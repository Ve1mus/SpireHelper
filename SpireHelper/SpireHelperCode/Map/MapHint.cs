using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Entities.Merchant;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Hooks;
using MegaCrit.Sts2.Core.Map;
using MegaCrit.Sts2.Core.Nodes.Screens.Map;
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
        var extra = node.Point.PointType switch
        {
            MapPointType.Shop when SpireHelperConfig.ShowShopRemovePrice => RemovePriceLine(),
            MapPointType.Monster or MapPointType.Elite when SpireHelperConfig.ShowPotionChance => PotionLine(node.Point.PointType == MapPointType.Elite),
            _ => null,
        };
        if (extra != null) lines.Add(extra);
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
