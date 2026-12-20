using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.HoverTips;
using MegaCrit.Sts2.Core.Nodes.Multiplayer;

namespace SpireHelper.SpireHelperCode.Coop;

/// <summary>
/// A teammate's potions as small icons in their row of the left player list (NMultiplayerPlayerState), with the game's
/// own potion hover tip on mouse-over. The local player's row is skipped: their potions are in the top bar.
/// The row's Hitbox button is resized over the whole TopInfoContainer and swallows mouse events, so hover is
/// detected by hit-testing the icons against the mouse position every frame.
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
    private readonly List<(TextureRect Icon, PotionModel Potion)> _icons = new();
    private TextureRect? _hovered;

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
        UpdateHover();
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
            SetHovered(null, null);
            _icons.Clear();
            foreach (var child in GetChildren()) child.QueueFree();
            foreach (var potion in potions)
            {
                var icon = new TextureRect
                {
                    Texture = potion.Image,
                    CustomMinimumSize = new Vector2(IconSize, IconSize),
                    ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
                    StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
                    MouseFilter = MouseFilterEnum.Ignore,
                };
                icon.TreeExiting += () => NHoverTipSet.Remove(icon);
                _icons.Add((icon, potion));
                AddChild(icon);
            }
        }
        catch (Exception e)
        {
            MainFile.Log($"teammate potions: {e.Message}");
        }
    }

    private void UpdateHover()
    {
        if (!IsVisibleInTree())
        {
            SetHovered(null, null);
            return;
        }
        var mouse = GetGlobalMousePosition();
        foreach (var (icon, potion) in _icons)
        {
            if (!icon.GetGlobalRect().HasPoint(mouse)) continue;
            if (icon != _hovered) SetHovered(icon, potion);
            return;
        }
        SetHovered(null, null);
    }

    private void SetHovered(TextureRect? icon, PotionModel? potion)
    {
        if (icon == _hovered) return;
        if (_hovered != null && IsInstanceValid(_hovered)) NHoverTipSet.Remove(_hovered);
        _hovered = icon;
        if (icon != null && potion != null)
            NHoverTipSet.CreateAndShow(icon, potion.HoverTips)?.SetAlignmentBelow(icon.GlobalPosition + new Vector2(0, icon.Size.Y + 8));
    }
}
