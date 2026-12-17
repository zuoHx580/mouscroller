namespace ScrollSwitch;

static class UiScale
{
    public static int Px(int value, int dpi)
    {
        if (value == 0 || dpi <= 96)
            return value;

        int sign = Math.Sign(value);
        return sign * Math.Max(1, (int)Math.Round(Math.Abs(value) * dpi / 96F));
    }

    public static Size Fit(Size desired, Rectangle working)
    {
        int width = Math.Min(desired.Width, Math.Max(1, working.Width));
        int height = Math.Min(desired.Height, Math.Max(1, working.Height));
        return new Size(width, height);
    }

    public readonly record struct OrderPane(int Width, float WindowPercent, float OrderPercent);

    // 当前窗口保持原宽，切换顺序在原 42% 的基础上再加宽 20%，多出来的宽度加到窗口上。
    public static OrderPane WiderOrderPane()
    {
        const int designWidth = 1180;
        const int frame = 15;
        const int chrome = 12 + 18 + 188 + 6;
        int lists = designWidth - frame - chrome;
        int windowPane = (int)Math.Round(lists * 0.58);
        int orderPane = (int)Math.Round(lists * 0.42);
        int wider = (int)Math.Round(orderPane * 1.2);
        int span = windowPane + wider;
        float orderPercent = wider * 100f / span;
        return new(designWidth + (wider - orderPane), 100f - orderPercent, orderPercent);
    }
}
