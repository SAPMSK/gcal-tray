using GCalTray.Services;

namespace GCalTray.Tests;

public class ProvidersTests
{
    [Theory]
    [InlineData("yandex", "yandex")]
    [InlineData("  Yandex ", "yandex")]
    [InlineData("Яндекс", "google")]
    [InlineData("", "google")]
    [InlineData(null, "google")]
    [InlineData("google", "google")]
    public void Normalize_ReturnsKnownProvider(string? input, string expected)
    {
        Assert.Equal(expected, Providers.Normalize(input));
    }

    [Fact]
    public void IsYandex_DetectsYandex()
    {
        Assert.True(Providers.IsYandex("YANDEX"));
        Assert.False(Providers.IsYandex("google"));
        Assert.False(Providers.IsYandex(null));
    }
}

public class YandexCalendarUrlTests
{
    [Fact]
    public void ForYandex_DefaultTemplate_ContainsIsoDate()
    {
        Assert.Equal(
            "https://360.yandex.ru/calendar/?date=2026-12-23",
            CalendarUrl.ForYandex(new DateTime(2026, 12, 23)));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("javascript:alert(1)")]
    [InlineData("calendar.yandex.ru/no-scheme")]
    public void ForYandex_InvalidTemplate_FallsBackToDefault(string? template)
    {
        Assert.StartsWith("https://360.yandex.ru/calendar/", CalendarUrl.ForYandex(new DateTime(2026, 1, 5), template));
    }

    [Fact]
    public void ForYandex_CustomTemplate_SubstitutesAllPlaceholders()
    {
        var url = CalendarUrl.ForYandex(new DateTime(2027, 3, 9), "https://example.ru/day/{date}?y={y}&m={m}&d={d}");

        Assert.Equal("https://example.ru/day/2027-03-09?y=2027&m=03&d=09", url);
    }

    [Fact]
    public void ForYandex_DoesNotUseLeadingZerosInIsoDateOnly()
    {
        // Регрессия: месяц и день в {date} должны быть двузначными (ISO), иначе Яндекс не поймёт.
        Assert.EndsWith("?date=2026-02-03", CalendarUrl.ForYandex(new DateTime(2026, 2, 3)));
    }
}

public class CalendarUrlForSettingsTests
{
    [Fact]
    public void ForSettings_Google_ByDefault()
    {
        var settings = new AppSettings { Accounts = { "user@gmail.com" }, DefaultAccount = "user@gmail.com" };

        Assert.Equal(
            "https://calendar.google.com/calendar/r/day/2026/12/23?authuser=user%40gmail.com",
            CalendarUrl.ForSettings(settings, new DateTime(2026, 12, 23)));
    }

    [Fact]
    public void ForSettings_Yandex_UsesYandexUrl()
    {
        var settings = new AppSettings { Provider = Providers.Yandex, Accounts = { "user@gmail.com" }, DefaultAccount = "user@gmail.com" };

        Assert.Equal("https://360.yandex.ru/calendar/?date=2026-12-23", CalendarUrl.ForSettings(settings, new DateTime(2026, 12, 23)));
    }

    [Fact]
    public void ForSettings_Yandex_CustomTemplateFromSettings()
    {
        var settings = new AppSettings { Provider = "yandex", YandexDayUrl = "https://my.ru/cal/{date}" };

        Assert.Equal("https://my.ru/cal/2026-12-23", CalendarUrl.ForSettings(settings, new DateTime(2026, 12, 23)));
    }
}

public class AdCatalogTests
{
    [Fact]
    public void ParseEntry_SplitsTextAndUrl()
    {
        var entry = AdCatalog.ParseEntry(" Ваша реклама | https://example.ru/promo ");

        Assert.NotNull(entry);
        Assert.Equal("Ваша реклама", entry!.Text);
        Assert.Equal("https://example.ru/promo", entry.Url);
    }

    [Fact]
    public void ParseEntry_WithoutUrl_KeepsText()
    {
        var entry = AdCatalog.ParseEntry("Просто текст");

        Assert.NotNull(entry);
        Assert.Equal("Просто текст", entry!.Text);
        Assert.Null(entry.Url);
    }

