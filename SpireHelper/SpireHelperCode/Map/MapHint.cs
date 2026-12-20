using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Entities.Merchant;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.RestSite;
using MegaCrit.Sts2.Core.Hooks;
using MegaCrit.Sts2.Core.Map;
using MegaCrit.Sts2.Core.Nodes.Screens.Map;
using MegaCrit.Sts2.Core.Odds;
using RoomType = MegaCrit.Sts2.Core.Rooms.RoomType;
using MegaCrit.Sts2.Core.Runs;
using SpireHelper.SpireHelperCode.Logic;
using SpireHelper.SpireHelperCode.UI;

namespace SpireHelper.SpireHelperCode.Map;

/// <summary>
/// Hover hint on the map: max elites / rest sites / shops / ? / treasures on one path from the point to the end.
/// NMapPoint.OnFocus fires for mouse hover and controller focus; every point subclass calls base.OnFocus().
/// </summary>
[HarmonyPatch(typeof(NMapPoint), "OnFocus")]
public static class MapHintFocusPatch
{
    public static void Postfix(NMapPoint __instance) => MapHint.Show(__instance);
}

[HarmonyPatch(typeof(NMapPoint), "OnUnfocus")]
public static class MapHintUnfocusPatch
{
    public static void Postfix(NMapPoint __instance) => MapHint.Hide(__instance);
}

public static class MapHint
{
    private const string NodeName = "SpireHelperMapHint";

    public static void Show(NMapPoint node)
    {
        Hide(node);
        if (node.Point == null) return;
        var lines = new List<string>();
        if (SpireHelperConfig.ShowMapHint)
        {
            var path = MapPaths.Format(MapPaths.Compute(node.Point, Room, p => p.Children, new Dictionary<MapPoint, PathCounts>()), Loc.Tr);
            if (path != null) lines.Add(path);
        }
        switch (node.Point.PointType)
        {
            case MapPointType.Shop when SpireHelperConfig.ShowShopRemovePrice:
                AddIfSet(lines, RemovePriceLine());
                break;
            case MapPointType.Monster or MapPointType.Elite:
                bool elite = node.Point.PointType == MapPointType.Elite;
                if (SpireHelperConfig.ShowPotionChance) AddIfSet(lines, PotionLine(elite));
                if (SpireHelperConfig.ShowRareCardChance) AddIfSet(lines, RareCardLine(elite));
                break;
            // The roll happens when the point is entered, so the odds are exact only for points the player can enter next.
            case MapPointType.Unknown when SpireHelperConfig.ShowUnknownRoomOdds && node.State == MapPointState.Travelable:
                AddIfSet(lines, UnknownOddsLine());
                break;
            case MapPointType.RestSite when SpireHelperConfig.ShowRestHeal:
                AddIfSet(lines, RestHealLine());
                break;
        }
        if (lines.Count == 0) return;
        var text = string.Join("\n", lines);

        var label = UiStyle.MakeLabel(20, UiStyle.Cream);
        label.Name = NodeName;
        label.Text = text;
        label.ZIndex = 100;
        label.Size = label.GetCombinedMinimumSize();
        // Centred above the point (control rect is the point's clickable area).
        label.Position = new Vector2((node.Size.X - label.Size.X) / 2, -label.Size.Y - 8);
        node.AddChild(label);
    }

    private static Player? LocalPlayer() =>
        LocalContext.GetMe((IPlayerCollection?)RunManager.Instance.DebugOnlyGetState());

    /// <summary>
    /// Card removal price. MerchantEntry.Cost applies merchant hooks (Membership Card, The Courier) only inside a
    /// MerchantRoom (and the map can be opened while the room is still the shop), so the base cost is read from the
    /// protected _cost field and the hook is applied by hand. The entry constructor only stores the player and calls CalcCost.
    /// </summary>
    private static string? RemovePriceLine()
    {
        try
        {
            var me = LocalPlayer();
            if (me == null) return null;
            var entry = new MerchantCardRemovalEntry(me);
            int gold = (int)Hook.ModifyMerchantPrice(me.RunState, me, entry, (int)AccessTools.Field(typeof(MerchantEntry), "_cost").GetValue(entry)!);
            return Loc.F("SPIREHELPER.map.remove_price", ("gold", gold));
        }
        catch (Exception e)
        {
            MainFile.Log($"remove price: {e.Message}");
            return null;
        }
    }

