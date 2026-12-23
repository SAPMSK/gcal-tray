using GCalTray.Services;

namespace GCalTray.Ui;

/// <summary>Всплывающий календарь рядом с треем: клик по дате открывает выбранный календарь (Google или Яндекс) на этой дате.</summary>
internal sealed class CalendarForm : Form
{
    private const int FooterHeight = 36;
    private const int EdgeMargin = 8;
    private const int LogicalWidth = 324;
    private const int LogicalHeight = 372;

    private readonly SettingsStore _store;
    private readonly AppSettings _settings;
    private readonly Theme _theme;
    private readonly MonthView _view;
    private readonly Label _accountLabel;
    private readonly ToolTip _toolTip = new();
    private readonly System.Windows.Forms.Timer _idleTimer = new() { Interval = 10000 };
    private float _scale = 1f;
    private bool _wasActivated;

    public CalendarForm(SettingsStore store, AppSettings settings)
    {
        _store = store;
        _settings = settings;
        _theme = Theme.Current();

        Text = "Календарь";
        FormBorderStyle = FormBorderStyle.None;
        ShowInTaskbar = false;
        TopMost = true;
        StartPosition = FormStartPosition.Manual;
        KeyPreview = true;
        AutoScaleMode = AutoScaleMode.None;
        BackColor = _theme.Border;
        Padding = new Padding(Dpi.Scaled(1));

        var root = new Panel { Dock = DockStyle.Fill, BackColor = _theme.Bg };

        _view = new MonthView(_theme) { Dock = DockStyle.Fill };
        _view.DateActivated += OnDateActivated;

        var footer = new Panel
        {
            Dock = DockStyle.Bottom,
            Height = Dpi.Scaled(FooterHeight),
            BackColor = _theme.Bg,
            Cursor = Cursors.Hand,
        };
        _accountLabel = new Label
        {
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleLeft,
            Padding = new Padding(Dpi.Scaled(12), 0, Dpi.Scaled(8), 0),
            ForeColor = _theme.Muted,
            BackColor = _theme.Bg,
            AutoEllipsis = true,
            Font = new Font("Segoe UI", 8.5f),
            Cursor = Cursors.Hand,
        };
        _accountLabel.Click += (_, _) => ShowAccountMenu();
        footer.Click += (_, _) => ShowAccountMenu();
        footer.Controls.Add(_accountLabel);

        // Порядок добавления важен для докинга: сначала Fill, затем фиксированные края.
        root.Controls.Add(_view);
        root.Controls.Add(footer);
        Controls.Add(root);

        _toolTip.SetToolTip(_accountLabel, "Календарь и аккаунт, в котором он откроется. Нажмите, чтобы сменить.");

        // Если система не дала попапу фокус (например, окно показано без участия пользователя),
        // окно не «зависнет» навсегда: через 10 секунд без активации закроется само.
        _idleTimer.Tick += (_, _) =>
        {
            _idleTimer.Stop();
            if (Visible && !_wasActivated)
            {
                HideNow();
            }
        };

        UpdateAccountLabel();
    }

    /// <summary>Момент последнего скрытия: нужен, чтобы клик по иконке в трее не открывал попап заново.</summary>
    public DateTime LastHidden { get; private set; } = DateTime.MinValue;

    public event EventHandler? SettingsRequested;

    public void ShowNearTray()
    {
        ApplyScale();
        UpdateAccountLabel();
        _view.GoToToday();
        _wasActivated = false;

        var area = Screen.FromPoint(Cursor.Position).WorkingArea;
        int margin = Dpi.Scaled(EdgeMargin);
        Location = new Point(area.Right - Width - margin, area.Bottom - Height - margin);

        Show();
        Activate();
        _view.Focus();
        _idleTimer.Stop();
        _idleTimer.Start();
    }

    private void ApplyScale()
    {
        float scale = DeviceDpi / 96f;
        if (Math.Abs(scale - _scale) < 0.001f && ClientSize.Width > 0)
        {
            return;
        }

        _scale = scale;
        ClientSize = new Size((int)Math.Round(LogicalWidth * scale), (int)Math.Round(LogicalHeight * scale));
        MinimumSize = new Size((int)Math.Round(280 * scale), (int)Math.Round(320 * scale));
    }

    public void HideNow()
    {
        LastHidden = DateTime.Now;
        Hide();
    }

