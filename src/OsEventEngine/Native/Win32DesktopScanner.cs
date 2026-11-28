namespace OsEventEngine.Native;

using MonkeyStack.Core.Character;

/// <summary>
/// Az <see cref="IDesktopScanner"/> Win32 megvalósítása (Wrapper Facade az <c>EnumWindows</c>, a DWM,
/// az <c>EnumDisplayMonitors</c> és a DPI API-k fölött). A szűrés megegyezik az ablakszámlálóéval
/// (<see cref="WindowEnumerator.IsUserWindow"/>), kiegészítve a minimalizált és a shell-ablakok kizárásával.
/// A koordináták a host folyamat DPI-tudatossága szerintiek (<see cref="MonitorSpace"/>), vegyes DPI-jű monitoroknál is.
/// </summary>
internal sealed class Win32DesktopScanner : IDesktopScanner
{
    private const double BaseDpi = 96.0;

    // A tálca és az asztal: ezek nem platformok, a talajt a monitor munkaterülete adja.
    private static readonly HashSet<string> ShellClasses = new(StringComparer.Ordinal)
    {
        "Shell_TrayWnd",
        "Shell_SecondaryTrayWnd",
        "Progman",
        "WorkerW",
    };

    public DesktopScene Scan()
    {
        int awareness = GetDpiAwareness();
        var monitors = GetMonitors(awareness);

        // Az ablakok fizikai keretét PerMonitorV2 szálkörnyezetben kérjük le, ahol a DWM kerete és a monitorok
        // téglalapja ugyanabban a (fizikai) rendszerben van, majd monitoronként a host koordinátáiba váltjuk.
        // Így vegyes DPI-nél sem csúszik el a monitorinformáció (virtualizált) és a DWM keret (fizikai).
        IntPtr previous = TrySetThreadDpiAwareness(NativeMethods.DPI_AWARENESS_CONTEXT_PER_MONITOR_AWARE_V2);
        if (previous == IntPtr.Zero)
        {
            // Windows 10 1607 előtt nincs szálszintű DPI-váltás: a host koordinátáiban kérdezünk, a GetWindowRect
            // láthatatlan keretével együtt (ilyenkor a DWM keret nem lenne összevethető a monitorokkal).
            return new DesktopScene(GetWindows(useDwm: false), monitors.ConvertAll(m => m.Monitor));
        }

        List<MonitorSpace> spaces;
        List<SceneWindow> physicalWindows;
        try
        {
            spaces = monitors.ConvertAll(m => new MonitorSpace(GetPhysicalBounds(m.Handle) ?? m.Monitor.Bounds, m.Monitor.Bounds));
            physicalWindows = GetWindows(useDwm: true);
        }
        finally
        {
            TrySetThreadDpiAwareness(previous);
        }

        var windows = physicalWindows.ConvertAll(w => w with { Bounds = MonitorSpace.ToHost(w.Bounds, spaces) });
        return new DesktopScene(windows, monitors.ConvertAll(m => m.Monitor));
    }

    private static List<SceneWindow> GetWindows(bool useDwm)
    {
        var result = new List<SceneWindow>();
        var className = new char[64];
        NativeMethods.EnumWindowsProc callback = (hWnd, _) =>
        {
            if (!WindowEnumerator.IsUserWindow(hWnd) || NativeMethods.IsIconic(hWnd))
            {
                return true;
            }

            int length = NativeMethods.GetClassName(hWnd, className, className.Length);
            if (length > 0 && ShellClasses.Contains(new string(className, 0, length)))
            {
                return true;
            }

            if (TryGetBounds(hWnd, useDwm, out var bounds) && bounds.Width > 0 && bounds.Height > 0)
            {
                result.Add(new SceneWindow(bounds, NativeMethods.IsZoomed(hWnd)));
            }

            return true;
        };

        NativeMethods.EnumWindows(callback, IntPtr.Zero);
        GC.KeepAlive(callback);
        return result;
    }

