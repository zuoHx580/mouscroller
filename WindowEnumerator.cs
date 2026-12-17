using System.Text;

namespace ScrollSwitch;

static class WindowEnumerator
{
    public static List<WindowInfo> GetAltTabWindows()
    {
        var list = new List<WindowInfo>();
        var processes = new Dictionary<int, (string Name, string Path)>();
        int self = Environment.ProcessId;
        NativeMethods.EnumWindowsProc callback = (hwnd, _) =>
        {
            try
            {
                if (TryCreate(hwnd, self, processes, out var info) && info != null)
                    list.Add(info);
            }
            catch
            {
                // 单个窗口查询失败时继续枚举其余窗口。
            }

            return true;
        };

        NativeMethods.EnumWindows(callback, IntPtr.Zero);
        GC.KeepAlive(callback);

        return list
            .OrderBy(w => w.ProcessName, StringComparer.CurrentCultureIgnoreCase)
            .ThenBy(w => w.Title, StringComparer.CurrentCultureIgnoreCase)
            .ToList();
    }

    public static string? GetForegroundProcessName()
    {
        var hwnd = NativeMethods.GetForegroundWindow();
        if (hwnd == IntPtr.Zero)
            return null;

        var process = QueryRealProcess(hwnd, new Dictionary<int, (string Name, string Path)>());
        return process.Name.Length == 0 ? null : process.Name;
    }

    static bool TryCreate(
        IntPtr hwnd,
        int selfPid,
        Dictionary<int, (string Name, string Path)> processes,
        out WindowInfo? info)
    {
        info = null;
        if (!IsAltTabWindow(hwnd))
            return false;

        var process = QueryRealProcess(hwnd, processes);
        if (process.Pid == selfPid || process.Name.Length == 0)
            return false;

        var placement = GetPlacement(hwnd);
        info = new WindowInfo
        {
            Hwnd = hwnd,
            Title = GetTitle(hwnd),
            ClassName = GetClassName(hwnd),
            ProcessName = process.Name,
            ProcessPath = process.Path,
            Pid = process.Pid,
            Left = placement.Left,
            Top = placement.Top,
            Width = Math.Max(0, placement.Right - placement.Left),
            Height = Math.Max(0, placement.Bottom - placement.Top),
            IsMinimized = NativeMethods.IsIconic(hwnd)
        };

        if (string.IsNullOrWhiteSpace(info.Title))
        {
            info = null;
            return false;
        }

        return true;
    }

    // 与资源管理器 Alt+Tab 使用同一套顶层窗口过滤：可见的根窗口、排除工具窗口、
    // 排除被 Cloak 的窗口（其他虚拟桌面），最小化窗口保留。
    public static bool IsAltTabWindow(IntPtr hwnd)
    {
        if (hwnd == IntPtr.Zero || hwnd == NativeMethods.GetShellWindow())
            return false;
        if (!NativeMethods.IsWindowVisible(hwnd))
            return false;
        if (IsCloaked(hwnd))
            return false;
        if (!IsOnCurrentVirtualDesktop(hwnd))
            return false;

        var root = NativeMethods.GetAncestor(hwnd, NativeMethods.GA_ROOTOWNER);
        var walk = IntPtr.Zero;
        var current = root;
        while (current != walk)
        {
            walk = current;
            current = NativeMethods.GetLastActivePopup(walk);
            if (NativeMethods.IsWindowVisible(current))
                break;
        }

        if (walk != hwnd)
            return false;

        var className = GetClassName(hwnd);
        if (className is "Progman" or "WorkerW" or "Shell_TrayWnd" or "Shell_SecondaryTrayWnd")
            return false;

        // 微信、浏览器等自绘标题栏的窗口，标题栏状态会显示为不可见，但它们仍出现在 Alt+Tab 中。
        long exStyle = NativeMethods.GetWindowLongPtr(hwnd, NativeMethods.GWL_EXSTYLE).ToInt64();
        if ((exStyle & NativeMethods.WS_EX_TOOLWINDOW) != 0)
            return false;

        return true;
    }

