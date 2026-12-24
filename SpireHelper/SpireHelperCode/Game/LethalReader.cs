using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Hooks;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Cards;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Models.Relics;
using MegaCrit.Sts2.Core.ValueProps;
using SpireHelper.SpireHelperCode.Logic;

namespace SpireHelper.SpireHelperCode.Game;

/// <summary>
/// Whether the attacks in hand can kill an enemy this turn. The estimate stays on the low side: only attacks held right now,
/// at current costs and with current powers, no draws, orbs or debuffs still to be played. Anything unclear counts as zero.
/// </summary>
public static class LethalReader
{
    public static IReadOnlyList<(Creature Enemy, Lethal Result, int Damage, int ToKill)> Read(CombatState state)
    {
        var result = new List<(Creature, Lethal, int, int)>();
        var enemies = state.Enemies.Where(e => e.IsAlive && e.IsHittable).ToList();
        foreach (var enemy in enemies)
        {
            if (enemy.HpDisplay.IsInfinite() || enemy.Powers.Any(Unpredictable)) continue;
            int mine = 0, others = 0;
            foreach (var player in state.Players.Where(CanStillAct))
            {
                int best = LethalCheck.Best(AttackerOf(player, enemy, enemies.Count == 1));
                if (LocalContext.IsMe(player)) mine = best; else others += best;
            }
            int toKill = enemy.CurrentHp + enemy.Block;
            var (lethal, damage) = LethalCheck.Compute(toKill, mine, others);
            if (lethal != Lethal.No) result.Add((enemy, lethal, damage, toKill));
        }
        return result;
    }

    private static bool CanStillAct(Player p) =>
        p.Creature.IsAlive && p.PlayerCombatState?.Phase == PlayerTurnPhase.Play && !CombatManager.Instance.IsPlayerReadyToEndTurn(p);

    /// <summary>Enemies that gain block when hit, limit the HP they lose, or come back after dying.</summary>
    private static bool Unpredictable(PowerModel power) => power is SkittishPower or CurlUpPower or SlipperyPower or HardenedShellPower
        or BufferPower or AdaptablePower or IllusionPower or ReattachPower or SteamEruptionPower;

    private static Attacker AttackerOf(Player player, Creature enemy, bool onlyEnemy)
    {
        var hand = PileType.Hand.GetPile(player).Cards;
        var attacks = hand.Select(c => Option(c, enemy, onlyEnemy)).OfType<AttackOption>().ToList();
        // These stop card plays after a few cards; CanPlay only knows about the next one.
        bool limited = hand.Any(c => c is Normality or Enthralled) || player.Relics.Any(r => r is VelvetChoker)
            || player.Creature.Powers.Any(p => p is ChainsOfBindingPower or SlothPower or EncorePower or RingingPower or SmoggyPower);
        return new Attacker(attacks, player.PlayerCombatState!.Energy, player.PlayerCombatState.Stars, limited ? 1 : int.MaxValue, player.PlayerCombatState.AvailableArrowCount);
    }

    private static AttackOption? Option(CardModel card, Creature enemy, bool onlyEnemy)
    {
        if (card.Type != CardType.Attack || !card.CanPlay()) return null;
        if (card.TargetType is not (TargetType.AnyEnemy or TargetType.AllEnemies) && !(card.TargetType == TargetType.RandomEnemy && onlyEnemy)) return null;
        // Nail, Pact's End and Rain Shot deal damage only under their own condition; Fiend Fire burns the rest of the hand
        // and Bone Shards kills Osty, which would spoil the other attacks.
        if (card is Nail or PactsEnd or RainShot or FiendFire or BoneShards) return null;

        var vars = card.DynamicVars;
        decimal amount;
        ValueProp props;
        bool byOsty = false;
        if (vars.TryGetValue(CalculatedDamageVar.defaultName, out var v) && v is CalculatedDamageVar calculated)
            (amount, props, byOsty) = (calculated.Calculate(enemy), calculated.Props, calculated.IsFromOsty);
        else if (vars.TryGetValue(OstyDamageVar.defaultName, out v) && v is OstyDamageVar osty)
            (amount, props, byOsty) = (osty.BaseValue, osty.Props, true);
        else if (vars.TryGetValue(DamageVar.defaultName, out v) && v is DamageVar plain)
            (amount, props) = (plain.BaseValue, plain.Props);
        else return null;
        if (byOsty && !card.Owner.IsOstyAlive) return null;

        var owner = card.Owner.Creature;
        var dealer = byOsty ? card.Owner.Osty! : owner;
        int Hit(decimal damage) => (int)Math.Max(0, Math.Min(
            Hook.ModifyDamage(card.Owner.RunState, card.CombatState, enemy, dealer, damage, props, card, null, ModifyDamageHookType.All, CardPreviewMode.None, out _),
            enemy.GetPower<HardToKillPower>()?.Amount ?? decimal.MaxValue));

        // The game adds next-attack bonuses to every card in hand, but only one attack will get them.
        decimal once = 1;
        if (owner.HasPower<GigantificationPower>()) once *= 3;
        if (owner.GetPower<QuietusPower>() is { } quietus) once *= Math.Max(1, quietus.Amount);
        if (owner.GetPower<LethalityPower>() is { } lethality) once *= 1 + lethality.Amount / 100m;
        if (card.Owner.GetRelic<PenNib>()?.AttacksPlayed == 9) once *= 2;
        int full = Hit(amount);
        int steady = (int)(Hit(Math.Max(0, amount - owner.GetPowerAmount<VigorPower>() - owner.GetPowerAmount<AimPower>() - owner.GetPowerAmount<PhantomBladesPower>())) / once);
        int hits = HitsOf(card, enemy);
        bool perEnergy = card.EnergyCost.CostsX, perStar = card.HasStarCostX;
        return new AttackOption(perEnergy ? 0 : EnergyOf(card), perStar ? 0 : StarsOf(card), steady * hits, (full - steady) * hits, perEnergy, perStar, card.Tags.Contains(CardTag.Shoot) ? 1 : 0);
    }

    // Free-attack powers discount every card in hand but pay for only one, so discounts from outside the card do not count.
    private static int EnergyOf(CardModel card) =>
        Math.Max(0, Math.Max(card.EnergyCost.GetWithModifiers(CostModifiers.All), card.EnergyCost.GetWithModifiers(CostModifiers.Local)));

    private static int StarsOf(CardModel card) => Math.Max(0, Math.Max(card.GetStarCostWithModifiers(), card.CurrentStarCost));

    private static int HitsOf(CardModel card, Creature enemy)
    {
        if (card.DynamicVars.TryGetValue("CalculatedHits", out var v) && v is CalculatedVar calculated) return Math.Max(0, (int)calculated.Calculate(enemy));
        // Their second hit has a condition.
        if (card is Dismantle or Spite) return 1;
        return card.DynamicVars.TryGetValue(HitCountVar.defaultName, out v) ? v.IntValue : 1;
    }
}
