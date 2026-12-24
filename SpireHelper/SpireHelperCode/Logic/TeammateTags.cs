namespace SpireHelper.SpireHelperCode.Logic;

/// <summary>A hand card reduced to what the tags need: ids of the debuffs it applies to enemies. Cost &lt; 0 means X-cost (always affordable).</summary>
public record TagCard(IReadOnlyList<string> Effects, int Cost);

public record Tag(string Effect, bool Muted);

public static class TeammateTags
{
    /// <summary>
    /// One tag per debuff in the hand; muted only when every card giving it costs more than <paramref name="energy"/>.
    /// Debuffs named in <paramref name="first"/> lead in that order, the rest follow by id.
    /// </summary>
    public static IReadOnlyList<Tag> Build(IEnumerable<TagCard> hand, int energy, IReadOnlyList<string> first)
    {
        int Rank(string id)
        {
            for (int i = 0; i < first.Count; i++) if (first[i] == id) return i;
            return first.Count;
        }
        return hand.SelectMany(c => c.Effects.Select(e => (Effect: e, c.Cost)))
            .GroupBy(x => x.Effect)
            .OrderBy(g => Rank(g.Key)).ThenBy(g => g.Key, StringComparer.Ordinal)
            .Select(g => new Tag(g.Key, g.All(x => x.Cost > energy)))
            .ToList();
    }
}
