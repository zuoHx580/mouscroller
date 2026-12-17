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
    bool _orderCheckPending;

    readonly AntdUI.Input _search = new()
    {
        PlaceholderText = "",
        AllowClear = true,
        Radius = 16,
        Dock = DockStyle.Fill,
        Margin = new Padding(0, 2, 8, 2),
        BackColor = Palette.Card
    };
    readonly AntdUI.Table _windows = new()
    {
        Name = Palette.CheckTable,
        Dock = DockStyle.Fill,
        Radius = 10,
        Bordered = true,
        RowHeight = 40,
        EmptyHeader = true,
        EmptyText = "",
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
        Name = Palette.CheckTable,
        Dock = DockStyle.Fill,
        Radius = 10,
        Bordered = true,
        RowHeight = 40,
        EmptyHeader = true,
        EmptyText = "",
        Gap = 4,
        ShowCheckBg = false,
        HandShortcutKeys = false,
        AutoSizeColumnsMode = AntdUI.ColumnsMode.Fill,
        BackColor = Palette.Card,
        BorderColor = Palette.Line,
        ColumnBack = Palette.Header,
        RowSelectedBg = Palette.RowSelected,
        RowSelectedFore = Palette.Ink
    };
    readonly AntdUI.Radio _altWheel = new() { AutoSize = true, Checked = true, ForeColor = Palette.Ink, Fill = Palette.Mint };
    readonly AntdUI.Radio _directWheel = new() { AutoSize = true, ForeColor = Palette.Ink, Fill = Palette.Mint };
    readonly AntdUI.Radio _loopOn = new() { AutoSize = true, Checked = true, ForeColor = Palette.Ink, Fill = Palette.Mint };
    readonly AntdUI.Radio _loopOff = new() { AutoSize = true, ForeColor = Palette.Ink, Fill = Palette.Mint };
    readonly AntdUI.Radio _scopeAnywhere = new() { AutoSize = true, Checked = true, ForeColor = Palette.Ink, Fill = Palette.Mint };
    readonly AntdUI.Radio _scopeMini = new() { AutoSize = true, ForeColor = Palette.Ink, Fill = Palette.Mint };
    readonly AntdUI.Radio _langSystem = new() { AutoSize = true, ForeColor = Palette.Ink, Fill = Palette.Mint };
    readonly AntdUI.Radio _langZh = new() { AutoSize = true, ForeColor = Palette.Ink, Fill = Palette.Mint };
    readonly AntdUI.Radio _langEn = new() { AutoSize = true, ForeColor = Palette.Ink, Fill = Palette.Mint };
    readonly MorandiToggle _enableOnStartup = new() { Checked = true };
    readonly MorandiToggle _showMini = new();
    readonly AntdUI.Label _startupTitle = OptionLabel("");
    readonly AntdUI.Label _showMiniTitle = OptionLabel("");
    readonly AntdUI.Label _triggerTitle = OptionLabel("");
    readonly AntdUI.Label _scopeTitle = OptionLabel("");
    readonly AntdUI.Label _loopTitle = OptionLabel("");
    readonly AntdUI.Label _languageTitle = OptionLabel("");
    readonly AntdUI.Label _status = new() { AutoSize = true, ForeColor = Palette.Muted, Font = new Font("Microsoft YaHei UI", 8.5F) };
    readonly AntdUI.Button _up = ActionButton("");
    readonly AntdUI.Button _down = ActionButton("");
    readonly AntdUI.Button _rename = ActionButton("");
    readonly AntdUI.Button _remove = ActionButton("");
    readonly AntdUI.Button _clear = ActionButton("");
    readonly AntdUI.Label _windowCount = TitleLabel("");
    readonly AntdUI.Label _orderCount = TitleLabel("");
    readonly AntdUI.Label _aboutTitle = TitleLabel("");
    readonly AntdUI.Label _aboutVersion = BodyLabel($"mouscroller  {typeof(SettingsForm).Assembly.GetName().Version!.ToString(3)}");
    readonly AntdUI.Label _aboutDesc = BodyLabel("");
    readonly AntdUI.Label _aboutTray = BodyLabel("");
    readonly AntdUI.Column _colWindowTitle = new("Title", "") { Width = "52%", Ellipsis = true, LineBreak = false };
    readonly AntdUI.Column _colWindowProcess = new("Process", "") { Width = "36%", Ellipsis = true, LineBreak = false };
    readonly AntdUI.Column _colOrderNo = new("No", "") { Width = "14%", Align = AntdUI.ColumnAlign.Center };
    readonly AntdUI.Column _colOrderTitle = new("Title", "") { Width = "34%", Ellipsis = true, LineBreak = false };
    readonly AntdUI.Column _colOrderProcess = new("Process", "") { Width = "24%", Ellipsis = true, LineBreak = false };
    readonly AntdUI.Column _colOrderStatus = new("Status", "") { Width = "18%", LineBreak = false };
    StatusKind _statusKind = StatusKind.Hint;
    readonly ArtPanel _art = new();
    readonly Panel _settingsPage = new() { Dock = DockStyle.Fill, BackColor = Palette.Page };
    readonly Panel _aboutPage = new() { Dock = DockStyle.Fill, BackColor = Palette.Page, Visible = false };
    readonly NavButton _navSettings = new("", NavGlyph.Settings) { Dock = DockStyle.Fill, Selected = true };
    readonly NavButton _navAbout = new("", NavGlyph.About) { Dock = DockStyle.Fill };
    readonly EmptyOrder _orderEmpty = new() { Dock = DockStyle.Fill, Visible = false };
    TableLayoutPanel? _startupRow;
    TableLayoutPanel? _triggerRow;
    TableLayoutPanel? _scopeRow;
    TableLayoutPanel? _loopRow;
    TableLayoutPanel? _languageRow;

    public SettingsForm(AppController controller)
    {
        _controller = controller;
        Text = "mouscroller";
        FormBorderStyle = FormBorderStyle.FixedSingle;
        MaximizeBox = false;
        MinimizeBox = true;
        ShowInTaskbar = true;
        DoubleBuffered = true;
        StartPosition = FormStartPosition.CenterScreen;
        var panes = UiScale.WiderOrderPane();
        var windowSize = UiScale.Fit(new Size(Px(panes.Width), Px(800)), Screen.FromPoint(Cursor.Position).WorkingArea);
        Size = windowSize;
        MinimumSize = windowSize;
        MaximumSize = windowSize;
        BackColor = Palette.Page;
        Font = new Font("Microsoft YaHei UI", 9F);
        Icon = AppIcon.Create();
        BuildLayout();
        LoadState();
        ApplyTexts();
        _controller.Changed += OnControllerChanged;
        _controller.WheelScrolled += _art.PulseWheel;
        UiText.Changed += OnUiTextChanged;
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

    int Px(int value) => UiScale.Px(value, DeviceDpi);

    Padding Pad(int left, int top, int right, int bottom) => new(Px(left), Px(top), Px(right), Px(bottom));

    void ScaleActions()
    {
        var size = new Size(Px(76), Px(34));
        var margin = new Padding(0, 0, Px(8), 0);
        foreach (var button in new[] { _up, _down, _rename, _remove, _clear })
        {
            button.Size = size;
            button.Margin = margin;
        }
    }

    void BuildLayout()
    {
        ScaleActions();
        _search.Margin = new Padding(0, Px(2), Px(8), Px(2));
        var root = new PageRoot
        {
            Dock = DockStyle.Fill,
            Padding = Pad(12, 16, 18, 16),
            ColumnCount = 2,
            RowCount = 1,
            BackColor = Palette.Page
        };
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, Px(188)));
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
        _scopeAnywhere.CheckedChanged += (_, e) => OnExclusive(_scopeAnywhere, _scopeMini, e.Value, OnScopeChanged);
        _scopeMini.CheckedChanged += (_, e) => OnExclusive(_scopeMini, _scopeAnywhere, e.Value, OnScopeChanged);
        _loopOn.CheckedChanged += (_, e) => OnExclusive(_loopOn, _loopOff, e.Value, OnLoopChanged);
        _loopOff.CheckedChanged += (_, e) => OnExclusive(_loopOff, _loopOn, e.Value, OnLoopChanged);
        _langSystem.CheckedChanged += (_, e) => OnLanguagePick(_langSystem, "auto", e.Value);
        _langZh.CheckedChanged += (_, e) => OnLanguagePick(_langZh, "zh", e.Value);
        _langEn.CheckedChanged += (_, e) => OnLanguagePick(_langEn, "en", e.Value);
        _enableOnStartup.CheckedChanged += (_, _) => OnStartupSwitchChanged();
        _showMini.CheckedChanged += (_, _) =>
        {
            if (_ready && !_suppress)
                _controller.SetMiniVisible(_showMini.Checked);
        };
        _search.TextChanged += (_, _) => RebuildWindows();
        _windows.CheckedChanged += Windows_Checked;
        _windows.CellClick += Windows_CellClick;
        _order.SelectIndexChanged += (_, _) => UpdateOrderButtons();
        _order.CheckedChanged += Order_Checked;
        _order.SetRowStyle += Order_SetRowStyle;
        _order.CellDoubleClick += (_, e) =>
        {
            if (e.Record is OrderRow row && e.Column == _colOrderTitle)
                RenameEntry(_entries.IndexOf(row.Source));
        };
        _up.Click += (_, _) => MoveSelected(-1);
        _down.Click += (_, _) => MoveSelected(1);
        _rename.Click += (_, _) => RenameEntry(SelectedEntryIndex);
        _remove.Click += (_, _) => RemoveSelected();
        _clear.Click += (_, _) => ClearSelected();
        ShowPage(0);
    }

    Control BuildSidebar()
    {
        var side = new SidebarPanel { Padding = Pad(16, 4, 16, 0) };
        var brand = new Panel { Dock = DockStyle.Top, Height = Px(136), BackColor = Palette.Page };
        var markHost = new Panel { Dock = DockStyle.Top, Height = Px(92), BackColor = Palette.Page };
        var mark = new BrandMark();
        markHost.Controls.Add(mark);
        void CenterMark() => mark.Location = new Point(
            Math.Max(0, (markHost.Width - mark.Width) / 2),
            Math.Max(0, (markHost.Height - mark.Height) / 2));
        markHost.Resize += (_, _) => CenterMark();
        mark.SizeChanged += (_, _) => CenterMark();
        var name = new AntdUI.Label
        {
            Text = "mouscroller",
            Dock = DockStyle.Top,
            Height = Px(32),
            TextAlign = ContentAlignment.TopCenter,
            ForeColor = Palette.Ink,
            Font = new Font("Microsoft YaHei UI", 10F, FontStyle.Bold)
        };
        brand.Controls.Add(name);
        brand.Controls.Add(markHost);

        int buttonHeight = Px(58);
        int buttonGap = Px(7);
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
            Padding = Pad(6, 0, 0, 0)
        };
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, Px(256)));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        root.Controls.Add(BuildOptions(), 0, 0);

        var lists = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 1,
            Margin = new Padding(0, Px(14), 0, 0),
            BackColor = Palette.Page
        };
        var panes = UiScale.WiderOrderPane();
        lists.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, panes.WindowPercent));
        lists.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, panes.OrderPercent));
        lists.Controls.Add(BuildWindowPane(), 0, 0);
        lists.Controls.Add(BuildOrderPane(), 1, 0);
        root.Controls.Add(lists, 0, 1);
        _settingsPage.Controls.Add(root);
    }

    void BuildAboutPage()
    {
        var wrap = new Panel { Dock = DockStyle.Top, Height = Px(230), BackColor = Palette.Page, Padding = Pad(6, 0, 0, 0) };
        var card = Card(Pad(28, 22, 28, 18));
        card.Dock = DockStyle.Fill;
        var text = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 4, BackColor = Palette.Card };
        text.RowStyles.Add(new RowStyle(SizeType.Absolute, Px(40)));
        text.RowStyles.Add(new RowStyle(SizeType.Absolute, Px(28)));
        text.RowStyles.Add(new RowStyle(SizeType.Absolute, Px(28)));
        text.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        _aboutTitle.Dock = DockStyle.Fill;
        _aboutVersion.Dock = DockStyle.Fill;
        _aboutDesc.Dock = DockStyle.Fill;
        _aboutTray.Dock = DockStyle.Fill;
        text.Controls.Add(_aboutTitle, 0, 0);
        text.Controls.Add(_aboutVersion, 0, 1);
        text.Controls.Add(_aboutDesc, 0, 2);
        text.Controls.Add(_aboutTray, 0, 3);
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
        card.Controls.Add(_art);

        var stack = new ClearLayout
        {
            Dock = DockStyle.Fill,
            Padding = Pad(20, 16, 20, 16),
            ColumnCount = 1,
            RowCount = 5
        };
        stack.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        stack.RowStyles.Add(new RowStyle(SizeType.Absolute, Px(40)));
        stack.RowStyles.Add(new RowStyle(SizeType.Absolute, Px(40)));
        stack.RowStyles.Add(new RowStyle(SizeType.Absolute, Px(40)));
        stack.RowStyles.Add(new RowStyle(SizeType.Absolute, Px(40)));
        stack.RowStyles.Add(new RowStyle(SizeType.Absolute, Px(40)));

        stack.Controls.Add(_startupRow = StartupRow(), 0, 0);
        stack.Controls.Add(_triggerRow = OptionRow(_triggerTitle, _altWheel, _directWheel), 0, 1);
        stack.Controls.Add(_scopeRow = OptionRow(_scopeTitle, _scopeAnywhere, _scopeMini), 0, 2);
        stack.Controls.Add(_loopRow = OptionRow(_loopTitle, _loopOn, _loopOff), 0, 3);
        stack.Controls.Add(LanguageRow(), 0, 4);
        _art.Controls.Add(stack);
        return card;
    }

    TableLayoutPanel StartupRow()
    {
        var row = new ClearLayout
        {
            Dock = DockStyle.Fill,
            Margin = Padding.Empty,
            ColumnCount = 4,
            RowCount = 1
        };
        row.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, Px(108)));
        row.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, Px(150)));
        row.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        row.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        row.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        PlaceOption(row, _startupTitle, 0, 0);
        PlaceOption(row, _enableOnStartup, 1, 0);
        _showMiniTitle.Anchor = AnchorStyles.Left;
        _showMiniTitle.Margin = new Padding(0, 0, Px(20), 0);
        row.Controls.Add(_showMiniTitle, 2, 0);
        PlaceOption(row, _showMini, 3, 0);
        return row;
    }

    TableLayoutPanel OptionRow(AntdUI.Label title, AntdUI.Radio first, AntdUI.Radio second)
    {
        var row = new ClearLayout
        {
            Dock = DockStyle.Fill,
            Margin = Padding.Empty,
            ColumnCount = 3,
            RowCount = 1
        };
        row.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, Px(108)));
        row.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, Px(150)));
        row.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        row.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        PlaceOption(row, title, 0, 0);
        PlaceOption(row, first, 1, 0);
        PlaceOption(row, second, 2, 0);
        return row;
    }

    TableLayoutPanel LanguageRow()
    {
        var row = new ClearLayout
        {
            Dock = DockStyle.Fill,
            Margin = Padding.Empty,
            ColumnCount = 4,
            RowCount = 1
        };
        row.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, Px(108)));
        row.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, Px(120)));
        row.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, Px(88)));
        row.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        row.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        PlaceOption(row, _languageTitle, 0, 0);
        PlaceOption(row, _langSystem, 1, 0);
        PlaceOption(row, _langZh, 2, 0);
        PlaceOption(row, _langEn, 3, 0);
        _languageRow = row;
        return row;
    }

    void PlaceOption(TableLayoutPanel grid, Control control, int column, int row)
    {
        control.Margin = Padding.Empty;
        if (control is MorandiToggle)
            control.Anchor = AnchorStyles.Left;
        else if (control is AntdUI.Radio radio)
        {
            radio.AutoSize = false;
            radio.Dock = DockStyle.None;
            radio.Anchor = AnchorStyles.Left;
            radio.Cursor = Cursors.Hand;
            radio.TextAlign = ContentAlignment.MiddleLeft;
            FitRadio(radio);
        }
        else if (control is AntdUI.Label label)
        {
            label.AutoSize = false;
            label.Dock = DockStyle.Fill;
            label.TextAlign = ContentAlignment.MiddleLeft;
        }

        grid.Controls.Add(control, column, row);
    }

    void FitRadio(AntdUI.Radio radio)
    {
        int textWidth = TextRenderer.MeasureText(radio.Text, radio.Font).Width;
        radio.Size = new Size(Math.Max(Px(28), textWidth + Px(28)), Px(32));
    }

    void FitOptionColumns()
    {
        int label = Px(108);
        foreach (var title in new[] { _startupTitle, _triggerTitle, _scopeTitle, _loopTitle, _languageTitle })
            label = Math.Max(label, TextRenderer.MeasureText(title.Text, title.Font).Width + Px(8));

        int choice = Px(150);
        foreach (var radio in new[] { _altWheel, _directWheel, _scopeAnywhere, _scopeMini, _loopOn, _loopOff })
            choice = Math.Max(choice, radio.Width + Px(12));

        foreach (var row in new[] { _startupRow, _triggerRow, _scopeRow, _loopRow, _languageRow })
        {
            if (row != null)
                row.ColumnStyles[0].Width = label;
        }

        foreach (var row in new[] { _startupRow, _triggerRow, _scopeRow, _loopRow })
        {
            if (row != null)
                row.ColumnStyles[1].Width = choice;
        }

        if (_languageRow == null)
            return;

        _languageRow.ColumnStyles[1].Width = Math.Max(Px(120), _langSystem.Width + Px(12));
        _languageRow.ColumnStyles[2].Width = Math.Max(Px(88), _langZh.Width + Px(12));
    }

    Control BuildWindowPane()
    {
        var card = Card(new Padding(Px(16)));
        card.Margin = new Padding(0, 0, Px(8), 0);
        var pane = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3, BackColor = Palette.Card };
        pane.RowStyles.Add(new RowStyle(SizeType.Absolute, Px(48)));
        pane.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        pane.RowStyles.Add(new RowStyle(SizeType.Absolute, Px(28)));

        var header = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 4, BackColor = Palette.Card, Margin = Padding.Empty };
        header.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, Px(33)));
        header.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, Px(148)));
        header.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        header.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, Px(44)));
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
            Margin = new Padding(0, Px(2), 0, Px(2))
        };
        refresh.Click += (_, _) => Reload(keepScroll: false);
        header.Controls.Add(_windowCount, 1, 0);
        header.Controls.Add(_search, 2, 0);
        header.Controls.Add(refresh, 3, 0);
        pane.Controls.Add(header, 0, 0);

        var windowColumns = new AntdUI.ColumnCollection();
        windowColumns.Add(new AntdUI.ColumnCheck("Check") { Width = "8%" });
        windowColumns.Add(_colWindowTitle);
        windowColumns.Add(_colWindowProcess);
        _windows.Columns = windowColumns;
        _windows.Margin = new Padding(0, _windows.Margin.Top, _windows.Margin.Right, _windows.Margin.Bottom);
        pane.Controls.Add(_windows, 0, 1);

        _status.Dock = DockStyle.Fill;
        _status.TextAlign = ContentAlignment.MiddleLeft;
        _status.Margin = Pad(2, 4, 0, 0);
        pane.Controls.Add(_status, 0, 2);
        card.Controls.Add(pane);
        return card;
    }

    Control BuildOrderPane()
    {
        var card = Card(new Padding(Px(16)));
        card.Margin = new Padding(Px(8), 0, 0, 0);
        var pane = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3, BackColor = Palette.Card };
        pane.RowStyles.Add(new RowStyle(SizeType.Absolute, Px(48)));
        pane.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        pane.RowStyles.Add(new RowStyle(SizeType.Absolute, Px(48)));

        var header = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 3, BackColor = Palette.Card, Margin = Padding.Empty };
        header.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, Px(33)));
        header.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        header.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, Px(88)));
        header.Controls.Add(new BadgeIcon(BadgeIcon.Switch) { Dock = DockStyle.Fill }, 0, 0);
        _orderCount.AutoSize = false;
        _orderCount.Margin = Padding.Empty;
        _orderCount.Dock = DockStyle.Fill;
        _orderCount.TextAlign = ContentAlignment.MiddleLeft;
        header.Controls.Add(_orderCount, 1, 0);
        _rename.Anchor = AnchorStyles.Right;
        _rename.Margin = Padding.Empty;
        _rename.Width = Px(88);
        header.Controls.Add(_rename, 2, 0);
        pane.Controls.Add(header, 0, 0);

        var orderColumns = new AntdUI.ColumnCollection();
        orderColumns.Add(new AntdUI.ColumnCheck(nameof(OrderRow.Participates)) { Width = "10%" });
        orderColumns.Add(_colOrderNo);
        orderColumns.Add(_colOrderTitle);
        orderColumns.Add(_colOrderProcess);
        orderColumns.Add(_colOrderStatus);
        _order.Columns = orderColumns;
        var body = new Panel { Dock = DockStyle.Fill, BackColor = Palette.Card, Margin = new Padding(0, Px(3), Px(3), Px(3)) };
        body.Controls.Add(_order);
        body.Controls.Add(_orderEmpty);
        pane.Controls.Add(body, 0, 1);

        var buttons = new FlowLayoutPanel { Dock = DockStyle.Fill, WrapContents = false, BackColor = Palette.Card, Padding = new Padding(0, Px(8), 0, 0) };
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
        bool onMini = _controller.Config.GetScope() == WheelScope.Mini;
        _scopeMini.Checked = onMini;
        _scopeAnywhere.Checked = !onMini;
        _enableOnStartup.Checked = _controller.Config.EnableOnStartup;
        _showMini.Checked = _controller.Config.ShowMini;
        _loopOn.Checked = _controller.Config.Loop;
        _loopOff.Checked = !_controller.Config.Loop;
        _suppress = false;
        UpdateTriggerEnabled();
        Reload(keepScroll: false);
        SetStatus(StatusKind.Hint);
    }

    void Reload(bool keepScroll)
    {
        _controller.RememberLiveTitles();
        _live = _controller.GetLiveWindows();
        int selected = keepScroll ? SelectedEntryIndex : -1;
        RebuildWindows();
        RebuildOrder(selected);
        SetStatus(StatusKind.Refreshed);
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
                Title = window.IsMinimized ? UiText.MinimizedTitle(window.Title) : window.Title,
                Process = window.ProcessName,
                Source = window
            });
        }

        _suppress = true;
        _windows.DataSource = rows;
        _suppress = false;
        _windowCount.Text = UiText.WindowCount(_live.Count);
    }

    // AntdUI includes the header at row 0; _entries contains only data rows.
    int SelectedEntryIndex => _order.SelectedIndex > 0 ? _order.SelectedIndex - 1 : -1;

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
                Participates = entry.Participates,
                No = (i + 1).ToString(),
                Title = entry.Alias ?? title,
                Process = entry.ProcessName,
                Status = UiText.OrderStatus(window != null, window?.IsMinimized == true),
                Missing = window == null,
                Source = entry
            });
        }

        _suppress = true;
        _order.DataSource = rows;
        if (selectIndex >= 0 && selectIndex < rows.Count)
        {
            int rowIndex = selectIndex + 1;
            _order.SelectedIndex = rowIndex;
            _order.ScrollLine(rowIndex, true);
        }
        _suppress = false;
        _orderCount.Text = UiText.OrderCount(_entries.Count(entry => entry.Participates), _entries.Count);
        bool empty = rows.Count == 0;
        _order.Visible = !empty;
        _orderEmpty.Visible = empty;
        if (empty)
            _orderEmpty.Invalidate();
        UpdateOrderButtons();
    }

    void Order_Checked(object? sender, AntdUI.TableCheckEventArgs e)
    {
        if (_suppress || !_ready || e.Record is not OrderRow row)
            return;

        row.Source.Participates = e.Value;
        // AntdUI raises one event per row for a header click. Save once after the batch
        // and rebind to refresh the header's checked/indeterminate state.
        if (_orderCheckPending)
            return;
        _orderCheckPending = true;
        BeginInvoke(() =>
        {
            _orderCheckPending = false;
            RebuildOrder(SelectedEntryIndex);
            Commit();
        });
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
        if (e.Record is OrderRow row && (row.Missing || !row.Source.Participates))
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
        int index = SelectedEntryIndex;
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

    void RenameEntry(int index)
    {
        if (index < 0 || index >= _entries.Count)
            return;

        var entry = _entries[index];
        using var dialog = new Form
        {
            Text = UiText.RenameWindow,
            Font = Font,
            BackColor = Palette.Card,
            FormBorderStyle = FormBorderStyle.FixedDialog,
            StartPosition = FormStartPosition.CenterParent,
            ShowInTaskbar = false,
            MinimizeBox = false,
            MaximizeBox = false,
            ClientSize = new Size(Px(400), Px(174)),
            AutoScaleMode = AutoScaleMode.None
        };
        dialog.SuspendLayout();
        var original = new Label
        {
            Text = string.IsNullOrWhiteSpace(entry.Title) ? entry.ProcessName : entry.Title,
            UseMnemonic = false,
            AutoEllipsis = true,
            ForeColor = Palette.Ink,
            Bounds = new Rectangle(Px(20), Px(16), Px(360), Px(22))
        };
        var input = new AntdUI.Input
        {
            Text = entry.Alias ?? "",
            PlaceholderText = original.Text,
            AccessibleName = UiText.RenameWindow,
            AllowClear = true,
            Radius = 12,
            Bounds = new Rectangle(Px(16), Px(40), Px(368), Px(42))
        };
        var hint = new AntdUI.Label
        {
            Text = UiText.AliasHint,
            ForeColor = Palette.Muted,
            TextAlign = ContentAlignment.MiddleLeft,
            Bounds = new Rectangle(Px(20), Px(88), Px(360), Px(24))
        };
        var cancel = ActionButton(UiText.Cancel);
        cancel.Size = new Size(Px(76), Px(34));
        cancel.Location = new Point(Px(220), Px(122));
        cancel.DialogResult = DialogResult.Cancel;
        var save = ActionButton(UiText.Save);
        save.Size = new Size(Px(76), Px(34));
        save.Location = new Point(Px(304), Px(122));
        save.Type = AntdUI.TTypeMini.Primary;
        save.DialogResult = DialogResult.OK;
        dialog.Controls.AddRange([original, input, hint, cancel, save]);
        dialog.AcceptButton = save;
        dialog.CancelButton = cancel;
        dialog.ResumeLayout();
        dialog.Shown += (_, _) =>
        {
            input.Focus();
            input.SelectAll();
        };
        if (dialog.ShowDialog(this) != DialogResult.OK)
            return;

        var previous = entry.Alias;
        entry.Alias = input.Text;
        if (entry.Alias == previous)
            return;

        RebuildOrder(index);
        Commit();
    }

    void RemoveSelected()
    {
        int index = SelectedEntryIndex;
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
        SetStatus(_enableOnStartup.Checked ? StatusKind.StartupOn : StatusKind.StartupOff);
    }

    void UpdateTriggerEnabled()
    {
        bool enabled = _enableOnStartup.Checked;
        _triggerTitle.Enabled = enabled;
        _altWheel.Enabled = enabled;
        _directWheel.Enabled = enabled;
        _scopeTitle.Enabled = enabled;
        _scopeAnywhere.Enabled = enabled;
        _scopeMini.Enabled = enabled;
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

    void OnScopeChanged()
    {
        if (!_ready || _suppress)
            return;

        if (_scopeMini.Checked && !_controller.Config.ShowMini)
            _controller.SetMiniVisible(true);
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
        var scope = _scopeMini.Checked ? WheelScope.Mini : WheelScope.Anywhere;
        _controller.ReplaceCycle(_entries, trigger, scope, _loopOn.Checked);
        UpdateCycleStatus();
    }

    void UpdateCycleStatus() =>
        SetStatus(_entries.Count(entry => entry.Participates) < 2 ? StatusKind.NeedTwo : StatusKind.Applied);

    void UpdateOrderButtons()
    {
        int index = SelectedEntryIndex;
        bool hasSelection = index >= 0 && index < _entries.Count;
        _up.Enabled = hasSelection && index > 0;
        _down.Enabled = hasSelection && index < _entries.Count - 1;
        _rename.Enabled = hasSelection;
        _remove.Enabled = hasSelection;
        _clear.Enabled = _entries.Count > 0;
    }

    void SetStatus(StatusKind kind)
    {
        _statusKind = kind;
        _status.Text = kind switch
        {
            StatusKind.Refreshed => UiText.StatusRefreshed,
            StatusKind.StartupOn => UiText.StatusStartupOn,
            StatusKind.StartupOff => UiText.StatusStartupOff,
            StatusKind.NeedTwo => UiText.StatusNeedTwo,
            StatusKind.Applied => UiText.StatusApplied(_loopOn.Checked, _scopeMini.Checked),
            _ => UiText.StatusHint
        };
    }

    void OnLanguagePick(AntdUI.Radio selected, string language, bool value)
    {
        if (!value || _suppress || !_ready)
            return;

        _suppress = true;
        _langSystem.Checked = selected == _langSystem;
        _langZh.Checked = selected == _langZh;
        _langEn.Checked = selected == _langEn;
        _suppress = false;
        _controller.SetLanguage(language);
    }

    void OnUiTextChanged()
    {
        if (IsDisposed)
            return;

        if (InvokeRequired)
        {
            try
            {
                BeginInvoke(OnUiTextChanged);
            }
            catch (InvalidOperationException)
            {
            }

            return;
        }

        ApplyTexts();
    }

    void ApplyTexts()
    {
        _navSettings.Text = UiText.Settings;
        _navAbout.Text = UiText.About;
        _search.PlaceholderText = UiText.SearchPlaceholder;
        _windows.EmptyText = UiText.NoMatchingWindows;
        _order.EmptyText = UiText.NoSelectedWindows;
        _altWheel.Text = UiText.AltWheel;
        _directWheel.Text = UiText.Wheel;
        _scopeAnywhere.Text = UiText.ScopeAnywhere;
        _scopeMini.Text = UiText.ScopeMini;
        _loopOn.Text = UiText.Loop;
        _loopOff.Text = UiText.NoLoop;
        _langSystem.Text = UiText.LanguageSystem;
        _langZh.Text = UiText.LanguageZh;
        _langEn.Text = UiText.LanguageEn;
        FitRadio(_altWheel);
        FitRadio(_directWheel);
        FitRadio(_scopeAnywhere);
        FitRadio(_scopeMini);
        FitRadio(_loopOn);
        FitRadio(_loopOff);
        FitRadio(_langSystem);
        FitRadio(_langZh);
        FitRadio(_langEn);
        FitOptionColumns();
        _startupTitle.Text = UiText.Startup;
        _showMiniTitle.Text = UiText.ShowMini;
        _showMini.AccessibleName = UiText.TrayShowMini;
        _triggerTitle.Text = UiText.Trigger;
        _scopeTitle.Text = UiText.Scope;
        _loopTitle.Text = UiText.AfterEnd;
        _languageTitle.Text = UiText.Language;
        _up.Text = UiText.MoveUp;
        _down.Text = UiText.MoveDown;
        _rename.Text = UiText.Rename;
        _remove.Text = UiText.Remove;
        _clear.Text = UiText.Clear;
        _aboutTitle.Text = UiText.About;
        _aboutDesc.Text = UiText.AboutBody;
        _aboutTray.Text = UiText.AboutTray;
        _colWindowTitle.Title = UiText.ColumnWindow;
        _colWindowProcess.Title = UiText.ColumnProcess;
        _colOrderNo.Title = UiText.ColumnOrder;
        _colOrderTitle.Title = UiText.ColumnWindow;
        _colOrderProcess.Title = UiText.ColumnProcess;
        _colOrderStatus.Title = UiText.ColumnStatus;

        string preference = _controller.Config.Language ?? "auto";
        _suppress = true;
        _langSystem.Checked = preference is not ("zh" or "en");
        _langZh.Checked = preference == "zh";
        _langEn.Checked = preference == "en";
        _suppress = false;

        SetStatus(_statusKind);
        if (_ready)
        {
            RebuildWindows();
            RebuildOrder(SelectedEntryIndex);
        }

        _windows.Invalidate();
        _order.Invalidate();
        _orderEmpty.Invalidate();
    }

    protected override void OnFormClosed(FormClosedEventArgs e)
    {
        _controller.Changed -= OnControllerChanged;
        _controller.WheelScrolled -= _art.PulseWheel;
        UiText.Changed -= OnUiTextChanged;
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

        _showMini.Checked = _controller.Config.ShowMini;
        // The mini window edits the saved entries while the settings panel keeps editable copies.
        bool changed = false;
        foreach (var (entry, saved) in _entries.Zip(_controller.Config.Cycle))
        {
            if (entry.Id != saved.Id || entry.Participates == saved.Participates)
                continue;
            entry.Participates = saved.Participates;
            changed = true;
        }
        if (changed)
        {
            RebuildOrder(SelectedEntryIndex);
            UpdateCycleStatus();
        }

        bool enabled = _controller.Config.Enabled;
        if (_enableOnStartup.Checked != enabled)
        {
            _suppress = true;
            _enableOnStartup.Checked = enabled;
            _suppress = false;
            SetStatus(enabled ? StatusKind.StartupOn : StatusKind.StartupOff);
        }

        UpdateTriggerEnabled();
    }

    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        if (_order.ContainsFocus)
        {
            if (keyData == Keys.F2)
            {
                RenameEntry(SelectedEntryIndex);
                return true;
            }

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

    enum StatusKind
    {
        Hint,
        Refreshed,
        StartupOn,
        StartupOff,
        NeedTwo,
        Applied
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
        public bool Participates { get; set; }
        public string No { get; set; } = "";
        public string Title { get; set; } = "";
        public string Process { get; set; } = "";
        public string Status { get; set; } = "";
        public bool Missing { get; set; }
        public CycleEntry Source { get; set; } = null!;
    }
}
