using Avalonia.Automation;
using Avalonia.Controls;
using Copyloft.Desktop.Controls;
using Copyloft.Desktop.Features;

namespace Copyloft.Desktop.Tests;

public sealed class LiveRegionTests
{
    [Theory]
    [InlineData("ExportStatus", AutomationLiveSetting.Polite)]
    [InlineData("ExportError", AutomationLiveSetting.Assertive)]
    [InlineData("UpdateStatus", AutomationLiveSetting.Polite)]
    [InlineData("UpdateError", AutomationLiveSetting.Assertive)]
    [InlineData("HotkeyWarning", AutomationLiveSetting.Assertive)]
    public Task Settings_status_lines_are_announced(string name, AutomationLiveSetting expected) => Ui.Run(() =>
    {
        var kit = new SettingsKit();

        Assert.Equal(expected, AutomationProperties.GetLiveSetting(kit.Page.FindControl<Control>(name)!));
    });

    [Theory]
    [InlineData("UndoText")]
    [InlineData("CopyNotice")]
    public Task History_notices_are_announced(string name) => Ui.Run(() =>
    {
        var page = new HistoryPage(new ViewModelKit().ViewModel);

        Assert.Equal(AutomationLiveSetting.Polite, AutomationProperties.GetLiveSetting(page.FindControl<Control>(name)!));
    });

    [Fact]
    public Task The_flyout_undo_is_announced() => Ui.Run(() =>
    {
        var kit = new FlyoutTestKit();

        Assert.Equal(AutomationLiveSetting.Polite, AutomationProperties.GetLiveSetting(kit.Window.FindControl<Control>("UndoText")!));
    });

    [Fact]
    public Task A_dialog_error_is_assertive() => Ui.Run(() =>
    {
        var dialog = new InlineDialog("Rename", "Save");

        Assert.Equal(AutomationLiveSetting.Assertive, AutomationProperties.GetLiveSetting(dialog.FindControl<Control>("ErrorText")!));
    });
}
