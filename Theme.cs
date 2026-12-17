using System.ComponentModel;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using AntdUI.Svg;

namespace ScrollSwitch;

static class Palette
{
    public static readonly Color Page = Color.FromArgb(0xF2, 0xF0, 0xEC);
    public static readonly Color Card = Color.FromArgb(0xFA, 0xF9, 0xF6);
    public static readonly Color Primary = Color.FromArgb(0x78, 0x90, 0x9C);
    public static readonly Color Mint = Color.FromArgb(0x6C, 0xD8, 0xB2);
    public static readonly Color NavSelected = Color.FromArgb(0xE3, 0xE8, 0xEB);
    public static readonly Color NavHover = Color.FromArgb(0xE8, 0xE4, 0xDE);
    public static readonly Color Ink = Color.FromArgb(0x3E, 0x3A, 0x36);
    public static readonly Color Muted = Color.FromArgb(0x8A, 0x84, 0x7C);
    public static readonly Color NavText = Color.FromArgb(0x4E, 0x5C, 0x64);
    public static readonly Color Line = Color.FromArgb(0xE6, 0xE1, 0xDA);
    public static readonly Color Accent = Color.FromArgb(0x8D, 0x84, 0x94);
    public static readonly Color Header = Color.FromArgb(0xF6, 0xF4, 0xF0);
    public static readonly Color RowSelected = Color.FromArgb(0xE4, 0xEA, 0xED);
    public static readonly Color ToggleOnHover = Color.FromArgb(0x55, 0xC9, 0xA1);
    public static readonly Color ToggleOff = Color.FromArgb(0xA8, 0x9F, 0x96);
    public static readonly Color ToggleOffHover = Color.FromArgb(0x97, 0x8E, 0x85);
    public static readonly Color ToggleThumb = Color.FromArgb(0xF6, 0xF3, 0xEE);
    public const string CheckTable = "MintCheck";

    public static void Apply()
    {
        AntdUI.Style.SetPrimary(Primary);
        AntdUI.Style.Set(AntdUI.Colour.Primary, Mint, nameof(AntdUI.Checkbox));
        AntdUI.Style.Set(AntdUI.Colour.Primary, Mint, nameof(AntdUI.Radio));
        // 表格名为空时，勾选色会先命中全局主色。给列表单独命名后才会用到这里的薄荷绿。
        AntdUI.Style.Set(AntdUI.Colour.Primary, Mint, CheckTable);
    }

    public static GraphicsPath Round(Rectangle rect, int radius)
    {
        var path = new GraphicsPath();
        int d = Math.Max(1, radius * 2);
        if (rect.Width < 2 || rect.Height < 2)
        {
            path.AddRectangle(rect);
            return path;
        }

        d = Math.Min(d, Math.Min(rect.Width, rect.Height));
        path.AddArc(rect.X, rect.Y, d, d, 180, 90);
        path.AddArc(rect.Right - d, rect.Y, d, d, 270, 90);
        path.AddArc(rect.Right - d, rect.Bottom - d, d, d, 0, 90);
        path.AddArc(rect.X, rect.Bottom - d, d, d, 90, 90);
        path.CloseFigure();
        return path;
    }

    public static void FillRound(Graphics graphics, Brush brush, Rectangle rect, int radius)
    {
        using var path = Round(rect, radius);
        graphics.FillPath(brush, path);
    }
}

enum NavGlyph
{
    Settings,
    About
}

sealed class NavButton : Control
{
    readonly NavGlyph _glyph;
    bool _selected;
    bool _hover;

    public NavButton(string text, NavGlyph glyph)
    {
        _glyph = glyph;
        Text = text;
        Height = 58;
        Margin = Padding.Empty;
        Padding = new Padding(16, 0, 16, 0);
        Cursor = Cursors.Hand;
        Font = new Font("Microsoft YaHei UI", 9.5F);
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
    }

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public bool Selected
    {
        get => _selected;
        set
        {
            _selected = value;
            Invalidate();
        }
    }

    protected override void OnMouseEnter(EventArgs e)
    {
        _hover = true;
        Invalidate();
        base.OnMouseEnter(e);
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        _hover = false;
        Invalidate();
        base.OnMouseLeave(e);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.Clear(Palette.Page);
        if (_selected || _hover)
            PaintChrome(g);

        DrawGlyph(g);
        int box = Px(20);
        int textX = Px(16) + box + Px(8);
        TextRenderer.DrawText(
            g,
            Text,
            Font,
            new Rectangle(textX, 0, Math.Max(0, Width - textX - Padding.Right), Height),
            _selected ? Palette.NavText : Palette.Muted,
            TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.EndEllipsis);
    }

