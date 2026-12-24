using Godot;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Hooks;
using MegaCrit.Sts2.Core.Models.Orbs;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Models.Relics;
using MegaCrit.Sts2.Core.ValueProps;
using MegaCrit.Sts2.Core.MonsterMoves.Intents;
using SpireHelper.SpireHelperCode.Logic;

namespace SpireHelper.SpireHelperCode.Game;

/// <summary>One thing the end of the turn costs the player besides enemy attacks: HP (all cards together as a heart, each power with its own icon), debuff stacks or gold.</summary>
public record TurnEndCost(string Id, Texture2D Icon, int Amount, bool IsLoss);

/// <summary><see cref="Attack"/> is the enemy-attack part of <see cref="Blockable"/>; <see cref="PetHp"/> is Osty's HP, which soaks unblocked attacks.</summary>
public record DamageSources(int Blockable, int Unblockable, bool HasUnknown, int Doom, IReadOnlyList<TurnEndCost> Extra, int Attack, int PetHp);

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

    /// <summary>The game computes an intent for the local player only; for a teammate the same formula runs with their powers and relics.</summary>
    private static int AttackOn(Player player, AttackIntent attack, Creature enemy, CombatState state)
    {
        if (LocalContext.IsMe(player) || attack.DamageCalc == null) return attack.GetTotalDamage(state.Allies, enemy);
        var single = Hook.ModifyDamage(player.RunState, state, player.Creature, enemy, attack.DamageCalc(), ValueProp.Move, null, null, ModifyDamageHookType.All, CardPreviewMode.None, out _);
        return Math.Max(0, (int)single) * attack.Repeats;
    }

    /// <summary>Per living enemy: total attack damage to the player (before block) and whether it has a hidden intent.</summary>
    public static IReadOnlyList<(Creature Enemy, int Damage, bool Unknown)> EnemyDamage(CombatState state, Player me)
    {
        var result = new List<(Creature, int, bool)>();
        foreach (var enemy in state.Enemies.Where(e => e.IsAlive && e.Monster != null))
        {
            if (Dot(enemy).Forecast.Outcome == DotOutcome.DiesBeforeActing) continue; // poison kills it before it attacks
            int damage = 0;
            bool unknown = false;
            foreach (var intent in enemy.Monster!.NextMove.Intents)
            {
                if (intent is AttackIntent attack) damage += AttackOn(me, attack, enemy, state);
                else if (intent is HiddenIntent or UnknownIntent) unknown = true;
            }
            result.Add((enemy, damage, unknown));
        }
        return result;
    }

    /// <summary>Living enemies with poison or doom and what these will do on the enemy's next turn.</summary>
    public static IReadOnlyList<(Creature Enemy, int Poison, int Doom, DotForecast Forecast)> Dots(CombatState state) =>
        state.Enemies.Where(e => e.IsAlive && !e.HpDisplay.IsInfinite())
            .Select(e => { var (p, d, f) = Dot(e); return (e, p, d, f); })
            .Where(x => x.f.Outcome != DotOutcome.None).ToList();

    private static (int Poison, int Doom, DotForecast Forecast) Dot(Creature enemy)
    {
        int poison = enemy.GetPower<PoisonPower>()?.CalculateTotalDamageNextTurn() ?? 0;
        int doom = enemy.GetPowerAmount<DoomPower>();
        return (poison, doom, enemy.HpDisplay.IsInfinite() ? new(DotOutcome.None, 0) : DotForecast.Compute(enemy.CurrentHp, poison, doom));
    }

    /// <summary>Block the player gains by just ending the turn: Plating, Frost orbs, Orichalcum, Cloak Clasp. All of it lands before enemies act.</summary>
    public static int EndTurnBlock(CombatState state, Player me)
    {
        var creature = me.Creature;
        int total = 0;
        void Gain(decimal amount) => total += (int)Math.Max(0, Hook.ModifyBlock(state, creature, amount, ValueProp.Unpowered, null, null, out _));

        if (creature.GetPower<PlatingPower>() is { } plating) Gain(plating.Amount);
        foreach (var frost in me.PlayerCombatState!.OrbQueue.Orbs.OfType<FrostOrb>()) Gain(frost.PassiveVal);
        foreach (var relic in me.Relics)
        {
            if (relic is Orichalcum or FakeOrichalcum && creature.Block <= 0) Gain(relic.DynamicVars.Block.BaseValue);
            else if (relic is CloakClasp) Gain(relic.DynamicVars.Block.BaseValue * PileType.Hand.GetPile(me).Cards.Count);
        }
        return total;
    }

    public static DamageSources Damage(CombatState state, Player me)
    {
        int blockable = 0, unblockable = 0, doom = 0, attack = 0;
        bool unknown = false;
        var extra = new Dictionary<string, TurnEndCost>();

        void List(string id, Texture2D icon, int amount, bool isLoss)
            => extra[id] = new TurnEndCost(id, icon, (extra.GetValueOrDefault(id)?.Amount ?? 0) + amount, isLoss);

        void Add(string id, Texture2D icon, int amount, bool isBlockable)
        {
            if (amount <= 0) return;
            if (isBlockable) blockable += amount; else unblockable += amount;
            List(id, icon, amount, true);
        }

        // Enemy attacks (counted in the main total, not listed as "extra").
        foreach (var (_, damage, isUnknown) in EnemyDamage(state, me))
        {
            blockable += damage;
            attack += damage;
            unknown |= isUnknown;
        }

        // Cards in hand with an end-of-turn effect.
        foreach (var card in PileType.Hand.GetPile(me).Cards)
        {
            if (CardHints.HarmOf(card) is not { } harm) continue;
            if (harm.Damage > 0) Add("cards", UI.UiStyle.GameIcon("top_bar/top_bar_heart"), harm.Damage, harm.Blockable);
            if (harm.Debuff != null) List(harm.Debuff.Id.Entry + " stacks", harm.Debuff.Icon, harm.DebuffAmount, false);
            if (harm.Gold > 0) List("gold", UI.UiStyle.GameIcon("top_bar/top_bar_gold"), harm.Gold, true);
        }

        // Powers on me.
        foreach (var power in me.Creature.Powers)
        {
            switch (power)
            {
                case ConstrictPower or DisintegrationPower or MagicBombPower:
                    Add(power.Id.Entry, power.Icon, power.Amount, true);
                    break;
                case DemisePower:
                    Add(power.Id.Entry, power.Icon, power.Amount, false);
                    break;
                case PoisonPower poison:
                    Add(power.Id.Entry, power.Icon, poison.CalculateTotalDamageNextTurn(), false);
                    break;
                case CrimsonMantlePower or InfernoPower:
                    Add(power.Id.Entry, power.Icon, (int)power.DynamicVars["SelfDamage"].BaseValue, false);
                    break;
                case DoomPower:
                    doom = power.Amount;
                    break;
            }
        }

        // Osty takes the unblocked part of enemy attacks until it dies (DieForYouPower).
        int petHp = me.IsOstyAlive ? me.Osty!.CurrentHp : 0;
        return new DamageSources(blockable, unblockable, unknown, doom,
            extra.Values.OrderByDescending(c => c.IsLoss).ThenByDescending(c => c.Amount).ToList(), attack, petHp);
    }
}