    [Fact]
    public void ParseEntry_DropsBadUrlButKeepsText()
    {
        var entry = AdCatalog.ParseEntry("Акция|javascript:alert(1)");

        Assert.NotNull(entry);
        Assert.Equal("Акция", entry!.Text);
        Assert.Null(entry.Url);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("# комментарий|https://example.ru")]
    [InlineData("|https://example.ru")]
    public void ParseEntry_SkipsEmptyAndComments(string? raw)
    {
        Assert.Null(AdCatalog.ParseEntry(raw));
    }

    [Fact]
    public void ParseAll_IgnoresGarbage()
    {
        var entries = AdCatalog.ParseAll(new[] { "Первая|https://a.ru", "", "# коммент", "Вторая" });

        Assert.Equal(2, entries.Count);
        Assert.Equal("Первая", entries[0].Text);
        Assert.Equal("Вторая", entries[1].Text);
    }

    [Fact]
    public void Resolve_EmptyList_ShowsPlaceholder()
    {
        var ad = AdCatalog.Resolve(new AppSettings());

        Assert.NotNull(ad);
        Assert.Equal(AdCatalog.PlaceholderText, ad!.Text);
        Assert.Equal(AdCatalog.RepositoryUrl, ad.Url);
    }

    [Fact]
    public void Resolve_FirstEntryWins()
    {
        var settings = new AppSettings { Ads = { "Первая|https://a.ru", "Вторая|https://b.ru" } };

        Assert.Equal("Первая", AdCatalog.Resolve(settings)!.Text);
    }

    [Fact]
    public void Resolve_Disabled_ReturnsNull()
    {
        Assert.Null(AdCatalog.Resolve(new AppSettings { AdsEnabled = false }));
    }

    [Fact]
    public void Resolve_OnlyComments_FallsBackToPlaceholder()
    {
        var settings = new AppSettings { Ads = { "# только комментарий" } };

        Assert.Equal(AdCatalog.PlaceholderText, AdCatalog.Resolve(settings)!.Text);
    }
}

public sealed class AdsSettingsStoreTests : IDisposable
{
    private readonly string _dir = Path.Combine(Path.GetTempPath(), "GCalTray.AdsTests." + Guid.NewGuid().ToString("N"));

    public void Dispose()
    {
        try
        {
            Directory.Delete(_dir, recursive: true);
        }
        catch (IOException)
        {
        }
    }

    [Fact]
    public void SaveAndLoad_RoundTripsProviderAdsAndYandexTemplate()
    {
        var store = new SettingsStore(_dir);
        store.Save(new AppSettings
        {
            Provider = Providers.Yandex,
            AdsEnabled = true,
            Ads = { "Реклама|https://example.ru" },
            YandexDayUrl = " https://my.ru/cal/{date} ",
        });

        var loaded = new SettingsStore(_dir).Load();

        Assert.Equal(Providers.Yandex, loaded.Provider);
        Assert.Equal(new[] { "Реклама|https://example.ru" }, loaded.Ads);
        Assert.Equal("https://my.ru/cal/{date}", loaded.YandexDayUrl);
        Assert.True(loaded.AdsEnabled);
    }

    [Fact]
    public void Load_UnknownProvider_FallsBackToGoogle()
    {
        Directory.CreateDirectory(_dir);
        File.WriteAllText(Path.Combine(_dir, "settings.json"), "{\"Provider\":\"mail.ru\"}");

        Assert.Equal(Providers.Google, new SettingsStore(_dir).Load().Provider);
    }

    [Fact]
    public void Load_OldSettingsWithoutAds_KeepsEmptyListAndAdsEnabled()
    {
        Directory.CreateDirectory(_dir);
        File.WriteAllText(Path.Combine(_dir, "settings.json"), "{\"Accounts\":[\"a@gmail.com\"]}");

        var loaded = new SettingsStore(_dir).Load();

        Assert.Equal(Providers.Google, loaded.Provider);
        Assert.NotNull(loaded.Ads);
        Assert.Empty(loaded.Ads);
        Assert.True(loaded.AdsEnabled);
    }

    [Fact]
    public void Clone_CopiesAdsProviderAndTemplate()
    {
        var original = new AppSettings { Provider = Providers.Yandex, Ads = { "A|https://a.ru" }, YandexDayUrl = "https://x/{date}" };

        var clone = original.Clone();
        clone.Ads.Add("B|https://b.ru");
        clone.Provider = Providers.Google;

        Assert.Single(original.Ads);
        Assert.Equal(Providers.Yandex, original.Provider);
        Assert.Equal("https://x/{date}", clone.YandexDayUrl);
    }
}
