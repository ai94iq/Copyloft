using System.Runtime.CompilerServices;
using Avalonia.Controls;
using Avalonia.Reactive;
using Avalonia.Media;
using Copyloft.Core.Theming;

namespace Copyloft.Desktop.Services;

// Window surfaces and backdrops, as main does them: Light and full black are opaque, Dark and
// System show the chosen backdrop, and the flyout is always acrylic. A window the backdrop does
// not reach (Windows 10, or no compositor) keeps its solid surface instead of turning clear.
internal static class WindowSurface
{
    private static readonly List<(WeakReference<Window> Window, string SurfaceKey, bool Flyout)> Attached = [];
    private static readonly ConditionalWeakTable<Window, IDisposable> Paints = new();
    private static AppSettings? _settings;

    // Windows attach once, in their constructor; they follow every later Apply.
    public static void Attach(Window window, string surfaceKey, bool flyout = false)
    {
        Attached.Add((new WeakReference<Window>(window), surfaceKey, flyout));
        window.PropertyChanged += (_, e) =>
        {
            if (e.Property == TopLevel.ActualTransparencyLevelProperty) Paint(window, surfaceKey);
        };
        ApplyTo(window, surfaceKey, flyout);
    }

    // Null (tests, or before startup applied the settings) leaves every window opaque.
    public static void Apply(AppSettings? settings)
    {
        _settings = settings;
        Attached.RemoveAll(entry => !entry.Window.TryGetTarget(out _));
        foreach (var (reference, key, flyout) in Attached)
            if (reference.TryGetTarget(out var window)) ApplyTo(window, key, flyout);
    }

    private static void ApplyTo(Window window, string surfaceKey, bool flyout)
    {
        window.TransparencyLevelHint = Levels(_settings, flyout);
        Paint(window, surfaceKey);
    }

    private static WindowTransparencyLevel[] Levels(AppSettings? settings, bool flyout)
    {
        if (settings is null) return [];
        if (flyout) return [WindowTransparencyLevel.AcrylicBlur];
        if (settings.Theme is AppTheme.Light or AppTheme.White or AppTheme.Black) return [];

        // ponytail: Avalonia has one Mica; Mica Alt shows as Mica until it offers the variant.
        return settings.Backdrop switch
        {
            BackdropKind.Mica or BackdropKind.MicaAlt => [WindowTransparencyLevel.Mica],
            BackdropKind.Acrylic => [WindowTransparencyLevel.AcrylicBlur],
            _ => [],
        };
    }

    // Live, an opaque window reports "Transparent" under WinUI composition, so only an actual
    // backdrop counts; anything else keeps the solid surface.
    public static bool ShowsBackdrop(WindowTransparencyLevel actual) =>
        actual == WindowTransparencyLevel.Mica ||
        actual == WindowTransparencyLevel.AcrylicBlur ||
        actual == WindowTransparencyLevel.Blur;

    // Avalonia's acrylic has no tint of its own (WinUI's does), so a blurred backdrop gets the
    // surface at 80% or Light text lands on whatever dark window sits behind. Mica arrives tinted
    // by the system. Anything else is opaque.
    public static double SurfaceOpacity(WindowTransparencyLevel actual) =>
        actual == WindowTransparencyLevel.Mica ? 0.0
        : actual == WindowTransparencyLevel.AcrylicBlur || actual == WindowTransparencyLevel.Blur ? 0.8
        : 1.0;

    private static void Paint(Window window, string surfaceKey)
    {
        var opacity = SurfaceOpacity(window.ActualTransparencyLevel);
        if (Paints.TryGetValue(window, out var previous))
        {
            previous.Dispose();
            Paints.Remove(window);
        }

        // Follows the surface resource, so a theme change repaints with the new color.
        Paints.Add(window, window.GetResourceObservable(surfaceKey).Subscribe(new AnonymousObserver<object?>(value =>
            window.Background = value switch
            {
                ISolidColorBrush brush when opacity < 1 => new SolidColorBrush(brush.Color, opacity),
                ISolidColorBrush { Color.A: < 255 } brush => new SolidColorBrush(Over(brush.Color, Canvas(window))),
                _ => value as IBrush,
            })));
    }

    /// <summary>
    /// Lays <paramref name="top"/> over <paramref name="under"/> as an opaque color. A translucent
    /// surface with no backdrop behind it shows whatever window sits underneath where the compositor
    /// honours alpha (X11 and XWayland), so it is laid over the canvas.
    /// </summary>
    internal static Color Over(Color top, Color under)
    {
        var a = top.A / 255.0;
        byte Mix(byte t, byte u) => (byte)Math.Round(t * a + u * (1 - a));
        return Color.FromRgb(Mix(top.R, under.R), Mix(top.G, under.G), Mix(top.B, under.B));
    }

    private static Color Canvas(Window window) =>
        window.TryFindResource("CopyloftCanvasBrush", window.ActualThemeVariant, out var canvas) &&
        canvas is ISolidColorBrush { Color.A: 255 } brush
            ? brush.Color
            : Colors.Black;
}
