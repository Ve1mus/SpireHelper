namespace SpireHelper.SpireHelperCode.Logic;

/// <summary>Room types an Unknown map point can become. Numeric values equal the game's RoomType (the fallback roll uses that order).</summary>
public enum UnknownRoom { Monster = 1, Elite = 2, Treasure = 4, Shop = 5, Event = 6 }

public static class UnknownRoomOdds
{
    /// <summary>
    /// Odds of each room type, mirroring UnknownMapPointOdds.Roll. <paramref name="nonEvent"/> is the game's
    /// _nonEventOdds in dictionary order (Monster, Elite, Treasure, Shop); <paramref name="allowed"/> is the room set
    /// after the blacklist and Hook.ModifyUnknownMapPointRoomTypes. A roll r in [0,1) picks the first allowed type
    /// whose running total reaches r (negative odds never roll); a roll above the total falls back to Event, or to the
    /// lowest allowed type. Returns whole percents in display order, without entries that round to 0.
    /// </summary>
    public static List<(UnknownRoom Room, int Pct)> Compute(IReadOnlyList<(UnknownRoom Room, float Odds)> nonEvent, IReadOnlySet<UnknownRoom> allowed)
    {
        var result = new List<(UnknownRoom, int)>();
        if (allowed.Count == 0) return result;
        var p = new Dictionary<UnknownRoom, double>();
        double cum = 0;
        foreach (var (room, odds) in nonEvent)
        {
            if (!allowed.Contains(room) || odds < 0) continue;
            double before = Math.Min(cum, 1);
            cum += odds;
            p[room] = p.GetValueOrDefault(room) + Math.Min(cum, 1) - before;
        }
        var fallback = allowed.Contains(UnknownRoom.Event) ? UnknownRoom.Event : allowed.Min();
        p[fallback] = p.GetValueOrDefault(fallback) + 1 - Math.Min(cum, 1);
        foreach (var room in new[] { UnknownRoom.Monster, UnknownRoom.Elite, UnknownRoom.Shop, UnknownRoom.Treasure, UnknownRoom.Event })
        {
            int pct = (int)Math.Round(p.GetValueOrDefault(room) * 100, MidpointRounding.AwayFromZero);
            if (pct > 0) result.Add((room, pct));
        }
        return result;
    }

    /// <summary>
    /// First-ever run (UnlockState.NumberOfRuns == 0): the game forces the first two Unknown points to Events and the
    /// third to a Monster. <paramref name="unknownVisited"/> counts the Unknown points already entered. Null = normal odds.
    /// </summary>
    public static UnknownRoom? FirstRunOverride(int numberOfRuns, int unknownVisited) =>
        numberOfRuns != 0 ? null : unknownVisited < 2 ? UnknownRoom.Event : unknownVisited == 2 ? UnknownRoom.Monster : null;

    /// <summary>"Fight 20% · Shop 6% · Treasure 4% · Event 70%".</summary>
    public static string Format(IEnumerable<(UnknownRoom Room, int Pct)> odds, Tr tr) =>
        string.Join(" · ", odds.Select(o => tr.F($"SPIREHELPER.map.unknown_{o.Room.ToString().ToLowerInvariant()}", ("pct", o.Pct))));
}
