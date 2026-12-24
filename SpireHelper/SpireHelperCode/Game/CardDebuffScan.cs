using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;

namespace SpireHelper.SpireHelperCode.Game;

/// <summary>
/// One PowerCmd.Apply&lt;Power&gt; in a card's code. The stacks come from the card's dynamic variable <see cref="Var"/>, or are the
/// constant <see cref="Fixed"/>; both are empty when the code computes them first.
/// </summary>
public record PowerHit(Type Power, bool ToOwner, bool Negative, string? Var, int? Fixed);

/// <summary>
/// Finds the debuffs a card puts on enemies. Cards apply powers in plain code (PowerCmd.Apply&lt;WeakPower&gt;(ctx, target, ...)),
/// so the card's OnPlay is read the same way as monster moves (<see cref="IntentMoveScan"/>). A power the card gives to its
/// owner is followed one step: Noxious Fumes is a buff on you that poisons enemies every turn.
/// </summary>
public static class CardDebuffScan
{
    private const BindingFlags Declared = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;

    /// <summary>Every power the card's OnPlay applies itself, in code order.</summary>
    public static List<PowerHit> Direct(Type card)
    {
        var hits = new List<PowerHit>();
        var entry = AccessTools.Method(card, "OnPlay");
        if (entry?.DeclaringType == null || entry.DeclaringType == typeof(CardModel)) return hits;
        IntentMoveScan.Walk(entry, entry.DeclaringType, new HashSet<MethodBase>(), (code, i) =>
        {
            if (Applied(code, i) is { } hit && !hits.Contains(hit)) hits.Add(hit);
        });
        return hits;
    }

    /// <param name="method">CardModel.OnPlay (debuffs for enemies) or OnTurnEndInHand.</param>
    /// <param name="onOwner">True to get the debuffs the card puts on its owner instead.</param>
    /// <param name="canonical">Canonical power of a type; ModelDb in the game.</param>
    public static List<Type> Debuffs(Type card, string method, bool onOwner, Func<Type, PowerModel?> canonical)
    {
        var found = new List<Type>();
        var entry = AccessTools.Method(card, method);
        if (entry?.DeclaringType == null || entry.DeclaringType == typeof(CardModel)) return found;
        IntentMoveScan.Walk(entry, entry.DeclaringType, new HashSet<MethodBase>(), (code, i) =>
        {
            if (Applied(code, i) is not { } hit) return;
            var debuff = IsDebuff(canonical(hit.Power), hit.Negative);
            if (hit.ToOwner == onOwner) { if (debuff) Add(hit.Power); }
            else if (!onOwner && !debuff)
                foreach (var m in hit.Power.GetMethods(Declared))
                    IntentMoveScan.Walk(m, hit.Power, new HashSet<MethodBase>(), (inner, j) =>
                    {
                        if (Applied(inner, j) is { ToOwner: false } next && IsDebuff(canonical(next.Power), next.Negative)) Add(next.Power);
                    });
        });
        return found;

        void Add(Type t) { if (!found.Contains(t)) found.Add(t); }
    }

    // Strength and the like are buffs that become debuffs when the amount is negative.
    internal static bool IsDebuff(PowerModel? power, bool negative) =>
        power != null && (power.Type == PowerType.Debuff || (power.AllowNegative && negative));

    /// <summary>Decodes a PowerCmd.Apply&lt;T&gt;(context, target, amount, ...) call from the code that loads its arguments.</summary>
    private static PowerHit? Applied(List<CodeInstruction> code, int call)
    {
        if (code[call].operand is not MethodInfo { IsGenericMethod: true, Name: "Apply" } m || m.DeclaringType != typeof(PowerCmd)) return null;
        var power = m.GetGenericArguments()[0];
        if (power.IsGenericParameter) return null;
        int start = call - 1;
        while (start > 0 && !LoadsContext(code[start])) start--;
        bool toOwner = false, negative = false;
        string? variable = null;
        int? constant = null;
        // The target is the argument right after the context: this.Owner[.Creature] is three loads at most.
        for (int i = start + 1; i < call; i++)
        {
            if (code[i].operand is MethodBase { Name: "get_Owner" } && i <= start + 3) toOwner = true;
            if (code[i].opcode == OpCodes.Neg || code[i].opcode == OpCodes.Ldc_I4_M1
                || code[i].operand is MethodBase { Name: "op_UnaryNegation" } or FieldInfo { Name: "MinusOne" }) negative = true;
            if (code[i].operand is FieldInfo { Name: "MinusOne" }) constant = 1;
            // DynamicVars["Name"] or a named shortcut such as DynamicVars.Weak.
            if (code[i].operand is string key) variable = key;
            else if (code[i].operand is MethodInfo { IsSpecialName: true } get && get.DeclaringType == typeof(DynamicVarSet) && get.Name.StartsWith("get_") && get.GetParameters().Length == 0)
                variable = get.ReturnType.IsGenericType ? get.ReturnType.GetGenericArguments()[0].Name : get.Name[4..];
            else if (code[i].operand is ConstructorInfo made && made.DeclaringType == typeof(decimal) && IntOf(code[i - 1]) is { } number) constant = number;
        }
        return new PowerHit(power, toOwner, negative, variable, constant);
    }

    private static int? IntOf(CodeInstruction c) =>
        c.opcode == OpCodes.Ldc_I4_S || c.opcode == OpCodes.Ldc_I4 ? Convert.ToInt32(c.operand)
        : c.opcode.Value >= OpCodes.Ldc_I4_0.Value && c.opcode.Value <= OpCodes.Ldc_I4_8.Value ? c.opcode.Value - OpCodes.Ldc_I4_0.Value : null;

    private static bool LoadsContext(CodeInstruction c) => c.opcode == OpCodes.Ldarg_1 || c.operand switch
    {
        FieldInfo f => typeof(PlayerChoiceContext).IsAssignableFrom(f.FieldType),
        ConstructorInfo k => typeof(PlayerChoiceContext).IsAssignableFrom(k.DeclaringType),
        _ => false,
    };
}
