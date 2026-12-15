namespace SpireHelper.SpireHelperCode.Logic;

public static class EnemyDamageLabel
{
    /// <summary>"−15", "?" for a hidden intent, null when the enemy does not attack.</summary>
    public static string? Format(int damage, bool unknown)
    {
        if (damage > 0) return unknown ? $"−{damage}+?" : $"−{damage}";
        return unknown ? "?" : null;
    }
}
