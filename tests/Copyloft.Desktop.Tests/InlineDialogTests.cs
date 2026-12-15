using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.VisualTree;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Threading;
using Copyloft.Desktop.Controls;

namespace Copyloft.Desktop.Tests;

// Drives an open InlineDialog the way a user would.
internal static class DialogDriver
{
    public static Window Window()
    {
        var window = new Window { Width = 400, Height = 400, Content = new Panel() };
        window.Show();
        return window;
    }

    public static InlineDialog Open(Window window)
    {
        Dispatcher.UIThread.RunJobs();
        return InlineDialog.OpenIn(window) ?? throw new InvalidOperationException("no dialog is open");
    }

    public static IReadOnlyList<TextBox> Boxes(InlineDialog dialog) =>
        dialog.GetLogicalDescendantsOf<TextBox>();

    public static void Click(Button button)
    {
        button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        Dispatcher.UIThread.RunJobs();
    }

    // Lays the window out first: until then a dialog's content has no visual route to it.
    public static void Press(Control target, Key key)
    {
        Dispatcher.UIThread.RunJobs();
        (Avalonia.Controls.TopLevel.GetTopLevel(target) as Window)?.UpdateLayout();
        target.RaiseEvent(new KeyEventArgs { RoutedEvent = InputElement.KeyDownEvent, Key = key });
        Dispatcher.UIThread.RunJobs();
    }

    private static IReadOnlyList<T> GetLogicalDescendantsOf<T>(this InlineDialog dialog) =>
        Avalonia.LogicalTree.LogicalExtensions.GetLogicalDescendants(dialog).OfType<T>().ToList();
}

public sealed class InlineDialogTests
{
    private static (InlineDialog Dialog, TextBox Box) Build()
    {
        var box = new TextBox();
        return (new InlineDialog("Rename", "Save", box), box);
    }

    [Fact]
    public Task A_dialog_shows_over_the_window_and_focuses_its_input() => Ui.Run(() =>
    {
        var window = DialogDriver.Window();
        var (dialog, box) = Build();

        _ = dialog.ShowAsync(window);
        Dispatcher.UIThread.RunJobs();

        Assert.Same(dialog, InlineDialog.OpenIn(window));
        Assert.Equal("Rename", dialog.FindControl<TextBlock>("TitleText")!.Text);
        Assert.True(box.IsFocused);
    });

    [Fact]
    public Task Cancel_closes_with_false() => Ui.Run(async () =>
    {
        var window = DialogDriver.Window();
        var (dialog, _) = Build();
        var result = dialog.ShowAsync(window);

        DialogDriver.Click(dialog.FindControl<Button>("CancelButton")!);

        Assert.False(await result.WaitAsync(TimeSpan.FromSeconds(5)));
        Assert.Null(InlineDialog.OpenIn(window));
    });

    [Fact]
    public Task The_primary_button_closes_with_true() => Ui.Run(async () =>
    {
        var window = DialogDriver.Window();
        var (dialog, _) = Build();
        var result = dialog.ShowAsync(window);

        DialogDriver.Click(dialog.FindControl<Button>("PrimaryButton")!);

        Assert.True(await result.WaitAsync(TimeSpan.FromSeconds(5)));
    });

    [Theory]
    [InlineData(Key.Enter, true)]
    [InlineData(Key.Escape, false)]
    public Task Enter_accepts_and_esc_cancels(Key key, bool expected) => Ui.Run(async () =>
    {
        var window = DialogDriver.Window();
        var (dialog, box) = Build();
        var result = dialog.ShowAsync(window);

        DialogDriver.Press(box, key);

        Assert.Equal(expected, await result.WaitAsync(TimeSpan.FromSeconds(5)));
    });

    [Fact]
    public Task A_failed_accept_check_keeps_the_dialog_open() => Ui.Run(() =>
    {
        var window = DialogDriver.Window();
        var (dialog, _) = Build();
        dialog.Accept = () => Task.FromResult(false);
        var result = dialog.ShowAsync(window);

        DialogDriver.Click(dialog.FindControl<Button>("PrimaryButton")!);

        Assert.False(result.IsCompleted);
        Assert.Same(dialog, InlineDialog.OpenIn(window));
    });

    [Fact]
    public Task A_disabled_primary_ignores_enter() => Ui.Run(() =>
    {
        var window = DialogDriver.Window();
        var (dialog, box) = Build();
        dialog.IsPrimaryEnabled = false;
        var result = dialog.ShowAsync(window);

        DialogDriver.Press(box, Key.Enter);

        Assert.False(result.IsCompleted);
        Assert.False(dialog.FindControl<Button>("PrimaryButton")!.IsEnabled);
    });

    [Fact]
    public Task An_error_shows_under_the_content() => Ui.Run(() =>
    {
        var window = DialogDriver.Window();
        var (dialog, _) = Build();
        _ = dialog.ShowAsync(window);

        dialog.ShowError("Taken");

        var error = dialog.FindControl<TextBlock>("ErrorText")!;
        Assert.True(error.IsVisible);
        Assert.Equal("Taken", error.Text);
    });

    private static InlineDialog Destructive() =>
        new("Delete category", "Delete", new TextBlock { Text = "Delete Work?" }) { IsDestructive = true };

    [Fact]
    public Task A_destructive_dialog_focuses_cancel() => Ui.Run(() =>
    {
        var window = DialogDriver.Window();
        var dialog = Destructive();

        _ = dialog.ShowAsync(window);
        Dispatcher.UIThread.RunJobs();

        Assert.True(dialog.FindControl<Button>("CancelButton")!.IsFocused);
    });

    [Theory]
    [InlineData("CancelButton", false)]
    [InlineData("PrimaryButton", true)]
    public Task Destructive_enter_presses_the_focused_button(string focused, bool expected) => Ui.Run(async () =>
    {
        var window = DialogDriver.Window();
        var dialog = Destructive();
        var result = dialog.ShowAsync(window);
        Dispatcher.UIThread.RunJobs();
        var button = dialog.FindControl<Button>(focused)!;
        button.Focus();

        DialogDriver.Press(button, Key.Enter);

        Assert.Equal(expected, await result.WaitAsync(TimeSpan.FromSeconds(5)));
    });

    [Fact]
    public Task Tab_stays_inside_the_dialog() => Ui.Run(() =>
    {
        var outside = new Button { Content = "Outside" };
        var window = new Window { Width = 400, Height = 400, Content = new StackPanel { Children = { outside, new Button { Content = "Other" } } } };
        window.Show();
        var (dialog, _) = Build();
        _ = dialog.ShowAsync(window);
        Dispatcher.UIThread.RunJobs();

        for (var i = 0; i < 4; i++)
        {
            window.KeyPress(Key.Tab, RawInputModifiers.None, PhysicalKey.None, null);
            Dispatcher.UIThread.RunJobs();
            var focused = window.FocusManager!.GetFocusedElement() as Visual;
            Assert.True(focused is not null && dialog.IsVisualAncestorOf(focused), $"tab {i} left the dialog");
        }
    });

    [Fact]
    public Task Closing_returns_focus_to_the_opener() => Ui.Run(async () =>
    {
        var opener = new Button { Content = "Open" };
        var window = new Window { Width = 400, Height = 400, Content = opener };
        window.Show();
        opener.Focus();
        var (dialog, _) = Build();
        var result = dialog.ShowAsync(window);
        Dispatcher.UIThread.RunJobs();

        DialogDriver.Click(dialog.FindControl<Button>("CancelButton")!);
        await result.WaitAsync(TimeSpan.FromSeconds(5));

        Assert.True(opener.IsFocused);
    });
}
