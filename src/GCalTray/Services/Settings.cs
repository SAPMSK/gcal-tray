using System.Text.Encodings.Web;
using System.Text.Json;

namespace GCalTray.Services;

/// <summary>Какой календарь открывать по клику на дату.</summary>
internal static class Providers
{
    public const string Google = "google";
    public const string Yandex = "yandex";

    /// <summary>Приводит значение из настроек к известному провайдеру (по умолчанию — Google).</summary>
    public static string Normalize(string? value) =>
        string.Equals(value?.Trim(), Yandex, StringComparison.OrdinalIgnoreCase) ? Yandex : Google;

    public static bool IsYandex(string? value) => Normalize(value) == Yandex;
}

internal sealed class AppSettings
{
    /// <summary>Какой календарь открывать: "google" (по умолчанию) или "yandex".</summary>
    public string Provider { get; set; } = Providers.Google;

    /// <summary>Google-аккаунты (e-mail), между которыми переключается пользователь.</summary>
    public List<string> Accounts { get; set; } = new();

    /// <summary>Аккаунт по умолчанию (уходит в authuser). null — «как в браузере».</summary>
    public string? DefaultAccount { get; set; }

    public bool HotkeyEnabled { get; set; } = true;

    public string HotkeyPreset { get; set; } = HotkeyPresets.Default.Name;

    public bool StartWithWindows { get; set; }

    public bool FirstRunCompleted { get; set; }

    /// <summary>Показывать рекламный блок в окне настроек (по умолчанию да).</summary>
    public bool AdsEnabled { get; set; } = true;

    /// <summary>
    /// Рекламные креативы: строки вида «Текст объявления|https://ссылка» (ссылка необязательна).
    /// Пусто — показывается заглушка «Здесь может быть ваша реклама».
    /// Правится прямо в settings.json, пересборка не нужна.
    /// </summary>
    public List<string> Ads { get; set; } = new();

    /// <summary>
    /// Шаблон ссылки на Яндекс Календарь для конкретного дня: {date} (ГГГГ-ММ-ДД), {y}, {m}, {d}.
    /// null/пусто — встроенный шаблон.
    /// </summary>
    public string? YandexDayUrl { get; set; }

    public AppSettings Clone() => new()
    {
        Provider = Provider,
        Accounts = new List<string>(Accounts),
        DefaultAccount = DefaultAccount,
        HotkeyEnabled = HotkeyEnabled,
        HotkeyPreset = HotkeyPreset,
        StartWithWindows = StartWithWindows,
        FirstRunCompleted = FirstRunCompleted,
        AdsEnabled = AdsEnabled,
        Ads = new List<string>(Ads),
        YandexDayUrl = YandexDayUrl,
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

    /// <summary>Переменная окружения для портативного запуска/QA: свой каталог настроек вместо %APPDATA%\GCalTray.</summary>
    public const string SettingsDirEnv = "GCALTRAY_SETTINGS_DIR";

    /// <param name="directory">Каталог настроек. null — %APPDATA%\GCalTray (в тестах подменяется на временный).</param>
    public SettingsStore(string? directory = null)
    {
        var custom = Environment.GetEnvironmentVariable(SettingsDirEnv);
        _directory = directory
            ?? (!string.IsNullOrWhiteSpace(custom)
                ? custom
                : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "GCalTray"));
        FilePath = Path.Combine(_directory, "settings.json");
    }

    public string FilePath { get; }

    /// <summary>Каталог настроек (там же лежит adstats.log).</summary>
    public string SettingsDirectory => _directory;

    public AppSettings Load()
    {
        try
        {
            if (File.Exists(FilePath))
            {
                var loaded = JsonSerializer.Deserialize<AppSettings>(File.ReadAllText(FilePath), JsonOptions);
                if (loaded is not null)
                {
                    loaded.Provider = Providers.Normalize(loaded.Provider);
                    loaded.Accounts = Normalize(loaded.Accounts);
                    if (loaded.DefaultAccount is not null &&
                        !loaded.Accounts.Contains(loaded.DefaultAccount, StringComparer.OrdinalIgnoreCase))
                    {
                        loaded.DefaultAccount = null;
                    }

                    loaded.Ads ??= new List<string>();
                    loaded.YandexDayUrl = string.IsNullOrWhiteSpace(loaded.YandexDayUrl) ? null : loaded.YandexDayUrl.Trim();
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
