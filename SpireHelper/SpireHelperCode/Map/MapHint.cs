using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Map;
using MegaCrit.Sts2.Core.Nodes.Screens.Map;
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
        if (!SpireHelperConfig.ShowMapHint || node.Point == null) return;
        var text = MapPaths.Format(MapPaths.Compute(node.Point, Room, p => p.Children, new Dictionary<MapPoint, PathCounts>()), Loc.Tr);
        if (text == null) return;

        var label = UiStyle.MakeLabel(20, UiStyle.Cream);
        label.Name = NodeName;
        label.Text = text;
        label.ZIndex = 100;
        label.Size = label.GetCombinedMinimumSize();
        // Centred above the point (control rect is the point's clickable area).
        label.Position = new Vector2((node.Size.X - label.Size.X) / 2, -label.Size.Y - 8);
        node.AddChild(label);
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