    void PaintChrome(Graphics destination)
    {
        const int scale = 4;
        int w = Math.Max(1, Width);
        int h = Math.Max(1, Height);
        using var bmp = new Bitmap(w * scale, h * scale, System.Drawing.Imaging.PixelFormat.Format32bppArgb);
        using var canvas = Graphics.FromImage(bmp);
        canvas.SmoothingMode = SmoothingMode.AntiAlias;
        canvas.PixelOffsetMode = PixelOffsetMode.Half;
        canvas.CompositingQuality = CompositingQuality.HighQuality;
        canvas.Clear(Palette.Page);

        var rect = new Rectangle(scale / 2, scale / 2, w * scale - scale, h * scale - scale);
        using var path = Palette.Round(rect, 18 * scale);
        using (var wash = new SolidBrush(_selected ? Palette.NavSelected : Palette.NavHover))
            canvas.FillPath(wash, path);

        if (_selected)
        {
            using var edge = LeftEdge(rect, 18 * scale, 5 * scale);
            using var barBrush = new SolidBrush(Palette.Primary);
            canvas.FillPath(barBrush, edge);
        }

        destination.InterpolationMode = InterpolationMode.HighQualityBilinear;
        destination.PixelOffsetMode = PixelOffsetMode.Half;
        destination.CompositingQuality = CompositingQuality.HighQuality;
        destination.DrawImage(bmp, new Rectangle(0, 0, w, h));
    }

    static GraphicsPath LeftEdge(Rectangle rect, int radius, int width)
    {
        var path = new GraphicsPath();
        int d = Math.Min(Math.Max(1, radius * 2), Math.Min(rect.Width, rect.Height));
        int r = d / 2;
        int cut = Math.Clamp(width, 1, Math.Max(1, rect.Width));
        float cutX = rect.X + cut;
        if (cut >= r)
        {
            path.AddArc(rect.X, rect.Y, d, d, 180, 90);
            path.AddLine(rect.X + r, rect.Y, cutX, rect.Y);
            path.AddLine(cutX, rect.Y, cutX, rect.Bottom);
            path.AddLine(cutX, rect.Bottom, rect.X + r, rect.Bottom);
            path.AddArc(rect.X, rect.Bottom - d, d, d, 90, 90);
            path.CloseFigure();
            return path;
        }

        float cx = rect.X + r;
        float cyTop = rect.Y + r;
        float cyBottom = rect.Bottom - r;
        float dx = cut - r;
        float dy = (float)Math.Sqrt(Math.Max(0D, r * (double)r - dx * (double)dx));
        float yTop = cyTop - dy;
        float yBottom = cyBottom + dy;
        float angTop = GdiAngle(yTop - cyTop, cutX - cx);
        float angBottom = GdiAngle(yBottom - cyBottom, cutX - cx);
        path.AddLine(cutX, yTop, cutX, yBottom);
        path.AddArc(rect.X, rect.Bottom - d, d, d, angBottom, 180F - angBottom);
        path.AddLine(cx - r, cyBottom, cx - r, cyTop);
        path.AddArc(rect.X, rect.Y, d, d, 180F, angTop - 180F);
        path.CloseFigure();
        return path;
    }

    static float GdiAngle(float dy, float dx)
    {
        float degrees = (float)(Math.Atan2(dy, dx) * 180D / Math.PI);
        return degrees < 0F ? degrees + 360F : degrees;
    }

    static readonly Bitmap SettingsIcon = LoadIcon("ScrollSwitch.nav.settings.png");
    static readonly Bitmap AboutIcon = LoadIcon("ScrollSwitch.nav.about.png");

    static Bitmap LoadIcon(string name)
    {
        using var stream = typeof(NavButton).Assembly.GetManifestResourceStream(name)
            ?? throw new InvalidOperationException("缺少导航图标。");
        using var source = new Bitmap(stream);
        return new Bitmap(source);
    }

    void DrawGlyph(Graphics g)
    {
        var image = _glyph == NavGlyph.Settings ? SettingsIcon : AboutIcon;
        int box = Px(20);
        float scale = Math.Min(box / (float)image.Width, box / (float)image.Height);
        int w = Math.Max(1, (int)(image.Width * scale));
        int h = Math.Max(1, (int)(image.Height * scale));
        g.InterpolationMode = InterpolationMode.HighQualityBicubic;
        g.PixelOffsetMode = PixelOffsetMode.HighQuality;
        g.DrawImage(image, new Rectangle(Px(16) + (box - w) / 2, (Height - h) / 2, w, h));
    }

    int Px(int value) => UiScale.Px(value, DeviceDpi);
}

sealed class MorandiToggle : Control
{
    readonly bool _mini;
    readonly Size _designSize;
    bool _checked = true;
    bool _hover;
    float _position = 1F;
    float _animFrom = 1F;
    long _animStart;
    readonly System.Windows.Forms.Timer _timer;

