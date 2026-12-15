using Godot;
using SpireHelper.SpireHelperCode.Logic;

namespace SpireHelper.SpireHelperCode.UI;

/// <summary>Draw pile grouped by card; never in the real draw order. Sits above the draw pile button and grows upward.</summary>
public partial class DrawPilePanel : PanelContainer
{
    private const int MaxLines = 12;
    private const float Width = 190;
    private const float GapAboveButton = 8;
    private const float LeftX = 12;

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
        var (visible, hidden) = DrawPileSummary.Truncate(DrawPileSummary.Summarize(cards), MaxLines);
        string signature = $"{cards.Count}|{hidden}|{string.Join(";", visible)}";
        if (signature == _signature) return;
        _signature = signature;

        foreach (var child in _box.GetChildren())
        {
            _box.RemoveChild(child);
            child.QueueFree();
        }

        _box.AddChild(UiStyle.MakeLabel(18, UiStyle.Gold).WithText($"Добор {cards.Count}"));
        if (visible.Count == 0)
            _box.AddChild(UiStyle.MakeLabel(17, UiStyle.Muted).WithText("Добор пуст"));

        DrawPileLine? previous = null;
        foreach (var line in visible)
        {
            // Unplayable and X-cost cards (cost < 0) form one group at the end.
            if (previous != null && Math.Max(previous.Cost, -1) != Math.Max(line.Cost, -1)) _box.AddChild(Separator());
            previous = line;
            _box.AddChild(Row(line));
        }
        if (hidden > 0) _box.AddChild(UiStyle.MakeLabel(17, UiStyle.Muted).WithText($"…ещё {hidden}"));
        ResetSize();
    }

    private static Control Row(DrawPileLine line)
    {
        var row = new HBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
        row.AddThemeConstantOverride("separation", 8);
        var cost = UiStyle.MakeLabel(17, UiStyle.Cost).WithText(line.Cost < 0 ? "–" : line.Cost.ToString());
        cost.CustomMinimumSize = new Vector2(16, 0);
        cost.HorizontalAlignment = HorizontalAlignment.Center;
        var name = UiStyle.MakeLabel(17, UiStyle.Cream).WithText(line.Count > 1 ? $"{line.Name} ×{line.Count}" : line.Name);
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

    /// <summary>Bottom edge GapAboveButton above the button's top; left edge fixed. Called every frame, the button animates.</summary>
    public void Reposition(Control overlay, Control button)
    {
        var top = button.GetGlobalRect().Position.Y;
        Position = new Vector2(LeftX, top - GapAboveButton - Size.Y) - overlay.GlobalPosition;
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
