using BepInEx.Configuration;
using HarmonyLib;
using System.Diagnostics;
using System.Reflection;
using UnityEngine;

// Opt in at startup so normal play has no per-frame profiling or logging.
internal static class BattleTimings
{
    private static int remaining;

    internal static void Install(Harmony harmony, ConfigFile config)
    {
        if (!config.Bind("Battle", "LogBattleTimings", false,
            "Log slow battle frames and turn starts for troubleshooting. Restart required.").Value) return;
        try
        {
            foreach (var name in new[] { nameof(BattleController.StartBattleButtonClicked),
                nameof(BattleController.RunBattle), nameof(BattleController.SetNowActiveUnitUI) })
                harmony.Patch(AccessTools.Method(typeof(BattleController), name, Type.EmptyTypes),
                    prefix: new HarmonyMethod(typeof(BattleTimings), nameof(Begin)) { priority = Priority.First },
                    postfix: new HarmonyMethod(typeof(BattleTimings), nameof(End)) { priority = Priority.Last });
        }
        catch (Exception ex) { LongYinTrainerPlugin.Logger.LogWarning($"Battle timings unavailable: {ex.Message}"); }
    }

    private static void Begin(out long __state) => __state = Stopwatch.GetTimestamp();

    private static void End(BattleController __instance, MethodBase __originalMethod, long __state)
    {
        if (__state == 0) return;
        var ms = (Stopwatch.GetTimestamp() - __state) * 1000d / Stopwatch.Frequency;
        var name = __originalMethod.Name;
        if (name == nameof(BattleController.StartBattleButtonClicked)) remaining = 80;
        if (remaining <= 0) return;
        var previous = Time.unscaledDeltaTime * 1000;
        if (name == nameof(BattleController.RunBattle) && ms < 50 && previous < 80) return;
        remaining--;
        var unit = __instance.nowActiveUnit;
        LongYinTrainerPlugin.Logger.LogInfo(
            $"BattleTiming frame={Time.frameCount} {name}={ms:F1}ms prevFrame={previous:F1}ms state={__instance.nowActiveState} player={unit?.playerControl} auto={unit?.autoFight}");
    }
}
