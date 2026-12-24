using BaseLib.Config;

namespace SpireHelper.SpireHelperCode;

/// <summary>
/// Toggles shown in the BaseLib mod settings. Labels come from localization/&lt;lang&gt;/settings_ui.json
/// (key SPIREHELPER-&lt;PROPERTY_IN_SNAKE_CASE&gt;.title). Features read these on every frame/call.
/// A section starts at its attribute and runs to the next one; its header uses the same key format.
/// </summary>
public class SpireHelperConfig : SimpleModConfig
{
    [ConfigSection("SectionCombat")]
    public static bool ShowHpPreview { get; set; } = true;
    public static bool ShowRemainingHp { get; set; } = false;
    public static bool ShowTurnEndCosts { get; set; } = true;
    public static bool ShowEnemyDamage { get; set; } = true;
    public static bool ShowIntentDebuffs { get; set; } = true;
    public static bool ShowDotForecast { get; set; } = true;
    public static bool ShowLethal { get; set; } = true;
    public static bool ShowDrawPile { get; set; } = true;

    [ConfigSection("SectionCards")]
    public static bool ShowCardDebuffs { get; set; } = true;
    public static bool ShowCurseWarnings { get; set; } = true;
    public static bool ShowCurseFlash { get; set; } = true;
    public static bool ShowCardPlayCount { get; set; } = true;
    public static bool AutoTargetSingleEnemy { get; set; } = true;
    public static bool AutoConfirmSelection { get; set; } = true;

    [ConfigSection("SectionCoop")]
    public static bool ShowTeammateHand { get; set; } = true;
    public static bool ShowTeammateTags { get; set; } = true;
    public static bool ShowTeammateHp { get; set; } = true;
    public static bool ShowTeammatePotions { get; set; } = true;
    public static bool ShowTeammateSynergy { get; set; } = false;
    public static bool GuardEndTurn { get; set; } = true;

    [ConfigSection("SectionDeck")]
    public static bool ShowDeckBreakdown { get; set; } = true;
    public static bool ShowRecommendations { get; set; } = true;
    public static bool ShowPickHints { get; set; } = true;

    [ConfigSection("SectionMap")]
    public static bool ShowMapHint { get; set; } = true;
    public static bool ShowMapFights { get; set; } = true;
    public static bool ShowShopRemovePrice { get; set; } = true;
    public static bool ShowPotionChance { get; set; } = true;
    public static bool ShowRareCardChance { get; set; } = true;
    public static bool ShowUnknownRoomOdds { get; set; } = true;
    public static bool ShowRestHeal { get; set; } = true;

    [ConfigSection("SectionSaves")]
    public static bool SharedSaves { get; set; } = true;
}
