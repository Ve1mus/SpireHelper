namespace SpireHelper.SpireHelperCode.Logic;

/// <summary>Name already carries "+" for upgraded cards; Cost &lt; 0 means unplayable or X.</summary>
public record CardInfo(string Name, int Cost);

public record DrawPileLine(string Name, int Cost, int Count);

public static class DrawPileSummary
{
    // Output order is by cost then name, never the real pile order (that would reveal the draw order).
    public static IReadOnlyList<DrawPileLine> Summarize(IEnumerable<CardInfo> cards) =>
        cards.GroupBy(c => c)
            .Select(g => new DrawPileLine(g.Key.Name, g.Key.Cost, g.Count()))
            .OrderBy(l => l.Cost < 0 ? 1 : 0)
            .ThenBy(l => l.Cost < 0 ? 0 : l.Cost)
            .ThenBy(l => l.Name, StringComparer.CurrentCulture)
            .ThenBy(l => l.Cost)
            .ToList();

    /// <summary>First <paramref name="max"/> lines plus how many were cut.</summary>
    public static (IReadOnlyList<DrawPileLine> Visible, int Hidden) Truncate(IReadOnlyList<DrawPileLine> lines, int max) =>
        lines.Count <= max ? (lines, 0) : (lines.Take(max).ToList(), lines.Count - max);
}
