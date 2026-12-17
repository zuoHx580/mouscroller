using System.Runtime.InteropServices;

namespace ScrollSwitch;

[ComImport]
[Guid("a5cd92ff-29be-454c-8d04-d82879fb3f1b")]
[InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface IVirtualDesktopManager
{
    void IsWindowOnCurrentVirtualDesktop(
        IntPtr topLevelWindow,
        [MarshalAs(UnmanagedType.Bool)] out bool onCurrentDesktop);

    Guid GetWindowDesktopId(IntPtr topLevelWindow);

    void MoveWindowToDesktop(IntPtr topLevelWindow, ref Guid desktopId);
}

[ComImport]
[Guid("aa509086-5ca9-4c25-8f95-589d3c07b48a")]
class VirtualDesktopManager
{
}
