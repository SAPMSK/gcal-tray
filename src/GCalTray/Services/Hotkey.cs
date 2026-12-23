namespace GCalTray.Services;

internal sealed record HotkeyPreset(string Name, uint Modifiers, uint VirtualKey)
{
    // ComboBox показывает элементы через ToString() — нужно человекочитаемое имя, а не дамп записи.
    public override string ToString() => Name;
}

internal static class HotkeyPresets
{
    private const uint ModAlt = 0x0001;
    private const uint ModControl = 0x0002;
    private const uint ModShift = 0x0004;
    private const uint ModNoRepeat = 0x4000;

    public static readonly HotkeyPreset Default = new("Ctrl+Alt+C", ModControl | ModAlt | ModNoRepeat, 0x43);

    public static readonly HotkeyPreset[] All =
    {
        Default,
        new("Ctrl+Alt+Shift+C", ModControl | ModAlt | ModShift | ModNoRepeat, 0x43),
        new("Ctrl+Alt+T", ModControl | ModAlt | ModNoRepeat, 0x54),
        new("Ctrl+Shift+F9", ModControl | ModShift | ModNoRepeat, 0x78),
    };

    public static HotkeyPreset ByName(string? name) =>
        All.FirstOrDefault(p => string.Equals(p.Name, name, StringComparison.OrdinalIgnoreCase)) ?? Default;
}

/// <summary>Слушает глобальный хоткей через WM_HOTKEY.</summary>
internal sealed class HotkeyListener : NativeWindow, IDisposable
{
    private const int WmHotkey = 0x0312;
    private const int HotkeyId = 0xC8C1;
    private bool _registered;

    public event EventHandler? Pressed;

    public HotkeyListener()
    {
        CreateHandle(new CreateParams());
    }

    public bool Register(HotkeyPreset preset)
    {
        Unregister();
        _registered = NativeMethods.RegisterHotKey(Handle, HotkeyId, preset.Modifiers, preset.VirtualKey);
        return _registered;
    }

    public void Unregister()
    {
        if (!_registered)
        {
            return;
        }

        NativeMethods.UnregisterHotKey(Handle, HotkeyId);
        _registered = false;
    }

    protected override void WndProc(ref Message m)
    {
        if (m.Msg == WmHotkey && m.WParam.ToInt32() == HotkeyId)
        {
            Pressed?.Invoke(this, EventArgs.Empty);
            return;
        }

        base.WndProc(ref m);
    }

    public void Dispose()
    {
        Unregister();
        if (Handle != IntPtr.Zero)
        {
            DestroyHandle();
        }
    }
}
