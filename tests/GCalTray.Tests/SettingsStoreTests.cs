using GCalTray.Services;

namespace GCalTray.Tests;

public sealed class SettingsStoreTests : IDisposable
{
    private readonly string _dir = Path.Combine(Path.GetTempPath(), "GCalTray.Tests." + Guid.NewGuid().ToString("N"));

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

    [Theory]
    [InlineData("user@gmail.com", true)]
    [InlineData("  user@gmail.com  ", true)]
    [InlineData("user.name+tag@sub.domain.ru", true)]
    [InlineData("", false)]
    [InlineData("plainaddress", false)]
    [InlineData("user@", false)]
    [InlineData("@gmail.com", false)]
    [InlineData("user@gmail", false)]
    [InlineData("user name@gmail.com", false)]
    [InlineData("a@b@c.com", false)]
    public void LooksLikeEmail_ValidatesInput(string value, bool expected)
    {
        Assert.Equal(expected, SettingsStore.LooksLikeEmail(value));
    }

    [Fact]
    public void Normalize_TrimsDeduplicatesAndDropsInvalid()
    {
        string?[] source = { " a@gmail.com ", "A@Gmail.com", "bad", "", "b@mail.ru", null };

        Assert.Equal(new[] { "a@gmail.com", "b@mail.ru" }, SettingsStore.Normalize(source));
    }

    [Fact]
    public void SaveAndLoad_RoundTripsAllFields()
    {
        var store = new SettingsStore(_dir);
        var settings = new AppSettings
        {
            Accounts = new List<string> { "a@gmail.com", "b@mail.ru" },
            DefaultAccount = "b@mail.ru",
            HotkeyEnabled = false,
            HotkeyPreset = "Ctrl+Alt+T",
            StartWithWindows = true,
            FirstRunCompleted = true,
        };

        store.Save(settings);
        var loaded = new SettingsStore(_dir).Load();

        Assert.Equal(settings.Accounts, loaded.Accounts);
        Assert.Equal("b@mail.ru", loaded.DefaultAccount);
        Assert.False(loaded.HotkeyEnabled);
        Assert.Equal("Ctrl+Alt+T", loaded.HotkeyPreset);
        Assert.True(loaded.StartWithWindows);
        Assert.True(loaded.FirstRunCompleted);
    }

    [Fact]
    public void Load_MissingFile_ReturnsDefaults()
    {
        var loaded = new SettingsStore(_dir).Load();

        Assert.Empty(loaded.Accounts);
        Assert.Null(loaded.DefaultAccount);
        Assert.True(loaded.HotkeyEnabled);
        Assert.Equal(HotkeyPresets.Default.Name, loaded.HotkeyPreset);
        Assert.False(loaded.StartWithWindows);
        Assert.False(loaded.FirstRunCompleted);
    }

    [Fact]
    public void Load_CorruptedFile_FallsBackToDefaults()
    {
        Directory.CreateDirectory(_dir);
        File.WriteAllText(Path.Combine(_dir, "settings.json"), "{ это не json ");

        var loaded = new SettingsStore(_dir).Load();

        Assert.Empty(loaded.Accounts);
        Assert.Null(loaded.DefaultAccount);
    }

    [Fact]
    public void Load_DropsDefaultAccountThatIsNotInList()
    {
        Directory.CreateDirectory(_dir);
        File.WriteAllText(
            Path.Combine(_dir, "settings.json"),
            "{\"Accounts\":[\"a@gmail.com\"],\"DefaultAccount\":\"zzz@gmail.com\"}");

        var loaded = new SettingsStore(_dir).Load();

        Assert.Null(loaded.DefaultAccount);
        Assert.Equal(new[] { "a@gmail.com" }, loaded.Accounts);
    }

    [Fact]
    public void Clone_IsDeepCopyOfAccounts()
    {
        var original = new AppSettings { Accounts = new List<string> { "a@gmail.com" } };

        var clone = original.Clone();
        clone.Accounts.Add("b@mail.ru");

        Assert.Single(original.Accounts);
        Assert.Equal(2, clone.Accounts.Count);
    }
}
