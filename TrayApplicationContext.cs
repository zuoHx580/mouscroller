namespace ScrollSwitch;

sealed class TrayApplicationContext : ApplicationContext
{
    readonly Mutex _mutex;
    readonly EventWaitHandle _showEvent;
    readonly AppController _controller;
    readonly NotifyIcon _tray;
    readonly TrayCommand _enableItem;
    readonly TrayCommand _disableItem;
    readonly Form _invoker;
    readonly Thread _waitThread;
    SettingsForm? _settings;
    volatile bool _stopping;

    public TrayApplicationContext(Mutex mutex, EventWaitHandle showEvent)
    {
        _mutex = mutex;
        _showEvent = showEvent;
        _controller = new AppController();
        _invoker = new Form();
        _ = _invoker.Handle;
        _controller.BindInvoker(_invoker);

        var menu = new TrayMenu();
        menu.AddCommand("打开", (_, _) => ShowSettings());
        _enableItem = menu.AddCommand("启用", (_, _) => _controller.SetEnabled(true));
        _disableItem = menu.AddCommand("关闭", (_, _) => _controller.SetEnabled(false));
        menu.AddCommand("退出", (_, _) => ExitThread());

        _tray = new NotifyIcon
        {
            Icon = AppIcon.Create(),
            Visible = true,
            ContextMenuStrip = menu
        };
        _tray.DoubleClick += (_, _) => ShowSettings();
        _controller.Changed += UpdateTray;
        UpdateTray();

        if (!_controller.InstallHook())
            _tray.ShowBalloonTip(3000, "mouscroller", _controller.HookError ?? "无法安装鼠标钩子。", ToolTipIcon.Warning);

        _waitThread = new Thread(WaitForShow)
        {
            IsBackground = true,
            Name = "ScrollSwitch.Show"
        };
        _waitThread.Start();

        _invoker.BeginInvoke(ShowSettings);

        Microsoft.Win32.SystemEvents.SessionEnding += OnSessionEnding;
    }

    void OnSessionEnding(object? sender, Microsoft.Win32.SessionEndingEventArgs e)
    {
        try
        {
            _controller.RememberLiveTitles();
        }
        catch
        {
            // 注销时尽量保存标题，失败也不阻塞关机。
        }
    }

    void WaitForShow()
    {
        try
        {
            while (_showEvent.WaitOne())
            {
                if (_stopping)
                    break;
                _invoker.BeginInvoke(ShowSettings);
            }
        }
        catch (ObjectDisposedException)
        {
        }
        catch (InvalidOperationException)
        {
        }
    }

    void ShowSettings()
    {
        if (_stopping)
            return;

        if (_settings == null || _settings.IsDisposed)
        {
            _settings = new SettingsForm(_controller);
            _settings.FormClosed += (_, _) => _settings = null;
            _settings.Show();
            _settings.Activate();
        }
        else
        {
            if (_settings.WindowState == FormWindowState.Minimized)
                _settings.WindowState = FormWindowState.Normal;
            _settings.Show();
            _settings.Activate();
        }
    }

    void UpdateTray()
    {
        bool enabled = _controller.Config.Enabled;
        int count = _controller.Config.Cycle.Count;
        _enableItem.Mark = enabled ? TrayCommand.EnabledMark : null;
        _disableItem.Mark = enabled ? null : TrayCommand.DisabledMark;
        _tray.Text = enabled ? $"mouscroller（{count} 个窗口）" : "mouscroller（已暂停）";
    }

    protected override void ExitThreadCore()
    {
        _stopping = true;
        Microsoft.Win32.SystemEvents.SessionEnding -= OnSessionEnding;
        _tray.Visible = false;
        _controller.Changed -= UpdateTray;
        _showEvent.Set();
        if (_waitThread.IsAlive)
            _waitThread.Join(1000);

        _settings?.Close();
        _controller.Dispose();
        var icon = _tray.Icon;
        _tray.Dispose();
        icon?.Dispose();
        _invoker.Dispose();
        try
        {
            _mutex.ReleaseMutex();
        }
        catch (ApplicationException)
        {
        }

        base.ExitThreadCore();
    }
}
