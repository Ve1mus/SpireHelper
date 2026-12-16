namespace SpireHelper.SpireHelperCode.Logic;

/// <summary>
/// Template lookup: key to localized text with {name} placeholders. The game layer passes the game's
/// loc table (Loc.Tr); tests pass the mod's own JSON files. Keeps Logic free of the game API.
/// </summary>
public delegate string Tr(string key);

public static class TrExtensions
{
    /// <summary>Looks the template up and replaces every {name} with its value.</summary>
    public static string F(this Tr tr, string key, params (string Name, object Value)[] args)
    {
        var text = tr(key);
        foreach (var (name, value) in args) text = text.Replace("{" + name + "}", value.ToString());
        return text;
    }
}
