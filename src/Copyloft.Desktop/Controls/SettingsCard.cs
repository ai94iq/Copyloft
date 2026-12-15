using Avalonia;
using Avalonia.Controls;

namespace Copyloft.Desktop.Controls;

// One settings row: header and optional description on the leading side, the control on the
// trailing side, or under the header when the row is too narrow (:narrow). The template lives
// in SettingsPage's styles, its only user.
public sealed class SettingsCard : ContentControl
{
    public static readonly StyledProperty<string?> HeaderProperty =
        AvaloniaProperty.Register<SettingsCard, string?>(nameof(Header));

    public static readonly StyledProperty<string?> DescriptionProperty =
        AvaloniaProperty.Register<SettingsCard, string?>(nameof(Description));

    public string? Header
    {
        get => GetValue(HeaderProperty);
        set => SetValue(HeaderProperty, value);
    }

    public string? Description
    {
        get => GetValue(DescriptionProperty);
        set => SetValue(DescriptionProperty, value);
    }

    /// <summary>The narrowest the header may get before the control moves under it.</summary>
    public const double MinHeaderWidth = 160;

    private const double HeaderGap = 16;

    protected override Size MeasureOverride(Size availableSize)
    {
        if (Content is Control content && !double.IsInfinity(availableSize.Width))
        {
            content.Measure(Size.Infinity);
            var room = availableSize.Width - Padding.Left - Padding.Right - HeaderGap - content.DesiredSize.Width;
            PseudoClasses.Set(":narrow", room < MinHeaderWidth);
        }

        return base.MeasureOverride(availableSize);
    }
}
