# mouscroller

[简体中文](#简体中文) · [English](#english) · [更新日志 / Changelog](CHANGELOG.md)

## 简体中文

mouscroller 是一款 Windows 窗口切换工具。选好常用窗口并排好顺序，就能用鼠标滚轮在它们之间切换。例如，把编辑器、浏览器和终端排成一组，向下滚动切到下一个窗口，向上滚动返回上一个。

### 运行环境

- **系统**：Windows 10 版本 1809（内部版本 17763）及以上，或 Windows 11，使用 x64 安装包。
- **安装**：运行 `mouscroller-1.1.1.exe`。安装包已包含 .NET 10 运行时，无需另行安装 .NET，也无需管理员权限。
- **界面语言**：简体中文、英语，可跟随系统设置。

### 快速上手

1. 在左侧「当前窗口」中勾选至少两个已打开的窗口。可按窗口标题或进程名搜索。
2. 在右侧「切换顺序」中用「上移」「下移」调整顺序。取消右侧勾选可暂时跳过该窗口，保留顺序和别名。
3. 切到任一参与切换的窗口，按住 **Alt** 并滚动鼠标滚轮。也可以把「触发方式」改为「滚轮」，无需按键即可切换。
4. 「生效区域」默认是「指针在任意地方」。若希望窗口内容仍能正常滚动，改为「指针在小窗」：只有指针停在迷你窗上时，滚轮才会切换。

### 主要功能

- **自定义切换顺序**：同一程序的多个窗口可独立选择。到达列表两端时，可选择循环切换或停在当前位置。
- **窗口别名**：双击右侧窗口名称或选中后按 **F2** 即可重命名。别名只在 mouscroller 中显示，不修改原窗口标题。
- **生效区域**：可选择指针在任意地方，或只在迷你窗上响应滚轮。选「指针在小窗」时，如果迷你窗是隐藏的，会自动显示。
- **置顶迷你窗**：高亮当前窗口，单击图标或名称即可切换并恢复最小化窗口。即使暂停滚轮切换或取消勾选，仍可手动切换。设置页和迷你窗上的开关为拟物样式。
- **托盘与设置**：关闭主窗口后，程序继续在系统托盘运行。可从托盘重新打开设置、暂停切换、显示或隐藏迷你窗。设置和迷你窗位置自动保存。

## English

mouscroller is a Windows utility for switching between selected windows with the mouse wheel. For example, put your editor, browser, and terminal in a fixed order. Scroll down to move to the next window or up to return to the previous one.

### System requirements

- **OS:** Windows 10 version 1809 (build 17763) or later, or Windows 11, with support for x64 applications.
- **Installation:** Run `mouscroller-1.1.1.exe`. The installer includes the .NET 10 runtime and does not require administrator privileges.
- **Interface languages:** Simplified Chinese and English. You can also follow the system language.

### Quick start

1. In **Windows** on the left, select at least two open windows. Search by window title or process name to find them.
2. In **Order** on the right, use **Up** and **Down** to arrange the windows. Uncheck a window here to skip it without losing its position or alias.
3. Focus a checked window, hold **Alt**, and scroll. To switch without a modifier key, set **Trigger** to **Scroll**.
4. **Area** defaults to **Pointer anywhere**. Choose **Pointer on mini window** when you still want to scroll inside an app. The wheel then switches windows only while the pointer is over the mini window.

### Features

- **Custom order:** Select multiple windows from the same app independently. Choose whether to wrap around or stop at either end of the list.
- **Window aliases:** Double-click a window name in **Order** or select it and press **F2**. The alias appears only in mouscroller and leaves the original window title unchanged.
- **Active area:** Choose whether the pointer works anywhere, or only on the mini window. Choosing **Pointer on mini window** shows the mini window if it is hidden.
- **Always-on-top mini window:** See which window is active. Click an icon or name to bring a window to the front, restoring it if minimized. This also works for unchecked windows and when wheel switching is paused. The switches on the settings page and the mini window have a raised, physical look.
- **System tray and settings:** Closing the main window leaves mouscroller running in the tray. Use the tray menu to reopen settings, pause switching, or show or hide the mini window. Settings and the mini window position are saved automatically.