    private static bool TryGetBounds(IntPtr hWnd, bool useDwm, out ScreenRect bounds)
    {
        // Windows 10+ alatt a GetWindowRect a láthatatlan (~7 px-es) átméretező keretet is tartalmazza,
        // ezért a DWM kiterjesztett keretét használjuk (fizikai pixel, ezért csak PerMonitorV2 szálkörnyezetben).
        int size = System.Runtime.InteropServices.Marshal.SizeOf<NativeMethods.RECT>();
        NativeMethods.RECT rect = default;
        bool ok = (useDwm && NativeMethods.DwmGetWindowRect(hWnd, NativeMethods.DWMWA_EXTENDED_FRAME_BOUNDS, out rect, size) == 0)
            || NativeMethods.GetWindowRect(hWnd, out rect);
        if (!ok)
        {
            bounds = default;
            return false;
        }

        bounds = ToRect(rect);
        return true;
    }

    private static List<(IntPtr Handle, SceneMonitor Monitor)> GetMonitors(int awareness)
    {
        var result = new List<(IntPtr Handle, SceneMonitor Monitor)>();
        double systemScale = awareness == NativeMethods.DPI_AWARENESS_SYSTEM_AWARE ? NativeMethods.GetDpiForSystem() / BaseDpi : 1.0;

        NativeMethods.MonitorEnumProc callback = (IntPtr hMonitor, IntPtr _, ref NativeMethods.RECT _, IntPtr _) =>
        {
            var info = new NativeMethods.MONITORINFO { cbSize = (uint)System.Runtime.InteropServices.Marshal.SizeOf<NativeMethods.MONITORINFO>() };
            if (!NativeMethods.GetMonitorInfo(hMonitor, ref info))
            {
                return true;
            }

            // DPI-tudatlan folyamatnál a Windows már 96 DPI-re virtualizálja a koordinátákat, rendszerszintűnél
            // egyetlen váltószám van; csak monitoronként tudatos (PerMonitorV2) folyamatnál kell a monitor saját DPI-je.
            double scale = awareness switch
            {
                NativeMethods.DPI_AWARENESS_PER_MONITOR_AWARE =>
                    NativeMethods.GetDpiForMonitor(hMonitor, NativeMethods.MDT_EFFECTIVE_DPI, out uint dpiX, out _) == 0 && dpiX > 0
                        ? dpiX / BaseDpi
                        : 1.0,
                NativeMethods.DPI_AWARENESS_SYSTEM_AWARE => systemScale,
                _ => 1.0,
            };

            result.Add((hMonitor, new SceneMonitor(ToRect(info.rcMonitor), ToRect(info.rcWork), scale)));
            return true;
        };

        NativeMethods.EnumDisplayMonitors(IntPtr.Zero, IntPtr.Zero, callback, IntPtr.Zero);
        GC.KeepAlive(callback);
        return result;
    }

    private static ScreenRect? GetPhysicalBounds(IntPtr hMonitor)
    {
        var info = new NativeMethods.MONITORINFO { cbSize = (uint)System.Runtime.InteropServices.Marshal.SizeOf<NativeMethods.MONITORINFO>() };
        return NativeMethods.GetMonitorInfo(hMonitor, ref info) ? ToRect(info.rcMonitor) : null;
    }

    private static IntPtr TrySetThreadDpiAwareness(IntPtr context)
    {
        try
        {
            return NativeMethods.SetThreadDpiAwarenessContext(context);
        }
        catch (EntryPointNotFoundException)
        {
            return IntPtr.Zero;
        }
    }

    private static int GetDpiAwareness()
    {
        try
        {
            return NativeMethods.GetAwarenessFromDpiAwarenessContext(NativeMethods.GetThreadDpiAwarenessContext());
        }
        catch (EntryPointNotFoundException)
        {
            // Windows 10 1607 előtt: rendszerszintű tudatosságot feltételezünk (a WPF alapértelmezése).
            return NativeMethods.DPI_AWARENESS_SYSTEM_AWARE;
        }
    }

    private static ScreenRect ToRect(NativeMethods.RECT r) => new(r.Left, r.Top, r.Right, r.Bottom);
}
