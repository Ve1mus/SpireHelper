using HarmonyLib;
using MegaCrit.Sts2.Core.Modding;
using MegaCrit.Sts2.Core.Saves;

namespace SpireHelper.SpireHelperCode.Patches;

/// <summary>
/// The game picks the "modded/" save folder when any mod is loaded
/// (OneTimeInitialization: UserDataPathProvider.IsRunningModded = ModManager.IsRunningModded()).
/// With the toggle on, only that path flag becomes "some loaded mod affects gameplay".
/// ModManager.IsRunningModded() itself (metrics, Sentry, console) is left alone.
/// </summary>
[HarmonyPatch(typeof(UserDataPathProvider), nameof(UserDataPathProvider.IsRunningModded), MethodType.Setter)]
public static class SharedSavesPatch
{
    public static void Prefix(ref bool value)
    {
        if (!SpireHelperConfig.SharedSaves) return;
        bool shared = ModManager.GetLoadedMods().Any(m => m.manifest?.affectsGameplay ?? true);
        MainFile.Log($"shared saves: IsRunningModded {value} -> {shared}");
        value = shared;
    }
}
