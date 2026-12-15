using System.Reflection;
using BaseLib.Config;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Modding;

namespace SpireHelper.SpireHelperCode;

[ModInitializer(nameof(Initialize))]
public partial class MainFile : Node
{
    public const string ModId = "SpireHelper";

    public static MegaCrit.Sts2.Core.Logging.Logger Logger { get; } = new(ModId, MegaCrit.Sts2.Core.Logging.LogType.Generic);

    public static void Initialize()
    {
        var assembly = Assembly.GetExecutingAssembly();
        Godot.Bridge.ScriptManagerBridge.LookupScriptsInAssembly(assembly);
        // The constructor loads the saved values, so toggles are valid before any patch runs
        // (SharedSavesPatch fires from OneTimeInitialization, right after ModManager.Initialize).
        ModConfigRegistry.Register(ModId, new SpireHelperConfig());
        new Harmony(ModId).PatchAll(assembly);
        Deck.DeckPanel.Install();
        Log("SpireHelper loaded");
    }

    public static void Log(string line)
    {
        Logger.Info(line);
        ModStorage.For(ModId).WriteLog(line);
    }
}
