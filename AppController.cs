namespace ScrollSwitch;

sealed class AppController : IDisposable
{
    readonly MouseHook _hook;
    readonly Dictionary<string, long> _hints = new();
    Control? _invoker;
    Func<Point, bool>? _miniHit;
    readonly System.Windows.Forms.Timer _focusTimer;
    int _wheelAccum;
    long _lastSwitchTick;
    long _pendingFocusSince;
    IntPtr _pendingFocus;
    IntPtr _lastForeground;

    public AppController()
    {
        var loaded = AppConfigStore.Load();
        Config = loaded.Config;
        ConfigExisted = loaded.Existed;
        Config.Enabled = Config.EnableOnStartup;
        Config.Language = NormalizeLanguage(Config.Language);
        UiText.Apply(Config.Language);
        AppConfigStore.Save(Config);
        _hook = new MouseHook(OnWheel);
        try
        {
            WindowActivator.ReleaseTopmost(WindowEnumerator.GetAltTabWindows().Select(window => window.Hwnd));
        }
        catch
        {
            // 启动时清掉残留的总在最前即可，失败不影响钩子。
        }
        _focusTimer = new System.Windows.Forms.Timer { Interval = 40 };
        _focusTimer.Tick += (_, _) => CompletePendingFocus();
    }

    public AppConfig Config { get; }
    public bool ConfigExisted { get; }
    public bool HookFailed { get; private set; }
    public string? HookError => HookFailed ? UiText.HookFailed : null;
    public event Action? Changed;
    public event Action? WheelScrolled;

    public void BindInvoker(Control invoker) => _invoker = invoker;

    public void BindMiniHitTest(Func<Point, bool> hitTest) => _miniHit = hitTest;

    public bool InstallHook()
    {
        if (_hook.Install())
            return true;

        HookFailed = true;
        return false;
    }

    public void SetLanguage(string language)
    {
        language = NormalizeLanguage(language);
        if (string.Equals(Config.Language, language, StringComparison.OrdinalIgnoreCase))
            return;

        Config.Language = language;
        AppConfigStore.Save(Config);
        UiText.Apply(language);
        Changed?.Invoke();
    }

    public static string NormalizeLanguage(string? language) => language switch
    {
        "zh" or "en" or "auto" => language,
        _ => "auto"
    };

    public void SetEnabled(bool enabled)
    {
        if (Config.Enabled == enabled && Config.EnableOnStartup == enabled)
            return;

        Config.Enabled = enabled;
        Config.EnableOnStartup = enabled;
        AppConfigStore.Save(Config);
        Changed?.Invoke();
    }

    public void SetEnableOnStartup(bool enable)
    {
        if (Config.EnableOnStartup == enable)
            return;

        Config.EnableOnStartup = enable;
        AppConfigStore.Save(Config);
    }

    public void SetMiniVisible(bool visible)
    {
        if (Config.ShowMini == visible)
            return;

        Config.ShowMini = visible;
        AppConfigStore.Save(Config);
        Changed?.Invoke();
    }

    public void SaveMiniLocation(Point location)
    {
        if (Config.MiniLocation == location)
            return;

        Config.MiniLocation = location;
        AppConfigStore.Save(Config);
    }

    public void SetParticipation(string id, bool participates)
    {
        var entry = Config.Cycle.Find(item => item.Id == id);
        if (entry == null || entry.Participates == participates)
            return;

        entry.Participates = participates;
        SaveCycle();
    }

    public void ReplaceCycle(IReadOnlyList<CycleEntry> entries, WheelTrigger trigger, WheelScope scope, bool loop)
    {
        var ids = new HashSet<string>(entries.Select(entry => entry.Id));
        foreach (var key in _hints.Keys.Where(key => !ids.Contains(key)).ToArray())
            _hints.Remove(key);

        Config.Loop = loop;
        Config.Trigger = AppConfig.FormatTrigger(trigger);
        Config.Scope = AppConfig.FormatScope(scope);
        Config.Cycle = entries.Select(entry => entry.Copy()).ToList();
        SaveCycle();
    }

    void SaveCycle()
    {
        _wheelAccum = 0;
        _pendingFocus = IntPtr.Zero;
        _focusTimer.Stop();
        AppConfigStore.Save(Config);
        Changed?.Invoke();
    }

    public List<WindowInfo> GetLiveWindows() => WindowEnumerator.GetAltTabWindows();

    public List<WindowInfo?> Resolve(IReadOnlyList<CycleEntry> entries, IReadOnlyList<WindowInfo> live) =>
        CycleEngine.Resolve(entries, live, _hints);

    public void RememberLiveTitles()
    {
        if (Config.Cycle.Count == 0)
            return;

        try
        {
            var live = WindowEnumerator.GetAltTabWindows();
            var resolved = CycleEngine.Resolve(Config.Cycle, live, _hints);
            bool changed = false;
            for (int i = 0; i < Config.Cycle.Count && i < resolved.Count; i++)
            {
                var window = resolved[i];
                if (window == null)
                    continue;
                var entry = Config.Cycle[i];
                if (entry.Title == window.Title
                    && entry.Left == window.Left
                    && entry.Top == window.Top
                    && entry.Width == window.Width
                    && entry.Height == window.Height
                    && string.Equals(entry.ClassName, window.ClassName, StringComparison.Ordinal))
                    continue;

                entry.Adopt(window);
                changed = true;
            }

            if (changed)
                AppConfigStore.Save(Config);
        }
        catch
        {
            // 退出时枚举失败不影响钩子卸载。
        }
    }

