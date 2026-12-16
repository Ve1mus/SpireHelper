namespace SpireHelper.SpireHelperCode.Logic;

public enum MapRoom { Other, Elite, RestSite, Shop, Unknown, Treasure }

/// <summary>Max rooms of each type collectible on one path (each type maximised separately).</summary>
public readonly record struct PathCounts(int Elite, int RestSite, int Shop, int Unknown, int Treasure)
{
    public static PathCounts Of(MapRoom room) => room switch
    {
        MapRoom.Elite => new(1, 0, 0, 0, 0),
        MapRoom.RestSite => new(0, 1, 0, 0, 0),
        MapRoom.Shop => new(0, 0, 1, 0, 0),
        MapRoom.Unknown => new(0, 0, 0, 1, 0),
        MapRoom.Treasure => new(0, 0, 0, 0, 1),
        _ => default,
    };

    public PathCounts Add(PathCounts o) => new(Elite + o.Elite, RestSite + o.RestSite, Shop + o.Shop, Unknown + o.Unknown, Treasure + o.Treasure);

    public PathCounts Max(PathCounts o) => new(Math.Max(Elite, o.Elite), Math.Max(RestSite, o.RestSite),
        Math.Max(Shop, o.Shop), Math.Max(Unknown, o.Unknown), Math.Max(Treasure, o.Treasure));
}

public static class MapPaths
{
    /// <summary>
    /// Counts for <paramref name="node"/> and everything reachable from it (the node itself counts).
    /// Bottom-up DP over a DAG; pass the same <paramref name="memo"/> for every node of one map.
    /// </summary>
    public static PathCounts Compute<T>(T node, Func<T, MapRoom> room, Func<T, IEnumerable<T>> children,
        Dictionary<T, PathCounts> memo) where T : notnull
    {
        if (memo.TryGetValue(node, out var known)) return known;
        var best = default(PathCounts);
        foreach (var child in children(node)) best = best.Max(Compute(child, room, children, memo));
        return memo[node] = best.Add(PathCounts.Of(room(node)));
    }

    /// <summary>"Elites 3 · Rest sites 2 · Shops 1 · ? 4 · Chests 1" (words from <paramref name="tr"/>) without zero entries; null if all zero.</summary>
    public static string? Format(PathCounts c, Tr tr)
    {
        var parts = new List<string>();
        if (c.Elite > 0) parts.Add(tr.F("SPIREHELPER.ui.map_elite", ("n", c.Elite)));
        if (c.RestSite > 0) parts.Add(tr.F("SPIREHELPER.ui.map_rest", ("n", c.RestSite)));
        if (c.Shop > 0) parts.Add(tr.F("SPIREHELPER.ui.map_shop", ("n", c.Shop)));
        if (c.Unknown > 0) parts.Add(tr.F("SPIREHELPER.ui.map_unknown", ("n", c.Unknown)));
        if (c.Treasure > 0) parts.Add(tr.F("SPIREHELPER.ui.map_treasure", ("n", c.Treasure)));
        return parts.Count == 0 ? null : string.Join(" · ", parts);
    }
}
