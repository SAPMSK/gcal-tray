using GCalTray.Services;

namespace GCalTray.Tests;

public class HotkeyPresetsTests
{
    [Fact]
    public void Default_IsCtrlAltC()
    {
        Assert.Equal("Ctrl+Alt+C", HotkeyPresets.Default.Name);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("нет такого")]
    public void ByName_UnknownFallsBackToDefault(string? name)
    {
        Assert.Same(HotkeyPresets.Default, HotkeyPresets.ByName(name));
    }

    [Fact]
    public void ByName_IsCaseInsensitive()
    {
        Assert.Same(HotkeyPresets.Default, HotkeyPresets.ByName("ctrl+alt+c"));
        Assert.Equal("Ctrl+Shift+F9", HotkeyPresets.ByName("CTRL+SHIFT+f9").Name);
    }

    [Fact]
    public void All_HaveUniqueNamesAndValidKeys()
    {
        const uint modNoRepeat = 0x4000;

        Assert.Equal(HotkeyPresets.All.Length, HotkeyPresets.All.Select(p => p.Name).Distinct(StringComparer.OrdinalIgnoreCase).Count());
        Assert.All(HotkeyPresets.All, preset =>
        {
            Assert.False(string.IsNullOrWhiteSpace(preset.Name));
            Assert.NotEqual(0u, preset.VirtualKey);
            Assert.True((preset.Modifiers & modNoRepeat) != 0, "хоткей должен иметь MOD_NOREPEAT");
        });
    }

    [Fact]
    public void ToString_ReturnsDisplayNameForComboBox()
    {
        Assert.Equal("Ctrl+Alt+T", HotkeyPresets.All.Single(p => p.Name == "Ctrl+Alt+T").ToString());
    }
}
