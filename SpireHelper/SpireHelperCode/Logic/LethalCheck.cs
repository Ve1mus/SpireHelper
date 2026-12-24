namespace SpireHelper.SpireHelperCode.Logic;

/// <summary>
/// One attack that can be aimed at the enemy. <see cref="Damage"/> leaves out bonuses that only the next attack gets (Vigor, Pen Nib);
/// <see cref="FirstBonus"/> is what the card adds when it is the one that gets them.
/// <see cref="Arrows"/> is 1 for a shot that needs one of the Fool's arrows. <see cref="PerEnergy"/> and <see cref="PerStar"/> are for X costs: the card hits once for each energy or star left.
/// </summary>
public record AttackOption(int Energy, int Stars, int Damage, int FirstBonus = 0, bool PerEnergy = false, bool PerStar = false, int Arrows = 0);

/// <summary>What one player can still pay for. <see cref="MaxCards"/> is below the hand size when something limits card plays.</summary>
public record Attacker(IReadOnlyList<AttackOption> Attacks, int Energy, int Stars, int MaxCards = int.MaxValue, int Arrows = 0);

public enum Lethal { No, Alone, Together }

public static class LethalCheck
{
    private const int MaxOptions = 12; // 4096 sets; the hand limit is 10

    /// <summary>The most damage the player's attacks can deal within their energy and stars.</summary>
    public static int Best(Attacker who)
    {
        // A hand over the limit is rare, so dropping its weakest attacks is enough.
        var cards = who.Attacks.OrderByDescending(a => a.Damage + a.FirstBonus).Take(MaxOptions).ToList();
        int best = 0;
        for (int set = 1; set < 1 << cards.Count; set++)
        {
            int energy = who.Energy, stars = who.Stars, arrows = who.Arrows, damage = 0, bonus = 0, count = 0, perEnergy = 0, perStar = 0;
            for (int i = 0; i < cards.Count; i++)
            {
                if ((set & 1 << i) == 0) continue;
                var c = cards[i];
                count++;
                energy -= c.Energy;
                stars -= c.Stars;
                arrows -= c.Arrows;
                // Only one X card gets the leftovers.
                if (c.PerEnergy) perEnergy = Math.Max(perEnergy, c.Damage);
                else if (c.PerStar) perStar = Math.Max(perStar, c.Damage);
                else
                {
                    damage += c.Damage;
                    bonus = Math.Max(bonus, c.FirstBonus);
                }
            }
            if (energy < 0 || stars < 0 || arrows < 0 || count > who.MaxCards) continue;
            best = Math.Max(best, damage + bonus + perEnergy * energy + perStar * stars);
        }
        return best;
    }

    /// <summary>Whether the enemy's HP and block fall to the local player alone, or only to everybody's attacks added up.</summary>
    public static (Lethal Result, int Damage) Compute(int toKill, int mine, int others)
    {
        if (toKill <= 0) return (Lethal.No, 0);
        if (mine >= toKill) return (Lethal.Alone, mine);
        return others > 0 && mine + others >= toKill ? (Lethal.Together, mine + others) : (Lethal.No, 0);
    }
}
