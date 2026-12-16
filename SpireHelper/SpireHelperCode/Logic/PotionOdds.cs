namespace SpireHelper.SpireHelperCode.Logic;

public static class PotionOdds
{
    /// <summary>Elite bonus is 0.25 * 0.5 (PotionRewardOdds.Roll).</summary>
    private const float EliteBonus = 0.125f;

    /// <summary>
    /// Potion drop chance in percent. A forced reward is 100; otherwise the odds plus the elite bonus, clamped to 0..100.
    /// Exact .5 rounds away from zero (elite at 40% is 52.5, shown as 53).
    /// </summary>
    public static int Percent(float current, bool elite, bool forced) =>
        forced ? 100 : Math.Clamp((int)Math.Round(((double)current + (elite ? EliteBonus : 0)) * 100, MidpointRounding.AwayFromZero), 0, 100);
}
