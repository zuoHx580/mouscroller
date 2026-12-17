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
        Check(failures, "同一个窗口不会被分配两次", NoDoubleAssign());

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
