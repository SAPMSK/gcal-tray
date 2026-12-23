using System.Drawing.Drawing2D;
using System.Globalization;

namespace GCalTray.Ui;

/// <summary>Сетка месяца, нарисованная вручную: выглядит как системный календарь, но кликабельна по-своему.</summary>
internal sealed class MonthView : Control
{
    private const int PadX = 8;
    private const int HeaderHeight = 40;
    private const int WeekdayHeight = 24;
    private const int Rows = 6;
    private const int CellRadius = 6;

    private const TextFormatFlags Centered =
        TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix;

    private static readonly CultureInfo Culture = CultureInfo.GetCultureInfo("ru-RU");

    private readonly Theme _theme;
    private readonly Font _headerFont = new("Segoe UI Semibold", 10.5f);
    private readonly Font _weekdayFont = new("Segoe UI", 8.5f);
    private readonly Font _dayFont = new("Segoe UI", 9.5f);
    private readonly Font _dayBoldFont = new("Segoe UI Semibold", 9.5f);

    private DateTime _month;
    private DateTime? _hoverDate;
    private Rectangle _hoverNav;
    private Rectangle _prevRect;
    private Rectangle _nextRect;
    private Rectangle _titleRect;

    public MonthView(Theme theme)
    {
        _theme = theme;
        SetStyle(
            ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint |
            ControlStyles.ResizeRedraw | ControlStyles.Selectable,
            true);

        BackColor = theme.Bg;
        TabStop = true;

        SelectedDate = DateTime.Today;
        _month = new DateTime(SelectedDate.Year, SelectedDate.Month, 1);
    }

    /// <summary>Выбранная дата (по умолчанию — сегодня).</summary>
    public DateTime SelectedDate { get; private set; }

    /// <summary>Клик по дню мышью или Enter с клавиатуры.</summary>
    public event EventHandler<DateTime>? DateActivated;

    public void GoToToday()
    {
        SelectedDate = DateTime.Today;
        _month = new DateTime(SelectedDate.Year, SelectedDate.Month, 1);
        Invalidate();
    }

    public void ShiftMonth(int months)
    {
        _month = _month.AddMonths(months);
        Invalidate();
    }

    public void ShiftSelection(int days)
    {
        SelectedDate = SelectedDate.AddDays(days);
        _month = new DateTime(SelectedDate.Year, SelectedDate.Month, 1);
        Invalidate();
    }

    private DateTime GridStart => _month.AddDays(-(((int)_month.DayOfWeek + 6) % 7));

    private int GridTop => HeaderHeight + WeekdayHeight;

    private int CellWidth => Math.Max(1, (ClientSize.Width - PadX * 2) / 7);

    private int CellHeight => Math.Max(1, (ClientSize.Height - GridTop - 6) / Rows);

    private int GridLeft => (ClientSize.Width - CellWidth * 7) / 2;

    private Rectangle CellRect(int column, int row) =>
        new(GridLeft + column * CellWidth, GridTop + row * CellHeight, CellWidth, CellHeight);

    private DateTime? DateAt(Point point)
    {
        if (point.Y < GridTop)
        {
            return null;
        }

        for (int row = 0; row < Rows; row++)
        {
            for (int col = 0; col < 7; col++)
            {
                if (CellRect(col, row).Contains(point))
                {
                    return GridStart.AddDays(row * 7 + col);
                }
            }
        }

        return null;
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.Clear(_theme.Bg);

        LayoutHeader();
        DrawChevron(g, _prevRect, -1);
        DrawChevron(g, _nextRect, 1);

        var title = _month.ToString("MMMM yyyy", Culture);
        title = char.ToUpper(title[0], Culture) + title[1..];
        TextRenderer.DrawText(g, title, _headerFont, _titleRect, _theme.Text, Centered);

        var dayNames = Culture.DateTimeFormat.AbbreviatedDayNames;
        for (int col = 0; col < 7; col++)
        {
            var headerRect = new Rectangle(GridLeft + col * CellWidth, HeaderHeight, CellWidth, WeekdayHeight);
            var dayOfWeek = (DayOfWeek)((col + 1) % 7); // col 0 — понедельник
            TextRenderer.DrawText(g, dayNames[(int)dayOfWeek], _weekdayFont, headerRect, _theme.Muted, Centered);
        }

        var start = GridStart;
        var today = DateTime.Today;
        for (int row = 0; row < Rows; row++)
        {
            for (int col = 0; col < 7; col++)
            {
                var date = start.AddDays(row * 7 + col);
                var cell = CellRect(col, row);
                var inner = Rectangle.Inflate(cell, -3, -2);
                bool inMonth = date.Month == _month.Month && date.Year == _month.Year;
                bool selected = date == SelectedDate;
                bool isToday = date == today;

                if (selected)
                {
                    using var path = Rounded(inner, CellRadius);
                    using var brush = new SolidBrush(_theme.Accent);
                    g.FillPath(brush, path);
                }
                else if (_hoverDate == date)
                {
                    using var path = Rounded(inner, CellRadius);
                    using var brush = new SolidBrush(_theme.Hover);
                    g.FillPath(brush, path);
                }

                var color = selected ? _theme.OnAccent : inMonth ? _theme.Text : _theme.Disabled;
                TextRenderer.DrawText(g, date.Day.ToString(Culture), selected || isToday ? _dayBoldFont : _dayFont, cell, color, Centered);

                if (isToday && !selected)
                {
                    var ring = Rectangle.Inflate(inner, -1, -1);
                    if (ring.Width > 2 && ring.Height > 2)
                    {
                        using var path = Rounded(ring, CellRadius);
                        using var pen = new Pen(_theme.Accent, 1.6f);
                        g.DrawPath(pen, path);
                    }
                }
            }
        }
    }

