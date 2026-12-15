using Avalonia.Controls;
using Avalonia.Input;
using Copyloft.Presentation.Features.ClipboardPanel;

namespace Copyloft.Desktop.Controls;

/// <summary>
/// The row actions without a pointer: Delete removes the keyboard row (with undo), Ctrl+P pins
/// or unpins it, Shift+F10 or the menu key opens its category menu; every clip row also gets a
/// context menu with the same three actions.
/// </summary>
internal static class RowActions
{
    public static void Attach(ListBox list) =>
        list.ContainerPrepared += (_, e) =>
        {
            if (e.Container.DataContext is ClipItemViewModel item) e.Container.ContextMenu = Menu(item);
        };

    public static bool Handle(KeyEventArgs e, ClipItemViewModel? row)
    {
        if (row is null) return false;

        if (e.Key == Key.Delete && e.KeyModifiers == KeyModifiers.None)
            row.DeleteCommand.Execute(null);
        else if (e.Key == Key.P && e.KeyModifiers == KeyModifiers.Control)
            row.TogglePinCommand.Execute(null);
        else if ((e.Key == Key.F10 && e.KeyModifiers == KeyModifiers.Shift) || e.Key == Key.Apps)
            row.CategoryCommand.Execute(null);
        else
            return false;

        return true;
    }

    /// <summary>True when Delete belongs to the text box: text after the caret or a selection.</summary>
    public static bool DeleteEditsText(TextBox box) =>
        box.IsKeyboardFocusWithin &&
        (box.SelectionStart != box.SelectionEnd || box.CaretIndex < (box.Text?.Length ?? 0));

    private static ContextMenu Menu(ClipItemViewModel item) => new()
    {
        Items =
        {
            new MenuItem { Header = Tr.Get("Panel_PinToggle"), Command = item.TogglePinCommand, InputGesture = new KeyGesture(Key.P, KeyModifiers.Control) },
            new MenuItem { Header = Tr.Get("Panel_Category"), Command = item.CategoryCommand, InputGesture = new KeyGesture(Key.F10, KeyModifiers.Shift) },
            new MenuItem { Header = Tr.Get("Panel_Delete"), Command = item.DeleteCommand, InputGesture = new KeyGesture(Key.Delete) },
        },
    };
}
