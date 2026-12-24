using System.Reflection;
using System.Runtime.CompilerServices;
using System.Reflection.Emit;
using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Models;

namespace SpireHelper.SpireHelperCode.Game;

/// <summary>
/// Finds which powers and cards a monster move touches. Moves are plain async methods
/// (PowerCmd.Apply&lt;WeakPower&gt;, CardPileCmd.AddToCombatAndPreview&lt;Slimed&gt;, ...), so the only way to know
/// the debuff before it lands is to read the move's IL. Reflection only: no game state, no running game needed.
/// </summary>
public static class IntentMoveScan
{
    private const int MaxDepth = 3;

    /// <summary>
    /// PowerModel / CardModel subclasses named by the move's code, in order of first appearance. OnTargets is set
    /// for a power applied through PowerCmd.Apply&lt;T&gt;(..., targets, ...), i.e. to the players: that is how
    /// Strength or Dexterity steals show up, since those powers are buffs until they go negative. Follows the
    /// compiler-generated parts of the monster class (async state machine, lambdas, helper methods) but never
    /// the game's own commands.
    /// </summary>
    public static List<(Type Type, bool OnTargets)> ModelTypes(MethodInfo move)
    {
        var found = new List<(Type, bool)>();
        var root = move.DeclaringType;
        while (root?.DeclaringType != null) root = root.DeclaringType;
        if (root != null) Walk(move, root, new HashSet<MethodBase>(), (code, i) => Visit(code, i, found));
        return found;
    }

    /// <summary>
    /// Calls <paramref name="visit"/> for every instruction of the method and of the parts of <paramref name="root"/> it
    /// reaches (async state machine, lambdas, helper methods).
    /// </summary>
    internal static void Walk(MethodBase method, Type root, HashSet<MethodBase> seen, Action<List<CodeInstruction>, int> visit, int depth = 0)
    {
        if (depth > MaxDepth || !seen.Add(method)) return;
        List<CodeInstruction> code;
        try { code = PatchProcessor.GetOriginalInstructions(method); }
        catch { return; }
        // An async method only builds its state machine; the real body is the machine's MoveNext.
        if (method.GetCustomAttribute<AsyncStateMachineAttribute>()?.StateMachineType is { } machine
            && machine.GetMethod("MoveNext", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic) is { } next)
            Walk(next, root, seen, visit, depth + 1);
        for (var i = 0; i < code.Count; i++)
        {
            visit(code, i);
            if (code[i].operand is MethodBase m && InScope(m, root)) Walk(m, root, seen, visit, depth + 1);
        }
    }

    private static void Visit(List<CodeInstruction> code, int i, List<(Type Type, bool OnTargets)> found)
    {
        switch (code[i].operand)
        {
            case MethodBase m:
                Add(m.DeclaringType, found);
                if (m is MethodInfo { IsGenericMethod: true } gm)
                {
                    var onTargets = AppliesToTargets(gm, code, i);
                    foreach (var a in gm.GetGenericArguments()) Add(a, found, onTargets);
                }
                break;
            case Type t:
                Add(t, found);
                break;
            case FieldInfo f:
                Add(f.FieldType, found);
                break;
        }
    }

    // PowerCmd.Apply<T>(context, IEnumerable<Creature> targets, ...) with the move's own `targets` loaded just before.
    private static bool AppliesToTargets(MethodInfo apply, List<CodeInstruction> code, int at)
    {
        if (apply.Name != "Apply" || apply.GetParameters() is not { Length: > 1 } ps || ps[1].ParameterType != typeof(IEnumerable<Creature>)) return false;
        for (var j = at - 1; j >= Math.Max(0, at - 12); j--)
            if (code[j].operand is FieldInfo { Name: "targets" } || code[j].opcode == OpCodes.Ldarg_1) return true;
        return false;
    }

    private static bool InScope(MethodBase m, Type root)
    {
        var t = m.DeclaringType;
        while (t != null && t != root) t = t.DeclaringType;
        return t == root;
    }

    private static void Add(Type? t, List<(Type Type, bool OnTargets)> found, bool onTargets = false)
    {
        if (t == null) return;
        if (t.HasElementType) { Add(t.GetElementType(), found, onTargets); return; }
        if (t.IsGenericType) foreach (var a in t.GetGenericArguments()) Add(a, found, onTargets);
        if (t.IsAbstract || !(t.IsSubclassOf(typeof(PowerModel)) || t.IsSubclassOf(typeof(CardModel)))) return;
        var at = found.FindIndex(f => f.Type == t);
        if (at < 0) found.Add((t, onTargets));
        else if (onTargets) found[at] = (t, true);
    }
}
