namespace SpireHelper.SpireHelperCode.Logic;

public enum MapRoom { Other, Elite, RestSite, Shop, Unknown, Treasure, Monster }

/// <summary>Max rooms of each type collectible on one path (each type maximised separately).</summary>
public readonly record struct PathCounts(int Elite, int RestSite, int Shop, int Unknown, int Treasure, int Monster = 0)
{
    public static PathCounts Of(MapRoom room) => room switch
    {
        MapRoom.Elite => new(1, 0, 0, 0, 0),
        MapRoom.RestSite => new(0, 1, 0, 0, 0),
        MapRoom.Shop => new(0, 0, 1, 0, 0),
        MapRoom.Unknown => new(0, 0, 0, 1, 0),
        MapRoom.Treasure => new(0, 0, 0, 0, 1),
        MapRoom.Monster => new(0, 0, 0, 0, 0, 1),
        _ => default,
    };

    public PathCounts Add(PathCounts o) => new(Elite + o.Elite, RestSite + o.RestSite, Shop + o.Shop, Unknown + o.Unknown, Treasure + o.Treasure, Monster + o.Monster);

    public PathCounts Max(PathCounts o) => new(Math.Max(Elite, o.Elite), Math.Max(RestSite, o.RestSite),
        Math.Max(Shop, o.Shop), Math.Max(Unknown, o.Unknown), Math.Max(Treasure, o.Treasure), Math.Max(Monster, o.Monster));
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

    /// <summary>Per-type maxima over several options (the points the player can enter next).</summary>
    public static PathCounts BestOf(IEnumerable<PathCounts> options) => options.Aggregate(default(PathCounts), (a, b) => a.Max(b));

    /// <summary>
    /// The tracked rows in display order; Best marks a non-zero count equal to the best one for that type.
    /// </summary>
    public static (MapRoom Room, int Count, bool Best)[] Rows(PathCounts c, PathCounts best) => new[]
    {
        (MapRoom.Elite, c.Elite, c.Elite > 0 && c.Elite == best.Elite),
        (MapRoom.RestSite, c.RestSite, c.RestSite > 0 && c.RestSite == best.RestSite),
        (MapRoom.Shop, c.Shop, c.Shop > 0 && c.Shop == best.Shop),
        (MapRoom.Unknown, c.Unknown, c.Unknown > 0 && c.Unknown == best.Unknown),
        (MapRoom.Treasure, c.Treasure, c.Treasure > 0 && c.Treasure == best.Treasure),
        (MapRoom.Monster, c.Monster, c.Monster > 0 && c.Monster == best.Monster),
    };
}
