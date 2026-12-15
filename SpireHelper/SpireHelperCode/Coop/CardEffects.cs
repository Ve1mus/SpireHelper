using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using SpireHelper.SpireHelperCode.Logic;

namespace SpireHelper.SpireHelperCode.Coop;

/// <summary>
/// The single place that maps a game card to <see cref="CardEffect"/> tags.
/// Enemy target (AnyEnemy/AllEnemies/RandomEnemy): Vulnerable/Weak from PowerVar&lt;VulnerablePower/WeakPower&gt;.
/// Ally target (AnyAlly/AllAllies/AnyPlayer, i.e. multiplayer cards): Strength from PowerVar&lt;StrengthPower&gt;,
/// Block from GainsBlock, Energy from EnergyVar, Cards from CardsVar. Unplayable cards give nothing.
/// </summary>
public static class CardEffects
{
    // Cards that apply Vulnerable/Weak to enemies with a plain DynamicVar("Power") or a computed amount
    // instead of a PowerVar, so the var scan cannot see them (type name -> effects).
    private static readonly Dictionary<string, CardEffect> EnemyDebuffsWithoutPowerVar = new()
    {
        ["Expose"] = CardEffect.Vulnerable,
        ["MoltenFist"] = CardEffect.Vulnerable,
        ["Malaise"] = CardEffect.Weak,
        ["HobblingShot"] = CardEffect.Weak | CardEffect.Vulnerable,
        ["Nail"] = CardEffect.Weak | CardEffect.Vulnerable,
        ["Putrefy"] = CardEffect.Weak | CardEffect.Vulnerable,
        ["Shockwave"] = CardEffect.Weak | CardEffect.Vulnerable,
        ["TheEmpress"] = CardEffect.Weak | CardEffect.Vulnerable,
        ["Uppercut"] = CardEffect.Weak | CardEffect.Vulnerable,
    };

    // Ally-target cards whose block goes to the caster, not the ally.
    private static readonly HashSet<string> BlockStaysWithOwner = new() { "Intercept", "Mimic" };

    public static CardEffect Of(CardModel card)
    {
        if (card.Keywords.Contains(CardKeyword.Unplayable)) return CardEffect.None;
        string id = card.GetType().Name;
        var powers = card.DynamicVars.Values
            .Select(v => v.GetType())
            .Where(t => t.IsGenericType && t.GetGenericTypeDefinition() == typeof(PowerVar<>))
            .Select(t => t.GenericTypeArguments[0])
            .ToHashSet();

        var effects = CardEffect.None;
        switch (card.TargetType)
        {
            case TargetType.AnyEnemy or TargetType.AllEnemies or TargetType.RandomEnemy:
                if (powers.Contains(typeof(VulnerablePower))) effects |= CardEffect.Vulnerable;
                if (powers.Contains(typeof(WeakPower))) effects |= CardEffect.Weak;
                effects |= EnemyDebuffsWithoutPowerVar.GetValueOrDefault(id);
                break;
            case TargetType.AnyAlly or TargetType.AllAllies or TargetType.AnyPlayer:
                if (powers.Contains(typeof(StrengthPower))) effects |= CardEffect.Strength;
                if (card.GainsBlock && !BlockStaysWithOwner.Contains(id)) effects |= CardEffect.Block;
                if (card.DynamicVars.Values.Any(v => v is EnergyVar)) effects |= CardEffect.Energy;
                if (card.DynamicVars.Values.Any(v => v is CardsVar)) effects |= CardEffect.Cards;
                break;
        }
        return effects;
    }
}
