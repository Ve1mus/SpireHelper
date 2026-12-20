using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Cards;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.MonsterMoves.Intents;
using SpireHelper.SpireHelperCode.Logic;

namespace SpireHelper.SpireHelperCode.Game;

/// <summary><see cref="Attack"/> is the enemy-attack part of <see cref="Blockable"/>; <see cref="PetHp"/> is Osty's HP, which soaks unblocked attacks.</summary>
public record DamageSources(int Blockable, int Unblockable, bool HasUnknown, int Doom, IReadOnlyList<string> Extra, int Attack, int PetHp);

/// <summary>Reads the game state for the overlay. Every damage source lives in <see cref="Damage"/>.</summary>
public static class CombatReader
{
    public static IReadOnlyList<CardInfo> DrawPile(Player me) =>
        PileType.Draw.GetPile(me).Cards.Select(c => new CardInfo(c.Title, CostOf(c))).ToList();

    // -1 for unplayable and X-cost cards.
    public static int CostOf(CardModel card)
    {
        if (card.Keywords.Contains(CardKeyword.Unplayable) || card.EnergyCost.CostsX) return -1;
        return Math.Max(-1, card.EnergyCost.GetWithModifiers(CostModifiers.All));
    }

    /// <summary>Per living enemy: total attack damage to the local player (before block) and whether it has a hidden intent.</summary>
    public static IReadOnlyList<(Creature Enemy, int Damage, bool Unknown)> EnemyDamage(CombatState state, Player me)
    {
        var result = new List<(Creature, int, bool)>();
        foreach (var enemy in state.Enemies.Where(e => e.IsAlive && e.Monster != null))
        {
            int damage = 0;
            bool unknown = false;
            foreach (var intent in enemy.Monster!.NextMove.Intents)
            {
                if (intent is AttackIntent attack) damage += attack.GetTotalDamage(state.Allies, enemy);
                else if (intent is HiddenIntent or UnknownIntent) unknown = true;
            }
            result.Add((enemy, damage, unknown));
        }
        return result;
    }

    public static DamageSources Damage(CombatState state, Player me)
    {
        int blockable = 0, unblockable = 0, doom = 0, attack = 0;
        bool unknown = false;
        var extra = new Dictionary<string, int>();

        void Add(string label, int amount, bool isBlockable)
        {
            if (amount <= 0) return;
            if (isBlockable) blockable += amount; else unblockable += amount;
            extra[label] = extra.GetValueOrDefault(label) + amount;
        }

        // Enemy attacks (counted in the main total, not listed as "extra").
        foreach (var (_, damage, isUnknown) in EnemyDamage(state, me))
        {
            blockable += damage;
            attack += damage;
            unknown |= isUnknown;
        }

        // Cards in hand with an end-of-turn effect.
        var hand = PileType.Hand.GetPile(me).Cards;
        foreach (var card in hand.Where(c => c.HasTurnEndInHandEffect))
        {
            switch (card)
            {
                case Regret:
                    Add(card.Title, hand.Count, false);
                    break;
                case Shame or Doubt or Debt:
                    break;
                default:
                    if (card.DynamicVars.TryGetValue("Damage", out var dmg)) Add(card.Title, (int)dmg.BaseValue, true);
                    else if (card.DynamicVars.TryGetValue("HpLoss", out var loss)) Add(card.Title, (int)loss.BaseValue, false);
                    break;
            }
        }

        // Powers on me.
        foreach (var power in me.Creature.Powers)
        {
            string label = power.Title.GetFormattedText();
            switch (power)
            {
                case ConstrictPower or DisintegrationPower or MagicBombPower:
                    Add(label, power.Amount, true);
                    break;
                case DemisePower:
                    Add(label, power.Amount, false);
                    break;
                case PoisonPower poison:
                    Add(label, poison.CalculateTotalDamageNextTurn(), false);
                    break;
                case CrimsonMantlePower or InfernoPower:
                    Add(label, (int)power.DynamicVars["SelfDamage"].BaseValue, false);
                    break;
                case DoomPower:
                    doom = power.Amount;
                    break;
            }
        }

        // Osty takes the unblocked part of enemy attacks until it dies (DieForYouPower).
        int petHp = me.IsOstyAlive ? me.Osty!.CurrentHp : 0;
        return new DamageSources(blockable, unblockable, unknown, doom,
            extra.OrderByDescending(kv => kv.Value).Select(kv => $"{kv.Key} {kv.Value}").ToList(), attack, petHp);
    }
}
