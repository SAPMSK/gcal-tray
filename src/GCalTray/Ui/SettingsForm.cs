using GCalTray.Services;

namespace GCalTray.Ui;

/// <summary>Настройки: список Google-аккаунтов, хоткей, автозапуск. При первом запуске работает как мастер.</summary>
internal sealed class SettingsForm : Form
{
    private const int Pad = 16;
    private const int FormWidth = 460;

    private readonly AppSettings _settings;
    private readonly ListBox _accountsBox = new();
    private readonly TextBox _emailBox = new();
    private readonly ComboBox _hotkeyBox = new();
    private readonly CheckBox _hotkeyEnabledBox = new();
    private readonly CheckBox _autoStartBox = new();

    public SettingsForm(AppSettings current, bool firstRun)
    {
        _settings = current.Clone();

        Text = firstRun ? "GCalTray — первый запуск" : "GCalTray — настройки";
        FormBorderStyle = FormBorderStyle.FixedDialog;
        StartPosition = FormStartPosition.CenterScreen;
        MaximizeBox = false;
        MinimizeBox = false;
        AutoScaleMode = AutoScaleMode.None;
        Font = new Font("Segoe UI", 9f);
        BackColor = SystemColors.Window;

        BuildUi(firstRun);
    }

    /// <summary>Итоговые настройки (имеют смысл только при DialogResult.OK).</summary>
    public AppSettings Result => _settings;

    private void BuildUi(bool firstRun)
    {
        int width = Dpi.Scaled(FormWidth - Pad * 2);
        int pad = Dpi.Scaled(Pad);
        int y = pad;

        if (firstRun)
        {
            var intro = new Label
            {
                Text = "Выберите Google-аккаунты, с которыми будет работать календарь. " +
                       "Приложение не запрашивает доступ к данным и ничего не читает из Google — " +
                       "оно только открывает Google Calendar в вашем браузере на выбранной дате.\n\n" +
                       "Изменить список можно позже: правый клик по иконке в трее → «Настройки…».",
                Location = new Point(pad, y),
                Size = new Size(width, Dpi.Scaled(88)),
                ForeColor = SystemColors.GrayText,
            };
            Controls.Add(intro);
            y += intro.Height + Dpi.Scaled(10);
        }

        Controls.Add(new Label
        {
            Text = "Аккаунты Google (e-mail):",
            Location = new Point(pad, y),
            AutoSize = true,
        });
        y += Dpi.Scaled(24);

        _accountsBox.Location = new Point(pad, y);
        _accountsBox.Size = new Size(width, Dpi.Scaled(110));
        _accountsBox.IntegralHeight = false;
        _accountsBox.DoubleClick += (_, _) => SetDefaultFromSelection();
        Controls.Add(_accountsBox);
        y += _accountsBox.Height + Dpi.Scaled(10);

        _emailBox.Location = new Point(pad, y);
        _emailBox.Size = new Size(width - Dpi.Scaled(120), Dpi.Scaled(28));
        _emailBox.PlaceholderText = "name@gmail.com";
        _emailBox.KeyDown += (_, e) =>
        {
            if (e.KeyCode == Keys.Enter)
            {
                e.SuppressKeyPress = true;
                AddAccount();
            }
        };
        Controls.Add(_emailBox);

        var addButton = new Button
        {
            Text = "Добавить",
            Location = new Point(pad + width - Dpi.Scaled(110), y),
            Size = new Size(Dpi.Scaled(110), Dpi.Scaled(30)),
        };
        addButton.Click += (_, _) => AddAccount();
        Controls.Add(addButton);
        y += Dpi.Scaled(42);

        var removeButton = new Button
        {
            Text = "Удалить",
            Location = new Point(pad, y),
            Size = new Size(Dpi.Scaled(110), Dpi.Scaled(30)),
        };
        removeButton.Click += (_, _) => RemoveAccount();
        Controls.Add(removeButton);

        var defaultButton = new Button
        {
            Text = "Открывать по умолчанию (★)",
            Location = new Point(pad + Dpi.Scaled(120), y),
            Size = new Size(Dpi.Scaled(200), Dpi.Scaled(30)),
        };
        defaultButton.Click += (_, _) => SetDefaultFromSelection();
        Controls.Add(defaultButton);
        y += Dpi.Scaled(48);

        _hotkeyEnabledBox.Text = "Глобальный хоткей:";
        _hotkeyEnabledBox.Location = new Point(pad, y);
        _hotkeyEnabledBox.AutoSize = true;
        _hotkeyEnabledBox.Checked = _settings.HotkeyEnabled;
        Controls.Add(_hotkeyEnabledBox);

        _hotkeyBox.DropDownStyle = ComboBoxStyle.DropDownList;
        _hotkeyBox.Location = new Point(pad + Dpi.Scaled(150), y - Dpi.Scaled(3));
        _hotkeyBox.Size = new Size(Dpi.Scaled(180), Dpi.Scaled(28));
        _hotkeyBox.Items.AddRange(HotkeyPresets.All.Cast<object>().ToArray());
        _hotkeyBox.SelectedItem = HotkeyPresets.ByName(_settings.HotkeyPreset);
        Controls.Add(_hotkeyBox);
        y += Dpi.Scaled(38);

        _autoStartBox.Text = "Запускать при входе в Windows";
        _autoStartBox.Location = new Point(pad, y);
        _autoStartBox.AutoSize = true;
        _autoStartBox.Checked = _settings.StartWithWindows;
        Controls.Add(_autoStartBox);
        y += Dpi.Scaled(48);

        var okButton = new Button
        {
            Text = firstRun ? "Готово" : "Сохранить",
            Location = new Point(pad + width - Dpi.Scaled(228), y),
            Size = new Size(Dpi.Scaled(112), Dpi.Scaled(32)),
            DialogResult = DialogResult.OK,
        };
        Controls.Add(okButton);

        var cancelButton = new Button
        {
            Text = firstRun ? "Позже" : "Отмена",
            Location = new Point(pad + width - Dpi.Scaled(110), y),
            Size = new Size(Dpi.Scaled(110), Dpi.Scaled(32)),
            DialogResult = DialogResult.Cancel,
        };
        Controls.Add(cancelButton);

        AcceptButton = okButton;
        CancelButton = cancelButton;
        ClientSize = new Size(Dpi.Scaled(FormWidth), y + Dpi.Scaled(32) + pad);

        RefreshAccounts();
    }

