using System.Diagnostics;
using System.Drawing.Drawing2D;

namespace ScrollSwitch;

sealed class MiniForm : Form
{
    readonly AppController _controller;
    readonly MorandiToggle _toggle = new(mini: true);
    readonly ProgramList _list = new();
    readonly System.Windows.Forms.Timer _timer = new() { Interval = 120 };
    readonly Font _heading = new("Microsoft YaHei UI", 10F, FontStyle.Bold);
    Point? _dragOffset;
    long _nextScan;

    public MiniForm(AppController controller)
    {
        _controller = controller;
        Text = "mouscroller";
        AutoScaleMode = AutoScaleMode.None;
        FormBorderStyle = FormBorderStyle.None;
        StartPosition = FormStartPosition.Manual;
        ShowInTaskbar = false;
        TopMost = true;
        DoubleBuffered = true;
        BackColor = Palette.Card;
        Font = new Font("Microsoft YaHei UI", 9F);
        Location = controller.Config.MiniLocation ?? DefaultLocation();
        Controls.Add(_toggle);
        Controls.Add(_list);
        _toggle.Checked = controller.Config.Enabled;
        _toggle.CheckedChanged += (_, _) => _controller.SetEnabled(_toggle.Checked);
        _list.ParticipationChanged += _controller.SetParticipation;
        _list.ActivationRequested += _controller.ActivateEntry;
        _timer.Tick += (_, _) => RefreshWindows();
        _controller.Changed += Sync;
    }

    public bool HitTest(Point screen)
    {
        if (!Visible || !IsHandleCreated || WindowState == FormWindowState.Minimized)
            return false;

        var client = PointToClient(screen);
        return Region?.IsVisible(client) ?? ClientRectangle.Contains(client);
    }

    protected override bool ShowWithoutActivation => true;

    protected override CreateParams CreateParams
    {
        get
        {
            const int WS_EX_NOACTIVATE = 0x08000000;
            var cp = base.CreateParams;
            cp.ExStyle |= WS_EX_NOACTIVATE | NativeMethods.WS_EX_TOOLWINDOW;
            return cp;
        }
    }

    protected override void WndProc(ref Message m)
    {
        const int WM_MOUSEACTIVATE = 0x0021;
        const int MA_NOACTIVATE = 3;
        if (m.Msg == WM_MOUSEACTIVATE)
        {
            m.Result = MA_NOACTIVATE;
            return;
        }
        base.WndProc(ref m);
    }

    int Px(int value) => (int)Math.Round(value * DeviceDpi / 96F);

    Point DefaultLocation()
    {
        var area = Screen.FromPoint(Cursor.Position).WorkingArea;
        return new Point(area.Right - Px(280), area.Top + Px(20));
    }

    internal static Point KeepOnScreen(Point location, Size size, Rectangle area) => new(
        Math.Clamp(location.X, area.Left, Math.Max(area.Left, area.Right - size.Width)),
        Math.Clamp(location.Y, area.Top, Math.Max(area.Top, area.Bottom - size.Height)));

    void FitWindow()
    {
        var area = Screen.FromPoint(Location).WorkingArea;
        int row = Px(38);
        int maxRows = Math.Clamp((area.Height - Px(96)) / row, 1, 10);
        int height = Math.Clamp(_controller.Config.Cycle.Count, 1, maxRows) * row;
        ClientSize = new Size(Px(260), Px(76) + height);
        Location = KeepOnScreen(Location, Size, area);
        _toggle.Bounds = new Rectangle(Width - Px(66), Px(16), Px(48), Px(26));
        _list.Bounds = new Rectangle(Px(10), Px(65), Width - Px(20), height);
        _list.SetRows(_controller.Config.Cycle, row);
        using var shape = Palette.Round(ClientRectangle, Px(16));
        Region = new Region(shape);
        Invalidate();
    }

    protected override void OnDpiChanged(DpiChangedEventArgs e)
    {
        base.OnDpiChanged(e);
        FitWindow();
    }

    protected override void OnVisibleChanged(EventArgs e)
    {
        base.OnVisibleChanged(e);
        if (!Visible)
        {
            _timer.Stop();
            return;
        }
        Sync();
        // Showing without activation can leave the managed TopMost flag out of sync with Windows.
        NativeMethods.SetWindowPos(Handle, NativeMethods.HWND_TOPMOST, 0, 0, 0, 0,
            NativeMethods.SWP_NOMOVE | NativeMethods.SWP_NOSIZE | NativeMethods.SWP_NOACTIVATE);
    }

