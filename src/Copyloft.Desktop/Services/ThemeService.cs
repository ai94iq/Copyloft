using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Styling;
using Copyloft.Core.Theming;
using Copyloft.Presentation.Hosting;
using Copyloft.Presentation.Services;

namespace Copyloft.Desktop.Services;

// Maps the saved theme and accent onto Fluent. No accent means Fluent keeps the system accent.
// Full black is its own variant on top of Dark: only the surfaces in Exceptions.axaml differ.
public sealed class ThemeService : IThemeService
{
    private static readonly string[] AccentKeys =
    [
        "SystemAccentColor",
        "SystemAccentColorLight1", "SystemAccentColorLight2", "SystemAccentColorLight3",
        "SystemAccentColorDark1", "SystemAccentColorDark2", "SystemAccentColorDark3",
    ];

    private const string AccentTextKey = "SystemControlForegroundAccentBrush";

    public static ThemeVariant Black { get; } = new("Black", ThemeVariant.Dark);

    // Text and glyphs drawn on an accent fill. Fluent paints them white, which vanishes on the
    // pastel presets, so they follow the accent's lightness instead.
    public static IReadOnlyList<string> OnAccentKeys { get; } =
    [
        "AccentButtonForeground", "AccentButtonForegroundPointerOver", "AccentButtonForegroundPressed",
        "CheckBoxCheckGlyphForegroundChecked", "CheckBoxCheckGlyphForegroundCheckedPointerOver",
        "CheckBoxCheckGlyphForegroundCheckedPressed", "RadioButtonCheckGlyphFill",
    ];

    // An on toggle's track and knob. Pastel tracks read under 3:1 on Light's white cards, so
    // Light fills them with the accent's Dark2 shade; the knob follows whichever fill it sits on.
    private static readonly string[] ToggleTrackKeys =
        ["ToggleSwitchFillOn", "ToggleSwitchFillOnPointerOver", "ToggleSwitchFillOnPressed"];

    private static readonly string[] ToggleKnobKeys =
        ["ToggleSwitchKnobFillOn", "ToggleSwitchKnobFillOnPointerOver", "ToggleSwitchKnobFillOnPressed"];

    public void Apply(AppSettings settings)
    {
        var app = Application.Current!;
        app.RequestedThemeVariant = settings.Theme switch
        {
            AppTheme.Light or AppTheme.White => ThemeVariant.Light,
            AppTheme.Dark => ThemeVariant.Dark,
            AppTheme.Black => Black,
            _ => ThemeVariant.Default,
        };

        WindowSurface.Apply(settings);

        foreach (var key in AccentKeys.Concat(OnAccentKeys)) app.Resources.Remove(key);
        var light = Dictionary(app, ThemeVariant.Light);
        var dark = Dictionary(app, ThemeVariant.Dark);
        foreach (var key in ToggleTrackKeys.Concat(ToggleKnobKeys).Append(AccentTextKey))
        {
            light.Remove(key);
            dark.Remove(key);
        }

        if (settings.Accent is null) return;

        var shades = AccentPalette.Shades(settings.Accent);
        string[] values =
            [shades.Base, shades.Light1, shades.Light2, shades.Light3, shades.Dark1, shades.Dark2, shades.Dark3];
        for (var i = 0; i < AccentKeys.Length; i++)
            app.Resources[AccentKeys[i]] = Color.Parse(values[i]);

        var onAccent = new SolidColorBrush(OnAccent(Color.Parse(shades.Base)));
        foreach (var key in OnAccentKeys) app.Resources[key] = onAccent;
        light[AccentTextKey] = new SolidColorBrush(Color.Parse(shades.Dark2));

        var lightTrack = Color.Parse(shades.Dark2);
        foreach (var key in ToggleTrackKeys) light[key] = new SolidColorBrush(lightTrack);
        foreach (var key in ToggleKnobKeys)
        {
            light[key] = new SolidColorBrush(OnAccent(lightTrack));
            dark[key] = onAccent;
        }
    }

    // Same rule as the swatch check: light accents take black, dark ones white.
    private static Color OnAccent(Color accent)
    {
        var luminance = ((0.2126 * accent.R) + (0.7152 * accent.G) + (0.0722 * accent.B)) / 255.0;
        return luminance > 0.25 ? Colors.Black : Colors.White;
    }

    private static IResourceDictionary Dictionary(Application app, ThemeVariant variant)
    {
        if (!app.Resources.ThemeDictionaries.TryGetValue(variant, out var dictionary))
        {
            dictionary = new ResourceDictionary();
            app.Resources.ThemeDictionaries[variant] = dictionary;
        }

        return (IResourceDictionary)dictionary;
    }
}
