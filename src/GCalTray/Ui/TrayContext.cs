using GCalTray.Services;

namespace GCalTray.Ui;

/// <summary>Жизненный цикл приложения: иконка в трее, меню, хоткей, попап календаря.</summary>
internal sealed class TrayContext : ApplicationContext
{
    private const int CloseSuppressMs = 250;

    private readonly SettingsStore _store;
    private readonly AppSettings _settings;
    private readonly NotifyIcon _tray;
    private readonly ContextMenuStrip _menu;
    private readonly CalendarForm _calendar;
    private readonly HotkeyListener _hotkeys = new();
    private readonly Icon _icon;
    private readonly EventWaitHandle _showEvent;
    private readonly ManualResetEvent _stopEvent = new(false);
    private readonly Control _invoker = new();
    private readonly Thread _signalThread;

    public TrayContext(SettingsStore store, AppSettings settings)
    {
        _store = store;
        _settings = settings;

        // Реестр — источник истины для автозапуска.
        _settings.StartWithWindows = AutoStart.IsEnabled();

        _icon = LoadIcon();
        _calendar = new CalendarForm(_store, _settings);
        _calendar.SettingsRequested += (_, _) => OpenSettings();

        _menu = BuildMenu();
        _tray = new NotifyIcon
        {
            Icon = _icon,
            Text = "GCalTray — календарь из трея",
            ContextMenuStrip = _menu,
            Visible = true,
        };
        _tray.MouseUp += OnTrayMouseUp;

        _hotkeys.Pressed += (_, _) => ToggleCalendar();
        ApplyHotkey();

        // Второй экземпляр (ярлык на рабочем столе, повторный запуск exe) шлёт сигнал — показываем календарь.
        _ = _invoker.Handle;
        _showEvent = new EventWaitHandle(false, EventResetMode.AutoReset, Program.ShowEventName);
        _signalThread = new Thread(SignalLoop) { IsBackground = true, Name = "GCalTray.ShowSignal" };
        _signalThread.Start();

        // Отладочный флаг: показывать попап сразу после старта (удобно для скриншотов и проверки вёрстки).
        if (Environment.GetEnvironmentVariable("GCALTRAY_SHOW_ON_START") == "1")
        {
            var demoTimer = new System.Windows.Forms.Timer { Interval = 500 };
            demoTimer.Tick += (_, _) =>
            {
                demoTimer.Stop();
                demoTimer.Dispose();
                ShowCalendar();
            };
            demoTimer.Start();
        }

        if (!_settings.FirstRunCompleted)
        {
            // Мастер выбора аккаунта показываем после старта цикла сообщений.
            var timer = new System.Windows.Forms.Timer { Interval = 300 };
            timer.Tick += (_, _) =>
            {
                timer.Stop();
                timer.Dispose();
                OpenSettings(firstRun: true);
            };
            timer.Start();
        }
        else if (Environment.GetEnvironmentVariable("GCALTRAY_OPEN_SETTINGS") == "1")
        {
            // Отладочный флаг: сразу открыть окно настроек (удобно для скриншотов и проверки рекламного слота).
            var timer = new System.Windows.Forms.Timer { Interval = 500 };
            timer.Tick += (_, _) =>
            {
                timer.Stop();
                timer.Dispose();
                OpenSettings();
            };
            timer.Start();
        }
    }

    private static Icon LoadIcon()
    {
        // Иконка из ресурсов exe: работает и при обычном запуске, и из publish.
        try
        {
            var exe = Environment.ProcessPath;
            if (!string.IsNullOrEmpty(exe))
            {
                var extracted = Icon.ExtractAssociatedIcon(exe);
                if (extracted is not null)
                {
                    return extracted;
                }
            }
        }
        catch (Exception ex) when (ex is ArgumentException or IOException or System.Security.SecurityException)
        {
            // Упадём в запасной вариант ниже.
        }

        return (Icon)SystemIcons.Application.Clone();
    }

