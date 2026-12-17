namespace ScrollSwitch;

static class SelfTest
{
    public static int Run()
    {
        var failures = new List<string>();
        Check(failures, "向下滚从中间到下一个", Step(1, 1) == 2);
        Check(failures, "向上滚从中间到上一个", Step(1, -1) == 0);
        Check(failures, "向下滚到末尾后回到第一个", Step(2, 1) == 0);
        Check(failures, "向上滚到开头后回到最后一个", Step(0, -1) == 2);
        Check(failures, "不循环时向下滚到末尾后停住", Step(2, 1, loop: false) == -1);
        Check(failures, "不循环时向上滚到开头后停住", Step(0, -1, loop: false) == -1);
        Check(failures, "不循环时从中间仍能到下一个", Step(1, 1, loop: false) == 2);
        Check(failures, "不循环时不在名单里向下滚仍进入第一个", StepMissing(1, loop: false) == 0);
        Check(failures, "不循环时不在名单里向上滚仍进入最后一个", StepMissing(-1, loop: false) == 2);
        Check(failures, "当前窗口不在名单里时向下滚进入第一个", StepMissing(1) == 0);
        Check(failures, "当前窗口不在名单里时向上滚进入最后一个", StepMissing(-1) == 2);
        Check(failures, "只有一个窗口时不切换", Single() == -1);
        Check(failures, "相同标题按窗口位置各自对应", MatchByRect());
        Check(failures, "会话中标题变化后仍对应同一窗口", MatchByHint());
        Check(failures, "别名独立保存，不影响窗口识别和原始标题更新", AliasIsDisplayOnly());
        Check(failures, "同一个窗口不会被分配两次", NoDoubleAssign());
        Check(failures, "旧配置和新增窗口默认参与切换", System.Text.Json.JsonSerializer.Deserialize<CycleEntry>("{}")!.Participates
            && CycleEntry.From(Window(1, "A")).Participates);
        Check(failures, "同进程窗口按各自勾选状态切换，跳过未打开的窗口", Participation());
        var size = new Size(260, 228);
        var desktop = new Rectangle(0, 0, 1280, 720);
        Check(failures, "迷你窗从已断开屏幕移回可见区域",
            MiniForm.KeepOnScreen(new Point(-800, 600), size, desktop) == new Point(0, 492));
        Check(failures, "迷你窗保留副屏负坐标",
            MiniForm.KeepOnScreen(new Point(-800, 100), size, new Rectangle(-1280, 0, 1280, 720)) == new Point(-800, 100));
        Check(failures, "旧配置默认显示迷你窗", new AppConfig().ShowMini);
        Check(failures, "旧配置默认在任意地方生效",
            new AppConfig().GetScope() == WheelScope.Anywhere
            && System.Text.Json.JsonSerializer.Deserialize<AppConfig>("{}")!.GetScope() == WheelScope.Anywhere);
        Check(failures, "100% 缩放下界面保持设计尺寸", UiScale.Px(1180, 96) == 1180 && UiScale.Px(800, 96) == 800 && UiScale.Px(0, 144) == 0);
        Check(failures, "2K 常用的 150% 缩放下界面放大到 1.5 倍", UiScale.Px(1180, 144) == 1770 && UiScale.Px(800, 144) == 1200);
        Check(failures, "放大后的窗口在 2K 工作区内保持原样",
            UiScale.Fit(new Size(1770, 1200), new Rectangle(0, 0, 2560, 1400)) == new Size(1770, 1200));
        Check(failures, "窗口高出屏幕时收缩到工作区",
            UiScale.Fit(new Size(1770, 1200), new Rectangle(0, 0, 1600, 900)) == new Size(1600, 900));
        var panes = UiScale.WiderOrderPane();
        int lists = 1180 - 15 - (12 + 18 + 188 + 6);
        int windowPane = (int)Math.Round(lists * 0.58);
        int orderPane = (int)Math.Round(lists * 0.42);
        int wider = (int)Math.Round(orderPane * 1.2);
        Check(failures, "切换顺序加宽 20% 时当前窗口宽度不变",
            panes.Width == 1180 + (wider - orderPane)
            && Math.Abs(panes.WindowPercent / 100f * (windowPane + wider) - windowPane) < 0.6f
            && Math.Abs(panes.OrderPercent / 100f * (windowPane + wider) - wider) < 0.6f);

        if (failures.Count == 0)
        {
            Console.WriteLine("self-test ok");
            return 0;
        }

        foreach (var failure in failures)
            Console.WriteLine("FAIL " + failure);
        return 1;
    }

    static void Check(List<string> failures, string name, bool passed)
    {
        if (!passed)
            failures.Add(name);
    }

