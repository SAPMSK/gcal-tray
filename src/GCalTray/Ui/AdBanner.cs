using System.Drawing.Drawing2D;
using GCalTray.Services;

namespace GCalTray.Ui;

/// <summary>
/// Рекламный слот в окне настроек: пунктирная рамка с подписью «РЕКЛАМА» и текстом креатива.
/// Клик открывает ссылку (если она задана) и пишется в adstats.log.
/// </summary>
internal sealed class AdBanner : Control
{
    private const string Caption = "РЕКЛАМА";
    private const int PadX = 8;

    private readonly AdEntry _entry;
    private readonly string? _statsDirectory;
    private readonly Font _captionFont = new("Segoe UI", 6.5f, FontStyle.Bold);
    private bool _impressionLogged;

    public AdBanner(AdEntry entry, string? statsDirectory)
    {
        _entry = entry;
        _statsDirectory = statsDirectory;

        SetStyle(
            ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint |
            ControlStyles.ResizeRedraw,
            true);
        TabStop = false;
        Font = new Font("Segoe UI", 8.5f);
        Cursor = entry.Url is null ? Cursors.Default : Cursors.Hand;
        AccessibleName = "Реклама";
        AccessibleDescription = entry.Text;
    }

    public AdEntry Entry => _entry;

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;

        using (var border = new Pen(Color.FromArgb(150, 150, 150)) { DashStyle = DashStyle.Dash, DashPattern = new[] { 3f, 2f } })
        {
            var rect = new Rectangle(0, 0, Width - 1, Height - 1);
            g.DrawRectangle(border, rect);
        }

        int captionH = Dpi.Scaled(15);
        var captionRect = new Rectangle(Dpi.Scaled(PadX), Dpi.Scaled(3), Width - Dpi.Scaled(PadX) * 2, captionH);
        TextRenderer.DrawText(g, Caption, _captionFont, captionRect, SystemColors.GrayText,
            TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding);

        var textRect = new Rectangle(
            Dpi.Scaled(PadX),
            captionH + Dpi.Scaled(1),
            Width - Dpi.Scaled(PadX) * 2,
            Height - captionH - Dpi.Scaled(4));
        TextRenderer.DrawText(g, _entry.Text, Font, textRect, SystemColors.ControlText,
            TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.WordBreak |
            TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
    }

    protected override void OnMouseClick(MouseEventArgs e)
    {
        base.OnMouseClick(e);
        if (e.Button == MouseButtons.Left)
        {
            OpenAd();
        }
    }

    /// <summary>Открыть ссылку креатива (и записать клик в статистику).</summary>
    public void OpenAd()
    {
        var url = _entry.Url;
        if (url is null)
        {
            return;
        }

        AdStats.Log(_statsDirectory, "click", _entry.Text);
        CalendarUrl.Open(url);
    }

    protected override void OnVisibleChanged(EventArgs e)
    {
        base.OnVisibleChanged(e);

        if (Visible && !_impressionLogged)
        {
            _impressionLogged = true;
            AdStats.Log(_statsDirectory, "imp", _entry.Text);
        }
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _captionFont.Dispose();
        }

        base.Dispose(disposing);
    }
}
