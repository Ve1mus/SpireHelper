namespace SpireHelper.SpireHelperCode.Logic;

public static class RestHeal
{
    /// <summary>
    /// HP after a rest. Same as Creature.SetCurrentHpInternal: (int)Math.Min(current + amount, max), so a fractional
    /// heal is truncated. Returns the HP actually gained and the new HP.
    /// </summary>
    public static (int Healed, int NewHp) Apply(decimal amount, int current, int max)
    {
        int hp = (int)Math.Min(current + amount, max);
        return (hp - current, hp);
    }
}
