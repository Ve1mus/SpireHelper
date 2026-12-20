namespace SpireHelper.SpireHelperCode.Logic;

public static class RareCardOdds
{
    /// <summary>Reward size: RewardsSet passes a literal 3 for monster and elite card rewards.</summary>
    public const int CardsPerReward = 3;

    /// <summary>CardRarityOdds._maxRarityOffset.</summary>
    private const float MaxOffset = 0.4f;

    /// <summary>
    /// Chance in percent that a card reward holds at least one Rare card. Mirrors CardFactory.CreateForReward: every
    /// card rolls rare with <paramref name="baseRare"/> + offset, and every non-rare roll raises the offset by
    /// <paramref name="growth"/> (capped at 0.4) for the next card. A rare roll resets the offset, but by then the
    /// reward already has its rare, so only the all-non-rare path matters.
    /// </summary>
    public static int Percent(float offset, float baseRare, float growth, int cards = CardsPerReward)
    {
        double none = 1;
        for (int i = 0; i < cards; i++)
        {
            none *= 1 - Math.Clamp(baseRare + offset, 0f, 1f);
            offset = Math.Min(offset + growth, MaxOffset);
        }
        return (int)Math.Round((1 - none) * 100, MidpointRounding.AwayFromZero);
    }
}
