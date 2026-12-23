using System.Globalization;
using System.Text;

namespace GCalTray.Services;

/// <summary>Один рекламный креатив: текст и (необязательная) ссылка.</summary>
internal sealed record AdEntry(string Text, string? Url);

/// <summary>
/// Рекламный слот в окне настроек. Креативы задаются в settings.json:
/// <code>
/// "Ads": [ "Ваша реклама здесь|https://example.ru" ],
/// "AdsEnabled": true
/// </code>
/// Пустой список — показывается заглушка «Здесь может быть ваша реклама» со ссылкой на репозиторий.
/// Пересобирать приложение для смены текста/ссылки не нужно.
/// </summary>
internal static class AdCatalog
{
    public const string PlaceholderText = "Здесь может быть ваша реклама";
    public const string RepositoryUrl = "https://github.com/SAPMSK/gcal-tray";

    public static AdEntry Placeholder { get; } = new(PlaceholderText, RepositoryUrl);

    /// <summary>Разбирает строку «текст|ссылка» (разделитель — первая вертикальная черта).</summary>
    public static AdEntry? ParseEntry(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw))
        {
            return null;
        }

        var line = raw.Trim();
        if (line.StartsWith('#'))
        {
            return null; // комментарий в списке креативов
        }

        string text = line;
        string? url = null;
        int bar = line.IndexOf('|');
        if (bar >= 0)
        {
            text = line[..bar].Trim();
            url = line[(bar + 1)..].Trim();
        }

        if (text.Length == 0)
        {
            return null;
        }

        if (!CalendarUrl.LooksLikeHttpUrl(url))
        {
            url = null;
        }

        return new AdEntry(text, url);
    }

    public static List<AdEntry> ParseAll(IEnumerable<string?>? source)
    {
        var result = new List<AdEntry>();
        if (source is null)
        {
            return result;
        }

        foreach (var raw in source)
        {
            var entry = ParseEntry(raw);
            if (entry is not null)
            {
                result.Add(entry);
            }
        }

        return result;
    }

    /// <summary>Креатив для показа: первый из настроек, иначе заглушка.</summary>
    public static AdEntry? Resolve(AppSettings settings)
    {
        if (!settings.AdsEnabled)
        {
            return null;
        }

        var entries = ParseAll(settings.Ads);
        return entries.Count > 0 ? entries[0] : Placeholder;
    }
}

/// <summary>
/// Статистика рекламного слота: строки «дата время  imp|click  текст» в adstats.log
/// рядом с settings.json. Нужна, чтобы понимать, сколько показов и кликов дал слот.
/// </summary>
internal static class AdStats
{
    public static void Log(string? directory, string kind, string text)
    {
        if (string.IsNullOrWhiteSpace(directory))
        {
            return;
        }

        try
        {
            Directory.CreateDirectory(directory);
            var line = string.Format(
                CultureInfo.InvariantCulture,
                "{0:yyyy-MM-dd HH:mm:ss}  {1}  {2}{3}",
                DateTime.Now,
                kind,
                text.ReplaceLineEndings(" "),
                Environment.NewLine);
            File.AppendAllText(Path.Combine(directory, "adstats.log"), line, Encoding.UTF8);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException)
        {
            // Статистика — не критичная функция: молча пропускаем.
        }
    }
}
