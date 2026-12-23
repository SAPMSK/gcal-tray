using System.ComponentModel;
using System.Diagnostics;

namespace GCalTray.Services;

internal static class CalendarUrl
{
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
