namespace SpireHelper.SpireHelperCode.Logic;

public enum DamageSeverity { Safe, Normal, Lethal }

public record DamageEstimate(
    int Blockable, int Unblockable, int Block, int HpLoss,
    DamageSeverity Severity, bool DoomLethal, bool HasUnknown)
{
    public static DamageEstimate Compute(
        int blockable, int unblockable, int block, int currentHp, int doom, bool hasUnknown)
    {
        int hpLoss = Math.Max(0, blockable - block) + unblockable;
        var severity = hpLoss == 0 ? DamageSeverity.Safe
            : hpLoss >= currentHp ? DamageSeverity.Lethal
            : DamageSeverity.Normal;
        bool doomLethal = doom > 0 && currentHp - hpLoss <= doom;
        return new DamageEstimate(blockable, unblockable, block, hpLoss, severity, doomLethal, hasUnknown);
    }
}