    public MorandiToggle(bool mini = false)
    {
        _mini = mini;
        _designSize = new Size(48, 26);
        Size = _designSize;
        Cursor = Cursors.Hand;
        TabStop = !mini;
        SetStyle(ControlStyles.Selectable, !mini);
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.SupportsTransparentBackColor, true);
        BackColor = Color.Transparent;
        _timer = new System.Windows.Forms.Timer { Interval = 16 };
        _timer.Tick += (_, _) => Step();
        UpdateRegion();
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        ApplyDesignSize();
    }

    protected override void OnDpiChangedAfterParent(EventArgs e)
    {
        base.OnDpiChangedAfterParent(e);
        ApplyDesignSize();
    }

    void ApplyDesignSize()
    {
        var size = new Size(UiScale.Px(_designSize.Width, DeviceDpi), UiScale.Px(_designSize.Height, DeviceDpi));
        if (Size != size)
            Size = size;
        UpdateRegion();
    }

    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        UpdateRegion();
    }

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public bool Checked
    {
        get => _checked;
        set
        {
            if (_checked == value)
                return;

            _checked = value;
            if (!IsHandleCreated || !Visible)
            {
                _position = value ? 1F : 0F;
            }
            else
            {
                _animFrom = _position;
                _animStart = Environment.TickCount64;
                _timer.Start();
            }

            Invalidate();
            CheckedChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    public event EventHandler? CheckedChanged;

    protected override void OnClick(EventArgs e)
    {
        if (Enabled)
            Checked = !_checked;
        base.OnClick(e);
    }

    protected override bool IsInputKey(Keys keyData) =>
        keyData is Keys.Space or Keys.Enter || base.IsInputKey(keyData);

    protected override void OnKeyDown(KeyEventArgs e)
    {
        if (e.KeyCode is Keys.Space or Keys.Enter)
        {
            Checked = !Checked;
            e.Handled = true;
            return;
        }

        base.OnKeyDown(e);
    }

    protected override void OnMouseEnter(EventArgs e)
    {
        _hover = true;
        Invalidate();
        base.OnMouseEnter(e);
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        _hover = false;
        Invalidate();
        base.OnMouseLeave(e);
    }

    protected override void OnPaintBackground(PaintEventArgs e)
    {
        var art = FindArt();
        if (art != null && IsHandleCreated && art.IsHandleCreated && art.Width > 1 && art.Height > 1)
        {
            var origin = art.PointToClient(PointToScreen(Point.Empty));
            var backdrop = art.Backdrop();
            var src = new Rectangle(origin, Size);
            var visible = Rectangle.Intersect(src, new Rectangle(Point.Empty, backdrop.Size));
            if (visible.Width > 0 && visible.Height > 0)
            {
                var dest = new Rectangle(visible.X - src.X, visible.Y - src.Y, visible.Width, visible.Height);
                e.Graphics.DrawImage(backdrop, dest, visible, GraphicsUnit.Pixel);
                return;
            }
        }

        var color = Parent?.BackColor ?? Palette.Card;
        if (color.A == 0)
            color = Palette.Card;
        e.Graphics.Clear(color);
    }

    ArtPanel? FindArt()
    {
        for (Control? node = Parent; node != null; node = node.Parent)
        {
            if (node is ArtPanel art)
                return art;
        }

        return null;
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.PixelOffsetMode = PixelOffsetMode.HighQuality;
        g.CompositingQuality = CompositingQuality.HighQuality;

        var track = TrackBounds();
        if (track.Width < 2F || track.Height < 2F)
            return;

        Color off = _hover ? Color.FromArgb(0xD2, 0xCB, 0xC2) : Color.FromArgb(0xE7, 0xE2, 0xDA);
        Color on = _hover && !_mini ? Palette.ToggleOnHover : Palette.Mint;
        var trackColor = Lerp(off, on, _position);
        using var path = Capsule(track);
        using (var fill = new LinearGradientBrush(track, Shade(trackColor, 0.78F), Shade(trackColor, 1.05F), LinearGradientMode.Vertical))
            g.FillPath(fill, path);

        var state = g.Save();
        g.SetClip(path);
        var recess = new RectangleF(track.X, track.Y, track.Width, track.Height * 0.55F);
        using (var inner = new LinearGradientBrush(recess, Color.FromArgb(70, 30, 24, 16), Color.FromArgb(0, 30, 24, 16), LinearGradientMode.Vertical))
            g.FillRectangle(inner, recess);
        g.Restore(state);

        float inset = Math.Max(2F, track.Height * 0.12F);
        float diameter = track.Height - inset * 2F;
        float travel = Math.Max(0F, track.Width - diameter - inset * 2F);
        var knob = new RectangleF(track.X + inset + travel * _position, track.Y + inset, diameter, diameter);

        state = g.Save();
        g.SetClip(path);
        using (var soft = new SolidBrush(Color.FromArgb(110, 36, 28, 18)))
            g.FillEllipse(soft, knob.X + 0.4F, knob.Y + 1.8F, knob.Width, knob.Height);
        g.Restore(state);
        PaintKnob(g, knob);
    }

    static void PaintKnob(Graphics g, RectangleF knob)
    {
        using (var body = new LinearGradientBrush(knob, Color.FromArgb(0xFF, 0xFF, 0xFF), Color.FromArgb(0xE6, 0xDF, 0xD6), LinearGradientMode.Vertical))
            g.FillEllipse(body, knob);

        var gloss = new RectangleF(knob.X + knob.Width * 0.16F, knob.Y + knob.Height * 0.06F, knob.Width * 0.68F, knob.Height * 0.42F);
        if (gloss.Width > 1F && gloss.Height > 1F)
        {
            using var shine = new LinearGradientBrush(gloss, Color.FromArgb(210, 255, 255, 255), Color.FromArgb(0, 255, 255, 255), LinearGradientMode.Vertical);
            g.FillEllipse(shine, gloss);
        }

        using var rim = new Pen(Color.FromArgb(90, 90, 74, 58), 1F);
        g.DrawEllipse(rim, knob.X + 0.5F, knob.Y + 0.5F, Math.Max(1F, knob.Width - 1F), Math.Max(1F, knob.Height - 1F));
    }

    RectangleF TrackBounds()
    {
        float unit = Math.Max(1F, DeviceDpi / 96F);
        float trackW = Math.Min(44F * unit, Math.Max(8F, Width - 2F));
        float trackH = Math.Min(22F * unit, Math.Max(8F, Height - 2F));
        var bounds = new RectangleF((Width - trackW) / 2F, (Height - trackH) / 2F, trackW, trackH);
        return RectangleF.Inflate(bounds, -1F, -1F);
    }

    void UpdateRegion()
    {
        if (Width < 2 || Height < 2)
            return;

        var track = TrackBounds();
        track.Inflate(2F, 2F);
        using var path = Capsule(track);
        Region = new Region(path);
    }

    static GraphicsPath Capsule(RectangleF rect)
    {
        var path = new GraphicsPath();
        float d = Math.Max(1F, rect.Height);
        path.AddArc(rect.X, rect.Y, d, d, 90, 180);
        path.AddArc(rect.Right - d, rect.Y, d, d, 270, 180);
        path.CloseFigure();
        return path;
    }

    void Step()
    {
        const float duration = 280F;
        float target = _checked ? 1F : 0F;
        float t = Math.Clamp((Environment.TickCount64 - _animStart) / duration, 0F, 1F);
        float eased = 1F - MathF.Pow(1F - t, 3F);
        _position = _animFrom + (target - _animFrom) * eased;
        if (t >= 1F)
        {
            _position = target;
            _timer.Stop();
        }

        Invalidate();
    }

    static Color Lerp(Color from, Color to, float amount)
    {
        amount = Math.Clamp(amount, 0F, 1F);
        return Color.FromArgb(
            (int)(from.R + (to.R - from.R) * amount),
            (int)(from.G + (to.G - from.G) * amount),
            (int)(from.B + (to.B - from.B) * amount));
    }

    static Color Shade(Color color, float amount)
    {
        int Channel(int value) => (int)Math.Clamp(value * amount, 0F, 255F);
        return Color.FromArgb(color.A, Channel(color.R), Channel(color.G), Channel(color.B));
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
            _timer.Dispose();
        base.Dispose(disposing);
    }
}

sealed class BrandMark : Control
{
    public BrandMark()
    {
        Size = new Size(72, 72);
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        ApplyDesignSize();
    }

    protected override void OnDpiChangedAfterParent(EventArgs e)
    {
        base.OnDpiChangedAfterParent(e);
        ApplyDesignSize();
    }

    void ApplyDesignSize()
    {
        int side = UiScale.Px(72, DeviceDpi);
        var size = new Size(side, side);
        if (Size != size)
            Size = size;
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.Clear(Palette.Page);
        g.InterpolationMode = InterpolationMode.HighQualityBicubic;
        g.PixelOffsetMode = PixelOffsetMode.HighQuality;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        int size = Math.Min(Width, Height);
        g.DrawImage(AppIcon.Image, new Rectangle((Width - size) / 2, (Height - size) / 2, size, size));
    }
}

sealed class BadgeIcon : Control
{
    public static readonly Bitmap Windows = Load("ScrollSwitch.icon.windows.png");
    public static readonly Bitmap Switch = Load("ScrollSwitch.icon.switch.png");
    readonly Bitmap _image;

    public BadgeIcon(Bitmap image)
    {
        _image = image;
        Size = new Size(36, 36);
        Margin = Padding.Empty;
        BackColor = Palette.Card;
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
    }

    static Bitmap Load(string name)
    {
        using var stream = typeof(BadgeIcon).Assembly.GetManifestResourceStream(name)
            ?? throw new InvalidOperationException("缺少分区图标。");
        using var source = new Bitmap(stream);
        return new Bitmap(source);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.Clear(Parent?.BackColor ?? Palette.Card);
        g.InterpolationMode = InterpolationMode.HighQualityBicubic;
        g.PixelOffsetMode = PixelOffsetMode.HighQuality;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        int size = Math.Min(Math.Min(Width, Height), UiScale.Px(25, DeviceDpi));
        int y = Math.Max(0, (Height - size) / 2);
        g.DrawImage(_image, new Rectangle(0, y, size, size));
    }
}

sealed class ArtPanel : Panel
{
    Bitmap? _backdrop;
    Rectangle _mouseBounds;
    readonly System.Windows.Forms.Timer _wheelTimer = new() { Interval = 16 };
    long _lastScroll;
    float _glow;

    public ArtPanel()
    {
        Dock = DockStyle.Fill;
        BackColor = Palette.Page;
        DoubleBuffered = true;
        SetStyle(ControlStyles.ResizeRedraw, true);
        _wheelTimer.Tick += (_, _) => StepGlow();
    }

    public void PulseWheel()
    {
        if (!IsHandleCreated || !Visible || FindForm()?.WindowState == FormWindowState.Minimized)
            return;

        _lastScroll = Environment.TickCount64;
        _wheelTimer.Start();
    }

    void StepGlow()
    {
        const int holdMs = 110;
        const float fadeMs = 360F;
        float t = Math.Clamp((Environment.TickCount64 - _lastScroll - holdMs) / fadeMs, 0F, 1F);
        float glow = Visible ? 1F - t * t * (3F - 2F * t) : 0F;
        if (glow <= 0F)
            _wheelTimer.Stop();
        if (_glow == glow)
            return;

        _glow = glow;
        Invalidate(_mouseBounds, true);
    }

    internal Bitmap Backdrop()
    {
        if (_backdrop == null)
        {
            _backdrop = new Bitmap(Width, Height);
            using var canvas = Graphics.FromImage(_backdrop);
            PaintBackdrop(canvas);
        }
        return _backdrop;
    }

    protected override void OnResize(EventArgs e)
    {
        _backdrop?.Dispose();
        _backdrop = null;
        base.OnResize(e);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _wheelTimer.Dispose();
            _backdrop?.Dispose();
            _backdrop = null;
        }

        base.Dispose(disposing);
    }

    protected override void OnPaintBackground(PaintEventArgs e)
    {
        if (Width < 1 || Height < 1)
            return;
        e.Graphics.DrawImageUnscaled(Backdrop(), Point.Empty);
        if (_glow > 0F && e.ClipRectangle.IntersectsWith(_mouseBounds))
            MouseArt.PaintGlow(e.Graphics, _mouseBounds, _glow);
    }

    void PaintBackdrop(Graphics g)
    {
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.InterpolationMode = InterpolationMode.HighQualityBicubic;
        g.PixelOffsetMode = PixelOffsetMode.HighQuality;
        g.Clear(Palette.Page);
        int radius = Math.Max(1, (int)Math.Round(16F * DeviceDpi / 96F));
        var rect = ClientRectangle;
        if (rect.Width > 1)
            rect.Width -= 1;
        if (rect.Height > 1)
            rect.Height -= 1;
        using var path = Palette.Round(rect, radius);
        using var brush = new SolidBrush(Palette.Card);
        g.FillPath(brush, path);
        var state = g.Save();
        g.SetClip(path);
        _mouseBounds = MouseArt.Paint(g, ClientRectangle);
        g.Restore(state);
    }
}