    public void Dispose()
    {
        _focusTimer.Stop();
        _focusTimer.Dispose();
        RememberLiveTitles();
        _hook.Dispose();
    }

    void QueueSwitch(int direction)
    {
        if (_invoker != null && _invoker.IsHandleCreated)
            _invoker.BeginInvoke(new Action<int>(SwitchNow), direction);
        else
            SwitchNow(direction);
    }

    public void ActivateEntry(string id)
    {
        var cycle = Config.Cycle;
        int index = cycle.FindIndex(entry => entry.Id == id);
        if (index < 0)
            return;

        // Re-resolve the full list so a stale handle or another window of the same app isn't used.
        var resolved = Resolve(cycle, GetLiveWindows());
        if (resolved[index] is WindowInfo window)
            ActivateTarget(window.Hwnd, [window.Hwnd]);
    }

    void SwitchNow(int direction)
    {
        var cycle = Config.Cycle.Select(entry => entry.Copy()).ToArray();
        if (!Config.Enabled || cycle.Count(entry => entry.Participates) < 2)
            return;

        var live = WindowEnumerator.GetAltTabWindows();
        var resolved = CycleEngine.Resolve(cycle, live, _hints);
        var ordered = CycleEngine.Participants(cycle, resolved);
        if (ordered.Count < 2)
            return;

        var foreground = NativeMethods.GetAncestor(NativeMethods.GetForegroundWindow(), NativeMethods.GA_ROOT);
        int source = resolved.FindIndex(window => window?.Hwnd == foreground);
        if (source >= 0 && !cycle[source].Participates)
            return;
        int index = CycleEngine.StepIndex(ordered, foreground, direction, Config.Loop);
        if (index < 0)
            return;

        ActivateTarget(ordered[index].Hwnd, ordered.Select(window => window.Hwnd).ToArray());
    }

    void ActivateTarget(IntPtr target, IReadOnlyList<IntPtr> handles)
    {
        if (WindowActivator.Activate(target, handles) && !NativeMethods.IsKeyDown(NativeMethods.VK_MENU))
        {
            _pendingFocus = IntPtr.Zero;
            _focusTimer.Stop();
            return;
        }

        _pendingFocus = target;
        _pendingFocusSince = Environment.TickCount64;
        _focusTimer.Start();
    }

    void CompletePendingFocus()
    {
        if (_pendingFocus == IntPtr.Zero || !NativeMethods.IsWindow(_pendingFocus))
        {
            _focusTimer.Stop();
            return;
        }

        if (NativeMethods.IsKeyDown(NativeMethods.VK_MENU))
        {
            if (Environment.TickCount64 - _pendingFocusSince > 8000)
            {
                _pendingFocus = IntPtr.Zero;
                _focusTimer.Stop();
            }

            return;
        }

        var hwnd = _pendingFocus;
        _pendingFocus = IntPtr.Zero;
        _focusTimer.Stop();
        WindowActivator.Activate(hwnd, [hwnd]);
    }

    bool OnWheel(int delta, Point cursor)
    {
        if (Config.GetScope() == WheelScope.Mini && _miniHit?.Invoke(cursor) != true)
            return false;

        WheelScrolled?.Invoke();

        if (!Config.Enabled)
            return false;

        var trigger = Config.GetTrigger();
        if (trigger == WheelTrigger.AltWheel && !NativeMethods.IsKeyDown(NativeMethods.VK_MENU))
            return false;

        var cycle = Config.Cycle;
        if (cycle.Count(entry => entry.Participates) < 2)
            return false;

        var foreground = NativeMethods.GetAncestor(NativeMethods.GetForegroundWindow(), NativeMethods.GA_ROOT);
        string? process = WindowEnumerator.GetProcessName(foreground);
        if (process == null || !cycle.Any(entry => entry.Participates &&
            entry.ProcessName.Equals(process, StringComparison.OrdinalIgnoreCase)))
            return false;

        // A process can own both checked and unchecked windows. Do not swallow the latter's wheel input.
        if (cycle.Any(entry => !entry.Participates && _hints.TryGetValue(entry.Id, out var hwnd)
            && hwnd == foreground.ToInt64() && entry.ProcessName.Equals(process, StringComparison.OrdinalIgnoreCase)))
            return false;

        if (_lastForeground != foreground)
        {
            _lastForeground = foreground;
            _wheelAccum = 0;
        }

        _wheelAccum += delta;
        if (Math.Abs(_wheelAccum) < 120)
            return true;

        int direction = _wheelAccum > 0 ? -1 : 1;
        _wheelAccum = 0;

        long now = Environment.TickCount64;
        if (now - _lastSwitchTick < 80)
            return true;

        _lastSwitchTick = now;
        QueueSwitch(direction);
        return true;
    }
}
