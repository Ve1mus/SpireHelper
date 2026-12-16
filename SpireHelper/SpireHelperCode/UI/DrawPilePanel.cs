using Godot;
using SpireHelper.SpireHelperCode.Logic;

namespace SpireHelper.SpireHelperCode.UI;

/// <summary>Draw pile grouped by card; never in the real draw order. Sits above the energy orb and grows upward.
/// Shows every card: when the list does not fit under the top bar, the font shrinks (down to MinFont) for the rest of the combat.</summary>
public partial class DrawPilePanel : PanelContainer
{
    private const float Width = 190;
    private const float Gap = 8;
    private const float LeftX = 12;
    private const float TopLimit = 120; // below the top bar and relic row at 1080p
    private const int MaxFont = 17;
    private const int MinFont = 11;

    private int _font = MaxFont;

    private readonly VBoxContainer _box = new() { MouseFilter = MouseFilterEnum.Ignore };
    private string _signature = "";

    public DrawPilePanel()
    {
        MouseFilter = MouseFilterEnum.Ignore;
        CustomMinimumSize = new Vector2(Width, 0);
        AddThemeStyleboxOverride("panel", new StyleBoxFlat
        {
            BgColor = new Color("#0E0A06", 0.55f),
            BorderColor = new Color("#5A4526"),
            BorderWidthLeft = 1, BorderWidthRight = 1, BorderWidthTop = 1, BorderWidthBottom = 1,
            CornerRadiusTopLeft = 4, CornerRadiusTopRight = 4, CornerRadiusBottomLeft = 4, CornerRadiusBottomRight = 4,
            ContentMarginLeft = 8, ContentMarginRight = 8, ContentMarginTop = 8, ContentMarginBottom = 8,
        });
        _box.AddThemeConstantOverride("separation", 2);
        AddChild(_box);
    }

    public void Refresh(IReadOnlyList<CardInfo> cards)
    {
        var visible = DrawPileSummary.Summarize(cards);
        string signature = $"{Loc.Language}|{cards.Count}|{_font}|{string.Join(";", visible)}";
        if (signature == _signature) return;
        _signature = signature;

        foreach (var child in _box.GetChildren())
        {
            _box.RemoveChild(child);
            child.QueueFree();
        }

        _box.AddChild(UiStyle.MakeLabel(18, UiStyle.Gold).WithText(Loc.F("SPIREHELPER.ui.draw_pile_n", ("n", cards.Count))));
        if (visible.Count == 0)
            _box.AddChild(UiStyle.MakeLabel(_font, UiStyle.Muted).WithText(Loc.Get("SPIREHELPER.ui.draw_pile_empty")));

        DrawPileLine? previous = null;
        foreach (var line in visible)
        {
            // Unplayable and X-cost cards (cost < 0) form one group at the end.
            if (previous != null && Math.Max(previous.Cost, -1) != Math.Max(line.Cost, -1)) _box.AddChild(Separator());
            previous = line;
            _box.AddChild(Row(line, _font));
        }
        ResetSize();
    }

    private static Control Row(DrawPileLine line, int font)
    {
        var row = new HBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
        row.AddThemeConstantOverride("separation", 8);
        var cost = UiStyle.MakeLabel(font, UiStyle.Cost).WithText(line.Cost < 0 ? "–" : line.Cost.ToString());
        cost.CustomMinimumSize = new Vector2(16, 0);
        cost.HorizontalAlignment = HorizontalAlignment.Center;
        var name = UiStyle.MakeLabel(font, UiStyle.Cream).WithText(line.Count > 1 ? $"{line.Name} ×{line.Count}" : line.Name);
        name.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        name.ClipText = true;
        row.AddChild(cost);
        row.AddChild(name);
        return row;
    }

    private static ColorRect Separator() => new()
    {
        Color = new Color("#3A2C18"),
        CustomMinimumSize = new Vector2(0, 1),
        MouseFilter = MouseFilterEnum.Ignore,
    };

    /// <summary>Bottom edge Gap above the energy orb (it animates, so called every frame); shrinks the font when too tall.</summary>
    public void Reposition(Control overlay, Control anchor)
    {
        float bottom = anchor.GetGlobalRect().Position.Y - Gap;
        float available = bottom - TopLimit;
        if (Size.Y > available && _font > MinFont) { _font--; _signature = ""; }
        Position = new Vector2(LeftX, bottom - Size.Y) - overlay.GlobalPosition;
    }
}

internal static class LabelExtensions
{
    public static Label WithText(this Label label, string text)
    {
        label.Text = text;
        return label;
    }
}
