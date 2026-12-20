using Godot;
using MegaCrit.Sts2.addons.mega_text;
using MegaCrit.Sts2.Core.Localization.Fonts;

namespace SpireHelper.SpireHelperCode.UI;

public enum HintTone { Priority, InBuild, OffBuild, Neutral, Map }

/// <summary>Shared palette, labels and framed hints.</summary>
public static class UiStyle
{
    public static readonly Color Cream = new("#F3E6C4");
    public static readonly Color Gold = new("#E8C060");
    public static readonly Color Muted = new("#A89C84");
    public static readonly Color Red = new("#E5534B");
    public static readonly Color Green = new("#7FCB7A");
    public static readonly Color Amber = new("#D9A441");
    public static readonly Color Cost = new("#6FB6E8");
    public static readonly Color Outline = new("#1A1208");
    private static readonly Color BadgeMuted = new("#CEC1A8");
    /// <summary>Map tooltip: dark ink on light parchment, like the map itself.</summary>
    public static readonly Color Ink = new("#2A1E12");
    public static readonly Color InkHighlight = new("#8A2BB0");

    public static Label MakeLabel(int size, Color color)
    {
        var label = new Label { MouseFilter = Control.MouseFilterEnum.Ignore };
        // No font override: the label inherits the game's font from the combat UI theme.
        // Locale substitution is what the game itself does for languages whose glyphs the default font lacks.
        label.ApplyLocaleFontSubstitution(FontType.Regular, ThemeConstants.Label.Font);
        label.AddThemeFontSizeOverride("font_size", size);
        label.AddThemeConstantOverride("outline_size", 3);
        label.AddThemeColorOverride("font_outline_color", Outline);
        Paint(label, color);
        return label;
    }

    public static void Paint(Label label, Color color) => label.AddThemeColorOverride("font_color", color);

    /// <summary>Adds a mouse-transparent, content-sized panel and measures it using the inherited UI theme.</summary>
    public static PanelContainer AddBadge(Control owner, string name, string? text, HintTone tone, float maxWidth,
        string? detail = null, Control? top = null)
    {
        bool tooltip = tone == HintTone.Map;
        var (ink, fill, rim) = tone switch
        {
            HintTone.Priority => (Gold, new Color("#302014"), new Color("#CA9A50")),
            HintTone.InBuild => (Cream, new Color("#282219"), new Color("#927341")),
            HintTone.OffBuild => (BadgeMuted, new Color("#22201D"), new Color("#6C6356")),
            HintTone.Map => (Ink, new Color("#E9DDBF"), new Color("#7A5A32")),
            _ => (Cream, new Color("#282219"), new Color("#705C3E")),
        };
        int paddingX = tooltip ? 12 : 9;
        int paddingY = tooltip ? 7 : 3;
        int radius = tooltip ? 7 : 5;
        var panel = new PanelContainer { Name = name, MouseFilter = Control.MouseFilterEnum.Ignore, ZIndex = 100 };
        panel.AddThemeStyleboxOverride("panel", new StyleBoxFlat
        {
            BgColor = fill,
            BorderColor = rim,
            BorderWidthTop = tone is HintTone.Priority or HintTone.Map ? 2 : 1,
            BorderWidthBottom = 1,
            BorderWidthLeft = 1,
            BorderWidthRight = 1,
            CornerRadiusTopLeft = radius,
            CornerRadiusTopRight = radius,
            CornerRadiusBottomLeft = radius,
            CornerRadiusBottomRight = radius,
            ContentMarginLeft = paddingX,
            ContentMarginRight = paddingX,
            ContentMarginTop = paddingY,
            ContentMarginBottom = paddingY,
            ShadowSize = tooltip ? 4 : 2,
            ShadowOffset = new Vector2(0, 1),
            ShadowColor = new Color(0, 0, 0, 0.55f),
        });

        var rows = new VBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        rows.AddThemeConstantOverride("separation", tooltip ? 4 : 1);
        panel.AddChild(rows);
        owner.AddChild(panel);

        if (top != null) rows.AddChild(top);
        if (text != null) AddRow(text, tooltip ? 20 : 22, ink);
        if (detail != null) AddRow(detail, tooltip ? 20 : 19, tooltip ? Ink : BadgeMuted);
        panel.ResetSize();
        return panel;

        void AddRow(string line, int size, Color color)
        {
            var label = MakeLabel(size, color);
            label.Text = line;
            label.HorizontalAlignment = tooltip ? HorizontalAlignment.Left : HorizontalAlignment.Center;
            label.AddThemeConstantOverride("outline_size", tooltip ? 0 : 1);
            rows.AddChild(label);

            float width = Math.Max(1f, maxWidth - paddingX * 2);
            if (label.GetCombinedMinimumSize().X <= width) return;
            if (!tooltip && size > 20)
            {
                label.AddThemeFontSizeOverride("font_size", 20);
                if (label.GetCombinedMinimumSize().X <= width) return;
            }
            label.AutowrapMode = TextServer.AutowrapMode.WordSmart;
            label.CustomMinimumSize = new Vector2(width, 0);
            // Set the wrapping width before measuring the panel's height.
            label.Size = new Vector2(width, 0);
        }
    }
}
