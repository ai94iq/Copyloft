using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Data;
using Copyloft.Presentation.Features.ClipboardPanel;

namespace Copyloft.Desktop.Controls;

/// <summary>
/// Gives clip rows their spoken name and group headers their title as a level-2 heading, so a
/// screen reader does not read the view-model type names.
/// </summary>
internal static class ListNames
{
    public static void Attach(ListBox list) =>
        list.ContainerPrepared += (_, e) =>
        {
            switch (e.Container.DataContext)
            {
                case ClipItemViewModel:
                    e.Container.Bind(AutomationProperties.NameProperty, new Binding(nameof(ClipItemViewModel.AccessibleName)));
                    break;
                case ClipGroup group:
                    AutomationProperties.SetName(e.Container, group.Title);
                    AutomationProperties.SetHeadingLevel(e.Container, 2);
                    break;
            }
        };
}
