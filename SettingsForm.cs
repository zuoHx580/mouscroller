namespace ScrollSwitch;

sealed class SettingsForm : Form
{
    static SettingsForm() => Palette.Apply();
    readonly AppController _controller;
    readonly List<CycleEntry> _entries = [];
    List<WindowInfo> _live = [];
    bool _suppress;
    bool _ready;
    bool _handlingCheck;

    readonly AntdUI.Input _search = new()
    {
        PlaceholderText = "搜索窗口标题或进程",
        AllowClear = true,
        Radius = 16,
        Dock = DockStyle.Fill,
        Margin = new Padding(0, 2, 8, 2),
        BackColor = Palette.Card
    };
    readonly AntdUI.Table _windows = new()
    {
        Dock = DockStyle.Fill,
        Radius = 10,
        Bordered = true,
        RowHeight = 40,
        EmptyHeader = true,
        EmptyText = "没有匹配的窗口",
        Gap = 4,
        AutoSizeColumnsMode = AntdUI.ColumnsMode.Fill,
        BackColor = Palette.Card,
        BorderColor = Palette.Line,
        ColumnBack = Palette.Header,
        RowSelectedBg = Palette.RowSelected,
        RowSelectedFore = Palette.Ink
    };
    readonly AntdUI.Table _order = new()
    {
        Dock = DockStyle.Fill,
        Radius = 10,
        Bordered = true,
        RowHeight = 40,
        EmptyHeader = true,
        EmptyText = "还没有勾选窗口",
        Gap = 8,
        HandShortcutKeys = false,
        AutoSizeColumnsMode = AntdUI.ColumnsMode.Fill,
        BackColor = Palette.Card,
        BorderColor = Palette.Line,
        ColumnBack = Palette.Header,
        RowSelectedBg = Palette.RowSelected,
        RowSelectedFore = Palette.Ink
    };
    readonly AntdUI.Radio _altWheel = new() { Text = "Alt+滚轮", AutoSize = true, Checked = true, ForeColor = Palette.Ink };
    readonly AntdUI.Radio _directWheel = new() { Text = "滚轮", AutoSize = true, ForeColor = Palette.Ink };
    readonly AntdUI.Radio _loopOn = new() { Text = "循环", AutoSize = true, Checked = true, ForeColor = Palette.Ink };
    readonly AntdUI.Radio _loopOff = new() { Text = "不循环", AutoSize = true, ForeColor = Palette.Ink };
    readonly MorandiToggle _enableOnStartup = new() { Checked = true };
    readonly AntdUI.Label _triggerTitle = OptionLabel("触发方式：");
    readonly AntdUI.Label _loopTitle = OptionLabel("到头之后：");
    readonly AntdUI.Label _status = new() { AutoSize = true, ForeColor = Palette.Muted, Font = new Font("Microsoft YaHei UI", 8.5F) };
    readonly AntdUI.Button _up = ActionButton("上移");
    readonly AntdUI.Button _down = ActionButton("下移");
    readonly AntdUI.Button _remove = ActionButton("移除");
    readonly AntdUI.Button _clear = ActionButton("清空");
    readonly AntdUI.Label _windowCount = TitleLabel("当前窗口");
    readonly AntdUI.Label _orderCount = TitleLabel("切换顺序");
    readonly Panel _settingsPage = new() { Dock = DockStyle.Fill, BackColor = Palette.Page };
    readonly Panel _aboutPage = new() { Dock = DockStyle.Fill, BackColor = Palette.Page, Visible = false };
    readonly NavButton _navSettings = new("设置", NavGlyph.Settings) { Dock = DockStyle.Fill, Selected = true };
    readonly NavButton _navAbout = new("关于", NavGlyph.About) { Dock = DockStyle.Fill };
    readonly EmptyOrder _orderEmpty = new() { Dock = DockStyle.Fill, Visible = false };

