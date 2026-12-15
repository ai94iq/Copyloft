using System.ComponentModel;
using Avalonia;
using Avalonia.Controls;
using Copyloft.Presentation.Features.ClipboardPanel;

namespace Copyloft.Desktop.Controls;

/// <summary>
/// Shows the Clear all confirmation as a destructive <see cref="InlineDialog"/> while the panel
/// asks for it, so the window key handlers stand aside and Enter cannot clear by default.
/// </summary>
internal static class ClearConfirm
{
    public static void Attach(Visual anchor, ClipboardPanelViewModel panel)
    {
        InlineDialog? open = null;
        panel.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName != nameof(ClipboardPanelViewModel.IsConfirmingClear)) return;
            if (!panel.IsConfirmingClear)
            {
                open?.Cancel();
                return;
            }

            if (open is not null || Avalonia.Controls.Primitives.OverlayLayer.GetOverlayLayer(anchor) is null) return;
            open = new InlineDialog(Tr.Get("Panel_ClearAll"), Tr.Get("Panel_ClearYes"),
                new TextBlock { Text = Tr.Get("Panel_ClearConfirm"), TextWrapping = Avalonia.Media.TextWrapping.Wrap })
            {
                IsDestructive = true,
            };
            UiTask.Run(() => AskAsync(open, anchor, panel, () => open = null), "Clearing the history");
        };
    }

    private static async Task AskAsync(InlineDialog dialog, Visual anchor, ClipboardPanelViewModel panel, Action closed)
    {
        bool accepted;
        try
        {
            accepted = await dialog.ShowAsync(anchor);
        }
        finally
        {
            closed();
        }

        if (accepted) await panel.ConfirmClearCommand.ExecuteAsync(null);
        else if (panel.IsConfirmingClear) panel.CancelClearCommand.Execute(null);
    }
}
