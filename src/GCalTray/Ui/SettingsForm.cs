using GCalTray.Services;

namespace GCalTray.Ui;

/// <summary>
/// Настройки: выбор календаря (Google / Яндекс), список Google-аккаунтов, хоткей, автозапуск
/// и рекламный слот внизу окна. При первом запуске работает как мастер.
/// </summary>
internal sealed class SettingsForm : Form
{
    private const int Pad = 16;
    private const int FormWidth = 480;

    private readonly AppSettings _settings;
    private readonly bool _firstRun;
    private readonly ListBox _accountsBox = new();
    private readonly TextBox _emailBox = new();
    private readonly Button _addButton = new();
    private readonly Button _removeButton = new();
    private readonly Button _defaultButton = new();
    private readonly ComboBox _providerBox = new();
    private readonly Label _providerHint = new();
    private readonly ComboBox _hotkeyBox = new();
    private readonly CheckBox _hotkeyEnabledBox = new();
    private readonly CheckBox _autoStartBox = new();

    private sealed record ProviderItem(string Id, string Title)
    {
        public override string ToString() => Title;
    }

    public SettingsForm(AppSettings current, bool firstRun, string? adStatsDirectory = null)
    {
        _settings = current.Clone();
        _firstRun = firstRun;
        AdStatsDirectory = adStatsDirectory;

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

    private string? AdStatsDirectory { get; }

    private void BuildUi(bool firstRun)
    {
        int width = Dpi.Scaled(FormWidth - Pad * 2);
        int pad = Dpi.Scaled(Pad);
        int y = pad;

        if (firstRun)
        {
            var intro = new Label
            {
                Text = "Выберите календарь, которым будет удобнее пользоваться: Google Календарь или Яндекс Календарь. " +
                       "Приложение не запрашивает доступ к данным и ничего не читает из календаря — " +
                       "оно только открывает выбранный календарь в вашем браузере на нужной дате.\n\n" +
                       "Изменить всё это можно позже: правый клик по иконке в трее → «Настройки…».",
                Location = new Point(pad, y),
                Size = new Size(width, Dpi.Scaled(100)),
                ForeColor = SystemColors.GrayText,
            };
            Controls.Add(intro);
            y += intro.Height + Dpi.Scaled(10);
        }

        // ---- выбор календаря: Google или Яндекс ----
        Controls.Add(new Label
        {
            Text = "Календарь:",
            Location = new Point(pad, y + Dpi.Scaled(4)),
            AutoSize = true,
        });

        _providerBox.DropDownStyle = ComboBoxStyle.DropDownList;
        _providerBox.Location = new Point(pad + Dpi.Scaled(90), y);
        _providerBox.Size = new Size(Dpi.Scaled(220), Dpi.Scaled(28));
        _providerBox.Items.Add(new ProviderItem(Providers.Google, "Google Календарь"));
        _providerBox.Items.Add(new ProviderItem(Providers.Yandex, "Яндекс Календарь"));
        _providerBox.SelectedIndex = Providers.IsYandex(_settings.Provider) ? 1 : 0;
        _providerBox.SelectedIndexChanged += (_, _) => OnProviderChanged();
        Controls.Add(_providerBox);
        y += Dpi.Scaled(36);

        _providerHint.Location = new Point(pad, y);
        _providerHint.Size = new Size(width, Dpi.Scaled(32));
        _providerHint.ForeColor = SystemColors.GrayText;
        Controls.Add(_providerHint);
        y += _providerHint.Height + Dpi.Scaled(8);

        // ---- аккаунты Google ----
        Controls.Add(new Label
        {
            Text = "Аккаунты Google (e-mail):",
            Location = new Point(pad, y),
            AutoSize = true,
            Name = "GoogleAccountsLabel",
        });
        y += Dpi.Scaled(24);

        _accountsBox.Location = new Point(pad, y);
        _accountsBox.Size = new Size(width, Dpi.Scaled(100));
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

        _addButton.Text = "Добавить";
        _addButton.Location = new Point(pad + width - Dpi.Scaled(110), y);
        _addButton.Size = new Size(Dpi.Scaled(110), Dpi.Scaled(30));
        _addButton.Click += (_, _) => AddAccount();
        Controls.Add(_addButton);
        y += Dpi.Scaled(42);

        _removeButton.Text = "Удалить";
        _removeButton.Location = new Point(pad, y);
        _removeButton.Size = new Size(Dpi.Scaled(110), Dpi.Scaled(30));
        _removeButton.Click += (_, _) => RemoveAccount();
        Controls.Add(_removeButton);

        _defaultButton.Text = "Открывать по умолчанию (★)";
        _defaultButton.Location = new Point(pad + Dpi.Scaled(120), y);
        _defaultButton.Size = new Size(Dpi.Scaled(200), Dpi.Scaled(30));
        _defaultButton.Click += (_, _) => SetDefaultFromSelection();
        Controls.Add(_defaultButton);
        y += Dpi.Scaled(46);

        // ---- хоткей и автозапуск ----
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
        y += Dpi.Scaled(36);

        _autoStartBox.Text = "Запускать при входе в Windows";
        _autoStartBox.Location = new Point(pad, y);
        _autoStartBox.AutoSize = true;
        _autoStartBox.Checked = _settings.StartWithWindows;
        Controls.Add(_autoStartBox);
        y += Dpi.Scaled(40);

        // ---- рекламный слот (текст и ссылка — в settings.json, пересборка не нужна) ----
        var ad = AdCatalog.Resolve(_settings);
        if (ad is not null)
        {
            var adBanner = new AdBanner(ad, AdStatsDirectory)
            {
                Location = new Point(pad, y),
                Size = new Size(width, Dpi.Scaled(52)),
            };
            Controls.Add(adBanner);
            y += adBanner.Height + Dpi.Scaled(10);
        }

        // ---- кнопки ----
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
        UpdateProviderUi();
    }

    private void OnProviderChanged()
    {
        if (_providerBox.SelectedItem is ProviderItem item)
        {
            _settings.Provider = item.Id;
        }

        UpdateProviderUi();
    }

    /// <summary>Подсказка и доступность полей Google-аккаунтов зависят от выбранного календаря.</summary>
    private void UpdateProviderUi()
    {
        bool google = !Providers.IsYandex(_settings.Provider);

        _providerHint.Text = google
            ? "Клик по дате откроет Google Calendar в браузере — в выбранном ниже аккаунте. " +
              "Доступ к данным не запрашивается, логин и пароль не нужны."
            : "Клик по дате откроет Яндекс Календарь (360.yandex.ru) в том аккаунте, " +
              "в котором вы вошли в браузере. Аккаунты ниже относятся только к Google.";

        foreach (var control in new Control[] { _accountsBox, _emailBox, _addButton, _removeButton, _defaultButton })
        {
            control.Enabled = google;
        }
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
            _settings.Provider = (_providerBox.SelectedItem as ProviderItem)?.Id ?? Providers.Google;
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
