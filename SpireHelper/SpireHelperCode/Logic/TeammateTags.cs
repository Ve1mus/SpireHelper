namespace SpireHelper.SpireHelperCode.Logic;

[Flags]
public enum CardEffect
{
    None = 0,
    Vulnerable = 1,
    Weak = 2,
    Strength = 4,
    Block = 8,
    Energy = 16,
    Cards = 32,
}

/// <summary>A hand card reduced to what the tags need. Cost &lt; 0 means X-cost (always affordable).</summary>
public record TagCard(CardEffect Effects, int Cost);

public record Tag(CardEffect Effect, string Text, bool Muted);

public static class TeammateTags
{
    // Fixed display order.
    private static readonly (CardEffect Effect, string Key)[] Order =
    {
        (CardEffect.Vulnerable, "SPIREHELPER.ui.tag_vulnerable"), (CardEffect.Weak, "SPIREHELPER.ui.tag_weak"),
        (CardEffect.Strength, "SPIREHELPER.ui.tag_strength"), (CardEffect.Block, "SPIREHELPER.ui.tag_block"),
        (CardEffect.Energy, "SPIREHELPER.ui.tag_energy"), (CardEffect.Cards, "SPIREHELPER.ui.tag_cards"),
    };

    /// <summary>One tag per effect present in the hand; muted only when every card giving it costs more than <paramref name="energy"/>.</summary>
    public static IReadOnlyList<Tag> Build(IEnumerable<TagCard> hand, int energy, Tr tr)
    {
        var cards = hand.ToList();
        var tags = new List<Tag>();
        foreach (var (effect, key) in Order)
        {
            var giving = cards.Where(c => c.Effects.HasFlag(effect)).ToList();
            if (giving.Count > 0) tags.Add(new Tag(effect, tr(key), giving.All(c => c.Cost > energy)));
        }
        return tags;
    }
}
