using Godot;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Cards;
using MegaCrit.Sts2.Core.Models.Orbs;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.MonsterMoves.Intents;
using SpireHelper.SpireHelperCode.Game;
using SpireHelper.SpireHelperCode.Logic;

namespace SpireHelper.SpireHelperCode.Coop;

/// <summary>Whom the effect lands on: enemies, the teammates of the player holding the card, or the holder (a power that works with the team).</summary>
public enum EffectSide { Enemy, Ally, Holder }

/// <summary><see cref="Power"/> is the canonical power behind the effect, or null for plain block, energy, cards and the like.</summary>
public record TeamEffect(string Id, EffectSide Side, Texture2D Icon, int Amount, bool IsLoss, PowerModel? Power, CardModel Card)
{
    public IEnumerable<IHoverTip> Tips => Power?.HoverTips ?? new[] { HoverTipFactory.FromCard(Card) };
}

/// <summary>
/// What teammates hold in hand that matters to the rest of the party: debuffs for enemies, gifts to allies and co-op cards.
/// Debuffs that only pay off for whoever applied them (Poison, Doom, Strangle...) are left out.
/// </summary>
public static class TeammateEffects
{
    private static readonly string[] First = { EnemyId(ModelDb.GetId(typeof(VulnerablePower)).Entry), EnemyId(ModelDb.GetId(typeof(WeakPower)).Entry) };

    private const string BlockGift = "2-BLOCK";

    // Ids sort by side: debuffs first, then gifts, then the holder's own co-op cards.
    private static string EnemyId(string entry) => "1-" + entry;

    public static IReadOnlyList<Player> Teammates(ICombatState state) =>
        state.Players.Where(p => !LocalContext.IsMe(p) && p.Creature.IsAlive && p.PlayerCombatState != null).ToList();

    /// <summary>The effects in the player's hand, Vulnerable and Weak first; muted ones cannot be paid for right now.</summary>
    public static IReadOnlyList<(TeamEffect Effect, bool Muted)> Held(Player player)
    {
        var known = new Dictionary<string, TeamEffect>();
        var cards = new List<TagCard>();
        foreach (var card in PileType.Hand.GetPile(player).Cards)
        {
            if (card.Keywords.Contains(CardKeyword.Unplayable)) continue;
            var effects = Of(card);
            foreach (var e in effects) known.TryAdd(e.Id, e);
            cards.Add(new TagCard(effects.Select(e => new TagEffect(e.Id, e.Amount)).ToList(), player.PlayerCombatState!.HasEnoughResourcesFor(card, out _)));
        }
        return TeammateTags.Build(cards, First).Select(t => (known[t.Effect] with { Amount = t.Amount }, t.Muted)).ToList();
    }

    /// <summary>True while the local player holds a card that gives block to a teammate (Lift, Rally...).</summary>
    public static bool CanBlockForAlly(Player me) =>
        PileType.Hand.GetPile(me).Cards.Any(c => Of(c).Any(e => e.Id == BlockGift));

    public static IReadOnlyList<TeamEffect> Of(CardModel card)
    {
        var result = new List<TeamEffect>();
        var hits = CardHints.Applies(card);
        foreach (var power in CardHints.EnemyDebuffs(card).Where(HelpsParty))
        {
            var hit = hits.FirstOrDefault(h => !h.ToOwner && h.Power == power.GetType());
            // A buff such as Strength is here because the enemy loses it.
            result.Add(new(EnemyId(power.Id.Entry), EffectSide.Enemy, power.Icon, hit == null ? 0 : CardHints.StacksOf(card, hit),
                power.Type != PowerType.Debuff, power, card));
        }

        bool toAllies = card.TargetType is TargetType.AnyAlly or TargetType.AllAllies;
        bool coop = card.MultiplayerConstraint == CardMultiplayerConstraint.MultiplayerOnly;
        if (toAllies || coop)
            foreach (var hit in hits)
            {
                if (CardHints.Canonical(hit.Power) is not { } power || CardDebuffScan.IsDebuff(power, hit.Negative)) continue;
                if (hit.ToOwner ? !coop : !toAllies) continue;
                result.Add(new((hit.ToOwner ? "3-" : "2-") + power.Id.Entry, hit.ToOwner ? EffectSide.Holder : EffectSide.Ally, power.Icon,
                    power.StackType == PowerStackType.Single ? 0 : CardHints.StacksOf(card, hit), false, power, card));
            }
        result.AddRange(PlainGifts(card));

        // Other co-op cards (Gang Up, Mimic...) have no power to show, so the card's picture stands for them.
        if (card is Whistle) result.Add(new(EnemyId("STUN"), EffectSide.Enemy, Load("atlases/intent_atlas.sprites/intent_stun.tres"), 0, false, null, card));
        if (result.Count == 0 && coop) result.Add(new("3-CARD-" + card.Id.Entry, EffectSide.Holder, card.Portrait, 0, false, null, card));
        return result;
    }

