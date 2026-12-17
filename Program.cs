using System.Text;

namespace ScrollSwitch;

static class Program
{
    const string MutexName = @"Local\mouscroller.Tray.v1";
    const string ShowEventName = @"Local\mouscroller.ShowSettings.v1";

    [STAThread]
    static int Main(string[] args)
    {
        if (args.Any(arg => arg.Equals("--self-test", StringComparison.OrdinalIgnoreCase)))
        {
            AttachOutput();
            return SelfTest.Run();
        }

        if (args.Any(arg => arg.Equals("--list", StringComparison.OrdinalIgnoreCase)))
        {
            AttachOutput();
            return ListWindows();
        }

        using var mutex = new Mutex(true, MutexName, out bool created);
        using var showEvent = new EventWaitHandle(false, EventResetMode.AutoReset, ShowEventName);
        if (!created)
        {
            showEvent.Set();
            return 0;
        }

        Application.SetHighDpiMode(HighDpiMode.PerMonitorV2);
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        Application.Run(new TrayApplicationContext(mutex, showEvent));
        return 0;
    }

    static int ListWindows()
    {
        var windows = WindowEnumerator.GetAltTabWindows();
        foreach (var window in windows)
        {
            string state = window.IsMinimized ? "minimized" : "normal";
            Console.WriteLine($"{window.ProcessName}\t{state}\t{window.ClassName}\t{window.Title}");
        }

        Console.WriteLine($"count={windows.Count}");
        return 0;
    }

    static void AttachOutput()
    {
        NativeMethods.AttachConsole(NativeMethods.ATTACH_PARENT_PROCESS);
        Console.OutputEncoding = Encoding.UTF8;
        var writer = new StreamWriter(Console.OpenStandardOutput()) { AutoFlush = true };
        Console.SetOut(writer);
    }
}
