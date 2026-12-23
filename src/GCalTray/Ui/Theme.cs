using Microsoft.Win32;

namespace GCalTray.Ui;

/// <summary>Палитра попапа: подстраивается под светлую/тёмную тему Windows (AppsUseLightTheme).</summary>
internal sealed class Theme
{
    public required Color Bg { get; init; }

    public required Color Text { get; init; }

    public required Color Muted { get; init; }

    public required Color Disabled { get; init; }

    public required Color Accent { get; init; }

    public required Color OnAccent { get; init; }

    public required Color Hover { get; init; }

    public required Color Border { get; init; }

    public static Theme Current()
    {
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize");
            if (key?.GetValue("AppsUseLightTheme") is int light)
            {
                return light == 0 ? Dark() : Light();
            }
        }
        catch (Exception ex) when (ex is System.Security.SecurityException or UnauthorizedAccessException or IOException)
        {
            // Не смогли прочитать настройку — считаем тему светлой.
        }

        return Light();
    }

    public static Theme Dark() => new()
    {
        Bg = Color.FromArgb(32, 33, 36),
        Text = Color.FromArgb(232, 234, 237),
        Muted = Color.FromArgb(154, 160, 166),
        Disabled = Color.FromArgb(95, 99, 104),
        Accent = Color.FromArgb(138, 180, 248),
        OnAccent = Color.FromArgb(32, 33, 36),
        Hover = Color.FromArgb(60, 64, 67),
        Border = Color.FromArgb(60, 64, 67),
    };

    public static Theme Light() => new()
    {
        Bg = Color.White,
        Text = Color.FromArgb(32, 33, 36),
        Muted = Color.FromArgb(112, 117, 122),
        Disabled = Color.FromArgb(189, 193, 198),
        Accent = Color.FromArgb(26, 115, 232),
        OnAccent = Color.White,
        Hover = Color.FromArgb(241, 243, 244),
        Border = Color.FromArgb(218, 220, 224),
    };
}