sealed class ClearLayout : TableLayoutPanel
{
    public ClearLayout()
    {
        SetStyle(ControlStyles.SupportsTransparentBackColor | ControlStyles.OptimizedDoubleBuffer, true);
        BackColor = Color.Transparent;
    }
}

sealed class PageRoot : TableLayoutPanel
{
    public PageRoot()
    {
        SetStyle(ControlStyles.ResizeRedraw | ControlStyles.OptimizedDoubleBuffer, true);
        BackColor = Palette.Page;
    }

    protected override void OnPaintBackground(PaintEventArgs e)
    {
        e.Graphics.Clear(Palette.Page);
        CornerArt.Paint(e.Graphics, this);
    }
}

sealed class SidebarPanel : Panel
{
    public SidebarPanel()
    {
        Dock = DockStyle.Fill;
        BackColor = Palette.Page;
        DoubleBuffered = true;
        SetStyle(ControlStyles.ResizeRedraw, true);
    }

    protected override void OnPaintBackground(PaintEventArgs e)
    {
        e.Graphics.Clear(Palette.Page);
        CornerArt.Paint(e.Graphics, this);
    }
}

static class CornerArt
{
    static readonly Bitmap Image = Load();

    static Bitmap Load()
    {
        using var stream = typeof(CornerArt).Assembly.GetManifestResourceStream("ScrollSwitch.background.bottom-left.png")
            ?? throw new InvalidOperationException("缺少左下角背景。");
        using var source = new Bitmap(stream);
        return new Bitmap(source);
    }

