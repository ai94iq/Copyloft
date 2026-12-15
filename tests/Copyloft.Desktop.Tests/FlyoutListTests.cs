using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.Media.Imaging;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Copyloft.Desktop.Controls;
using Copyloft.Presentation.Features.ClipboardPanel;
using NSubstitute;
using SkiaSharp;

namespace Copyloft.Desktop.Tests;

public sealed class FlyoutListTests
{
    private static void Press(FlyoutTestKit kit, Key key, RawInputModifiers modifiers = RawInputModifiers.None)
    {
        kit.Window.KeyPress(key, modifiers, PhysicalKey.None, null);
        kit.Window.KeyRelease(key, modifiers, PhysicalKey.None, null);
        Dispatcher.UIThread.RunJobs();
    }

    private static FlyoutTestKit OpenWith(params string[] clips) => OpenWith(canPaste: true, clips);

    private static FlyoutTestKit OpenWith(bool canPaste, params string[] clips)
    {
        var kit = new FlyoutTestKit(canPaste);
        foreach (var clip in clips) kit.AddClip(clip);
        kit.Window.ShowFlyout();
        Dispatcher.UIThread.RunJobs();
        return kit;
    }

    [Fact]
    public Task Typing_goes_to_the_search_box() => Ui.Run(() =>
    {
        var kit = OpenWith("alpha");

        kit.Window.KeyTextInput("al");
        Dispatcher.UIThread.RunJobs();

        Assert.Equal("al", kit.ViewModel.SearchText);
    });

    // Keys arrive while the search box has focus.
    [Fact]
    public Task Enter_in_an_open_dialog_does_not_paste() => Ui.Run(async () =>
    {
        var kit = OpenWith("first");
        var dialog = new InlineDialog("New category", "Create", new TextBox()).ShowAsync(kit.Window);
        Dispatcher.UIThread.RunJobs();

        Press(kit, Key.Enter);

        Assert.True(await dialog.WaitAsync(TimeSpan.FromSeconds(5)));
        _ = kit.PasteBack.DidNotReceiveWithAnyArgs().IntoAsync(default);
        Assert.True(kit.Window.IsOpen);
    });

    [Fact]
    public Task Delete_removes_the_keyboard_row() => Ui.Run(() =>
    {
        var kit = OpenWith("first", "second");
        kit.ViewModel.MoveSelection(1);
        var selected = kit.ViewModel.SelectedItem!;

        Press(kit, Key.Delete);

        Assert.DoesNotContain(selected, kit.ViewModel.Items);
        Assert.True(kit.ViewModel.HasPendingDelete);
    });

    [Fact]
    public Task Delete_inside_search_text_edits_it() => Ui.Run(() =>
    {
        var kit = OpenWith("ab");
        kit.Window.KeyTextInput("ab");
        Dispatcher.UIThread.RunJobs();
        kit.Window.FindControl<TextBox>("SearchBox")!.CaretIndex = 0;

        Press(kit, Key.Delete);

        Assert.False(kit.ViewModel.HasPendingDelete);
    });

    [Fact]
    public Task Ctrl_P_pins_the_keyboard_row() => Ui.Run(async () =>
    {
        var kit = OpenWith("first");
        kit.ViewModel.MoveSelection(1);
        var selected = kit.ViewModel.SelectedItem!;

        Press(kit, Key.P, RawInputModifiers.Control);

        await kit.Repository.Received().SetPinnedAsync(selected.Id, true, Arg.Any<CancellationToken>(), Arg.Any<IReadOnlyCollection<long>?>());
    });

    [Fact]
    public Task Shift_F10_opens_the_category_menu() => Ui.Run(() =>
    {
        var kit = OpenWith("first");
        kit.ViewModel.MoveSelection(1);
        ClipItemViewModel? asked = null;
        kit.ViewModel.CategoryMenuRequested += item => asked = item;

        Press(kit, Key.F10, RawInputModifiers.Shift);

        Assert.NotNull(asked);
        Assert.Same(kit.ViewModel.SelectedItem, asked);
    });