    private static string? PotionLine(bool elite)
    {
        try
        {
            var me = LocalPlayer();
            if (me == null) return null;
            bool forced = Hook.ShouldForcePotionReward(me.RunState, me, elite ? RoomType.Elite : RoomType.Monster);
            int pct = PotionOdds.Percent(me.PlayerOdds.PotionReward.CurrentValue, elite, forced);
            return Loc.F("SPIREHELPER.map.potion_chance", ("pct", pct));
        }
        catch (Exception e)
        {
            MainFile.Log($"potion chance: {e.Message}");
            return null;
        }
    }

    private static void AddIfSet(List<string> lines, string? line)
    {
        if (line != null) lines.Add(line);
    }

    /// <summary>
    /// Chance of at least one Rare in the next fight's card reward. Monster and elite rewards roll rarity through
    /// CardRarityOdds.Roll (CardFactory.RollForRarity), which moves the offset after every card.
    /// </summary>
    private static string? RareCardLine(bool elite)
    {
        try
        {
            var me = LocalPlayer();
            if (me == null) return null;
            var odds = me.PlayerOdds.CardRarity;
            int pct = RareCardOdds.Percent(odds.CurrentValue, elite ? CardRarityOdds.EliteRareOdds : CardRarityOdds.RegularRareOdds, odds.RarityGrowth);
            return Loc.F("SPIREHELPER.map.rare_chance", ("pct", pct));
        }
        catch (Exception e)
        {
            MainFile.Log($"rare chance: {e.Message}");
            return null;
        }
    }

    /// <summary>
    /// Room odds of an Unknown point, built exactly like RunManager.EnterMapPointInternal + UnknownMapPointOdds.Roll
    /// up to the dice roll: blacklist, room-type hook, then the running totals. The roll itself is never made.
    /// </summary>
    private static string? UnknownOddsLine()
    {
        try
        {
            var me = LocalPlayer();
            if (me == null) return null;
            var run = me.RunState;
            int unknownVisited = run.MapPointHistory.SelectMany(l => l).Count(p => p.MapPointType == MapPointType.Unknown);
            var forced = UnknownRoomOdds.FirstRunOverride(run.UnlockState.NumberOfRuns, unknownVisited);
            List<(UnknownRoom Room, int Pct)> result;
            if (forced != null) result = new() { (forced.Value, 100) };
            else
            {
                var o = run.Odds.UnknownMapPoint;
                var nonEvent = new List<(UnknownRoom, float)>
                {
                    (UnknownRoom.Monster, o.MonsterOdds), (UnknownRoom.Elite, o.EliteOdds),
                    (UnknownRoom.Treasure, o.TreasureOdds), (UnknownRoom.Shop, o.ShopOdds),
                };
                var blacklist = RunManager.BuildRoomTypeBlacklist(run.CurrentMapPointHistoryEntry, run.CurrentMapPoint?.Children ?? new HashSet<MapPoint>());
                IReadOnlySet<RoomType> types = new[] { RoomType.Monster, RoomType.Elite, RoomType.Treasure, RoomType.Shop, RoomType.Event }
                    .Except(blacklist).ToHashSet();
                types = Hook.ModifyUnknownMapPointRoomTypes(run, types);
                var allowed = types.Select(t => (UnknownRoom)(int)t).ToHashSet();
                result = UnknownRoomOdds.Compute(nonEvent, allowed);
            }
            return result.Count == 0 ? null : UnknownRoomOdds.Format(result, Loc.Tr);
        }
        catch (Exception e)
        {
            MainFile.Log($"unknown odds: {e.Message}");
            return null;
        }
    }

    /// <summary>Heal at a rest site from the current HP; GetHealAmount already applies Hook.ModifyRestSiteHealAmount.</summary>
    private static string? RestHealLine()
    {
        try
        {
            var me = LocalPlayer();
            if (me == null) return null;
            var (healed, hp) = RestHeal.Apply(HealRestSiteOption.GetHealAmount(me), me.Creature.CurrentHp, me.Creature.MaxHp);
            return Loc.F("SPIREHELPER.map.rest_heal", ("heal", healed), ("hp", hp), ("max", me.Creature.MaxHp));
        }
        catch (Exception e)
        {
            MainFile.Log($"rest heal: {e.Message}");
            return null;
        }
    }

    public static void Hide(NMapPoint node) => node.GetNodeOrNull(NodeName)?.QueueFree();

    private static MapRoom Room(MapPoint p) => p.PointType switch
    {
        MapPointType.Elite => MapRoom.Elite,
        MapPointType.RestSite => MapRoom.RestSite,
        MapPointType.Shop => MapRoom.Shop,
        MapPointType.Unknown => MapRoom.Unknown,
        MapPointType.Treasure => MapRoom.Treasure,
        _ => MapRoom.Other,
    };
}