    public static void Paint(Graphics graphics, Control surface)
    {
        var form = surface.FindForm();
        if (form == null || form.ClientSize.Width < 2 || form.ClientSize.Height < 2)
            return;

        var origin = form.PointToClient(surface.PointToScreen(Point.Empty));
        float factor = Math.Max(1F, form.DeviceDpi / 96F);
        int width = Math.Max(1, (int)Math.Round(Image.Width * factor));
        int height = Math.Max(1, (int)Math.Round(Image.Height * factor));
        var dest = new Rectangle(-origin.X, form.ClientSize.Height - height - origin.Y, width, height);
        var interpolation = graphics.InterpolationMode;
        var offset = graphics.PixelOffsetMode;
        graphics.InterpolationMode = InterpolationMode.NearestNeighbor;
        graphics.PixelOffsetMode = PixelOffsetMode.Half;
        graphics.DrawImage(Image, dest);
        graphics.InterpolationMode = interpolation;
        graphics.PixelOffsetMode = offset;
    }
}

static class MouseArt
{
    static readonly Bitmap Image;
    static readonly Bitmap Glow;

    static MouseArt()
    {
        using var stream = typeof(MouseArt).Assembly.GetManifestResourceStream("ScrollSwitch.mouse.svg")
            ?? throw new InvalidOperationException("缺少鼠标插图。");
        var svg = SvgDocument.Open<SvgDocument>(stream)
            ?? throw new InvalidDataException("Invalid mouse SVG.");
        int width = (int)svg.ViewBox.Width * 3;
        int height = (int)svg.ViewBox.Height * 3;
        Bitmap RenderLayer() => svg.Draw(width, height)
            ?? throw new InvalidDataException("Cannot render mouse SVG.");
        Image = RenderLayer();
        svg.GetElementById("mouse").Opacity = 0;
        svg.GetElementById("wheel-glow").Opacity = 1;
        Glow = RenderLayer();
    }