    static List<WindowInfo> Sample() =>
    [
        Window(1, "A"),
        Window(2, "B"),
        Window(3, "C")
    ];

    static int Step(int current, int direction, bool loop = true)
    {
        var windows = Sample();
        return CycleEngine.StepIndex(windows, windows[current].Hwnd, direction, loop);
    }

    static int StepMissing(int direction, bool loop = true) =>
        CycleEngine.StepIndex(Sample(), (IntPtr)99, direction, loop);

    static int Single() =>
        CycleEngine.StepIndex([Window(1, "A")], (IntPtr)1, 1);

    static bool MatchByRect()
    {
        var entries = new List<CycleEntry>
        {
            Entry("微信", 10, "left"),
            Entry("微信", 800, "right")
        };
        var live = new List<WindowInfo>
        {
            Window(2, "微信", left: 790),
            Window(1, "微信", left: 20)
        };
        var resolved = CycleEngine.Resolve(entries, live, new Dictionary<string, long>());
        return resolved[0]?.Hwnd == (IntPtr)1 && resolved[1]?.Hwnd == (IntPtr)2;
    }

    static bool MatchByHint()
    {
        var entry = Entry("旧标题", 0, "chat");
        var hints = new Dictionary<string, long> { [entry.Id] = 7 };
        var live = new List<WindowInfo> { Window(7, "新标题", left: 400) };
        var resolved = CycleEngine.Resolve([entry], live, hints);
        return resolved[0]?.Hwnd == (IntPtr)7 && resolved[0]?.Title == "新标题";
    }

    static bool AliasIsDisplayOnly()
    {
        var entry = Entry("原始标题", 0, "chat");
        entry.Alias = "  工作  ";
        var json = System.Text.Json.JsonSerializer.Serialize(entry.Copy());
        var saved = System.Text.Json.JsonSerializer.Deserialize<CycleEntry>(json)!;
        var windows = new[] { Window(1, "工作"), Window(2, "原始标题") };
        var match = CycleEngine.Resolve([saved], windows, new Dictionary<string, long>());
        if (match[0]?.Hwnd != (IntPtr)2 || saved.Id != entry.Id)
            return false;

        saved.Adopt(Window(2, "新标题"));
        if (saved.Alias != "工作" || saved.Title != "新标题")
            return false;
        saved.Alias = "  ";
        return saved.Alias == null && saved.Title == "新标题";
    }

    static bool Participation()
    {
        var entries = new[] { Entry("A", 0, "a"), Entry("B", 0, "b"), Entry("C", 0, "c"), Entry("D", 0, "d") };
        entries[1].Participates = false;
        entries[1].Alias = "工作";
        var saved = System.Text.Json.JsonSerializer.Serialize(entries.Select(entry => entry.Copy()));
        entries = System.Text.Json.JsonSerializer.Deserialize<CycleEntry[]>(saved)!;
        var resolved = CycleEngine.Resolve(entries, Sample(), new Dictionary<string, long>());
        var active = CycleEngine.Participants(entries, resolved);
        if (resolved[1]?.Hwnd != 2 || entries[1].Alias != "工作" || active.Count != 2 ||
            active[0].Hwnd != 1 || active[1].Hwnd != 3 ||
            CycleEngine.StepIndex(active, 1, 1) != 1 || CycleEngine.StepIndex(active, 3, -1) != 0)
            return false;

        entries[0].Participates = false;
        entries[2].Participates = false;
        if (CycleEngine.Participants(entries, resolved).Count != 0)
            return false;
        entries[1].Participates = true;
        active = CycleEngine.Participants(entries, resolved);
        return active.Count == 1 && active[0].Hwnd == 2 && CycleEngine.StepIndex(active, 2, 1) == -1;
    }

    static bool NoDoubleAssign()
    {
        var entries = new List<CycleEntry>
        {
            Entry("微信", 0, "one"),
            Entry("微信", 0, "two")
        };
        var live = new List<WindowInfo> { Window(5, "微信") };
        var resolved = CycleEngine.Resolve(entries, live, new Dictionary<string, long>());
        return resolved[0]?.Hwnd == (IntPtr)5 && resolved[1] == null;
    }

    static WindowInfo Window(int hwnd, string title, int left = 0) => new()
    {
        Hwnd = (IntPtr)hwnd,
        Title = title,
        ClassName = "WeChatMainWndForPC",
        ProcessName = "Weixin.exe",
        Left = left,
        Top = 10,
        Width = 400,
        Height = 600
    };

    static CycleEntry Entry(string title, int left, string id) => new()
    {
        Id = id,
        Title = title,
        ClassName = "WeChatMainWndForPC",
        ProcessName = "Weixin.exe",
        Left = left,
        Top = 10,
        Width = 400,
        Height = 600
    };
}
