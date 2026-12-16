namespace SpireHelper.SpireHelperCode.Logic;

/// <summary>Colour class of the bracket part; <see cref="Lethal"/> paints the whole line.</summary>
public enum BracketColor { Safe, Loss, Unknown, Lethal }

public record HpPreviewText(string Hp, string Bracket, BracketColor Color, string? Warning)
{
    public string Main => $"{Hp} {Bracket}";
}

public static class HpPreview
{
    public static HpPreviewText Format(DamageEstimate e, int currentHp, bool showRemaining, Tr tr)
    {
        bool lethal = e.Severity == DamageSeverity.Lethal || e.DoomLethal;
        string inner;
        if (showRemaining)
            inner = $"{Math.Max(0, currentHp - e.HpLoss)}{(e.HasUnknown ? "?" : "")}";
        else
            inner = $"{(e.HpLoss == 0 ? "0" : $"−{e.HpLoss}")}{(e.HasUnknown ? "+?" : "")}";

        var color = lethal ? BracketColor.Lethal
            : e.HasUnknown ? BracketColor.Unknown
            : e.HpLoss == 0 ? BracketColor.Safe
            : BracketColor.Loss;
        string? warning = e.Severity == DamageSeverity.Lethal ? tr("SPIREHELPER.ui.hp_death")
            : e.DoomLethal ? tr("SPIREHELPER.ui.hp_death_doom")
            : null;
        return new HpPreviewText(currentHp.ToString(), $"({inner})", color, warning);
    }
}