    private void RefreshAccounts()
    {
        _accountsBox.BeginUpdate();
        _accountsBox.Items.Clear();
        foreach (var account in _settings.Accounts)
        {
            bool isDefault = string.Equals(account, _settings.DefaultAccount, StringComparison.OrdinalIgnoreCase);
            _accountsBox.Items.Add(isDefault ? "★  " + account : "     " + account);
        }

        _accountsBox.EndUpdate();
    }

    private void AddAccount()
    {
        var email = _emailBox.Text.Trim();
        if (!SettingsStore.LooksLikeEmail(email))
        {
            MessageBox.Show(this, "Введите e-mail Google-аккаунта, например name@gmail.com", "GCalTray",
                MessageBoxButtons.OK, MessageBoxIcon.Information);
            _emailBox.Focus();
            return;
        }

        if (_settings.Accounts.Contains(email, StringComparer.OrdinalIgnoreCase))
        {
            MessageBox.Show(this, "Такой аккаунт уже есть в списке.", "GCalTray", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        _settings.Accounts.Add(email);
        _settings.DefaultAccount ??= email;
        _emailBox.Text = string.Empty;
        RefreshAccounts();
    }

    private void RemoveAccount()
    {
        int index = _accountsBox.SelectedIndex;
        if (index < 0 || index >= _settings.Accounts.Count)
        {
            return;
        }

        var removed = _settings.Accounts[index];
        _settings.Accounts.RemoveAt(index);
        if (string.Equals(removed, _settings.DefaultAccount, StringComparison.OrdinalIgnoreCase))
        {
            _settings.DefaultAccount = _settings.Accounts.FirstOrDefault();
        }

        RefreshAccounts();
    }

    private void SetDefaultFromSelection()
    {
        int index = _accountsBox.SelectedIndex;
        if (index < 0 || index >= _settings.Accounts.Count)
        {
            return;
        }

        _settings.DefaultAccount = _settings.Accounts[index];
        RefreshAccounts();
    }

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        if (DialogResult == DialogResult.OK)
        {
            _settings.HotkeyEnabled = _hotkeyEnabledBox.Checked;
            _settings.HotkeyPreset = (_hotkeyBox.SelectedItem as HotkeyPreset)?.Name ?? HotkeyPresets.Default.Name;
            _settings.StartWithWindows = _autoStartBox.Checked;
        }

        base.OnFormClosing(e);
    }

    protected override void OnShown(EventArgs e)
    {
        base.OnShown(e);

        // Диалог должен оказаться поверх остальных окон, даже если система не отдала нам фокус
        // (например, приложение только что запущено из трея или по автозапуску).
        TopMost = true;
        Activate();
        TopMost = false;
    }
}
