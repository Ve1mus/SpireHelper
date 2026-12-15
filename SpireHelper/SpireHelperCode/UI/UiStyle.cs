using Godot;
using MegaCrit.Sts2.addons.mega_text;
using MegaCrit.Sts2.Core.Localization.Fonts;

namespace SpireHelper.SpireHelperCode.UI;

/// <summary>Shared look for every SpireHelper label: game font, 3 px dark outline, fixed palette.</summary>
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
}
