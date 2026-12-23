using System.Text.Encodings.Web;
using System.Text.Json;

namespace GCalTray.Services;

internal sealed class AppSettings
{
    /// <summary>Google-аккаунты (e-mail), между которыми переключается пользователь.</summary>
    public List<string> Accounts { get; set; } = new();

    /// <summary>Аккаунт по умолчанию (уходит в authuser). null — «как в браузере».</summary>
    public string? DefaultAccount { get; set; }

    public bool HotkeyEnabled { get; set; } = true;

    public string HotkeyPreset { get; set; } = HotkeyPresets.Default.Name;

    public bool StartWithWindows { get; set; }

    public bool FirstRunCompleted { get; set; }

    public AppSettings Clone() => new()
    {
        Accounts = new List<string>(Accounts),
        DefaultAccount = DefaultAccount,
        HotkeyEnabled = HotkeyEnabled,
        HotkeyPreset = HotkeyPreset,
        StartWithWindows = StartWithWindows,
        FirstRunCompleted = FirstRunCompleted,
    };
}

internal sealed class SettingsStore
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
    };

    private readonly string _directory;

    /// <param name="directory">Каталог настроек. null — %APPDATA%\GCalTray (в тестах подменяется на временный).</param>
    public SettingsStore(string? directory = null)
    {
        _directory = directory ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "GCalTray");
        FilePath = Path.Combine(_directory, "settings.json");
    }

    public string FilePath { get; }

    public AppSettings Load()
    {
        try
        {
            if (File.Exists(FilePath))
            {
                var loaded = JsonSerializer.Deserialize<AppSettings>(File.ReadAllText(FilePath), JsonOptions);
                if (loaded is not null)
                {
                    loaded.Accounts = Normalize(loaded.Accounts);
                    if (loaded.DefaultAccount is not null &&
                        !loaded.Accounts.Contains(loaded.DefaultAccount, StringComparer.OrdinalIgnoreCase))
                    {
                        loaded.DefaultAccount = null;
                    }

                    return loaded;
                }
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException)
        {
            // Повреждённый файл настроек не должен мешать запуску — стартуем со значениями по умолчанию.
        }

        return new AppSettings();
    }

    public void Save(AppSettings settings)
    {
        try
        {
            Directory.CreateDirectory(_directory);
            File.WriteAllText(FilePath, JsonSerializer.Serialize(settings, JsonOptions));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // Не смогли сохранить — не повод падать.
        }
    }

    internal static List<string> Normalize(IEnumerable<string?>? source)
    {
        var result = new List<string>();
        if (source is null)
        {
            return result;
        }

        foreach (var raw in source)
        {
            var value = raw?.Trim();
            if (value is null || !LooksLikeEmail(value))
            {
                continue;
            }

            if (!result.Contains(value, StringComparer.OrdinalIgnoreCase))
            {
                result.Add(value);
            }
        }

        return result;
    }

    internal static bool LooksLikeEmail(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return false;
        }

        var v = value.Trim();
        int at = v.IndexOf('@');
        return at > 0
            && at < v.Length - 3
            && v.IndexOf('@', at + 1) < 0
            && v.IndexOf('.', at) > at
            && !v.Any(char.IsWhiteSpace);
    }
}
