using BaseLib.Config;

namespace SpireHelper.SpireHelperCode;

/// <summary>
/// Toggles shown in the BaseLib mod settings. Labels come from localization/&lt;lang&gt;/settings_ui.json
/// (key SPIREHELPER-&lt;PROPERTY_IN_SNAKE_CASE&gt;.title). Features read these on every frame/call.
/// </summary>
public class SpireHelperConfig : SimpleModConfig
{
    public static bool ShowEnemyDamage { get; set; } = true;
    public static bool ShowHpPreview { get; set; } = true;
    public static bool ShowRemainingHp { get; set; } = false;
    public static bool ShowDrawPile { get; set; } = true;
    public static bool GuardEndTurn { get; set; } = true;
    public static bool SharedSaves { get; set; } = true;
    public static bool ShowMapHint { get; set; } = true;
    public static bool ShowDeckBreakdown { get; set; } = true;
    public static bool ShowRecommendations { get; set; } = true;
    public static bool ShowTeammateHand { get; set; } = true;
    public static bool ShowTeammateTags { get; set; } = true;
    public static bool ShowTeammatePotions { get; set; } = true;
    public static bool ShowCardPlayCount { get; set; } = true;
    public static bool AutoTargetSingleEnemy { get; set; } = true;
    public static bool ShowShopRemovePrice { get; set; } = true;
    public static bool ShowPotionChance { get; set; } = true;
    public static bool ShowRareCardChance { get; set; } = true;
    public static bool ShowUnknownRoomOdds { get; set; } = true;
    public static bool ShowRestHeal { get; set; } = true;
    public static bool ShowIntentDebuffs { get; set; } = true;
}
