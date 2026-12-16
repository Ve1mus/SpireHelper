using MegaCrit.Sts2.Core.Localization;
using SpireHelper.SpireHelperCode.Logic;

namespace SpireHelper.SpireHelperCode;

/// <summary>
/// Mod text from localization/&lt;lang&gt;/settings_ui.json. The game merges a mod's file into its own table of the same
/// name (res://&lt;modId&gt;/localization/&lt;lang&gt;/&lt;table&gt;.json) and only for tables the game itself ships, so a mod cannot
/// add a new table and shares settings_ui with BaseLib's config labels; keys are all prefixed SPIREHELPER.
/// The merged table falls back to English per key.
/// </summary>
public static class Loc
{
    private const string Table = "settings_ui";
    private static readonly HashSet<string> Missing = new();

    /// <summary>Key to template with {name} placeholders, in the current game language.</summary>
    public static readonly Tr Tr = Get;

    public static string Language => LocManager.Instance?.Language ?? "";

    /// <summary>Looks the template up and fills {name} placeholders.</summary>
    public static string F(string key, params (string Name, object Value)[] args) => Tr.F(key, args);

    public static string Get(string key)
    {
        try
        {
            return LocManager.Instance!.GetTable(Table).GetRawText(key);
        }
        catch (Exception e) when (e is LocException or NullReferenceException)
        {
            if (Missing.Add(key)) MainFile.Log($"missing loc key {key}: {e.Message}");
            return key;
        }
    }
}
