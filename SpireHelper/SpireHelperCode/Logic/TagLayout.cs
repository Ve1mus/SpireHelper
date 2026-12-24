namespace SpireHelper.SpireHelperCode.Logic;

/// <summary>Screen rectangle, y down.</summary>
public readonly record struct Box(float X, float Y, float W, float H)
{
    public float Right => X + W;
    public float Bottom => Y + H;
    public bool Overlaps(Box o) => X < o.Right && o.X < Right && Y < o.Bottom && o.Y < Bottom;
    public bool Inside(Box o) => X >= o.X && Y >= o.Y && Right <= o.Right && Bottom <= o.Bottom;
}

/// <summary>Moves labels that would land on something else to the nearest free spot.</summary>
public static class TagLayout
{
    /// <summary>
    /// <paramref name="home"/> kept inside the screen sideways if it is free there; otherwise the closest position that
    /// touches the side of an obstacle, is inside <paramref name="screen"/> and is free. With no such spot it stays home.
    /// </summary>
    public static Box Place(Box home, IReadOnlyCollection<Box> obstacles, Box screen, float gap)
    {
        home = home with { X = Math.Clamp(home.X, screen.X, Math.Max(screen.X, screen.Right - home.W)) };
        bool Free(Box b) => !obstacles.Any(b.Overlaps);
        if (Free(home)) return home;
        var xs = obstacles.SelectMany(o => new[] { o.Right + gap, o.X - gap - home.W }).Append(home.X).ToList();
        var ys = obstacles.SelectMany(o => new[] { o.Bottom + gap, o.Y - gap - home.H }).Append(home.Y).ToList();
        return xs.SelectMany(x => ys.Select(y => home with { X = x, Y = y }))
            .Where(b => b.Inside(screen) && Free(b))
            .OrderBy(b => MathF.Abs(b.X - home.X) + MathF.Abs(b.Y - home.Y))
            .Cast<Box?>().FirstOrDefault() ?? home;
    }
}
