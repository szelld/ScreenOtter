namespace OsEventEngine.Native;

using MonkeyStack.Core.Character;

/// <summary>
/// Egy monitor téglalapja kétféle koordináta-rendszerben: fizikai pixelben és a mi folyamatunk (a host)
/// DPI-tudatossága szerinti, a Windows által virtualizált koordinátákban.
/// </summary>
/// <param name="Physical">A monitor fizikai pixelben (PerMonitorV2 szálkörnyezetből lekérdezve).</param>
/// <param name="Host">Ugyanez a monitor a host szálkörnyezetéből lekérdezve.</param>
internal readonly record struct MonitorSpace(ScreenRect Physical, ScreenRect Host)
{
    /// <summary>
    /// Fizikai téglalap átvitele a host koordináta-rendszerébe. Azzal a monitorral váltunk, amelyikkel a téglalap
    /// a legnagyobb területen fed át (mint a <c>MonitorFromRect</c>), átfedés híján a legközelebbivel.
    /// </summary>
    /// <remarks>
    /// Erre vegyes DPI-nél van szükség: rendszerszintű (WPF alapértelmezés) vagy DPI-tudatlan folyamatban a
    /// <c>GetMonitorInfo</c> a nem rendszer-DPI-jű monitort virtualizált koordinátákban adja, a DWM kerete viszont
    /// mindig fizikai pixel. Átváltás nélkül a két monitoron eltérő skálázásnál az ablakok elcsúsznak,
    /// a maximalizált ablak pedig lefedheti az (összezsugorított) monitort, és tévesen teljes képernyősnek számít.
    /// </remarks>
    public static ScreenRect ToHost(ScreenRect physical, IReadOnlyList<MonitorSpace> monitors)
    {
        ArgumentNullException.ThrowIfNull(monitors);
        if (monitors.Count == 0)
        {
            return physical;
        }

        var monitor = monitors[0];
        double bestArea = -1;
        double bestDistance = double.MaxValue;
        foreach (var candidate in monitors)
        {
            var m = candidate.Physical;
            double width = Math.Min(physical.Right, m.Right) - Math.Max(physical.Left, m.Left);
            double height = Math.Min(physical.Bottom, m.Bottom) - Math.Max(physical.Top, m.Top);
            double area = width > 0 && height > 0 ? width * height : 0;
            double distance = Math.Max(0, -width) + Math.Max(0, -height);
            if (area > bestArea || (area == 0 && bestArea == 0 && distance < bestDistance))
            {
                monitor = candidate;
                bestArea = area;
                bestDistance = distance;
            }
        }

        return monitor.Map(physical);
    }

    private ScreenRect Map(ScreenRect r)
    {
        double sx = Physical.Width > 0 ? Host.Width / Physical.Width : 1;
        double sy = Physical.Height > 0 ? Host.Height / Physical.Height : 1;
        return new ScreenRect(
            Host.Left + ((r.Left - Physical.Left) * sx),
            Host.Top + ((r.Top - Physical.Top) * sy),
            Host.Left + ((r.Right - Physical.Left) * sx),
            Host.Top + ((r.Bottom - Physical.Top) * sy));
    }
}
