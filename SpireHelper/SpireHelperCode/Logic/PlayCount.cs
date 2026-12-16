namespace SpireHelper.SpireHelperCode.Logic;

public static class PlayCount
{
    /// <summary>Badge text for a card played <paramref name="count"/> times; null when it is played once or never.</summary>
    public static string? Badge(int count) => count > 1 ? $"x{count}" : null;
}
