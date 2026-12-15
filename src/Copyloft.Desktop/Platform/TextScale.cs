namespace Copyloft.Desktop.Platform;

/// <summary>
/// The Windows text size setting (Settings, Accessibility, Text size) as a factor: 1.0 at 100%,
/// up to 2.25. Other platforms scale text through their display scaling, so they read 1.0.
/// </summary>
internal static class TextScale
{
    private const string AccessibilityKey = @"Software\Microsoft\Accessibility";

    public static double Read()
    {
        if (!OperatingSystem.IsWindows()) return 1.0;

        using var key = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(AccessibilityKey);
        return key?.GetValue("TextScaleFactor") is int percent ? Normalize(percent) : 1.0;
    }

    public static double Normalize(int percent) => Math.Clamp(percent, 100, 225) / 100.0;
}