    public SettingsForm(AppController controller)
    {
        _controller = controller;
        Text = "mouscroller";
        FormBorderStyle = FormBorderStyle.Sizable;
        MaximizeBox = true;
        MinimizeBox = true;
        ShowInTaskbar = true;
        DoubleBuffered = true;
        StartPosition = FormStartPosition.CenterScreen;
        Size = new Size(1180, 760);
        MinimumSize = new Size(1040, 680);
        BackColor = Palette.Page;
        Font = new Font("Microsoft YaHei UI", 9F);
        Icon = AppIcon.Create();
        BuildLayout();
        LoadState();
        _controller.Changed += OnControllerChanged;
        _ready = true;
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        ApplyCaptionColor();
    }

    protected override void OnShown(EventArgs e)
    {
        base.OnShown(e);
        ApplyCaptionColor();
    }

    void ApplyCaptionColor()
    {
        if (!IsHandleCreated)
            return;

        int caption = ColorTranslator.ToWin32(Palette.Page);
        int text = ColorTranslator.ToWin32(Palette.Ink);
        NativeMethods.DwmSetWindowAttribute(Handle, NativeMethods.DWMWA_CAPTION_COLOR, ref caption, sizeof(int));
        NativeMethods.DwmSetWindowAttribute(Handle, NativeMethods.DWMWA_BORDER_COLOR, ref caption, sizeof(int));
        NativeMethods.DwmSetWindowAttribute(Handle, NativeMethods.DWMWA_TEXT_COLOR, ref text, sizeof(int));
    }

