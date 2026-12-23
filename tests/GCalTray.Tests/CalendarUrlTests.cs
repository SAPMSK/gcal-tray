using GCalTray.Services;

namespace GCalTray.Tests;

public class CalendarUrlTests
{
    [Fact]
    public void ForDay_WithoutAccount_BuildsPlainDayUrl()
    {
        Assert.Equal(
            "https://calendar.google.com/calendar/r/day/2026/12/15",
            CalendarUrl.ForDay(new DateTime(2026, 12, 15), null));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void ForDay_EmptyAccount_OmitsAuthUser(string? account)
    {
        Assert.DoesNotContain("authuser", CalendarUrl.ForDay(new DateTime(2026, 1, 5), account));
    }

    [Fact]
    public void ForDay_WithAccount_EncodesEmailAndTrimsSpaces()
    {
        Assert.Equal(
            "https://calendar.google.com/calendar/r/day/2026/12/23?authuser=user%40gmail.com",
            CalendarUrl.ForDay(new DateTime(2026, 12, 23), "  user@gmail.com "));
    }

    [Fact]
    public void ForDay_EncodesPlusInAlias()
    {
        Assert.EndsWith(
            "?authuser=me%2Bwork%40gmail.com",
            CalendarUrl.ForDay(new DateTime(2026, 3, 1), "me+work@gmail.com"));
    }

    [Theory]
    [InlineData(2026, 1, 1)]
    [InlineData(2026, 12, 31)]
    [InlineData(2027, 2, 28)]
    public void ForDay_UsesInvariantDateComponents(int year, int month, int day)
    {
        // Без ведущих нулей и независимо от культуры: путь Google — /day/ГГГГ/М/Д.
        Assert.Contains($"/day/{year}/{month}/{day}", CalendarUrl.ForDay(new DateTime(year, month, day), null));
    }
}
