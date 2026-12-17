namespace ScrollSwitch;

static class CycleEngine
{
    public static List<WindowInfo?> Resolve(
        IReadOnlyList<CycleEntry> entries,
        IReadOnlyList<WindowInfo> live,
        IDictionary<string, long> hints)
    {
        var result = new WindowInfo?[entries.Count];
        var used = new HashSet<IntPtr>();

        for (int i = 0; i < entries.Count; i++)
        {
            if (!hints.TryGetValue(entries[i].Id, out long hint) || hint == 0)
                continue;

            var hwnd = (IntPtr)hint;
            var match = live.FirstOrDefault(w => w.Hwnd == hwnd && !used.Contains(w.Hwnd) && SameProcess(entries[i], w));
            if (match == null)
                continue;

            used.Add(match.Hwnd);
            result[i] = match;
        }

        for (int i = 0; i < entries.Count; i++)
        {
            if (result[i] != null)
                continue;

            var entry = entries[i];
            WindowInfo? best = null;
            int bestDistance = int.MaxValue;
            foreach (var window in live)
            {
                if (used.Contains(window.Hwnd) || !SameIdentity(entry, window))
                    continue;

                int distance = Math.Abs(entry.Left - window.Left) + Math.Abs(entry.Top - window.Top);
                if (distance < bestDistance)
                {
                    bestDistance = distance;
                    best = window;
                }
            }

            if (best == null)
                continue;

            used.Add(best.Hwnd);
            result[i] = best;
            hints[entry.Id] = best.Hwnd.ToInt64();
        }

        for (int i = 0; i < entries.Count; i++)
        {
            if (result[i] != null)
                hints[entries[i].Id] = result[i]!.Hwnd.ToInt64();
        }

        return result.ToList();
    }

    public static List<WindowInfo> Participants(IReadOnlyList<CycleEntry> entries, IReadOnlyList<WindowInfo?> resolved)
    {
        // Resolve all rows first so a skipped window cannot be reassigned to a similar entry.
        var ordered = new List<WindowInfo>();
        for (int i = 0; i < entries.Count; i++)
        {
            if (entries[i].Participates && resolved[i] is WindowInfo window)
                ordered.Add(window);
        }
        return ordered;
    }

    public static int StepIndex(IReadOnlyList<WindowInfo> ordered, IntPtr current, int direction, bool loop = true)
    {
        int count = ordered.Count;
        if (count == 0 || direction == 0)
            return -1;

        int sign = direction > 0 ? 1 : -1;
        int index = -1;
        for (int i = 0; i < count; i++)
        {
            if (ordered[i].Hwnd == current)
            {
                index = i;
                break;
            }
        }

        if (index < 0)
            return sign > 0 ? 0 : count - 1;

        int next = index + sign;
        if (next >= count || next < 0)
        {
            if (!loop)
                return -1;
            next = next >= count ? 0 : count - 1;
        }

        return next == index ? -1 : next;
    }

    public static bool SameProcess(CycleEntry entry, WindowInfo window) =>
        string.Equals(entry.ProcessName, window.ProcessName, StringComparison.OrdinalIgnoreCase);

    public static bool SameIdentity(CycleEntry entry, WindowInfo window) =>
        SameProcess(entry, window)
        && string.Equals(entry.ClassName, window.ClassName, StringComparison.Ordinal)
        && string.Equals(entry.Title, window.Title, StringComparison.Ordinal);
}
