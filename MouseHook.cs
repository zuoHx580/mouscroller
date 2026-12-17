namespace ScrollSwitch;

sealed class MouseHook : IDisposable
{
    readonly Func<int, Point, bool> _onWheel;
    readonly NativeMethods.LowLevelMouseProc _callback;
    IntPtr _hook;

    public MouseHook(Func<int, Point, bool> onWheel)
    {
        _onWheel = onWheel;
        _callback = Callback;
    }

    public bool Install()
    {
        if (_hook != IntPtr.Zero)
            return true;

        _hook = NativeMethods.SetWindowsHookEx(NativeMethods.WH_MOUSE_LL, _callback, IntPtr.Zero, 0);
        return _hook != IntPtr.Zero;
    }

    public void Dispose()
    {
        if (_hook != IntPtr.Zero)
        {
            NativeMethods.UnhookWindowsHookEx(_hook);
            _hook = IntPtr.Zero;
        }

        GC.KeepAlive(_callback);
    }

    IntPtr Callback(int nCode, IntPtr wParam, IntPtr lParam)
    {
        if (nCode >= 0 && wParam == NativeMethods.WM_MOUSEWHEEL && lParam != IntPtr.Zero)
        {
            try
            {
                var data = System.Runtime.InteropServices.Marshal.PtrToStructure<NativeMethods.MSLLHOOKSTRUCT>(lParam);
                int delta = NativeMethods.WheelDelta(data.MouseData);
                var cursor = new Point(data.Point.X, data.Point.Y);
                if (delta != 0 && _onWheel(delta, cursor))
                    return (IntPtr)1;
            }
            catch
            {
                return NativeMethods.CallNextHookEx(_hook, nCode, wParam, lParam);
            }
        }

        return NativeMethods.CallNextHookEx(_hook, nCode, wParam, lParam);
    }
}
