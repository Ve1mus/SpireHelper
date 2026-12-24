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
/// Hover hint on the map: max elites / rest sites / shops / ? / treasures / fights on one path from the point to the end.
/// NMapPoint.OnFocus fires for mouse hover and controller focus; every point subclass calls base.OnFocus().
/// </summary>
[HarmonyPatch(typeof(NMapPoint), "OnFocus")]
public static class MapHintFocusPatch
{
    public static void Postfix(NMapPoint __instance) => MapHint.ShowFor(__instance);
}

[HarmonyPatch(typeof(NMapPoint), "OnUnfocus")]
public static class MapHintUnfocusPatch
{
    public static void Postfix(NMapPoint __instance) => MapHint.HideFor(__instance);
}

public partial class MapHint : Control
{
    private const string NodeName = "SpireHelperMapHint";
    private const float ViewportMargin = 8;
    private const float PointGap = 10;
    private const float TooltipWidth = 510;
    private const float IconSize = 44;
    private PanelContainer? _panel;

    public static void ShowFor(NMapPoint node)
    {
        HideFor(node);
        if (node.Point == null) return;
        var lines = new List<string>();
        Control? route = SpireHelperConfig.ShowMapHint ? RouteColumn(node) : null;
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
        if (route == null && lines.Count == 0) return;
        var stats = lines.Count > 0 ? string.Join("\n", lines) : null;

        var hint = new MapHint { Name = NodeName, MouseFilter = MouseFilterEnum.Ignore };
        node.AddChild(hint);
        hint._panel = UiStyle.AddBadge(hint, "Panel", stats, HintTone.Map, TooltipWidth, top: route);
        hint.PlacePanel(node);
        UiStyle.PopIn(hint._panel, 0.18);
    }

    /// <summary>
    /// One row per room type: the map's own icon and the best count on a path from the point to the boss.
    /// A count equal to the best among the points the player can enter next is highlighted, a zero is dimmed.
    /// </summary>
    private static Control RouteColumn(NMapPoint node)
    {
        var memo = new Dictionary<MapPoint, PathCounts>();
        PathCounts Counts(MapPoint p) => MapPaths.Compute(p, Room, q => q.Children, memo);
        // All map points are siblings under one container.
        var next = node.GetParent()?.GetChildren().OfType<NMapPoint>()
            .Where(n => n.State == MapPointState.Travelable && n.Point != null).Select(n => Counts(n.Point)) ?? Enumerable.Empty<PathCounts>();
        var column = new VBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
        column.AddThemeConstantOverride("separation", 2);
        foreach (var (room, count, best) in MapPaths.Rows(Counts(node.Point), MapPaths.BestOf(next)))
        {
            if (room == MapRoom.Monster && !SpireHelperConfig.ShowMapFights) continue;
            var row = new HBoxContainer { MouseFilter = MouseFilterEnum.Ignore, Modulate = new Color(1, 1, 1, count == 0 ? 0.35f : 1) };
            row.AddThemeConstantOverride("separation", 8);
            row.AddChild(new TextureRect
            {
                Texture = ResourceLoader.Load<Texture2D>(NNormalMapPoint.IconPath(NNormalMapPoint.IconName(PointType(room))), null, ResourceLoader.CacheMode.Reuse),
                CustomMinimumSize = new Vector2(IconSize, IconSize),
                ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
                StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
                MouseFilter = MouseFilterEnum.Ignore,
            });
            var number = UiStyle.MakeLabel(28, best ? UiStyle.InkHighlight : UiStyle.Ink);
            number.AddThemeConstantOverride("outline_size", 0);
            number.Text = count.ToString();
            number.VerticalAlignment = VerticalAlignment.Center;
            row.AddChild(number);
            column.AddChild(row);
        }
        return column;
    }

    private static MapPointType PointType(MapRoom room) => room switch
    {
        MapRoom.Elite => MapPointType.Elite,
        MapRoom.RestSite => MapPointType.RestSite,
        MapRoom.Shop => MapPointType.Shop,
        MapRoom.Treasure => MapPointType.Treasure,
        MapRoom.Monster => MapPointType.Monster,
        _ => MapPointType.Unknown,
    };

    public override void _Process(double delta)
    {
        // The focused point can move while the map scrolls.
        if (_panel != null && GetParent() is NMapPoint node) PlacePanel(node);
    }

    private void PlacePanel(NMapPoint node)
    {
        var panel = _panel!;
        var viewport = GetViewportRect();
        var point = node.GetGlobalTransformWithCanvas() * new Rect2(Vector2.Zero, node.Size);
        panel.Visible = viewport.Intersects(point);
        if (!panel.Visible) return;

        var transform = GetGlobalTransformWithCanvas();
        var bounds = transform * new Rect2(Vector2.Zero, panel.Size);
        var safe = viewport.Grow(-ViewportMargin);
        float x = point.GetCenter().X - bounds.Size.X / 2;
        float y = point.Position.Y - PointGap - bounds.Size.Y;
        if (y < safe.Position.Y && point.End.Y + PointGap + bounds.Size.Y <= safe.End.Y)
            y = point.End.Y + PointGap;
        x = Mathf.Clamp(x, safe.Position.X, Mathf.Max(safe.Position.X, safe.End.X - bounds.Size.X));
        y = Mathf.Clamp(y, safe.Position.Y, Mathf.Max(safe.Position.Y, safe.End.Y - bounds.Size.Y));
        panel.Position = transform.AffineInverse().BasisXform(new Vector2(x, y) - bounds.Position);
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

    public static void HideFor(NMapPoint node)
    {
        var hint = node.GetNodeOrNull(NodeName);
        if (hint == null) return;
        node.RemoveChild(hint);
        hint.QueueFree();
    }

    /// <summary>Every path ends with the same rest site in front of the boss, so it says nothing about the path and is not counted.</summary>
    private static bool IsGuaranteedRest(MapPoint p) => p.Children.Any(next =>
        next.PointType == MapPointType.Boss && next.parents.All(before => before.PointType == MapPointType.RestSite));

    private static MapRoom Room(MapPoint p) => p.PointType switch
    {
        MapPointType.Elite => MapRoom.Elite,
        MapPointType.RestSite => IsGuaranteedRest(p) ? MapRoom.Other : MapRoom.RestSite,
        MapPointType.Shop => MapRoom.Shop,
        MapPointType.Unknown => MapRoom.Unknown,
        MapPointType.Treasure => MapRoom.Treasure,
        MapPointType.Monster => MapRoom.Monster,
        _ => MapRoom.Other,
    };
}
