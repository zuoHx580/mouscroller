namespace ScrollSwitch;

static class WindowActivator
{
    public static void ReleaseTopmost(IEnumerable<IntPtr> windows)
    {
        foreach (var hwnd in windows)
            ReleaseTopmost(hwnd);
    }

    public static bool Activate(IntPtr hwnd, IReadOnlyList<IntPtr> others)
    {
        if (hwnd == IntPtr.Zero || !NativeMethods.IsWindow(hwnd))
            return false;

        foreach (var other in others)
        {
            if (other != hwnd)
                ReleaseTopmost(other);
        }

        ReleaseTopmost(hwnd);
        if (NativeMethods.IsIconic(hwnd))
            NativeMethods.ShowWindow(hwnd, NativeMethods.SW_RESTORE);

        if (BecomeForeground(hwnd))
            return true;

        // 前台锁会拒绝激活。松开的 Alt 点按不会带上 Tab，所以不会切到别的程序。
        if (NativeMethods.IsKeyDown(NativeMethods.VK_MENU))
            return false;

        NativeMethods.keybd_event(NativeMethods.VK_MENU, 0x38, NativeMethods.KEYEVENTF_EXTENDEDKEY, UIntPtr.Zero);
        NativeMethods.keybd_event(
            NativeMethods.VK_MENU,
            0x38,
            NativeMethods.KEYEVENTF_EXTENDEDKEY | NativeMethods.KEYEVENTF_KEYUP,
            UIntPtr.Zero);
        return BecomeForeground(hwnd);
    }

    static void ReleaseTopmost(IntPtr hwnd)
    {
        if (hwnd == IntPtr.Zero || !NativeMethods.IsWindow(hwnd))
            return;

        NativeMethods.SetWindowPos(
            hwnd,
            NativeMethods.HWND_NOTOPMOST,
            0,
            0,
            0,
            0,
            NativeMethods.SWP_NOMOVE | NativeMethods.SWP_NOSIZE | NativeMethods.SWP_NOACTIVATE);
    }

    static bool BecomeForeground(IntPtr hwnd)
    {
        NativeMethods.ShowWindow(hwnd, NativeMethods.SW_SHOW);
        NativeMethods.SetWindowPos(
            hwnd,
            NativeMethods.HWND_TOP,
            0,
            0,
            0,
            0,
            NativeMethods.SWP_NOMOVE | NativeMethods.SWP_NOSIZE | NativeMethods.SWP_SHOWWINDOW);
        NativeMethods.BringWindowToTop(hwnd);
        NativeMethods.SetForegroundWindow(hwnd);
        return IsForeground(hwnd);
    }

    public static bool IsForeground(IntPtr hwnd)
    {
        var foreground = NativeMethods.GetForegroundWindow();
        if (foreground == hwnd)
            return true;

        return foreground != IntPtr.Zero
            && NativeMethods.GetAncestor(foreground, NativeMethods.GA_ROOT) == hwnd;
    }
}