    public static Rectangle Paint(Graphics graphics, Rectangle bounds)
    {
        if (bounds.Width < 40 || bounds.Height < 40)
            return Rectangle.Empty;

        int unit = Math.Max(1, (int)Math.Round(graphics.DpiX / 96F));
        int mouseSpan = (int)(bounds.Height * 1.35F);
        float scale = Math.Min(mouseSpan * 0.62F / Image.Width, (bounds.Height - 20F * unit) / Image.Height);
        int w = Math.Max(1, (int)(Image.Width * scale));
        int h = Math.Max(1, (int)(Image.Height * scale));
        var dest = new Rectangle(bounds.Right - w - 22 * unit, bounds.Y + Math.Max(0, (bounds.Height - h) / 2), w, h);

        int diameter = mouseSpan * 3;
        var arc = new Rectangle(dest.Right - diameter / 2, dest.Bottom - diameter / 2, diameter, diameter);
        using var wash = new SolidBrush(Color.FromArgb(0xEF, 0xEB, 0xE4));
        graphics.FillEllipse(wash, arc);

        int mouseW = Math.Max(1, (int)(w * 1.2F));
        int mouseH = Math.Max(1, (int)(h * 1.2F));
        var mouse = new Rectangle(
            dest.X - (mouseW - w) / 2 - 40 * unit,
            dest.Y - (mouseH - h) / 2,
            mouseW,
            mouseH);
        graphics.DrawImage(Image, mouse);
        return mouse;
    }

    public static void PaintGlow(Graphics graphics, Rectangle mouse, float opacity)
    {
        using var attributes = new ImageAttributes();
        attributes.SetColorMatrix(new ColorMatrix { Matrix33 = opacity });
        var state = graphics.Save();
        graphics.InterpolationMode = InterpolationMode.HighQualityBicubic;
        graphics.PixelOffsetMode = PixelOffsetMode.HighQuality;
        graphics.DrawImage(Glow, mouse, 0, 0, Glow.Width, Glow.Height, GraphicsUnit.Pixel, attributes);
        graphics.Restore(state);
    }
}

sealed class EmptyOrder : Control
{
    static readonly Bitmap Image = Load();

    public EmptyOrder()
    {
        BackColor = Palette.Card;
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        UiText.Changed += OnLanguageChanged;
    }

    void OnLanguageChanged()
    {
        if (IsDisposed)
            return;
        if (InvokeRequired)
        {
            BeginInvoke(OnLanguageChanged);
            return;
        }

        Invalidate();
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
            UiText.Changed -= OnLanguageChanged;
        base.Dispose(disposing);
    }

