namespace SpireHelper.SpireHelperCode.Logic;

public enum CardKind { Attack, Skill, Power, Other }

/// <summary>Cost: <see cref="DeckBreakdown.CostX"/> for X-cost, <see cref="DeckBreakdown.Unplayable"/> for unplayable cards, else the base energy cost.</summary>
public record DeckCard(CardKind Kind, int Cost);

/// <summary>Cost buckets are 0, 1, 2, 3+, X; unplayable cards (curses, statuses) are not in any bucket.</summary>
public record DeckSummary(int Total, int Attacks, int Skills, int Powers, int Other, IReadOnlyList<int> CostBuckets)
{
    public static readonly string[] BucketNames = { "0", "1", "2", "3+", "X" };
}

public static class DeckBreakdown
{
    public const int CostX = -1;
    public const int Unplayable = -2;

    public static DeckSummary Summarize(IEnumerable<DeckCard> cards)
    {
        int total = 0, attacks = 0, skills = 0, powers = 0, other = 0;
        var buckets = new int[5];
        foreach (var c in cards)
        {
            total++;
            switch (c.Kind)
            {
                case CardKind.Attack: attacks++; break;
                case CardKind.Skill: skills++; break;
                case CardKind.Power: powers++; break;
                default: other++; break;
            }
            if (c.Cost == Unplayable) continue;
            buckets[c.Cost == CostX ? 4 : Math.Min(Math.Max(c.Cost, 0), 3)]++;
        }
        return new DeckSummary(total, attacks, skills, powers, other, buckets);
    }
}
