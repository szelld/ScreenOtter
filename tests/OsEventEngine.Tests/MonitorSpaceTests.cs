namespace OsEventEngine.Tests;

using MonkeyStack.Core.Character;
using OsEventEngine.Native;
using OsEventEngine.Platforms;

/// <summary>
/// Vegyes DPI: rendszerszintű (WPF alapértelmezés) folyamatban a 125%-os bal monitort a Windows virtualizálva adja,
/// a DWM keret viszont fizikai pixel. A <see cref="MonitorSpace"/> hozza közös rendszerbe a kettőt.
/// A számok egy valós elrendezésből jönnek: bal monitor 1920×1080 125%-on, fő monitor 1920×1080 100%-on, rendszer-DPI 96.
/// </summary>
public class MonitorSpaceTests
{
    private static readonly MonitorSpace Left = new(new ScreenRect(-1920, 0, 0, 1080), new ScreenRect(-1920, 0, -384, 864));
    private static readonly MonitorSpace Primary = new(new ScreenRect(0, 0, 1920, 1080), new ScreenRect(0, 0, 1920, 1080));
    private static readonly MonitorSpace[] Spaces = [Left, Primary];

    [Fact]
    public void SameScaleMonitorIsIdentity()
    {
        var rect = new ScreenRect(100, 200, 900, 700);

        Assert.Equal(rect, MonitorSpace.ToHost(rect, Spaces));
    }

    [Fact]
    public void ScaledMonitorIsShrunkAroundItsOrigin()
    {
        var mapped = MonitorSpace.ToHost(new ScreenRect(-1920, 0, 0, 1020), Spaces);

        Assert.Equal(new ScreenRect(-1920, 0, -384, 816), mapped);
    }

    [Fact]
    public void WindowSpanningMonitorsUsesTheOneWithLargestOverlap()
    {
        // Nagyobb része a fő monitoron van, ezért annak (azonos) váltásával kerül át.
        var rect = new ScreenRect(-100, 100, 900, 500);

        Assert.Equal(rect, MonitorSpace.ToHost(rect, Spaces));
    }

    [Fact]
    public void OffscreenWindowUsesTheNearestMonitor()
    {
        var mapped = MonitorSpace.ToHost(new ScreenRect(-2920, 100, -2420, 200), Spaces);

        Assert.Equal(new ScreenRect(-2720, 80, -2320, 160), mapped);
    }

    [Fact]
    public void MaximizedWindowOnScaledMonitorIsNotFullscreen()
    {
        // Átváltás nélkül a fizikai [-1920..0]×[0..1020] lefedné a virtualizált [-1920..-384]×[0..864] monitort,
        // és a talaj a tálca teteje (816) helyett a monitor aljára (864) kerülne.
        var window = new SceneWindow(MonitorSpace.ToHost(new ScreenRect(-1920, 0, 0, 1020), Spaces), IsMaximized: true);
        var scene = new DesktopScene(
            [window],
            [
                new SceneMonitor(Left.Host, new ScreenRect(-1920, 0, -384, 816), 1.0),
                new SceneMonitor(Primary.Host, new ScreenRect(0, 0, 1920, 1032), 1.0),
            ]);

        var (platforms, screens) = PlatformCalculator.Calculate(scene);

        Assert.False(screens[0].HasFullscreenWindow);
        Assert.Contains(new PlatformSegment(816, -1920, -384), platforms);
    }
}