    [Fact]
    public Task Rows_offer_a_context_menu() => Ui.Run(() =>
    {
        var kit = OpenWith("first");
        var row = kit.Window.FindControl<ListBox>("ClipList")!.ContainerFromIndex(0)!;

        Assert.Equal(3, Assert.IsType<ContextMenu>(row.ContextMenu).Items.Count);
    });

    [Theory]
    [InlineData("OpenHistoryButton")]
    [InlineData("SelectButton")]
    [InlineData("ClearAllButton")]
    public Task Footer_buttons_take_focus(string name) => Ui.Run(() =>
    {
        var kit = OpenWith("first");

        Assert.True(kit.Window.FindControl<Button>(name)!.Focusable);
    });

    [Theory]
    [InlineData(false, "Pin")]
    [InlineData(true, "Unpin")]
    public Task The_pin_button_says_what_it_does(bool pinned, string expected) => Ui.Run(() =>
    {
        var kit = new FlyoutTestKit();
        kit.StoreClip("first", pinned);
        kit.ViewModel.Items.Add(new ClipItemViewModel(new Copyloft.Core.Models.ClipListItem(1, "first", "Notepad", pinned, DateTimeOffset.UtcNow,
            new Copyloft.Core.Models.PageCursor("x", 1)), Substitute.For<Copyloft.Presentation.Services.IDateFormatter>(), kit.ViewModel));
        kit.Window.ShowFlyout();
        Dispatcher.UIThread.RunJobs();
        var row = kit.Window.FindControl<ListBox>("ClipList")!.ContainerFromIndex(0)!;
        var pin = row.GetVisualDescendants().OfType<Button>().Single(b => b.Command == ((ClipItemViewModel)row.DataContext!).TogglePinCommand);

        Assert.Equal(expected, Avalonia.Automation.AutomationProperties.GetName(pin));
        Assert.Equal(expected, ToolTip.GetTip(pin));
    });

    [Fact]
    public Task Rows_have_screen_reader_names() => Ui.Run(() =>
    {
        var kit = OpenWith("alpha");
        var list = kit.Window.FindControl<ListBox>("ClipList")!;

        Assert.StartsWith("alpha, Notepad", Avalonia.Automation.AutomationProperties.GetName(list.ContainerFromIndex(0)!));
    });

    [Fact]
    public Task Enter_in_the_clear_confirm_cancels() => Ui.Run(() =>
    {
        var kit = OpenWith("first");
        kit.ViewModel.RequestClearCommand.Execute(null);
        Dispatcher.UIThread.RunJobs();

        Press(kit, Key.Enter);

        _ = kit.Clipboard.DidNotReceiveWithAnyArgs().WriteText(default!);
        _ = kit.Repository.DidNotReceiveWithAnyArgs().ClearUnpinnedAsync(default);
        Assert.False(kit.ViewModel.IsConfirmingClear);
        Assert.True(kit.Window.IsOpen);
    });

    [Fact]
    public Task The_clear_confirm_clears_on_its_button() => Ui.Run(async () =>
    {
        var kit = OpenWith("first");
        kit.ViewModel.RequestClearCommand.Execute(null);
        var dialog = DialogDriver.Open(kit.Window);

        DialogDriver.Click(dialog.FindControl<Button>("PrimaryButton")!);

        await kit.Repository.Received().ClearUnpinnedAsync(Arg.Any<CancellationToken>());
        Assert.Null(InlineDialog.OpenIn(kit.Window));
    });

    [Theory]
    [InlineData(Key.Down, RawInputModifiers.None)]
    [InlineData(Key.D1, RawInputModifiers.Control)]
    public Task The_clear_confirm_holds_list_keys(Key key, RawInputModifiers modifiers) => Ui.Run(() =>
    {
        var kit = OpenWith("first", "second");
        var selected = kit.ViewModel.SelectedItem;
        kit.ViewModel.RequestClearCommand.Execute(null);
        Dispatcher.UIThread.RunJobs();

        Press(kit, key, modifiers);

        Assert.Same(selected, kit.ViewModel.SelectedItem);
        _ = kit.Clipboard.DidNotReceiveWithAnyArgs().WriteText(default!);
        Assert.True(kit.ViewModel.IsConfirmingClear);
    });

