using System.Reflection;
using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.MonsterMoves.Intents;
using MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using SpireHelper.SpireHelperCode.Game;

namespace SpireHelper.SpireHelperCode.Patches;

/// <summary>
/// The game's hover tip on a debuff / status / card-debuff intent only says "this enemy will debuff you". When such
/// an intent is hovered we also show the game's own tips for the powers (Weak, Frail, ...) or the status cards
/// (Dazed, Slimed, ...) the move applies, found by reading the move's code (IntentMoveScan). Display only: the
/// move itself is untouched. If nothing is found, the game's tip is shown exactly as before.
/// </summary>
[HarmonyPatch(typeof(NIntent), "OnHovered")]
public static class IntentDebuffTipsPatch
{
    private static readonly AccessTools.FieldRef<NIntent, Creature> Owner = AccessTools.FieldRefAccess<NIntent, Creature>("_owner");
    private static readonly AccessTools.FieldRef<NIntent, IEnumerable<Creature>> Targets = AccessTools.FieldRefAccess<NIntent, IEnumerable<Creature>>("_targets");
    private static readonly AccessTools.FieldRef<NIntent, AbstractIntent> Intent = AccessTools.FieldRefAccess<NIntent, AbstractIntent>("_intent");
    private static readonly AccessTools.FieldRef<MoveState, Func<IReadOnlyList<Creature>, Task>> OnPerform =
        AccessTools.FieldRefAccess<MoveState, Func<IReadOnlyList<Creature>, Task>>("_onPerform");

    private static readonly Dictionary<MethodInfo, List<(Type Type, bool OnTargets)>> Scanned = new();

    public static bool Prefix(NIntent __instance)
    {
        if (!SpireHelperConfig.ShowIntentDebuffs) return true;
        try
        {
            var intent = Intent(__instance);
            if (intent is not (DebuffIntent or CardDebuffIntent or StatusIntent) || !intent.HasIntentTip) return true;
            var owner = Owner(__instance);
            var extra = ExtraTips(owner, intent);
            if (extra.Count == 0) return true;
            var tips = new List<IHoverTip> { intent.GetHoverTip(Targets(__instance), owner) };
            tips.AddRange(extra);
            NCombatRoom.Instance?.GetCreatureNode(owner)?.ShowHoverTips(tips);
            return false;
        }
        catch (Exception e)
        {
            MainFile.Log($"intent debuff tips failed: {e.Message}");
            return true;
        }
    }

    private static List<IHoverTip> ExtraTips(Creature owner, AbstractIntent intent)
    {
        var tips = new List<IHoverTip>();
        var move = owner.Monster?.NextMove;
        if (move == null || !move.Intents.Contains(intent)) return tips;
        var method = OnPerform(move).Method;
        if (!Scanned.TryGetValue(method, out var types)) Scanned[method] = types = IntentMoveScan.ModelTypes(method);
        var cards = intent is StatusIntent;
        foreach (var (type, onTargets) in types)
        {
            if (!ModelDb.Contains(type)) continue;
            switch (ModelDb.GetById<AbstractModel>(ModelDb.GetId(type)))
            {
                case PowerModel { IsVisible: true } power when !cards && (onTargets || power.Type == PowerType.Debuff):
                    tips.Add(HoverTipFactory.FromPower(power));
                    break;
                case CardModel { Type: CardType.Status or CardType.Curse } card when cards:
                    tips.Add(HoverTipFactory.FromCard(card));
                    break;
            }
        }
        return tips;
    }
}
