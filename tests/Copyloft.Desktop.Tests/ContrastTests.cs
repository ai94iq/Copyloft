using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Styling;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Copyloft.Desktop.Services;

namespace Copyloft.Desktop.Tests;

internal static class Contrast
{
    private static double Channel(byte c)
    {
        var s = c / 255.0;
        return s <= 0.04045 ? s / 12.92 : Math.Pow((s + 0.055) / 1.055, 2.4);
    }

    private static double Luminance(Color c) => 0.2126 * Channel(c.R) + 0.7152 * Channel(c.G) + 0.0722 * Channel(c.B);

    public static double Ratio(Color top, Color under)
    {
        var a = Luminance(WindowSurface.Over(top, under));
        var b = Luminance(under);
        return (Math.Max(a, b) + 0.05) / (Math.Min(a, b) + 0.05);
    }

    public static Color Of(IBrush? brush, double opacity = 1) =>
        brush is ISolidColorBrush solid
            ? Color.FromArgb((byte)Math.Round(solid.Color.A * solid.Opacity * opacity), solid.Color.R, solid.Color.G, solid.Color.B)
            : throw new InvalidOperationException($"not a solid brush: {brush}");
}

public sealed class ContrastTests
{
    [Theory]
    [InlineData("Light", "#FFFFFF")]
    [InlineData("Dark", "#2B2B2B")]
    public Task The_search_placeholder_reads_at_4_5(string variant, string card) => Ui.Run(() =>
    {
        Application.Current!.RequestedThemeVariant = variant == "Light" ? ThemeVariant.Light : ThemeVariant.Dark;
        var kit = new FlyoutTestKit();
        kit.AddClip("alpha");
        kit.Window.ShowFlyout();
        Dispatcher.UIThread.RunJobs();
        var box = kit.Window.FindControl<TextBox>("SearchBox")!;
        var placeholder = box.GetVisualDescendants().OfType<TextBlock>().First(t => t.Text == box.PlaceholderText && t.IsEffectivelyVisible);

        var ratio = Contrast.Ratio(Contrast.Of(placeholder.Foreground, placeholder.Opacity), Color.Parse(card));

        Assert.True(ratio >= 4.5, $"{variant} placeholder {ratio:F2}:1 {placeholder.Name} {placeholder.Classes}");
        kit.Window.HideFlyout();
    });

    [Theory]
    [InlineData("Light", "#FFFFFF")]
    [InlineData("Dark", "#2B2B2B")]
    public Task The_keyboard_row_has_a_3_to_1_edge(string variant, string card) => Ui.Run(() =>
    {
        Application.Current!.RequestedThemeVariant = variant == "Light" ? ThemeVariant.Light : ThemeVariant.Dark;
        var kit = new FlyoutTestKit();
        kit.AddClip("alpha");
        kit.Window.ShowFlyout();
        kit.ViewModel.MoveSelection(1);
        Dispatcher.UIThread.RunJobs();
        kit.Window.UpdateLayout();
        var row = kit.Window.FindControl<ListBox>("ClipList")!.ContainerFromIndex(0)!;
        var presenter = row.GetVisualDescendants().OfType<Avalonia.Controls.Presenters.ContentPresenter>().First(p => p.Name == "PART_ContentPresenter");

        Assert.Equal(3, presenter.BorderThickness.Left);
        var ratio = Contrast.Ratio(Contrast.Of(presenter.BorderBrush), Color.Parse(card));
        Assert.True(ratio >= 3, $"{variant} edge {ratio:F2}:1");
        kit.Window.HideFlyout();
    });

    [Theory]
    [InlineData("Light", "#EFEFEF")]
    [InlineData("Dark", "#2B2B2B")]
    public Task The_copied_notice_reads_on_the_layer_with_any_accent(string variant, string layer) => Ui.Run(() =>
    {
        Application.Current!.RequestedThemeVariant = variant == "Light" ? ThemeVariant.Light : ThemeVariant.Dark;
        var page = new Copyloft.Desktop.Features.HistoryPage(new ViewModelKit().ViewModel);
        var window = new Window { Content = page, Width = 800, Height = 600 };
        window.Show();
        var notice = page.FindControl<TextBlock>("CopyNotice")!;
        Application.Current.TryGetResource("SystemControlForegroundBaseHighBrush", window.ActualThemeVariant, out var baseHigh);

        Assert.Same(baseHigh, notice.Foreground);
        var ratio = Contrast.Ratio(Contrast.Of(notice.Foreground), Color.Parse(layer));
        Assert.True(ratio >= 4.5, $"{variant} notice {ratio:F2}:1");
        window.Close();
    });

    [Theory]
    [InlineData("Dark", "#2B2B2B")]
    [InlineData("Black", "#000000")]
    public Task Errors_read_as_critical_in_dark(string variant, string card) => Ui.Run(() =>
    {
        var theme = variant == "Dark" ? ThemeVariant.Dark : ThemeService.Black;
        Application.Current!.TryGetResource("SystemControlErrorTextForegroundBrush", theme, out var brush);

        var color = Contrast.Of(brush as IBrush);
        Assert.Equal(Color.Parse("#FF99A4"), color);
        Assert.True(Contrast.Ratio(color, Color.Parse(card)) >= 4.5);
    });
}