    static bool IsCloaked(IntPtr hwnd)
    {
        int cloaked = 0;
        int hr = NativeMethods.DwmGetWindowAttribute(hwnd, NativeMethods.DWMWA_CLOAKED, out cloaked, sizeof(int));
        return hr == 0 && cloaked != 0;
    }

    static IVirtualDesktopManager? _desktops;
    static bool _desktopsBroken;

    static bool IsOnCurrentVirtualDesktop(IntPtr hwnd)
    {
        if (_desktopsBroken)
            return true;

        try
        {
            _desktops ??= (IVirtualDesktopManager)new VirtualDesktopManager();
            _desktops.IsWindowOnCurrentVirtualDesktop(hwnd, out bool onCurrent);
            return onCurrent;
        }
        catch
        {
            _desktopsBroken = true;
            return true;
        }
    }

    static (int Pid, string Name, string Path) QueryRealProcess(
        IntPtr hwnd,
        Dictionary<int, (string Name, string Path)> cache)
    {
        var queryHwnd = hwnd;
        if (GetClassName(hwnd) == "ApplicationFrameWindow")
        {
            var core = FindChildByClass(hwnd, "Windows.UI.Core.CoreWindow");
            if (core != IntPtr.Zero)
                queryHwnd = core;
        }

        NativeMethods.GetWindowThreadProcessId(queryHwnd, out uint pid);
        if (pid == 0)
            return (0, "", "");

        if (cache.TryGetValue((int)pid, out var cached))
            return ((int)pid, cached.Name, cached.Path);

        string path = "";
        string name = "";
        var handle = NativeMethods.OpenProcess(NativeMethods.PROCESS_QUERY_LIMITED_INFORMATION, false, pid);
        if (handle != IntPtr.Zero)
        {
            try
            {
                var buffer = new StringBuilder(1024);
                int size = buffer.Capacity;
                if (NativeMethods.QueryFullProcessImageName(handle, 0, buffer, ref size))
                {
                    path = buffer.ToString();
                    name = Path.GetFileName(path);
                }
            }
            finally
            {
                NativeMethods.CloseHandle(handle);
            }
        }

        if (name.Length == 0)
        {
            try
            {
                using var process = System.Diagnostics.Process.GetProcessById((int)pid);
                name = process.ProcessName;
                if (!name.EndsWith(".exe", StringComparison.OrdinalIgnoreCase))
                    name += ".exe";
            }
            catch
            {
                name = "";
            }
        }

        cache[(int)pid] = (name, path);
        return ((int)pid, name, path);
    }

    static IntPtr FindChildByClass(IntPtr parent, string className)
    {
        IntPtr found = IntPtr.Zero;
        NativeMethods.EnumWindowsProc callback = (hwnd, _) =>
        {
            if (GetClassName(hwnd) == className)
            {
                found = hwnd;
                return false;
            }

            return true;
        };
        NativeMethods.EnumChildWindows(parent, callback, IntPtr.Zero);
        GC.KeepAlive(callback);
        return found;
    }

    public static string GetTitle(IntPtr hwnd)
    {
        // 游戏窗口经常不处理 WM_GETTEXT。GetWindowText 读的是系统保存的标题，不会卡在游戏线程上。
        var buffer = new StringBuilder(512);
        NativeMethods.GetWindowText(hwnd, buffer, buffer.Capacity);
        return buffer.ToString().Trim();
    }

    public static string GetClassName(IntPtr hwnd)
    {
        var buffer = new StringBuilder(256);
        int length = NativeMethods.GetClassName(hwnd, buffer, buffer.Capacity);
        return length > 0 ? buffer.ToString() : "";
    }

    static NativeMethods.RECT GetPlacement(IntPtr hwnd)
    {
        var placement = new NativeMethods.WINDOWPLACEMENT
        {
            length = System.Runtime.InteropServices.Marshal.SizeOf<NativeMethods.WINDOWPLACEMENT>()
        };
        if (NativeMethods.GetWindowPlacement(hwnd, ref placement))
            return placement.normalPosition;

        return default;
    }
}