    void BuildLayout()
    {
        var root = new PageRoot
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(12, 16, 18, 16),
            ColumnCount = 2,
            RowCount = 1,
            BackColor = Palette.Page
        };
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 188));
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        root.Controls.Add(BuildSidebar(), 0, 0);

        var pages = new Panel { Dock = DockStyle.Fill, BackColor = Palette.Page };
        BuildSettingsPage();
        BuildAboutPage();
        pages.Controls.Add(_aboutPage);
        pages.Controls.Add(_settingsPage);
        root.Controls.Add(pages, 1, 0);
        Controls.Add(root);

        _navSettings.Click += (_, _) => ShowPage(0);
        _navAbout.Click += (_, _) => ShowPage(1);
        _altWheel.CheckedChanged += (_, e) => OnExclusive(_altWheel, _directWheel, e.Value, OnTriggerChanged);
        _directWheel.CheckedChanged += (_, e) => OnExclusive(_directWheel, _altWheel, e.Value, OnTriggerChanged);
        _loopOn.CheckedChanged += (_, e) => OnExclusive(_loopOn, _loopOff, e.Value, OnLoopChanged);
        _loopOff.CheckedChanged += (_, e) => OnExclusive(_loopOff, _loopOn, e.Value, OnLoopChanged);
        _enableOnStartup.CheckedChanged += (_, _) => OnStartupSwitchChanged();
        _search.TextChanged += (_, _) => RebuildWindows();
        _windows.CheckedChanged += Windows_Checked;
        _windows.CellClick += Windows_CellClick;
        _order.SelectIndexChanged += (_, _) => UpdateOrderButtons();
        _order.SetRowStyle += Order_SetRowStyle;
        _up.Click += (_, _) => MoveSelected(-1);
        _down.Click += (_, _) => MoveSelected(1);
        _remove.Click += (_, _) => RemoveSelected();
        _clear.Click += (_, _) => ClearSelected();
        ShowPage(0);
    }

    Control BuildSidebar()
    {
        var side = new SidebarPanel { Padding = new Padding(16, 4, 16, 0) };
        var brand = new Panel { Dock = DockStyle.Top, Height = 136, BackColor = Palette.Page };
        var markHost = new Panel { Dock = DockStyle.Top, Height = 92, BackColor = Palette.Page };
        var mark = new BrandMark();
        markHost.Controls.Add(mark);
        markHost.Resize += (_, _) =>
            mark.Location = new Point(Math.Max(0, (markHost.Width - mark.Width) / 2), Math.Max(0, (markHost.Height - mark.Height) / 2));
        var name = new AntdUI.Label
        {
            Text = "mouscroller",
            Dock = DockStyle.Top,
            Height = 32,
            TextAlign = ContentAlignment.TopCenter,
            ForeColor = Palette.Ink,
            Font = new Font("Microsoft YaHei UI", 10F, FontStyle.Bold)
        };
        brand.Controls.Add(name);
        brand.Controls.Add(markHost);

        const int buttonHeight = 58;
        const int buttonGap = 7;
        var nav = new TableLayoutPanel
        {
            Dock = DockStyle.Top,
            Height = buttonHeight * 2 + buttonGap,
            ColumnCount = 1,
            RowCount = 3,
            Margin = Padding.Empty,
            Padding = Padding.Empty,
            BackColor = Palette.Page
        };
        nav.RowStyles.Add(new RowStyle(SizeType.Absolute, buttonHeight));
        nav.RowStyles.Add(new RowStyle(SizeType.Absolute, buttonGap));
        nav.RowStyles.Add(new RowStyle(SizeType.Absolute, buttonHeight));
        nav.Controls.Add(_navSettings, 0, 0);
        nav.Controls.Add(_navAbout, 0, 2);

        side.Controls.Add(nav);
        side.Controls.Add(brand);
        return side;
    }

    void BuildSettingsPage()
    {
        var root = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 2,
            BackColor = Palette.Page,
            Padding = new Padding(6, 0, 0, 0)
        };
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 176));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        root.Controls.Add(BuildOptions(), 0, 0);

        var lists = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 1,
            Margin = new Padding(0, 14, 0, 0),
            BackColor = Palette.Page
        };
        lists.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 58));
        lists.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 42));
        lists.Controls.Add(BuildWindowPane(), 0, 0);
        lists.Controls.Add(BuildOrderPane(), 1, 0);
        root.Controls.Add(lists, 0, 1);
        _settingsPage.Controls.Add(root);
    }

    void BuildAboutPage()
    {
        var wrap = new Panel { Dock = DockStyle.Top, Height = 230, BackColor = Palette.Page, Padding = new Padding(6, 0, 0, 0) };
        var card = Card(new Padding(28, 22, 28, 18));
        card.Dock = DockStyle.Fill;
        var text = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 4, BackColor = Palette.Card };
        text.RowStyles.Add(new RowStyle(SizeType.Absolute, 40));
        text.RowStyles.Add(new RowStyle(SizeType.Absolute, 28));
        text.RowStyles.Add(new RowStyle(SizeType.Absolute, 28));
        text.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        var title = TitleLabel("关于");
        title.Dock = DockStyle.Fill;
        var version = BodyLabel("mouscroller  1.0.0");
        version.Dock = DockStyle.Fill;
        var desc = BodyLabel("用鼠标滚轮在选定窗口之间循环切换。");
        desc.Dock = DockStyle.Fill;
        var tray = BodyLabel("关闭窗口后程序仍留在托盘，可从托盘图标再次打开。");
        tray.Dock = DockStyle.Fill;
        text.Controls.Add(title, 0, 0);
        text.Controls.Add(version, 0, 1);
        text.Controls.Add(desc, 0, 2);
        text.Controls.Add(tray, 0, 3);
        card.Controls.Add(text);
        wrap.Controls.Add(card);
        _aboutPage.Controls.Add(wrap);
    }

    void ShowPage(int index)
    {
        _settingsPage.Visible = index == 0;
        _aboutPage.Visible = index == 1;
        _navSettings.Selected = index == 0;
        _navAbout.Selected = index == 1;
    }

    AntdUI.Panel BuildOptions()
    {
        var card = Card(Padding.Empty);
        var art = new ArtPanel();
        card.Controls.Add(art);

        var stack = new ClearLayout
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(20, 16, 20, 16),
            ColumnCount = 1,
            RowCount = 3
        };
        stack.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        stack.RowStyles.Add(new RowStyle(SizeType.Absolute, 40));
        stack.RowStyles.Add(new RowStyle(SizeType.Absolute, 40));
        stack.RowStyles.Add(new RowStyle(SizeType.Absolute, 40));

        stack.Controls.Add(StartupRow(), 0, 0);
        stack.Controls.Add(OptionRow(_triggerTitle, _altWheel, _directWheel), 0, 1);
        stack.Controls.Add(OptionRow(_loopTitle, _loopOn, _loopOff), 0, 2);
        art.Controls.Add(stack);
        return card;
    }

    Control StartupRow()
    {
        var row = new ClearLayout
        {
            Dock = DockStyle.Fill,
            Margin = Padding.Empty,
            ColumnCount = 3,
            RowCount = 1
        };
        row.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 108));
        row.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 48));
        row.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        row.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        PlaceOption(row, OptionLabel("启动/关闭："), 0, 0);
        _enableOnStartup.Margin = Padding.Empty;
        _enableOnStartup.Dock = DockStyle.Fill;
        row.Controls.Add(_enableOnStartup, 1, 0);
        return row;
    }

    static TableLayoutPanel OptionRow(AntdUI.Label title, AntdUI.Radio first, AntdUI.Radio second)
    {
        var row = new ClearLayout
        {
            Dock = DockStyle.Fill,
            Margin = Padding.Empty,
            ColumnCount = 3,
            RowCount = 1
        };
        row.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 108));
        row.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 150));
        row.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        row.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        PlaceOption(row, title, 0, 0);
        PlaceOption(row, first, 1, 0);
        PlaceOption(row, second, 2, 0);
        return row;
    }

    static void PlaceOption(TableLayoutPanel grid, Control control, int column, int row)
    {
        control.Margin = Padding.Empty;
        control.Dock = DockStyle.Fill;
        control.AutoSize = false;
        if (control is AntdUI.Radio radio)
            radio.TextAlign = ContentAlignment.MiddleLeft;
        if (control is AntdUI.Label label)
            label.TextAlign = ContentAlignment.MiddleLeft;
        grid.Controls.Add(control, column, row);
    }

    Control BuildWindowPane()
    {
        var card = Card(new Padding(16));
        card.Margin = new Padding(0, 0, 8, 0);
        var pane = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3, BackColor = Palette.Card };
        pane.RowStyles.Add(new RowStyle(SizeType.Absolute, 48));
        pane.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        pane.RowStyles.Add(new RowStyle(SizeType.Absolute, 28));

        var header = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 4, BackColor = Palette.Card, Margin = Padding.Empty };
        header.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 33));
        header.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 148));
        header.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        header.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 44));
        header.Controls.Add(new BadgeIcon(BadgeIcon.Windows) { Dock = DockStyle.Fill }, 0, 0);
        _windowCount.AutoSize = false;
        _windowCount.Margin = Padding.Empty;
        _windowCount.Dock = DockStyle.Fill;
        _windowCount.TextAlign = ContentAlignment.MiddleLeft;
        var refresh = new AntdUI.Button
        {
            Icon = LoadIcon("ScrollSwitch.icon.refresh.png"),
            IconRatio = 0.98F,
            Type = AntdUI.TTypeMini.Primary,
            Dock = DockStyle.Fill,
            Radius = 16,
            Margin = new Padding(0, 2, 0, 2)
        };
        refresh.Click += (_, _) => Reload(keepScroll: false);
        header.Controls.Add(_windowCount, 1, 0);
        header.Controls.Add(_search, 2, 0);
        header.Controls.Add(refresh, 3, 0);
        pane.Controls.Add(header, 0, 0);

        var windowColumns = new AntdUI.ColumnCollection();
        windowColumns.Add(new AntdUI.ColumnCheck("Check") { Width = "8%" });
        windowColumns.Add(new AntdUI.Column("Title", "窗口") { Width = "52%", Ellipsis = true, LineBreak = false });
        windowColumns.Add(new AntdUI.Column("Process", "进程") { Width = "36%", Ellipsis = true, LineBreak = false });
        _windows.Columns = windowColumns;
        _windows.Margin = new Padding(0, _windows.Margin.Top, _windows.Margin.Right, _windows.Margin.Bottom);
        pane.Controls.Add(_windows, 0, 1);

        _status.Dock = DockStyle.Fill;
        _status.TextAlign = ContentAlignment.MiddleLeft;
        _status.Margin = new Padding(2, 4, 0, 0);
        pane.Controls.Add(_status, 0, 2);
        card.Controls.Add(pane);
        return card;
    }

    Control BuildOrderPane()
    {
        var card = Card(new Padding(16));
        card.Margin = new Padding(8, 0, 0, 0);
        var pane = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3, BackColor = Palette.Card };
        pane.RowStyles.Add(new RowStyle(SizeType.Absolute, 48));
        pane.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        pane.RowStyles.Add(new RowStyle(SizeType.Absolute, 48));

        var header = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, BackColor = Palette.Card, Margin = Padding.Empty };
        header.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 33));
        header.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        header.Controls.Add(new BadgeIcon(BadgeIcon.Switch) { Dock = DockStyle.Fill }, 0, 0);
        _orderCount.AutoSize = false;
        _orderCount.Margin = Padding.Empty;
        _orderCount.Dock = DockStyle.Fill;
        _orderCount.TextAlign = ContentAlignment.MiddleLeft;
        header.Controls.Add(_orderCount, 1, 0);
        pane.Controls.Add(header, 0, 0);

        var orderColumns = new AntdUI.ColumnCollection();
        orderColumns.Add(new AntdUI.Column("No", "顺序") { Width = "14%", Align = AntdUI.ColumnAlign.Center });
        orderColumns.Add(new AntdUI.Column("Title", "窗口") { Width = "40%", Ellipsis = true, LineBreak = false });
        orderColumns.Add(new AntdUI.Column("Process", "进程") { Width = "28%", Ellipsis = true, LineBreak = false });
        orderColumns.Add(new AntdUI.Column("Status", "状态") { Width = "18%", LineBreak = false });
        _order.Columns = orderColumns;
        var body = new Panel { Dock = DockStyle.Fill, BackColor = Palette.Card, Margin = new Padding(0, 3, 3, 3) };
        body.Controls.Add(_order);
        body.Controls.Add(_orderEmpty);
        pane.Controls.Add(body, 0, 1);

        var buttons = new FlowLayoutPanel { Dock = DockStyle.Fill, WrapContents = false, BackColor = Palette.Card, Padding = new Padding(0, 8, 0, 0) };
        buttons.Controls.Add(_up);
        buttons.Controls.Add(_down);
        buttons.Controls.Add(_remove);
        buttons.Controls.Add(_clear);
        pane.Controls.Add(buttons, 0, 2);
        card.Controls.Add(pane);
        return card;
    }

    static AntdUI.Panel Card(Padding padding) => new()
    {
        Dock = DockStyle.Fill,
        Padding = padding,
        Radius = 16,
        Back = Palette.Card,
        BackColor = Palette.Page,
        BorderWidth = 1F,
        BorderColor = Palette.Line,
        Shadow = 8,
        ShadowOpacity = 0.045F,
        ShadowOpacityHover = 0.045F,
        ShadowOffsetY = 2,
        ShadowColor = Color.FromArgb(120, 100, 80)
    };

    static Bitmap LoadIcon(string name)
    {
        using var stream = typeof(SettingsForm).Assembly.GetManifestResourceStream(name)
            ?? throw new InvalidOperationException("缺少图标。");
        using var source = new Bitmap(stream);
        return new Bitmap(source);
    }

    static AntdUI.Label TitleLabel(string text) => new()
    {
        Text = text,
        AutoSize = true,
        ForeColor = Palette.Ink,
        Font = new Font("Microsoft YaHei UI", 10F, FontStyle.Bold)
    };

    static AntdUI.Label OptionLabel(string text) => new()
    {
        Text = text,
        AutoSize = true,
        ForeColor = Palette.Ink,
        Font = new Font("Microsoft YaHei UI", 10F, FontStyle.Bold)
    };

    static AntdUI.Label BodyLabel(string text) => new()
    {
        Text = text,
        AutoSize = true,
        ForeColor = Palette.Muted,
        Font = new Font("Microsoft YaHei UI", 9F)
    };

    static AntdUI.Button ActionButton(string text) => new()
    {
        Text = text,
        Size = new Size(76, 34),
        Radius = 16,
        Margin = new Padding(0, 0, 8, 0),
        Type = AntdUI.TTypeMini.Default,
        DefaultBack = Palette.Card,
        DefaultBorderColor = Palette.Line,
        ForeColor = Palette.Ink
    };

    void LoadState()
    {
        _entries.AddRange(_controller.Config.Cycle.Select(entry => entry.Copy()));
        _suppress = true;
        bool direct = _controller.Config.GetTrigger() == WheelTrigger.Wheel;
        _directWheel.Checked = direct;
        _altWheel.Checked = !direct;
        _enableOnStartup.Checked = _controller.Config.EnableOnStartup;
        _loopOn.Checked = _controller.Config.Loop;
        _loopOff.Checked = !_controller.Config.Loop;
        _suppress = false;
        UpdateTriggerEnabled();
        Reload(keepScroll: false);
        UpdateStatus("勾选至少两个已打开的窗口。更改会立即保存。");
    }

    void Reload(bool keepScroll)
    {
        _controller.RememberLiveTitles();
        _live = _controller.GetLiveWindows();
        int selected = keepScroll ? _order.SelectedIndex : -1;
        RebuildWindows();
        RebuildOrder(selected);
        UpdateStatus("列表已刷新，更改会立即生效。");
    }

    void RebuildWindows()
    {
        var resolved = _controller.Resolve(_entries, _live);
        var checkedHwnds = new HashSet<IntPtr>(resolved.Where(window => window != null).Select(window => window!.Hwnd));
        string filter = _search.Text.Trim();
        var rows = new List<WindowRow>();
        foreach (var window in _live)
        {
            if (filter.Length > 0
                && window.Title.IndexOf(filter, StringComparison.CurrentCultureIgnoreCase) < 0
                && window.ProcessName.IndexOf(filter, StringComparison.CurrentCultureIgnoreCase) < 0)
                continue;

            rows.Add(new WindowRow
            {
                Check = checkedHwnds.Contains(window.Hwnd),
                Title = window.IsMinimized ? window.Title + "（最小化）" : window.Title,
                Process = window.ProcessName,
                Source = window
            });
        }

        _suppress = true;
        _windows.DataSource = rows;
        _suppress = false;
        _windowCount.Text = $"当前窗口（{_live.Count}）";
    }

    void RebuildOrder(int selectIndex)
    {
        var resolved = _controller.Resolve(_entries, _live);
        var rows = new List<OrderRow>();
        for (int i = 0; i < _entries.Count; i++)
        {
            var entry = _entries[i];
            var window = i < resolved.Count ? resolved[i] : null;
            if (window != null)
                entry.Adopt(window);

            string title = window?.Title ?? entry.Title;
            if (string.IsNullOrWhiteSpace(title))
                title = entry.ProcessName;

            rows.Add(new OrderRow
            {
                No = (i + 1).ToString(),
                Title = title,
                Process = entry.ProcessName,
                Status = window == null ? "未打开" : window.IsMinimized ? "最小化" : "就绪",
                Missing = window == null,
                Source = entry
            });
        }

        _suppress = true;
        _order.DataSource = rows;
        if (selectIndex >= 0 && selectIndex < rows.Count)
        {
            _order.SelectedIndex = selectIndex;
            _order.ScrollLine(selectIndex, true);
        }
        _suppress = false;
        _orderCount.Text = $"切换顺序（{_entries.Count}）";
        bool empty = rows.Count == 0;
        _order.Visible = !empty;
        _orderEmpty.Visible = empty;
        if (empty)
            _orderEmpty.Invalidate();
        UpdateOrderButtons();
    }

    void Windows_Checked(object? sender, AntdUI.TableCheckEventArgs e)
    {
        if (_suppress || !_ready || _handlingCheck || e.Record is not WindowRow row)
            return;

        ApplyCheck(row.Source, e.Value);
    }

    void Windows_CellClick(object? sender, AntdUI.TableClickEventArgs e)
    {
        if (_suppress || !_ready || _handlingCheck || e.Column is AntdUI.ColumnCheck || e.Record is not WindowRow row)
            return;

        ApplyCheck(row.Source, !row.Check);
    }

    void ApplyCheck(WindowInfo window, bool check)
    {
        _handlingCheck = true;
        try
        {
            if (check)
                AddEntry(window);
            else
                RemoveEntry(window);
        }
        finally
        {
            _handlingCheck = false;
        }
    }

    AntdUI.Table.CellStyleInfo? Order_SetRowStyle(object sender, AntdUI.TableSetRowStyleEventArgs e)
    {
        if (e.Record is OrderRow row && row.Missing)
            return new AntdUI.Table.CellStyleInfo { ForeColor = Color.Gray };
        return null;
    }

    void AddEntry(WindowInfo window)
    {
        var resolved = _controller.Resolve(_entries, _live);
        if (resolved.Any(item => item?.Hwnd == window.Hwnd))
            return;

        _entries.Add(CycleEntry.From(window));
        RebuildWindows();
        RebuildOrder(_entries.Count - 1);
        Commit();
    }

    void RemoveEntry(WindowInfo window)
    {
        var resolved = _controller.Resolve(_entries, _live);
        for (int i = 0; i < resolved.Count; i++)
        {
            if (resolved[i]?.Hwnd != window.Hwnd)
                continue;
            _entries.RemoveAt(i);
            RebuildWindows();
            RebuildOrder(Math.Min(i, _entries.Count - 1));
            Commit();
            return;
        }

        RebuildWindows();
    }

    void MoveSelected(int delta)
    {
        int index = _order.SelectedIndex;
        if (index < 0 || index >= _entries.Count)
            return;

        int target = index + delta;
        if (target < 0 || target >= _entries.Count)
            return;

        var moved = _entries[index];
        _entries.RemoveAt(index);
        _entries.Insert(target, moved);
        RebuildOrder(target);
        Commit();
    }

    void RemoveSelected()
    {
        int index = _order.SelectedIndex;
        if (index < 0 || index >= _entries.Count)
            return;

        _entries.RemoveAt(index);
        RebuildWindows();
        RebuildOrder(Math.Min(index, _entries.Count - 1));
        Commit();
    }

    void ClearSelected()
    {
        if (_entries.Count == 0)
            return;

        _entries.Clear();
        RebuildWindows();
        RebuildOrder(-1);
        Commit();
    }

    void OnExclusive(AntdUI.Radio selected, AntdUI.Radio other, bool value, Action changed)
    {
        if (!value || _suppress)
            return;

        _suppress = true;
        other.Checked = false;
        _suppress = false;
        changed();
    }

    void OnStartupSwitchChanged()
    {
        if (!_ready || _suppress)
            return;

        _controller.SetEnabled(_enableOnStartup.Checked);
        UpdateTriggerEnabled();
        UpdateStatus(_enableOnStartup.Checked
            ? "下次启动程序时会开启滚轮切换。"
            : "下次启动程序时滚轮切换保持暂停，可在托盘菜单里点「启用」。");
    }

    void UpdateTriggerEnabled()
    {
        bool enabled = _enableOnStartup.Checked;
        _triggerTitle.Enabled = enabled;
        _altWheel.Enabled = enabled;
        _directWheel.Enabled = enabled;
        _loopTitle.Enabled = enabled;
        _loopOn.Enabled = enabled;
        _loopOff.Enabled = enabled;
    }

    void OnTriggerChanged()
    {
        if (!_ready || _suppress)
            return;
        Commit();
    }

    void OnLoopChanged()
    {
        if (!_ready || _suppress)
            return;
        Commit();
    }

    void Commit()
    {
        var trigger = _directWheel.Checked ? WheelTrigger.Wheel : WheelTrigger.AltWheel;
        _controller.ReplaceCycle(_entries, trigger, _loopOn.Checked);
        string ends = _loopOn.Checked ? "到头后从另一端继续" : "到头后停住";
        UpdateStatus(_entries.Count < 2
            ? "至少勾选两个已打开的窗口后，滚轮才会开始切换。"
            : $"更改已生效。前台是这些程序时，滚轮会按右侧顺序切换，{ends}。");
    }

    void UpdateOrderButtons()
    {
        int index = _order.SelectedIndex;
        bool hasSelection = index >= 0 && index < _entries.Count;
        _up.Enabled = hasSelection && index > 0;
        _down.Enabled = hasSelection && index < _entries.Count - 1;
        _remove.Enabled = hasSelection;
        _clear.Enabled = _entries.Count > 0;
    }

    void UpdateStatus(string text) => _status.Text = text;

    protected override void OnResizeBegin(EventArgs e)
    {
        _windows.PauseLayout = true;
        _order.PauseLayout = true;
        SuspendLayout();
        base.OnResizeBegin(e);
    }

    protected override void OnResizeEnd(EventArgs e)
    {
        _windows.PauseLayout = false;
        _order.PauseLayout = false;
        ResumeLayout(true);
        base.OnResizeEnd(e);
    }

    protected override void OnFormClosed(FormClosedEventArgs e)
    {
        _controller.Changed -= OnControllerChanged;
        _controller.RememberLiveTitles();
        Icon?.Dispose();
        base.OnFormClosed(e);
    }

    void OnControllerChanged()
    {
        if (IsDisposed)
            return;

        if (InvokeRequired)
        {
            try
            {
                BeginInvoke(OnControllerChanged);
            }
            catch (InvalidOperationException)
            {
            }

            return;
        }

        bool enabled = _controller.Config.Enabled;
        if (_enableOnStartup.Checked != enabled)
        {
            _suppress = true;
            _enableOnStartup.Checked = enabled;
            _suppress = false;
            UpdateStatus(enabled
                ? "下次启动程序时会开启滚轮切换。"
                : "下次启动程序时滚轮切换保持暂停，可在托盘菜单里点「启用」。");
        }

        UpdateTriggerEnabled();
    }

    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        if (_order.ContainsFocus)
        {
            if (keyData == Keys.Delete)
            {
                RemoveSelected();
                return true;
            }

            if (keyData == (Keys.Control | Keys.Up))
            {
                MoveSelected(-1);
                return true;
            }

            if (keyData == (Keys.Control | Keys.Down))
            {
                MoveSelected(1);
                return true;
            }
        }

        return base.ProcessCmdKey(ref msg, keyData);
    }

    sealed class WindowRow
    {
        public bool Check { get; set; }
        public string Title { get; set; } = "";
        public string Process { get; set; } = "";
        public WindowInfo Source { get; set; } = null!;
    }

    sealed class OrderRow
    {
        public string No { get; set; } = "";
        public string Title { get; set; } = "";
        public string Process { get; set; } = "";
        public string Status { get; set; } = "";
        public bool Missing { get; set; }
        public CycleEntry Source { get; set; } = null!;
    }
}
