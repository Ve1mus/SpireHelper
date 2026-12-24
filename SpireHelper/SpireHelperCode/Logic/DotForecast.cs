namespace SpireHelper.SpireHelperCode.Logic;

public enum DotOutcome { None, Survives, DiesBeforeActing, DiesAtTurnEnd }

/// <summary>What poison and doom will do to an enemy on its next turn if nobody touches it. HpToGo: HP still to remove for them to finish it.</summary>
public record DotForecast(DotOutcome Outcome, int HpToGo)
{
    /// <param name="poison">Total poison damage at the start of the enemy's turn, before it acts.</param>
    /// <param name="doom">Doom stacks: kills at the end of the enemy's turn when HP is at or below them.</param>
    public static DotForecast Compute(int hp, int poison, int doom)
    {
        if (hp <= 0 || (poison <= 0 && doom <= 0)) return new(DotOutcome.None, 0);
        poison = Math.Max(0, poison);
        doom = Math.Max(0, doom);
        if (poison >= hp) return new(DotOutcome.DiesBeforeActing, 0);
        return doom >= hp - poison ? new(DotOutcome.DiesAtTurnEnd, 0) : new(DotOutcome.Survives, hp - poison - doom);
    }
}