    private ContextMenuStrip BuildMenu()
    {
        var menu = new ContextMenuStrip { ShowImageMargin = false };

        var openItem = new ToolStripMenuItem("Открыть календарь") { Font = new Font(menu.Font, FontStyle.Bold) };
        openItem.Click += (_, _) => ShowCalendar();

        var browserItem = new ToolStripMenuItem("Открыть календарь в браузере (сегодня)");
        browserItem.Click += (_, _) => CalendarUrl.Open(CalendarUrl.ForSettings(_settings, DateTime.Today));

        var settingsItem = new ToolStripMenuItem("Настройки…");
        settingsItem.Click += (_, _) => OpenSettings();

        var exitItem = new ToolStripMenuItem("Выход");
        exitItem.Click += (_, _) => ExitThread();

        menu.Items.Add(openItem);
        menu.Items.Add(browserItem);
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add(settingsItem);
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add(exitItem);

        return menu;
    }

    private void OnTrayMouseUp(object? sender, MouseEventArgs e)
    {
        if (e.Button == MouseButtons.Left)
        {
            ToggleCalendar();
        }
    }

    private void ToggleCalendar()
    {
        if (_calendar.Visible)
        {
            _calendar.HideNow();
            return;
        }

        // Попап только что закрылся из-за этого же клика по иконке — не открываем заново.
        if ((DateTime.Now - _calendar.LastHidden).TotalMilliseconds < CloseSuppressMs)
        {
            return;
        }

        ShowCalendar();
    }

    private void ShowCalendar()
    {
        _calendar.ShowNearTray();
    }

    /// <summary>Ждёт сигнал от второго экземпляра (ярлык на рабочем столе) и показывает календарь в UI-потоке.</summary>
    private void SignalLoop()
    {
        var handles = new WaitHandle[] { _showEvent, _stopEvent };
        while (true)
        {
            if (WaitHandle.WaitAny(handles) != 0)
            {
                return; // приложение закрывается
            }

            try
            {
                _invoker.BeginInvoke(new Action(ShowCalendar));
            }
            catch (InvalidOperationException)
            {
                return; // окно-приёмник уже уничтожено
            }
        }
    }

    private void ApplyHotkey()
    {
        _hotkeys.Unregister();
        if (_settings.HotkeyEnabled)
        {
            _hotkeys.Register(HotkeyPresets.ByName(_settings.HotkeyPreset));
        }
    }

    private void OpenSettings(bool firstRun = false)
    {
        _calendar.HideNow();

        using var form = new SettingsForm(_settings, firstRun, _store.SettingsDirectory);
        var result = form.ShowDialog();

        if (result == DialogResult.OK)
        {
            _settings.Provider = form.Result.Provider;
            _settings.Accounts = new List<string>(form.Result.Accounts);
            _settings.DefaultAccount = form.Result.DefaultAccount;
            _settings.HotkeyEnabled = form.Result.HotkeyEnabled;
            _settings.HotkeyPreset = form.Result.HotkeyPreset;
            _settings.StartWithWindows = form.Result.StartWithWindows;
        }

        _settings.FirstRunCompleted = true;
        _store.Save(_settings);
        ApplyHotkey();
        AutoStart.Set(_settings.StartWithWindows);
        _calendar.UpdateAccountLabel();

        if (firstRun)
        {
            _tray.ShowBalloonTip(4000, "GCalTray запущен",
                "Клик по иконке в трее открывает календарь. Клик по дате — выбранный календарь (Google или Яндекс) на этот день.",
                ToolTipIcon.Info);

            // Сразу показываем календарь, чтобы было видно, что приложение работает и как оно выглядит.
            ShowCalendar();
        }
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _stopEvent.Set();
            _tray.Visible = false;
            _tray.Dispose();
            _menu.Dispose();
            _hotkeys.Dispose();
            _calendar.Dispose();
            _icon.Dispose();
            _invoker.Dispose();
            _showEvent.Dispose();
            _stopEvent.Dispose();
        }

        base.Dispose(disposing);
    }
}
