using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Styling;
using Avalonia.Threading;
using Copyloft.Core.Theming;
using Copyloft.Desktop.Services;
using Copyloft.Desktop.Shell;
using Copyloft.Presentation.Hosting;

namespace Copyloft.Desktop.Tests;

// Main's rule: Light and full black are opaque; Dark and System show the chosen backdrop; the
// flyout is always acrylic. Where the backdrop is not available the window keeps its surface.
public sealed class WindowSurfaceTests
{
    private static Window Shown(Window window)
    {
        window.Show();
        Dispatcher.UIThread.RunJobs();
        return window;
    }

    private static WindowTransparencyLevel[] Levels(string kind) => kind switch
    {
        "Mica" => [WindowTransparencyLevel.Mica],
        "Acrylic" => [WindowTransparencyLevel.AcrylicBlur],
        _ => [],
    };

    private static void With(AppSettings settings, Action body)
    {
        try
        {
            WindowSurface.Apply(settings);
            body();
        }
        finally
        {
            WindowSurface.Apply(null);
        }
    }

    [Theory]
    [InlineData(AppTheme.Dark, BackdropKind.Mica, "Mica")]
    [InlineData(AppTheme.System, BackdropKind.Acrylic, "Acrylic")]
    [InlineData(AppTheme.Dark, BackdropKind.None, "None")]
    [InlineData(AppTheme.Light, BackdropKind.Mica, "None")]
    [InlineData(AppTheme.Black, BackdropKind.Acrylic, "None")]
    public Task The_main_window_asks_for_the_backdrop_its_theme_allows(AppTheme theme, BackdropKind backdrop, string expected) => Ui.Run(() =>
        With(new AppSettings { Theme = theme, Backdrop = backdrop }, () =>
        {
            var window = Shown(new MainWindow(new AppLifetime()));

            Assert.Equal(Levels(expected), window.TransparencyLevelHint);
        }));

    [Fact]
    public Task The_flyout_is_always_acrylic() => Ui.Run(() =>
        With(new AppSettings { Theme = AppTheme.Light, Backdrop = BackdropKind.None }, () =>
        {
            var kit = new FlyoutTestKit();

            Assert.Equal(Levels("Acrylic"), kit.Window.TransparencyLevelHint);
        }));

    [Fact]
    public Task A_theme_change_reaches_open_windows() => Ui.Run(() =>
        With(new AppSettings { Theme = AppTheme.Dark, Backdrop = BackdropKind.Mica }, () =>
        {
            var window = Shown(new MainWindow(new AppLifetime()));

            WindowSurface.Apply(new AppSettings { Theme = AppTheme.Light, Backdrop = BackdropKind.Mica });

            Assert.Empty(window.TransparencyLevelHint);
        }));

    // Headless has no Mica, the same as Windows 10: the window must not turn see-through.
    [Fact]
    public Task Without_the_backdrop_the_window_keeps_its_canvas() => Ui.Run(() =>
        With(new AppSettings { Theme = AppTheme.Dark, Backdrop = BackdropKind.Mica }, () =>
        {
            Avalonia.Application.Current!.RequestedThemeVariant = ThemeVariant.Dark;
            var window = Shown(new MainWindow(new AppLifetime()));

            Assert.Equal(Color.Parse("#202020"), Assert.IsType<ISolidColorBrush>(window.Background, exactMatch: false).Color);
        }));

    // Live, an opaque window still reports "Transparent" (WinUI composition): only a real
    // backdrop may clear the surface, or Light shows black behind dark text.
    [Theory]
    [InlineData("Mica", true)]
    [InlineData("AcrylicBlur", true)]
    [InlineData("Blur", true)]
    [InlineData("Transparent", false)]
    [InlineData("None", false)]
    public void Only_a_real_backdrop_clears_the_surface(string level, bool seeThrough)
    {
        var actual = level switch
        {
            "Mica" => WindowTransparencyLevel.Mica,
            "AcrylicBlur" => WindowTransparencyLevel.AcrylicBlur,
            "Blur" => WindowTransparencyLevel.Blur,
            "Transparent" => WindowTransparencyLevel.Transparent,
            _ => WindowTransparencyLevel.None,
        };

        Assert.Equal(seeThrough, WindowSurface.ShowsBackdrop(actual));
    }

    // Avalonia's acrylic has no tint of its own: without the surface over it, Light text sat on
    // the dark desktop. Blur gets the surface at 80%; Mica is tinted by the system; else opaque.
    [Theory]
    [InlineData("AcrylicBlur", 0.8)]
    [InlineData("Blur", 0.8)]
    [InlineData("Mica", 0.0)]
    [InlineData("Transparent", 1.0)]
    [InlineData("None", 1.0)]
    public void The_surface_tints_each_backdrop(string level, double opacity)
    {
        var actual = level switch
        {
            "Mica" => WindowTransparencyLevel.Mica,
            "AcrylicBlur" => WindowTransparencyLevel.AcrylicBlur,
            "Blur" => WindowTransparencyLevel.Blur,
            "Transparent" => WindowTransparencyLevel.Transparent,
            _ => WindowTransparencyLevel.None,
        };

        Assert.Equal(opacity, WindowSurface.SurfaceOpacity(actual));
    }

    [Fact]
    public void Over_lays_a_translucent_card_over_the_canvas_as_an_opaque_color()
    {
        var color = WindowSurface.Over(Color.Parse("#0DFFFFFF"), Color.Parse("#202020"));

        Assert.Equal(Color.Parse("#2B2B2B"), color);
    }

    [Theory]
    [InlineData("#0000FF", "#80007F")]
    [InlineData("#80FFFFFF", "#800000")]
    public Task A_translucent_surface_paints_opaque(string canvas, string expected) => Ui.Run(() =>
    {
        var window = new Window();
        window.Resources["TestSurface"] = new SolidColorBrush(Color.Parse("#80FF0000"));
        window.Resources["CopyloftCanvasBrush"] = new SolidColorBrush(Color.Parse(canvas));
        WindowSurface.Attach(window, "TestSurface");
        Shown(window);

        Assert.Equal(Color.Parse(expected), Assert.IsType<ISolidColorBrush>(window.Background, exactMatch: false).Color);
        window.Close();
    });

    [Fact]
    public void Over_keeps_each_channel_apart()
    {
        var color = WindowSurface.Over(Color.Parse("#80FF0000"), Color.Parse("#0000FF"));

        Assert.Equal(Color.Parse("#80007F"), color);
    }

    [Fact]
    public void Over_clear_shows_the_under_color()
    {
        var color = WindowSurface.Over(Color.Parse("#00123456"), Color.Parse("#ABCDEF"));

        Assert.Equal(Color.Parse("#ABCDEF"), color);
    }

    [Fact]
    public void Over_rounds_half_fractions_up()
    {
        var color = WindowSurface.Over(Color.Parse("#C0C8C8C8"), Colors.Black);

        Assert.Equal(Color.Parse("#979797"), color);
    }

    [Fact]
    public void Over_keeps_an_opaque_color_unchanged()
    {
        var color = WindowSurface.Over(Color.Parse("#FF336699"), Colors.Black);

        Assert.Equal(Color.Parse("#336699"), color);
    }
}
