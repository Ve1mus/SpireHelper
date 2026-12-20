using Godot;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Runs;
using SpireHelper.SpireHelperCode.Logic;
using SpireHelper.SpireHelperCode.UI;

namespace SpireHelper.SpireHelperCode.Rewards;

/// <summary>Loads archetypes.json from the mod pck once; any failure is logged once and recommendations stay off.</summary>
public static class ArchetypeStore
{
    private const string DataPath = "res://SpireHelper/data/archetypes.json";
    private const float CardBadgeWidth = 280;
    private static ArchetypeData? _data;
    private static bool _loaded;

    /// <summary>Build path of the local player's current deck, or null when the feature is off or unavailable.</summary>
    public static Archetypes? ForMe()
    {
        if (!SpireHelperConfig.ShowRecommendations) return null;
        var data = Load();
        if (data == null) return null;
        try
        {
            var me = LocalContext.GetMe((IPlayerCollection?)RunManager.Instance.DebugOnlyGetState());
            return me == null ? null : new Archetypes(data, me.Character.Id.Entry, me.Deck.Cards.Select(c => c.Id.Entry), Loc.Tr);
        }
        catch (Exception e)
        {
            MainFile.Log($"recommendations: no local player ({e.Message})");
            return null;
        }
    }

    public static Label? MakeLabel(Recommendation? rec, int size)
    {
        if (rec == null) return null;
        var label = UiStyle.MakeLabel(size, rec.Color switch
        {
            RecColor.Gold => UiStyle.Gold,
            RecColor.Cream => UiStyle.Cream,
            _ => UiStyle.Muted,
        });
        label.Text = rec.Text;
        label.ZIndex = 100;
        label.Size = label.GetCombinedMinimumSize();
        return label;
    }

    public static PanelContainer? AddCardBadge(Control owner, string name, Recommendation? recommendation, string? copies = null)
    {
        if (recommendation == null && copies == null) return null;
        var tone = recommendation switch
        {
            { Stars: >= 2 } => HintTone.Priority,
            { Stars: 1 } => HintTone.InBuild,
            { Color: RecColor.Muted } => HintTone.OffBuild,
            _ => HintTone.Neutral,
        };
        return UiStyle.AddBadge(owner, name, recommendation?.Text ?? copies!, tone, CardBadgeWidth,
            recommendation != null ? copies : null);
    }

    /// <summary>
    /// Detach before freeing: a hint only queued for deletion keeps its name until the frame ends, so a new hint added
    /// in the same frame would be renamed by Godot and never found again.
    /// </summary>
    public static void RemoveHint(Node owner, string name)
    {
        var old = owner.GetNodeOrNull(name);
        if (old == null) return;
        owner.RemoveChild(old);
        old.QueueFree();
    }

    private static ArchetypeData? Load()
    {
        if (_loaded) return _data;
        _loaded = true;
        try
        {
            using var file = Godot.FileAccess.Open(DataPath, Godot.FileAccess.ModeFlags.Read)
                ?? throw new IOException($"cannot open {DataPath}: {Godot.FileAccess.GetOpenError()}");
            _data = ArchetypeData.Parse(file.GetAsText());
        }
        catch (Exception e)
        {
            MainFile.Log($"recommendations disabled, archetypes.json not loaded: {e.Message}");
        }
        return _data;
    }
}