    // Wayland: no keystroke can reach other apps, so the pick is copied and a hint says how to paste.
    [Fact]
    public Task Where_paste_back_is_impossible_the_pick_is_copied_with_a_hint() => Ui.Run(() =>
    {
        var kit = OpenWith(canPaste: false, "first");

        Press(kit, Key.Enter);

        _ = kit.Clipboard.Received().WriteText("first");
        _ = kit.PasteBack.DidNotReceiveWithAnyArgs().IntoAsync(default);
        Assert.False(kit.Window.IsOpen);
        Assert.True(kit.Window.Hint?.IsVisible);
        Assert.Contains(OperatingSystem.IsMacOS() ? "Cmd+V" : "Ctrl+V", kit.Window.Hint!.Text);
        var frame = Assert.IsType<Border>(kit.Window.Hint.Content);
        Assert.True(frame.BorderThickness.Left > 0 && frame.BorderBrush is not null, "the hint needs a visible edge");
    });

    [Fact]
    public Task Down_then_enter_pastes_that_clip_into_the_previous_window() => Ui.Run(() =>
    {
        var kit = OpenWith("first", "second");

        Press(kit, Key.Down);
        Press(kit, Key.Down);
        Press(kit, Key.Enter);

        _ = kit.Clipboard.Received().WriteText("second");
        kit.PasteBack.Received().IntoAsync(new IntPtr(42));
        Assert.False(kit.Window.IsOpen);
    });

    // A slow write (an image load) that ends after the user closed the flyout sends no keystroke.
    [Fact]
    public Task Late_pick_does_not_paste() => Ui.Run(() =>
    {
        var kit = OpenWith("first");
        var write = new TaskCompletionSource<bool>();
        kit.Clipboard.WriteText("first").Returns(write.Task);

        Press(kit, Key.Enter);
        kit.Window.HideFlyout();
        write.SetResult(true);
        Dispatcher.UIThread.RunJobs();

        _ = kit.PasteBack.DidNotReceiveWithAnyArgs().IntoAsync(default);
    });

    [Fact]
    public Task Ctrl_and_a_digit_picks_that_row() => Ui.Run(() =>
    {
        var kit = OpenWith("first", "second", "third");

        Press(kit, Key.D2, RawInputModifiers.Control);

        _ = kit.Clipboard.Received().WriteText("second");
    });

    [Fact]
    public Task Escape_leaves_select_mode_before_it_closes() => Ui.Run(() =>
    {
        var kit = OpenWith("first");
        kit.ViewModel.ToggleSelectionCommand.Execute(null);

        Press(kit, Key.Escape);
        Assert.False(kit.ViewModel.IsSelecting);
        Assert.True(kit.Window.IsOpen);

        Press(kit, Key.Escape);
        Assert.False(kit.Window.IsOpen);
    });

    [Fact]
    public Task Every_row_shows_its_preview() => Ui.Run(() =>
    {
        var kit = OpenWith("alpha", "beta");

        var list = kit.Window.FindControl<ListBox>("ClipList")!;

        Assert.Equal(2, list.ItemCount);
    });

    [Fact]
    public Task A_png_becomes_a_bitmap_and_garbage_becomes_nothing() => Ui.Run(() =>
    {
        using var source = new SKBitmap(4, 4);
        var png = source.Encode(SKEncodedImageFormat.Png, 100).ToArray();
        var converter = BytesToBitmapConverter.Instance;

        Assert.IsType<Bitmap>(converter.Convert(png, typeof(Bitmap), null, System.Globalization.CultureInfo.InvariantCulture));
        Assert.Null(converter.Convert(null, typeof(Bitmap), null, System.Globalization.CultureInfo.InvariantCulture));
        Assert.Null(converter.Convert(new byte[] { 1, 2, 3 }, typeof(Bitmap), null, System.Globalization.CultureInfo.InvariantCulture));
    });
}