    public void UpdateAccountLabel()
    {
        if (Providers.IsYandex(_settings.Provider))
        {
            _accountLabel.Text = "Яндекс Календарь  ▾";
            return;
        }

        _accountLabel.Text = string.IsNullOrEmpty(_settings.DefaultAccount)
            ? "Google · как в браузере  ▾"
            : _settings.DefaultAccount + "  ▾";
    }

    private void OnDateActivated(object? sender, DateTime date)
    {
        CalendarUrl.Open(CalendarUrl.ForSettings(_settings, date));
        HideNow();
    }

    private void ShowAccountMenu()
    {
        var menu = new ContextMenuStrip { ShowImageMargin = false };

        // Переключение календаря: Google ↔ Яндекс.
        foreach (var (id, title) in new[] { (Providers.Google, "Google Календарь"), (Providers.Yandex, "Яндекс Календарь") })
        {
            var capturedId = id;
            var providerItem = new ToolStripMenuItem(title)
            {
                Checked = Providers.Normalize(_settings.Provider) == capturedId,
            };
            providerItem.Click += (_, _) =>
            {
                _settings.Provider = capturedId;
                _store.Save(_settings);
                UpdateAccountLabel();
            };
            menu.Items.Add(providerItem);
        }

        bool google = !Providers.IsYandex(_settings.Provider);
        if (google)
        {
            menu.Items.Add(new ToolStripSeparator());

            foreach (var account in _settings.Accounts)
            {
                var captured = account;
                var item = new ToolStripMenuItem(captured)
                {
                    Checked = string.Equals(captured, _settings.DefaultAccount, StringComparison.OrdinalIgnoreCase),
                };
                item.Click += (_, _) =>
                {
                    _settings.DefaultAccount = captured;
                    _store.Save(_settings);
                    UpdateAccountLabel();
                };
                menu.Items.Add(item);
            }

            if (_settings.Accounts.Count > 0)
            {
                menu.Items.Add(new ToolStripSeparator());
            }

            var browserItem = new ToolStripMenuItem("Как в браузере (без привязки)")
            {
                Checked = string.IsNullOrEmpty(_settings.DefaultAccount),
            };
            browserItem.Click += (_, _) =>
            {
                _settings.DefaultAccount = null;
                _store.Save(_settings);
                UpdateAccountLabel();
            };
            menu.Items.Add(browserItem);
        }

        menu.Items.Add(new ToolStripSeparator());
        var settingsItem = new ToolStripMenuItem("Настройки…");
        settingsItem.Click += (_, _) =>
        {
            HideNow();
            SettingsRequested?.Invoke(this, EventArgs.Empty);
        };
        menu.Items.Add(settingsItem);

        menu.Closed += (_, _) => BeginInvoke(new Action(menu.Dispose));
        menu.Show(_accountLabel, new Point(0, -menu.PreferredSize.Height - 4));
    }

    protected override void OnDeactivate(EventArgs e)
    {
        base.OnDeactivate(e);
        // Скрываем только если окно реально было активно: иначе при отказе Windows отдать фокус
        // (хоткей/ярлык при активном чужом окне) попап закрывался бы сразу после появления.
        if (Visible && _wasActivated)
        {
            HideNow();
        }
    }

    protected override void OnActivated(EventArgs e)
    {
        base.OnActivated(e);
        _wasActivated = true;
        _idleTimer.Stop();
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        ApplyScale();
    }

    protected override void OnDpiChanged(DpiChangedEventArgs e)
    {
        base.OnDpiChanged(e);
        _scale = 0;
        ApplyScale();
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        switch (e.KeyCode)
        {
            case Keys.Escape:
                HideNow();
                e.Handled = true;
                break;
            case Keys.Left:
                _view.ShiftSelection(-1);
                e.Handled = true;
                break;
            case Keys.Right:
                _view.ShiftSelection(1);
                e.Handled = true;
                break;
            case Keys.Up:
                _view.ShiftSelection(-7);
                e.Handled = true;
                break;
            case Keys.Down:
                _view.ShiftSelection(7);
                e.Handled = true;
                break;
            case Keys.PageUp:
                _view.ShiftMonth(-1);
                e.Handled = true;
                break;
            case Keys.PageDown:
                _view.ShiftMonth(1);
                e.Handled = true;
                break;
            case Keys.Enter:
                OnDateActivated(this, _view.SelectedDate);
                e.Handled = true;
                break;
            case Keys.T:
                _view.GoToToday();
                e.Handled = true;
                break;
        }

        base.OnKeyDown(e);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _toolTip.Dispose();
            _idleTimer.Dispose();
        }

        base.Dispose(disposing);
    }
}