    /// <summary>Gifts that are commands rather than powers. Icons are the game's own, some borrowed from its "next turn" powers; the tip is the card itself.</summary>
    private static IEnumerable<TeamEffect> PlainGifts(CardModel card)
    {
        var vars = card.DynamicVars;
        return card switch
        {
            BelieveInYou or EnergySurge => new[] { Energy() },
            Constellation => new[] { Energy(), Draw(), Block(vars.Block.IntValue) },
            HuddleUp => new[] { Draw() },
            Lift or Rally => new[] { Block(vars.Block.IntValue) },
            DemonicShield => new[] { Block(card.Owner.Creature.Block) },
            Ignition => new[] { Gift("PLASMA", ModelDb.Orb<PlasmaOrb>().Icon, 0) },
            LegionOfBone => new[] { Gift("SUMMON", Icon<SummonNextTurnPower>(), vars.Summon.IntValue) },
            _ => Array.Empty<TeamEffect>(),
        };

        TeamEffect Energy() => Gift("ENERGY", Icon<EnergyNextTurnPower>(), vars.Energy.IntValue);
        TeamEffect Draw() => Gift("DRAW", Icon<DrawCardsNextTurnPower>(), vars.Cards.IntValue);
        TeamEffect Block(int amount) => Gift(BlockGift[2..], Load("ui/combat/block.png"), amount);
        TeamEffect Gift(string id, Texture2D icon, int amount) => new("2-" + id, EffectSide.Ally, icon, amount, false, null, card);
        Texture2D Icon<T>() where T : PowerModel => ModelDb.Power<T>().Icon;
    }

    private static Texture2D Load(string image) => ResourceLoader.Load<Texture2D>("res://images/" + image, null, ResourceLoader.CacheMode.Reuse);

    /// <summary>Poison and Doom scale with their own builds; per-applier debuffs, Conqueror and Hang react only to the applier's cards.</summary>
    private static bool HelpsParty(PowerModel power) =>
        power is not (PoisonPower or DoomPower or ConquerorPower or HangPower) && power.InstanceType != PowerInstanceType.InstancedPerApplier;

    /// <summary>
    /// Why it may pay to let a teammate go first with this card: they can apply Vulnerable before your attack, or Weak
    /// before you spend on Block, and some enemy does not have it yet.
    /// </summary>
    public static IReadOnlyList<PowerModel> WorthWaitingFor(CardModel card, ICombatState state, IReadOnlyList<PowerModel> offered)
    {
        var result = new List<PowerModel>();
        if (offered.Count == 0) return result;
        var own = CardHints.EnemyDebuffs(card);
        var enemies = state.HittableEnemies;
        if (card.Type == CardType.Attack && offered.FirstOrDefault(p => p is VulnerablePower) is { } vulnerable
            && !own.Any(p => p is VulnerablePower) && enemies.Any(e => !e.HasPower<VulnerablePower>()))
            result.Add(vulnerable);
        if (card.GainsBlock && offered.FirstOrDefault(p => p is WeakPower) is { } weak && !own.Any(p => p is WeakPower)
            && enemies.Any(e => !e.HasPower<WeakPower>() && e.Monster?.NextMove.Intents.Any(i => i is AttackIntent) == true))
            result.Add(weak);
        return result;
    }
}