    void Sync()
    {
        if (!Visible)
            return;

        _toggle.Checked = _controller.Config.Enabled;
        _toggle.AccessibleName = _toggle.Checked ? UiText.TrayPause : UiText.TrayEnable;
        FitWindow();
        _nextScan = 0;
        _timer.Enabled = _controller.Config.Cycle.Count > 0;
        RefreshWindows();
    }

    void RefreshWindows()
    {
        var cycle = _controller.Config.Cycle;
        if (cycle.Count == 0)
            return;

        // Only the foreground handle needs fast updates. Resolve open/closed windows less often.
        if (Environment.TickCount64 >= _nextScan)
        {
            _nextScan = Environment.TickCount64 + 2000;
            _list.UpdateWindows(_controller.Resolve(cycle, _controller.GetLiveWindows()));
        }
        var foreground = NativeMethods.GetForegroundWindow();
        _list.Highlight(NativeMethods.GetAncestor(foreground, NativeMethods.GA_ROOT));
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if (e.Button == MouseButtons.Left && e.Y < Px(58))
        {
            _dragOffset = e.Location;
            Capture = true;
        }
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        if (_dragOffset is Point offset)
            Location = Cursor.Position - new Size(offset);
    }

    protected override void OnMouseCaptureChanged(EventArgs e)
    {
        base.OnMouseCaptureChanged(e);
        if (Capture || _dragOffset == null)
            return;
        _dragOffset = null;
        Location = KeepOnScreen(Location, Size, Screen.FromRectangle(Bounds).WorkingArea);
        _controller.SaveMiniLocation(Location);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.InterpolationMode = InterpolationMode.HighQualityBicubic;
        g.PixelOffsetMode = PixelOffsetMode.HighQuality;
        using var line = new Pen(Palette.Line, Px(1));
        using var outline = Palette.Round(new Rectangle(0, 0, Width - 1, Height - 1), Px(16));
        g.DrawPath(line, outline);
        g.DrawImage(AppIcon.Image, new Rectangle(Px(15), Px(14), Px(30), Px(30)));
        TextRenderer.DrawText(g, Text, _heading, new Rectangle(Px(52), 0, Px(140), Px(58)),
            Palette.Ink, TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
        g.DrawLine(line, Px(16), Px(58), Width - Px(16), Px(58));
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _controller.Changed -= Sync;
            _timer.Dispose();
            _heading.Dispose();
        }
        base.Dispose(disposing);
    }

    sealed class ProgramList : Panel
    {
        const TextFormatFlags Flags = TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding
            | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis;
        readonly List<Row> _rows = [];
        int _active = -1;
        int _rowHeight;
        public event Action<string, bool>? ParticipationChanged;
        public event Action<string>? ActivationRequested;

        public ProgramList()
        {
            AutoScroll = true;
            DoubleBuffered = true;
            BackColor = Palette.Card;
        }

        public void SetRows(List<CycleEntry> entries, int height)
        {
            _rowHeight = height;
            if (!_rows.Select(row => row.Entry).SequenceEqual(entries))
            {
                ClearRows();
                var repeated = entries.GroupBy(e => e.ProcessName, StringComparer.OrdinalIgnoreCase)
                    .Where(group => group.Count() > 1).Select(group => group.Key)
                    .ToHashSet(StringComparer.OrdinalIgnoreCase);
                foreach (var entry in entries)
                    _rows.Add(new Row(entry, repeated.Contains(entry.ProcessName)));
                _active = -1;
            }
            AutoScrollMinSize = new Size(0, _rows.Count * height);
            Invalidate();
        }

        public void UpdateWindows(List<WindowInfo?> windows)
        {
            for (int i = 0; i < _rows.Count; i++)
            {
                var row = _rows[i];
                var window = windows[i];
                string title = window?.Title ?? row.Entry.Title;
                string name = row.Entry.Alias ?? (row.UseTitle && !string.IsNullOrWhiteSpace(title) ? title : row.AppName);
                nint handle = window?.Hwnd ?? 0;
                if (row.Handle == handle && row.Name == name)
                    continue;
                row.Handle = handle;
                row.Name = name;
                Invalidate();
            }
        }

        public void Highlight(nint foreground)
        {
            int index = foreground == 0 ? -1 : _rows.FindIndex(r => r.Handle == foreground);
            if (_active == index)
                return;
            _active = index;
            if (index >= 0)
            {
                int y = index * _rowHeight;
                int top = -AutoScrollPosition.Y;
                if (y < top || y + _rowHeight > top + ClientSize.Height)
                    AutoScrollPosition = new Point(0, Math.Max(0, y - ClientSize.Height / 2 + _rowHeight / 2));
            }
            Invalidate();
        }

        int Px(int value) => (int)Math.Round(value * DeviceDpi / 96F);