    static Bitmap Load()
    {
        using var stream = typeof(EmptyOrder).Assembly.GetManifestResourceStream("ScrollSwitch.empty.png")
            ?? throw new InvalidOperationException("缺少空状态插图。");
        using var source = new Bitmap(stream);
        return new Bitmap(source);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.InterpolationMode = InterpolationMode.HighQualityBicubic;
        g.PixelOffsetMode = PixelOffsetMode.HighQuality;
        g.Clear(Palette.Card);

        int textBlock = Px(58);
        int maxW = Math.Max(Px(48), Width - Px(48));
        int maxH = Math.Max(Px(48), Height - textBlock - Px(28));
        float scale = Math.Min(maxW / (float)Image.Width, maxH / (float)Image.Height);
        scale = Math.Min(scale, 1.15F) * 0.6F;
        int w = Math.Max(1, (int)(Image.Width * scale));
        int h = Math.Max(1, (int)(Image.Height * scale));
        int block = h + Px(14) + textBlock;
        int top = Math.Max(Px(4), (Height - block) / 2);
        g.DrawImage(Image, new Rectangle((Width - w) / 2 + Px(8), top, w, h));

        int textTop = top + h + Px(14);
        TextRenderer.DrawText(g, UiText.EmptyOrderTitle, Font, new Rectangle(0, textTop, Width, Px(24)), Palette.Ink, TextFormatFlags.HorizontalCenter);
        TextRenderer.DrawText(g, UiText.EmptyOrderHint, Font, new Rectangle(Px(12), textTop + Px(26), Width - Px(24), Px(22)), Palette.Muted, TextFormatFlags.HorizontalCenter | TextFormatFlags.EndEllipsis);
    }

    int Px(int value) => UiScale.Px(value, DeviceDpi);
}

sealed class TrayMenu : ContextMenuStrip
{
    const int Corner = 14;
    Size _shape;

    public TrayMenu()
    {
        Font = new Font("Microsoft YaHei UI", 9.5F);
        ShowImageMargin = false;
        ShowCheckMargin = false;
        AutoSize = true;
        Padding = DefaultPadding;
        BackColor = Palette.Card;
        ForeColor = Palette.Ink;
        Renderer = new TrayMenuRenderer();
        DropShadowEnabled = true;
    }

    protected override Padding DefaultPadding => new(Scale(8), Scale(8), Scale(8), Scale(8));

    public TrayCommand AddCommand(string text, EventHandler click)
    {
        var item = new TrayCommand(text)
        {
            Font = Font,
            ForeColor = Palette.Ink,
            BackColor = Color.Transparent,
            AutoSize = false,
            Height = Scale(36),
            Padding = Padding.Empty,
            Margin = Padding.Empty,
            DisplayStyle = ToolStripItemDisplayStyle.Text,
            TextAlign = ContentAlignment.MiddleLeft
        };
        item.Click += click;
        Items.Add(item);
        return item;
    }

    public override Size GetPreferredSize(Size proposedSize)
    {
        var flags = TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix;
        int textWidth = 0;
        foreach (ToolStripItem item in Items)
            textWidth = Math.Max(textWidth, TextRenderer.MeasureText(item.Text, Font, new Size(int.MaxValue, int.MaxValue), flags).Width);

        int width = textWidth + Scale(20) + Scale(6) + Scale(8) + Scale(20);
        int height = Padding.Vertical + Items.Count * Scale(36);
        return new Size(width, height);
    }

    protected override void OnLayout(LayoutEventArgs e)
    {
        base.OnLayout(e);
        FitItems();
    }

    protected override void OnOpened(EventArgs e)
    {
        Padding = DefaultPadding;
        base.OnOpened(e);
        FitItems();
        ApplyShape();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        FitItems();
        base.OnPaint(e);
        DrawMarks(e.Graphics);
    }

    void DrawMarks(Graphics graphics)
    {
        var smoothing = graphics.SmoothingMode;
        graphics.SmoothingMode = SmoothingMode.AntiAlias;
        var flags = TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix;
        int inset = Scale(20);
        int gap = Scale(6);
        int dot = Scale(7);
        foreach (ToolStripItem item in Items)
        {
            if (item is not TrayCommand { Mark: Color mark })
                continue;

            int textWidth = TextRenderer.MeasureText(item.Text, item.Font, new Size(int.MaxValue, int.MaxValue), flags).Width;
            int x = item.Bounds.X + inset + textWidth + gap;
            int y = item.Bounds.Y + (item.Height - dot) / 2;
            using var brush = new SolidBrush(mark);
            graphics.FillEllipse(brush, x, y, dot, dot);
        }

        graphics.SmoothingMode = smoothing;
    }

    void FitItems()
    {
        if (SetItemBounds == null || ClientSize.Width < 4)
            return;

        int height = Scale(36);
        int y = Padding.Top;
        int width = ClientSize.Width;
        foreach (ToolStripItem item in Items)
        {
            item.AutoSize = false;
            item.Margin = Padding.Empty;
            var bounds = new Rectangle(0, y, width, height);
            if (item.Bounds != bounds)
                SetItemBounds.Invoke(item, [bounds]);
            y += height;
        }
    }