    private void LayoutHeader()
    {
        const int button = 30;
        int top = (HeaderHeight - button) / 2;
        _prevRect = new Rectangle(PadX + 2, top, button, button);
        _nextRect = new Rectangle(ClientSize.Width - PadX - 2 - button, top, button, button);
        _titleRect = new Rectangle(_prevRect.Right, 0, Math.Max(1, _nextRect.Left - _prevRect.Right), HeaderHeight);
    }

    private void DrawChevron(Graphics g, Rectangle box, int direction)
    {
        float cx = box.X + box.Width / 2f;
        float cy = box.Y + box.Height / 2f;
        const float half = 4.5f;
        const float width = 2.7f;

        PointF[] points = direction < 0
            ? new[] { new PointF(cx + width, cy - half), new PointF(cx - width, cy), new PointF(cx + width, cy + half) }
            : new[] { new PointF(cx - width, cy - half), new PointF(cx + width, cy), new PointF(cx - width, cy + half) };

        using var pen = new Pen(_hoverNav == box ? _theme.Text : _theme.Muted, 1.8f)
        {
            StartCap = LineCap.Round,
            EndCap = LineCap.Round,
            LineJoin = LineJoin.Round,
        };
        g.DrawLines(pen, points);
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);

        var nav = _prevRect.Contains(e.Location) ? _prevRect : _nextRect.Contains(e.Location) ? _nextRect : Rectangle.Empty;
        if (nav != _hoverNav)
        {
            _hoverNav = nav;
            Invalidate();
        }

        var date = DateAt(e.Location);
        Cursor = date is not null || nav != Rectangle.Empty ? Cursors.Hand : Cursors.Default;
        if (date != _hoverDate)
        {
            _hoverDate = date;
            Invalidate();
        }
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        _hoverDate = null;
        _hoverNav = Rectangle.Empty;
        Invalidate();
    }

    protected override void OnMouseClick(MouseEventArgs e)
    {
        base.OnMouseClick(e);
        if (e.Button != MouseButtons.Left)
        {
            return;
        }

        if (_prevRect.Contains(e.Location))
        {
            ShiftMonth(-1);
            return;
        }

        if (_nextRect.Contains(e.Location))
        {
            ShiftMonth(1);
            return;
        }

        var date = DateAt(e.Location);
        if (date is not null)
        {
            SelectedDate = date.Value;
            Invalidate();
            DateActivated?.Invoke(this, date.Value);
        }
    }

    internal static GraphicsPath Rounded(Rectangle rect, int radius)
    {
        var path = new GraphicsPath();
        if (rect.Width <= 0 || rect.Height <= 0)
        {
            path.AddRectangle(rect);
            return path;
        }

        int d = Math.Min(radius * 2, Math.Min(rect.Width, rect.Height));
        path.AddArc(rect.X, rect.Y, d, d, 180, 90);
        path.AddArc(rect.Right - d, rect.Y, d, d, 270, 90);
        path.AddArc(rect.Right - d, rect.Bottom - d, d, d, 0, 90);
        path.AddArc(rect.X, rect.Bottom - d, d, d, 90, 90);
        path.CloseFigure();
        return path;
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _headerFont.Dispose();
            _weekdayFont.Dispose();
            _dayFont.Dispose();
            _dayBoldFont.Dispose();
        }

        base.Dispose(disposing);
    }
}
