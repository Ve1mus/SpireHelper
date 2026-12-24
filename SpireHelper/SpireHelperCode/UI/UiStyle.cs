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
    private static readonly Color Slate = new("#8FA7B8");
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

    public static TextureRect Icon(Texture2D texture, float size) => new()
    {
        Texture = texture,
        CustomMinimumSize = new Vector2(size, size),
        ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
        StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
        MouseFilter = Control.MouseFilterEnum.Ignore,
    };

    /// <summary>An icon of the game's UI atlas, e.g. "top_bar/top_bar_heart".</summary>
    public static Texture2D GameIcon(string name) =>
        ResourceLoader.Load<Texture2D>($"res://images/atlases/ui_atlas.sprites/{name}.tres", null, ResourceLoader.CacheMode.Reuse);

    public static StyleBoxFlat Box(Color fill, Color rim, int border, int radius, int marginX, int marginY)
    {
        var box = new StyleBoxFlat
        {
            BgColor = fill, BorderColor = rim,
            ContentMarginLeft = marginX, ContentMarginRight = marginX, ContentMarginTop = marginY, ContentMarginBottom = marginY,
            ShadowSize = 3, ShadowColor = new Color(0, 0, 0, 0.5f),
        };
        box.SetBorderWidthAll(border);
        box.SetCornerRadiusAll(radius);
        return box;
    }

    /// <summary>Thought cloud: rounded slate, the game's tooltip colours, tinted toward <paramref name="tint"/> (the character's colour).</summary>
    public static StyleBoxFlat Cloud(float radius, int marginX, int marginY, Color? tint = null) =>
        Box(new Color("#17222C", 0.92f).Lerp(new Color(tint ?? Slate, 0.92f), tint == null ? 0 : 0.14f), Slate.Lerp(tint ?? Slate, 0.6f), 2, (int)radius, marginX, marginY);

    /// <summary>0..1..0 once per <paramref name="seconds"/>, shared by everything that pulses so it beats together.</summary>
    public static float Wave(double seconds) => (1 - MathF.Cos((float)(Time.GetTicksMsec() / 1000.0 / seconds * Math.Tau))) / 2;

    /// <summary>Springs a sized control from nothing to full size around its centre.</summary>
    public static void PopIn(Control control, double seconds = 0.3)
    {
        control.PivotOffset = control.Size / 2;
        control.Scale = Vector2.Zero;
        control.CreateTween().TweenProperty(control, "scale", Vector2.One, seconds)
            .SetEase(Tween.EaseType.Out).SetTrans(Tween.TransitionType.Back);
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
