namespace ScrollSwitch;

sealed class TrayApplicationContext : ApplicationContext
{
    readonly Mutex _mutex;
    readonly EventWaitHandle _showEvent;
    readonly AppController _controller;
    readonly NotifyIcon _tray;
    readonly TrayCommand _openItem;
    readonly TrayCommand _miniItem;
    readonly MiniForm _mini;
    readonly TrayCommand _enableItem;
    readonly TrayCommand _disableItem;
    readonly TrayCommand _exitItem;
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
        _mini = new MiniForm(_controller);
        _controller.BindMiniHitTest(_mini.HitTest);

        var menu = new TrayMenu();
        _openItem = menu.AddCommand(UiText.TrayOpen, (_, _) => ShowSettings());
        _miniItem = menu.AddCommand(UiText.TrayShowMini, (_, _) => _controller.SetMiniVisible(!_controller.Config.ShowMini));
        _enableItem = menu.AddCommand(UiText.TrayEnable, (_, _) => _controller.SetEnabled(true));
        _disableItem = menu.AddCommand(UiText.TrayPause, (_, _) => _controller.SetEnabled(false));
        _exitItem = menu.AddCommand(UiText.TrayExit, (_, _) => ExitThread());

        _tray = new NotifyIcon
        {
            Icon = AppIcon.Create(),
            Visible = true,
            ContextMenuStrip = menu
        };
        _tray.DoubleClick += (_, _) => ShowSettings();
        _controller.Changed += SyncMiniAndTray;
        UiText.Changed += UpdateTray;
        UpdateTray();

        if (!_controller.InstallHook())
            _tray.ShowBalloonTip(3000, "mouscroller", _controller.HookError ?? UiText.HookFailed, ToolTipIcon.Warning);

        _waitThread = new Thread(WaitForShow)
        {
            IsBackground = true,
            Name = "ScrollSwitch.Show"
        };
        _waitThread.Start();

        _invoker.BeginInvoke(() =>
        {
            SyncMiniAndTray();
            ShowSettings();
        });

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

    void SyncMiniAndTray()
    {
        _mini.Visible = _controller.Config.ShowMini;
        UpdateTray();
    }

    void UpdateTray()
    {
        bool enabled = _controller.Config.Enabled;
        int count = _controller.Config.Cycle.Count(entry => entry.Participates);
        _openItem.Text = UiText.TrayOpen;
        _miniItem.Text = _mini.Visible ? UiText.TrayHideMini : UiText.TrayShowMini;
        _enableItem.Text = UiText.TrayEnable;
        _disableItem.Text = UiText.TrayPause;
        _exitItem.Text = UiText.TrayExit;
        _enableItem.Mark = enabled ? TrayCommand.EnabledMark : null;
        _disableItem.Mark = enabled ? null : TrayCommand.DisabledMark;
        _tray.Text = UiText.TrayTip(enabled, count);
    }

    protected override void ExitThreadCore()
    {
        _stopping = true;
        Microsoft.Win32.SystemEvents.SessionEnding -= OnSessionEnding;
        _tray.Visible = false;
        _controller.Changed -= SyncMiniAndTray;
        UiText.Changed -= UpdateTray;
        _showEvent.Set();
        if (_waitThread.IsAlive)
            _waitThread.Join(1000);

        _mini.Dispose();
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
