using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.MonsterMoves.Intents;
using SpireHelper.SpireHelperCode.Game;
using SpireHelper.SpireHelperCode.Logic;

namespace SpireHelper.SpireHelperCode.Coop;

/// <summary>Debuffs teammates hold in hand that matter to the rest of the party. Poison and doom only help whoever stacks them, so they are left out.</summary>
public static class TeammateDebuffs
{
    private static readonly string[] First = { Id<VulnerablePower>(), Id<WeakPower>() };

    public static IReadOnlyList<Player> Teammates(ICombatState state) =>
        state.Players.Where(p => !LocalContext.IsMe(p) && p.Creature.IsAlive && p.PlayerCombatState != null).ToList();

    /// <summary>The debuffs in the player's hand, Vulnerable and Weak first; muted ones cannot be paid for right now.</summary>
    public static IReadOnlyList<(PowerModel Power, bool Muted)> Held(Player player)
    {
        var powers = new Dictionary<string, PowerModel>();
        var cards = new List<TagCard>();
        foreach (var card in PileType.Hand.GetPile(player).Cards)
        {
            if (card.Keywords.Contains(CardKeyword.Unplayable)) continue;
            var shared = CardHints.EnemyDebuffs(card).Where(p => p is not (PoisonPower or DoomPower)).ToList();
            foreach (var power in shared) powers[power.Id.Entry] = power;
            cards.Add(new TagCard(shared.Select(p => p.Id.Entry).ToList(), CombatReader.CostOf(card)));
        }
        return TeammateTags.Build(cards, player.PlayerCombatState!.Energy, First).Select(t => (powers[t.Effect], t.Muted)).ToList();
    }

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

    private static string Id<T>() where T : PowerModel => ModelDb.GetId(typeof(T)).Entry;
}
