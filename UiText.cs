using System.Globalization;

namespace ScrollSwitch;

static class UiText
{
    static readonly bool SystemChinese = CultureInfo.CurrentUICulture.Name.StartsWith("zh", StringComparison.OrdinalIgnoreCase);
    static bool _english;
    static bool _applied;

    public static string Preference { get; private set; } = "auto";
    public static event Action? Changed;

    public static void Apply(string? preference)
    {
        preference = AppController.NormalizeLanguage(preference);
        bool english = preference == "en" || (preference == "auto" && !SystemChinese);
        if (_applied && Preference == preference && _english == english)
            return;

        Preference = preference;
        _english = english;
        _applied = true;
        var culture = english ? CultureInfo.GetCultureInfo("en") : CultureInfo.GetCultureInfo("zh-CN");
        CultureInfo.CurrentUICulture = culture;
        Changed?.Invoke();
    }

    static string Pick(string zh, string en) => _english ? en : zh;

    public static string Settings => Pick("设置", "Settings");
    public static string About => Pick("关于", "About");
    public static string SearchPlaceholder => Pick("搜索窗口标题或进程", "Search title or process");
    public static string NoMatchingWindows => Pick("没有匹配的窗口", "No matching windows");
    public static string NoSelectedWindows => Pick("还没有勾选窗口", "No windows selected");
    public static string AltWheel => Pick("Alt+滚轮", "Alt+Scroll");
    public static string Wheel => Pick("滚轮", "Scroll");
    public static string Loop => Pick("循环", "Loop");
    public static string NoLoop => Pick("不循环", "Stop");
    public static string Trigger => Pick("触发方式：", "Trigger:");
    public static string Scope => Pick("生效区域：", "Area:");
    public static string ScopeAnywhere => Pick("指针在任意地方", "Pointer anywhere");
    public static string ScopeMini => Pick("指针在小窗", "Pointer on mini window");
    public static string AfterEnd => Pick("到头之后：", "At ends:");
    public static string Startup => Pick("启动/关闭：", "Startup:");
    public static string ShowMini => Pick("显示迷你窗：", "Show mini window:");
    public static string Language => Pick("语言：", "Language:");
    public static string LanguageSystem => Pick("跟随系统", "System");
    public static string LanguageZh => "中文";
    public static string LanguageEn => "English";
    public static string MoveUp => Pick("上移", "Up");
    public static string MoveDown => Pick("下移", "Down");
    public static string Rename => Pick("重命名", "Rename");
    public static string RenameWindow => Pick("重命名窗口", "Rename window");
    public static string AliasHint => Pick("仅更改显示名称，留空恢复默认名称。", "Display name only. Leave blank to restore the default.");
    public static string Save => Pick("保存", "Save");
    public static string Cancel => Pick("取消", "Cancel");
    public static string Remove => Pick("移除", "Remove");
    public static string Clear => Pick("清空", "Clear");
    public static string ColumnWindow => Pick("窗口", "Window");
    public static string ColumnProcess => Pick("进程", "Process");
    public static string ColumnOrder => Pick("顺序", "#");
    public static string ColumnStatus => Pick("状态", "Status");
    public static string AboutBody => Pick("用鼠标滚轮在选定窗口之间循环切换。", "Cycle selected windows with the mouse wheel.");
    public static string AboutTray => Pick("关闭窗口后程序仍留在托盘，可从托盘图标再次打开。", "The app stays in the tray after you close this window.");
    public static string EmptyOrderTitle => Pick("还没有勾选窗口", "Nothing selected");
    public static string EmptyOrderHint => Pick("请先在左侧选择窗口加入切换顺序", "Select windows on the left.");
    public static string TrayOpen => Pick("打开设置", "Open settings");
    public static string TrayShowMini => Pick("显示迷你窗", "Show mini window");
    public static string TrayHideMini => Pick("隐藏迷你窗", "Hide mini window");
    public static string TrayEnable => Pick("启用", "Enable");
    public static string TrayPause => Pick("关闭", "Pause");
    public static string TrayExit => Pick("退出", "Exit");
    public static string HookFailed => Pick("无法安装鼠标钩子。", "Could not install the mouse hook.");
    public static string StatusHint => Pick("左侧添加窗口，右侧勾选参与切换的窗口。", "Add windows on the left. Check which ones to cycle on the right.");
    public static string StatusRefreshed => Pick("列表已刷新，更改会立即生效。", "List refreshed. Changes apply immediately.");
    public static string StatusStartupOn => Pick("下次启动程序时会开启滚轮切换。", "Wheel switching turns on the next time the app starts.");
    public static string StatusStartupOff => Pick("下次启动程序时滚轮切换保持暂停，可在托盘菜单里点「启用」。", "Wheel switching stays paused. Choose Enable in the tray.");
    public static string StatusNeedTwo => Pick("请在切换顺序中勾选至少两个已打开的窗口。", "Check at least two open windows in the switch order.");

    public static string WindowCount(int count) => _english ? $"Windows ({count})" : $"当前窗口（{count}）";
    public static string OrderCount(int active, int total)
    {
        string count = active == total ? total.ToString() : $"{active}/{total}";
        return _english ? $"Order ({count})" : $"切换顺序（{count}）";
    }
    public static string MinimizedTitle(string title) => _english ? $"{title} (minimized)" : $"{title}（最小化）";

    public static string OrderStatus(bool open, bool minimized)
    {
        if (!open)
            return Pick("未打开", "Closed");
        if (minimized)
            return Pick("最小化", "Minimized");
        return Pick("就绪", "Ready");
    }

    public static string StatusApplied(bool loop, bool onMini)
    {
        if (onMini)
        {
            return loop
                ? Pick("更改已生效。在迷你窗上滚动会按右侧顺序切换，到头后从另一端继续。", "Saved. Scrolling on the mini window follows the order on the right and wraps around.")
                : Pick("更改已生效。在迷你窗上滚动会按右侧顺序切换，到头后停住。", "Saved. Scrolling on the mini window follows the order on the right and stops at the ends.");
        }

        return loop
            ? Pick("更改已生效。前台是这些程序时，滚轮会按右侧顺序切换，到头后从另一端继续。", "Saved. Scrolling follows the order on the right and wraps around.")
            : Pick("更改已生效。前台是这些程序时，滚轮会按右侧顺序切换，到头后停住。", "Saved. Scrolling follows the order on the right and stops at the ends.");
    }

    public static string TrayTip(bool enabled, int count) => enabled
        ? (_english ? $"mouscroller ({count} windows)" : $"mouscroller（{count} 个窗口）")
        : Pick("mouscroller（已暂停）", "mouscroller (paused)");
}
