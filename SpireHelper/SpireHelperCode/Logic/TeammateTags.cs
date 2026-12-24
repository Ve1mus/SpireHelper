namespace SpireHelper.SpireHelperCode.Logic;

/// <summary>What one hand card offers the party. Amount 0 = no number to show.</summary>
public record TagEffect(string Id, int Amount);

public record TagCard(IReadOnlyList<TagEffect> Effects, bool Affordable);

public record Tag(string Effect, int Amount, bool Muted);

public static class TeammateTags
{
    /// <summary>
    /// One tag per effect in the hand; muted only when no card giving it can be paid for. The number is the biggest one
    /// among the cards that can be paid for (among all of them when muted).
    /// Effects named in <paramref name="first"/> lead in that order, the rest follow by id.
    /// </summary>
    public static IReadOnlyList<Tag> Build(IEnumerable<TagCard> hand, IReadOnlyList<string> first)
    {
        int Rank(string id)
        {
            for (int i = 0; i < first.Count; i++) if (first[i] == id) return i;
            return first.Count;
        }
        return hand.SelectMany(c => c.Effects.Select(e => (e.Id, e.Amount, c.Affordable)))
            .GroupBy(x => x.Id)
            .OrderBy(g => Rank(g.Key)).ThenBy(g => g.Key, StringComparer.Ordinal)
            .Select(g =>
            {
                bool muted = !g.Any(x => x.Affordable);
                return new Tag(g.Key, g.Where(x => muted || x.Affordable).Max(x => x.Amount), muted);
            })
            .ToList();
    }
}
