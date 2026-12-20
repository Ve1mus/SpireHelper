namespace SpireHelper.SpireHelperCode.Logic;

public enum DamageSeverity { Safe, Normal, Lethal }

public record DamageEstimate(
    int Blockable, int Unblockable, int Block, int HpLoss,
    DamageSeverity Severity, bool DoomLethal, bool HasUnknown)
{
    /// <param name="blockable">All blockable damage, enemy attacks included.</param>
    /// <param name="attack">The enemy-attack part of <paramref name="blockable"/>. It lands after the end-of-turn sources.</param>
    /// <param name="petHp">HP of a pet that takes unblocked attack damage first (Osty, via DieForYouPower); overkill reaches the player.</param>
    public static DamageEstimate Compute(
        int blockable, int unblockable, int block, int currentHp, int doom, bool hasUnknown,
        int attack = 0, int petHp = 0)
    {
        int other = blockable - attack;
        int attackThrough = Math.Max(0, attack - Math.Max(0, block - other));
        int hpLoss = Math.Max(0, other - block) + Math.Max(0, attackThrough - petHp) + unblockable;
        var severity = hpLoss == 0 ? DamageSeverity.Safe
            : hpLoss >= currentHp ? DamageSeverity.Lethal
            : DamageSeverity.Normal;
        bool doomLethal = doom > 0 && currentHp - hpLoss <= doom;
        return new DamageEstimate(blockable, unblockable, block, hpLoss, severity, doomLethal, hasUnknown);
    }
}
