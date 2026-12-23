using System.ComponentModel;
using System.Diagnostics;
using System.Globalization;

namespace GCalTray.Services;

internal static class CalendarUrl
{
    /// <summary>
    /// Встроенный шаблон дня Яндекс Календаря (Яндекс 360). Параметр date — ГГГГ-ММ-ДД;
    /// если Яндекс его игнорирует, откроется просто Яндекс Календарь. Свой шаблон можно задать
    /// в settings.json → "YandexDayUrl": "https://...?date={date}".
    /// </summary>
    public const string DefaultYandexDayTemplate = "https://360.yandex.ru/calendar/?date={date}";

    /// <summary>
    /// Ссылка на дневной режим Google Calendar для конкретной даты.
    /// Параметр authuser принимает e-mail, поэтому Google открывает нужный аккаунт
    /// из числа залогиненных в браузере (без OAuth и без доступа к данным пользователя).
    /// </summary>
    public static string ForDay(DateTime date, string? account)
    {
        var url = $"https://calendar.google.com/calendar/r/day/{date.Year}/{date.Month}/{date.Day}";
        return string.IsNullOrWhiteSpace(account)
            ? url
            : $"{url}?authuser={Uri.EscapeDataString(account.Trim())}";
    }

    /// <summary>Ссылка на Яндекс Календарь на конкретный день. Шаблон можно переопределить в настройках.</summary>
    public static string ForYandex(DateTime date, string? template = null)
    {
        var t = template?.Trim();
        if (string.IsNullOrEmpty(t) || !LooksLikeHttpUrl(t))
        {
            t = DefaultYandexDayTemplate;
        }

        return t
            .Replace("{date}", date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture), StringComparison.Ordinal)
            .Replace("{y}", date.Year.ToString(CultureInfo.InvariantCulture), StringComparison.Ordinal)
            .Replace("{m}", date.Month.ToString("00", CultureInfo.InvariantCulture), StringComparison.Ordinal)
            .Replace("{d}", date.Day.ToString("00", CultureInfo.InvariantCulture), StringComparison.Ordinal);
    }

    /// <summary>Ссылка на выбранный в настройках календарь (Google или Яндекс) на эту дату.</summary>
    public static string ForSettings(AppSettings settings, DateTime date) =>
        Providers.IsYandex(settings.Provider)
            ? ForYandex(date, settings.YandexDayUrl)
            : ForDay(date, settings.DefaultAccount);

    internal static bool LooksLikeHttpUrl(string? value) =>
        !string.IsNullOrWhiteSpace(value)
        && (value.StartsWith("https://", StringComparison.OrdinalIgnoreCase)
            || value.StartsWith("http://", StringComparison.OrdinalIgnoreCase));

    public static void Open(string url)
    {
        try
        {
            Process.Start(new ProcessStartInfo(url) { UseShellExecute = true });
        }
        catch (Win32Exception)
        {
            // В системе нет браузера по умолчанию — открывать нечем.
        }
    }
}
