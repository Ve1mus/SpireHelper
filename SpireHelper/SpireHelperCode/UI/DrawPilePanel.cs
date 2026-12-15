using Godot;
using SpireHelper.SpireHelperCode.Logic;

namespace SpireHelper.SpireHelperCode.UI;

/// <summary>Draw pile grouped by card; never in the real draw order.</summary>
public partial class DrawPilePanel : PanelContainer
{
    private readonly Label _header = new() { Text = "Добор (0)" };
    private readonly Label _body = new();

    public DrawPilePanel()
    {
        MouseFilter = MouseFilterEnum.Ignore;
        CustomMinimumSize = new Vector2(230, 480);
        AddThemeStyleboxOverride("panel", new StyleBoxFlat
        {
            BgColor = new Color(0, 0, 0, 0.55f),
            CornerRadiusTopLeft = 6, CornerRadiusTopRight = 6, CornerRadiusBottomLeft = 6, CornerRadiusBottomRight = 6,
            ContentMarginLeft = 8, ContentMarginRight = 8, ContentMarginTop = 6, ContentMarginBottom = 6,
        });

        var box = new VBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
        _header.MouseFilter = MouseFilterEnum.Ignore;
        _body.MouseFilter = MouseFilterEnum.Ignore;
        _header.AddThemeFontSizeOverride("font_size", 22);
        _body.AddThemeFontSizeOverride("font_size", 18);
        var scroll = new ScrollContainer
        {
            SizeFlagsVertical = SizeFlags.ExpandFill,
            HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled,
        };
        _body.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        scroll.AddChild(_body);
        box.AddChild(_header);
        box.AddChild(scroll);
        AddChild(box);
    }

    public void Refresh(IReadOnlyList<CardInfo> cards)
    {
        var lines = DrawPileSummary.Summarize(cards);
        _header.Text = $"Добор ({cards.Count})";
        _body.Text = lines.Count == 0
            ? "Добор пуст"
            : string.Join("\n", lines.Select(l => l.Count > 1 ? $"{l.Name} ×{l.Count}" : l.Name));
    }
}
