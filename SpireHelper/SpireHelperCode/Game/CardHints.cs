using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Cards;

namespace SpireHelper.SpireHelperCode.Game;

/// <summary>What a card does to its owner when it is still in the hand at the end of the turn.</summary>
public record TurnEndHarm(int Damage, bool Blockable, PowerModel? Debuff, int DebuffAmount, int Gold);

/// <summary>Per-card facts for the badges: debuffs for enemies and the end-of-turn price of curses and statuses.</summary>
public static class CardHints
{
    private static readonly Dictionary<Type, IReadOnlyList<PowerModel>> EnemyCache = new();
    private static readonly Dictionary<Type, IReadOnlyList<PowerModel>> OwnerCache = new();
    private static readonly AccessTools.FieldRef<Regret, int> RegretCards = AccessTools.FieldRefAccess<Regret, int>("_cardsInHand");

    /// <summary>Canonical debuffs the card applies to enemies when played, including through a power it gives its owner.</summary>
    public static IReadOnlyList<PowerModel> EnemyDebuffs(CardModel card) =>
        Scan(EnemyCache, card.GetType(), "OnPlay", false);

    public static TurnEndHarm? HarmOf(CardModel card)
    {
        if (!card.HasTurnEndInHandEffect) return null;
        int damage = 0, gold = 0;
        bool blockable = false;
        if (card is Regret regret)
        {
            // The game stores the hand size right before the effect; until then it is the current hand.
            damage = RegretCards(regret);
            if (damage == 0 && card.Pile?.Type == PileType.Hand) damage = card.Pile.Cards.Count;
        }
        else if (card.DynamicVars.TryGetValue("Damage", out var dmg)) (damage, blockable) = ((int)dmg.BaseValue, true);
        else if (card.DynamicVars.TryGetValue("HpLoss", out var loss)) damage = (int)loss.BaseValue;
        else if (card is Debt) gold = Math.Min(card.DynamicVars.Gold.IntValue, card.IsMutable ? card.Owner?.Gold ?? 0 : int.MaxValue);

        var debuff = Scan(OwnerCache, card.GetType(), "OnTurnEndInHand", true).FirstOrDefault();
        int amount = debuff == null ? 0 : card.DynamicVars.Values.Select(v => (int)v.BaseValue).DefaultIfEmpty(1).First();
        return damage > 0 || gold > 0 || debuff != null || card is Regret
            ? new TurnEndHarm(damage, blockable, debuff, amount, gold) : null;
    }

    private static IReadOnlyList<PowerModel> Scan(Dictionary<Type, IReadOnlyList<PowerModel>> cache, Type card, string method, bool onOwner)
    {
        if (cache.TryGetValue(card, out var known)) return known;
        try
        {
            known = CardDebuffScan.Debuffs(card, method, onOwner, Canonical).Select(t => Canonical(t)!).ToList();
        }
        catch (Exception e)
        {
            MainFile.Log($"debuff scan of {card.Name}: {e.Message}");
            known = Array.Empty<PowerModel>();
        }
        return cache[card] = known;
    }

    private static PowerModel? Canonical(Type type) =>
        ModelDb.Contains(type) ? ModelDb.GetById<AbstractModel>(ModelDb.GetId(type)) as PowerModel : null;
}