    static readonly System.Reflection.MethodInfo? SetItemBounds = typeof(ToolStripMenuItem).GetMethod(
        "SetBounds",
        System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic,
        null,
        [typeof(Rectangle)],
        null);

    int Scale(int value) => Math.Max(1, (int)Math.Round(value * DeviceDpi / 96F));

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        int preference = 2;
        NativeMethods.DwmSetWindowAttribute(Handle, NativeMethods.DWMWA_WINDOW_CORNER_PREFERENCE, ref preference, sizeof(int));
    }

    protected override void OnSizeChanged(EventArgs e)
    {
        base.OnSizeChanged(e);
        if (Visible)
            ApplyShape();
    }

    void ApplyShape()
    {
        if (Width < 4 || Height < 4 || _shape == Size)
            return;

        _shape = Size;
        using var path = Palette.Round(new Rectangle(0, 0, Width, Height), Scale(Corner));
        var next = new Region(path);
        var previous = Region;
        Region = next;
        previous?.Dispose();
    }

    protected override void WndProc(ref Message m)
    {
        if (m.Msg == 0x0085)
            return;

        base.WndProc(ref m);
    }
}

sealed class TrayMenuRenderer : ToolStripProfessionalRenderer
{
    public TrayMenuRenderer() : base(new TrayMenuColors())
    {
        RoundedEdges = false;
    }

    protected override void OnRenderToolStripBackground(ToolStripRenderEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.PixelOffsetMode = PixelOffsetMode.HighQuality;
        g.Clear(Palette.Card);
        var rect = new Rectangle(0, 0, e.ToolStrip.Width - 1, e.ToolStrip.Height - 1);
        using var path = Palette.Round(rect, Radius(e.ToolStrip));
        using var pen = new Pen(Palette.Line);
        g.DrawPath(pen, path);
    }

    protected override void OnRenderToolStripBorder(ToolStripRenderEventArgs e)
    {
    }

    protected override void OnRenderImageMargin(ToolStripRenderEventArgs e)
    {
    }

    protected override void OnRenderMenuItemBackground(ToolStripItemRenderEventArgs e)
    {
        if (!e.Item.Selected && !e.Item.Pressed)
            return;

        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.PixelOffsetMode = PixelOffsetMode.HighQuality;
        int pad = Scale(e.ToolStrip, 8);
        var rect = new Rectangle(pad, 0, Math.Max(1, e.Item.Width - pad * 2), Math.Max(1, e.Item.Height));
        using var path = Palette.Round(rect, Scale(e.ToolStrip, 8));
        using var brush = new SolidBrush(e.Item.Pressed ? Palette.NavSelected : Palette.NavHover);
        g.FillPath(brush, path);
    }

    protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e)
    {
        int inset = Scale(e.ToolStrip, 20);
        var font = e.Item.Font ?? e.TextFont;
        var flags = TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix;
        int textWidth = TextRenderer.MeasureText(e.Graphics, e.Text, font, new Size(int.MaxValue, int.MaxValue), flags).Width;
        var rect = new Rectangle(inset, 0, Math.Max(1, textWidth), e.Item.Height);
        var color = e.Item.Selected || e.Item.Pressed ? Palette.NavText : Palette.Ink;
        TextRenderer.DrawText(
            e.Graphics,
            e.Text,
            font,
            rect,
            color,
            TextFormatFlags.Left | TextFormatFlags.VerticalCenter | flags);
    }

    static int Radius(Control control) => Scale(control, 14);

    static int Scale(Control? control, int value)
    {
        int dpi = control?.DeviceDpi ?? 96;
        return Math.Max(1, (int)Math.Round(value * dpi / 96F));
    }
}

sealed class TrayCommand : ToolStripMenuItem
{
    public static readonly Color EnabledMark = Color.FromArgb(0x3D, 0xB8, 0x6A);
    public static readonly Color DisabledMark = Color.FromArgb(0xE0, 0x54, 0x48);

    Color? _mark;

    public TrayCommand(string text) : base(text)
    {
    }

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Color? Mark
    {
        get => _mark;
        set
        {
            if (_mark == value)
                return;

            _mark = value;
            Invalidate();
        }
    }
}

sealed class TrayMenuColors : ProfessionalColorTable
{
    public override Color ToolStripDropDownBackground => Palette.Card;
    public override Color MenuBorder => Palette.Line;
    public override Color MenuItemBorder => Color.Transparent;
    public override Color MenuItemSelected => Palette.NavHover;
    public override Color MenuItemSelectedGradientBegin => Palette.NavHover;
    public override Color MenuItemSelectedGradientEnd => Palette.NavHover;
    public override Color MenuItemPressedGradientBegin => Palette.NavSelected;
    public override Color MenuItemPressedGradientEnd => Palette.NavSelected;
    public override Color ImageMarginGradientBegin => Palette.Card;
    public override Color ImageMarginGradientMiddle => Palette.Card;
    public override Color ImageMarginGradientEnd => Palette.Card;
}