        Row? RowAt(Point point)
        {
            if (_rowHeight == 0 || !ClientRectangle.Contains(point))
                return null;
            int index = (point.Y - AutoScrollPosition.Y) / _rowHeight;
            return index < _rows.Count ? _rows[index] : null;
        }

        bool InCheckArea(Point point) => point.X >= ClientSize.Width - Px(36);

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            var row = RowAt(e.Location);
            Cursor = row != null && (row.Handle != 0 || InCheckArea(e.Location)) ? Cursors.Hand : Cursors.Default;
        }

        protected override void OnMouseClick(MouseEventArgs e)
        {
            base.OnMouseClick(e);
            if (e.Button != MouseButtons.Left || RowAt(e.Location) is not Row row)
                return;
            if (InCheckArea(e.Location))
                ParticipationChanged?.Invoke(row.Entry.Id, !row.Entry.Participates);
            else if (row.Handle != 0)
                ActivationRequested?.Invoke(row.Entry.Id);
        }

        void DrawCheck(Graphics g, int y, bool isChecked)
        {
            int size = Px(16);
            var box = new Rectangle(ClientSize.Width - Px(26), y + (_rowHeight - size) / 2, size, size);
            using var path = Palette.Round(box, Px(4));
            if (!isChecked)
            {
                using var border = new Pen(Palette.ToggleOff, Px(1));
                g.DrawPath(border, path);
                return;
            }

            using var fill = new SolidBrush(Palette.Primary);
            g.FillPath(fill, path);
            using var tick = new Pen(Color.White, Px(2)) { LineJoin = LineJoin.Round };
            g.DrawLines(tick, new Point[] {
                new(box.X + Px(3), box.Y + Px(8)),
                new(box.X + Px(7), box.Y + Px(12)),
                new(box.X + Px(13), box.Y + Px(5))
            });
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            if (_rows.Count == 0)
            {
                TextRenderer.DrawText(g, UiText.NoSelectedWindows, Font, ClientRectangle,
                    Palette.Muted, Flags | TextFormatFlags.HorizontalCenter);
                return;
            }

            using var highlight = new SolidBrush(Color.FromArgb(48, Palette.Mint));
            for (int i = 0; i < _rows.Count; i++)
            {
                int y = AutoScrollPosition.Y + i * _rowHeight;
                var rect = new Rectangle(0, y, ClientSize.Width, _rowHeight);
                if (!rect.IntersectsWith(e.ClipRectangle))
                    continue;
                var row = _rows[i];
                bool muted = row.Handle == 0 || !row.Entry.Participates;
                if (i == _active)
                    Palette.FillRound(g, highlight, Rectangle.Inflate(rect, -1, -1), Px(10));
                TextRenderer.DrawText(g, (i + 1).ToString("00"), Font,
                    new Rectangle(Px(8), y, Px(24), _rowHeight), Palette.Muted, Flags);
                var iconRect = new Rectangle(Px(34), y + (_rowHeight - Px(20)) / 2, Px(20), Px(20));
                g.DrawIcon(row.Icon ?? SystemIcons.Application, iconRect);
                if (muted)
                {
                    using var wash = new SolidBrush(Color.FromArgb(145, BackColor));
                    g.FillRectangle(wash, iconRect);
                }
                TextRenderer.DrawText(g, row.Name, Font, new Rectangle(Px(64), y, rect.Width - Px(100), _rowHeight),
                    muted ? Palette.Muted : Palette.Ink, Flags);
                DrawCheck(g, y, row.Entry.Participates);
            }
        }

        void ClearRows()
        {
            foreach (var row in _rows)
                row.Icon?.Dispose();
            _rows.Clear();
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
                ClearRows();
            base.Dispose(disposing);
        }

        sealed class Row
        {
            public CycleEntry Entry { get; }
            public bool UseTitle { get; }
            public Icon? Icon { get; }
            public string AppName { get; }
            public string Name { get; set; }
            public nint Handle { get; set; }

            public Row(CycleEntry entry, bool useTitle)
            {
                Entry = entry;
                UseTitle = useTitle;
                Name = entry.Title;
                AppName = Path.GetFileNameWithoutExtension(entry.ProcessName);
                if (!File.Exists(entry.ProcessPath))
                    return;
                try
                {
                    Icon = System.Drawing.Icon.ExtractAssociatedIcon(entry.ProcessPath);
                    var description = FileVersionInfo.GetVersionInfo(entry.ProcessPath).FileDescription;
                    if (!string.IsNullOrWhiteSpace(description))
                        AppName = description;
                }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException
                    or ArgumentException or System.ComponentModel.Win32Exception)
                {
                    // Protected or recently closed apps can still be identified by process name.
                }
            }
        }
    }
}
