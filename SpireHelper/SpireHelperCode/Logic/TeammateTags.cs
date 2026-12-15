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

public record Tag(string Text, bool Muted);

public static class TeammateTags
{
    // Fixed display order.
    private static readonly (CardEffect Effect, string Text)[] Order =
    {
        (CardEffect.Vulnerable, "Уязв."), (CardEffect.Weak, "Слаб."), (CardEffect.Strength, "Сила"),
        (CardEffect.Block, "Броня"), (CardEffect.Energy, "Энергия"), (CardEffect.Cards, "Карты"),
    };

    /// <summary>One tag per effect present in the hand; muted only when every card giving it costs more than <paramref name="energy"/>.</summary>
    public static IReadOnlyList<Tag> Build(IEnumerable<TagCard> hand, int energy)
    {
        var cards = hand.ToList();
        var tags = new List<Tag>();
        foreach (var (effect, text) in Order)
        {
            var giving = cards.Where(c => c.Effects.HasFlag(effect)).ToList();
            if (giving.Count > 0) tags.Add(new Tag(text, giving.All(c => c.Cost > energy)));
        }
        return tags;
    }
}
