namespace ScrollSwitch;

enum WheelTrigger
{
    AltWheel,
    Wheel
}

enum WheelScope
{
    Anywhere,
    Mini
}

sealed class WindowInfo
{
    public IntPtr Hwnd { get; init; }
    public string Title { get; init; } = "";
    public string ClassName { get; init; } = "";
    public string ProcessName { get; init; } = "";
    public string ProcessPath { get; init; } = "";
    public int Pid { get; init; }
    public int Left { get; init; }
    public int Top { get; init; }
    public int Width { get; init; }
    public int Height { get; init; }
    public bool IsMinimized { get; init; }
}

sealed class CycleEntry
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public bool Participates { get; set; } = true;
    public string ProcessName { get; set; } = "";
    public string ProcessPath { get; set; } = "";
    public string ClassName { get; set; } = "";
    public string Title { get; set; } = "";
    public string? Alias
    {
        get;
        set => field = string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    }
    public int Left { get; set; }
    public int Top { get; set; }
    public int Width { get; set; }
    public int Height { get; set; }

    public CycleEntry Copy() => new()
    {
        Id = Id,
        Participates = Participates,
        ProcessName = ProcessName,
        ProcessPath = ProcessPath,
        ClassName = ClassName,
        Title = Title,
        Alias = Alias,
        Left = Left,
        Top = Top,
        Width = Width,
        Height = Height
    };

    public static CycleEntry From(WindowInfo window) => new()
    {
        ProcessName = window.ProcessName,
        ProcessPath = window.ProcessPath,
        ClassName = window.ClassName,
        Title = window.Title,
        Left = window.Left,
        Top = window.Top,
        Width = window.Width,
        Height = window.Height
    };

    public void Adopt(WindowInfo window)
    {
        Title = window.Title;
        ClassName = window.ClassName;
        ProcessName = window.ProcessName;
        ProcessPath = window.ProcessPath;
        Left = window.Left;
        Top = window.Top;
        Width = window.Width;
        Height = window.Height;
    }
}

sealed class AppConfig
{
    public bool Enabled { get; set; } = true;
    public bool EnableOnStartup { get; set; } = true;
    public bool Loop { get; set; } = true;
    public string Trigger { get; set; } = "Alt+Wheel";
    public string Scope { get; set; } = "Anywhere";
    public string Language { get; set; } = "auto";
    public Point? MiniLocation { get; set; }
    public bool ShowMini { get; set; } = true;
    public List<CycleEntry> Cycle { get; set; } = [];

    public WheelTrigger GetTrigger() =>
        string.Equals(Trigger, "Wheel", StringComparison.OrdinalIgnoreCase)
            ? WheelTrigger.Wheel
            : WheelTrigger.AltWheel;

    public static string FormatTrigger(WheelTrigger trigger) =>
        trigger == WheelTrigger.Wheel ? "Wheel" : "Alt+Wheel";

    public WheelScope GetScope() =>
        string.Equals(Scope, "Mini", StringComparison.OrdinalIgnoreCase)
            ? WheelScope.Mini
            : WheelScope.Anywhere;

    public static string FormatScope(WheelScope scope) =>
        scope == WheelScope.Mini ? "Mini" : "Anywhere";
}
