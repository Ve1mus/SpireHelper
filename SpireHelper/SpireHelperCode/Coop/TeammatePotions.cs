using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Nodes.HoverTips;
using MegaCrit.Sts2.Core.Nodes.Multiplayer;

namespace SpireHelper.SpireHelperCode.Coop;

/// <summary>
/// A teammate's potions as small icons in their row of the left player list (NMultiplayerPlayerState), with the game's
/// own potion hover tip on mouse-over. The local player's row is skipped: their potions are in the top bar.
/// </summary>
[HarmonyPatch(typeof(NMultiplayerPlayerState), nameof(NMultiplayerPlayerState._Ready))]
public static class TeammatePotionsPatch
{
    public static void Postfix(NMultiplayerPlayerState __instance)
    {
        try
        {
            if (LocalContext.IsMe(__instance.Player)) return;
            __instance.GetNode<HBoxContainer>("TopInfoContainer").AddChild(new TeammatePotions(__instance.Player));
        }
        catch (Exception e)
        {
            MainFile.Log($"teammate potions: {e.Message}");
        }
    }
}

public partial class TeammatePotions : HBoxContainer
{
    private const double RefreshSeconds = 0.5;
    private const float IconSize = 36;

    private readonly Player _player;
    private string _signature = "";
    private double _sinceRefresh = RefreshSeconds;

    public TeammatePotions(Player player)
    {
        _player = player;
        Name = "SpireHelperTeammatePotions";
        MouseFilter = MouseFilterEnum.Ignore;
        AddThemeConstantOverride("separation", 2);
    }

    public override void _Process(double delta)
    {
        Visible = SpireHelperConfig.ShowTeammatePotions;
        if (!Visible) return;
        _sinceRefresh += delta;
        if (_sinceRefresh < RefreshSeconds) return;
        _sinceRefresh = 0;
        try
        {
            var potions = _player.Potions.ToList();
            var signature = string.Join(",", potions.Select(p => p.Id.Entry));
            if (signature == _signature) return;
            _signature = signature;
            foreach (var child in GetChildren())
            {
                NHoverTipSet.Remove((Control)child);
                child.QueueFree();
            }
            foreach (var potion in potions)
            {
                var icon = new TextureRect
                {
                    Texture = potion.Image,
                    CustomMinimumSize = new Vector2(IconSize, IconSize),
                    ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
                    StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
                    MouseFilter = MouseFilterEnum.Stop,
                };
                icon.MouseEntered += () =>
                    NHoverTipSet.CreateAndShow(icon, potion.HoverTips)?.SetAlignmentBelow(icon.GlobalPosition + new Vector2(0, icon.Size.Y + 8));
                icon.MouseExited += () => NHoverTipSet.Remove(icon);
                icon.TreeExiting += () => NHoverTipSet.Remove(icon);
                AddChild(icon);
            }
        }
        catch (Exception e)
        {
            MainFile.Log($"teammate potions: {e.Message}");
        }
    }
}
