using System;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Unity.IL2CPP.Hook;
using HarmonyLib;
using Il2CppInterop.Common;

// The native planner asks for the same definition once per damage tile,
// including empty tiles. Scope reuse to ONE synchronous candidate evaluation.
// Never cache damage, targets, random choices or changes between turns.
internal static class BattleSkillLookup
{
    [ThreadStatic] private static Scope? active;

    internal sealed class Scope
    {
        internal IntPtr Level, Definition;
        internal KungfuSkillData? ManagedDefinition;
    }

    // In this Windows x64 build DataBase() forwards to GetSkillDataBase(id).
    // Keep the latter Harmony hook as the sole source of custom definitions.
    // Avoid marshaling millions of skill wrappers inside the tile loop.
    private const string KnownBuild = "AE5D88363F8A32DE32A6D387FB2815BFE20F95036CDE9578C564227858ECA079";
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate IntPtr Getter(IntPtr level, IntPtr methodInfo);
    private static readonly Getter Hook = Lookup;
    private static Getter original = null!;
    private static INativeDetour? detour;

    internal static void Install(Harmony harmony, ConfigFile config)
    {
        harmony.Patch(AccessTools.Method(typeof(GameDataController), nameof(GameDataController.GetSkillDataBase), new[] { typeof(int) }),
            prefix: new HarmonyMethod(typeof(LongYinTrainerPlugin), nameof(LongYinTrainerPlugin.CustomKungfuDatabaseLookupPrefix)));
        var getter = AccessTools.Method(typeof(KungfuSkillLvData), nameof(KungfuSkillLvData.DataBase), Type.EmptyTypes);
        var enabled = config.Bind("Battle", "ReuseSkillLookupDuringAI", true,
            "Reuse skill definitions during AI planning. Set false to restore the old lookup path. Restart required.").Value;
        var fast = config.Bind("Battle", "FastBattleLookup", true,
            "Enable the faster lookup on verified Windows game builds. Set false for Harmony only. Restart required.").Value;
        var planner = AccessTools.Method(typeof(BattleController), nameof(BattleController.GenerateAIPlanUseSkill), new[] { typeof(AIBattlePlan) });
        if (enabled && planner != null && (Harmony.GetPatchInfo(getter)?.Owners.Count is null or 0)
            && TryScope(harmony, planner))
        {
            if (fast && TryInstallFastGetter(getter))
            {
                LongYinTrainerPlugin.Logger.LogInfo("Battle AI lookup: fast");
                return;
            }
            // Unknown builds stay on Harmony. Cache the actual getter result
            // rather than assuming that DataBase still forwards to GetSkillDataBase.
            harmony.Patch(getter, prefix: new HarmonyMethod(typeof(BattleSkillLookup), nameof(ManagedLookup)),
                postfix: new HarmonyMethod(typeof(BattleSkillLookup), nameof(Remember)));
            LongYinTrainerPlugin.Logger.LogInfo("Battle AI lookup: managed");
            return;
        }
        LongYinTrainerPlugin.Logger.LogInfo("Battle AI lookup: off");
        harmony.Patch(getter,
            prefix: new HarmonyMethod(typeof(LongYinTrainerPlugin), nameof(LongYinTrainerPlugin.CustomKungfuLevelDatabasePrefix)));
    }

    private static bool TryScope(Harmony harmony, MethodInfo planner)
    {
        try
        {
            harmony.Patch(planner, prefix: new HarmonyMethod(typeof(BattleSkillLookup), nameof(Begin)),
                finalizer: new HarmonyMethod(typeof(BattleSkillLookup), nameof(End)));
            return true;
        }
        catch (Exception ex)
        {
            LongYinTrainerPlugin.Logger.LogWarning($"Battle AI lookup reuse unavailable: {ex.Message}");
            return false;
        }
    }

    private static bool TryInstallFastGetter(MethodInfo getter)
    {
        try
        {
            if (!IsSupported()) return false;
            var field = Il2CppInteropUtils.GetIl2CppMethodInfoPointerFieldForGeneratedMethod(getter);
            if (field?.GetValue(null) is not IntPtr info || info == IntPtr.Zero) return false;
            var ptr = Marshal.ReadIntPtr(info);
            if (ptr == IntPtr.Zero) return false;
            detour = INativeDetour.CreateAndApply(ptr, Hook, out original);
            return true;
        }
        catch (Exception ex)
        {
            LongYinTrainerPlugin.Logger.LogWarning($"Fast battle lookup unavailable: {ex.Message}");
            return false;
        }
    }

    private static bool IsSupported()
    {
        if (!OperatingSystem.IsWindows() || RuntimeInformation.ProcessArchitecture != Architecture.X64) return false;
        using var file = File.OpenRead(Path.Combine(Paths.GameRootPath, "GameAssembly.dll"));
        using var sha = SHA256.Create();
        return Convert.ToHexString(sha.ComputeHash(file)) == KnownBuild;
    }

    internal static void Begin(out Scope? __state)
    {
        __state = active;
        active = new Scope();
    }

    internal static void End(Scope? __state) => active = __state;

    private static bool ManagedLookup(KungfuSkillLvData __instance, ref KungfuSkillData __result)
    {
        var scope = active;
        if (scope?.ManagedDefinition != null && __instance != null && scope.Level == __instance.Pointer)
        {
            __result = scope.ManagedDefinition;
            return false;
        }
        return LongYinTrainerPlugin.CustomKungfuLevelDatabasePrefix(__instance!, ref __result);
    }

    private static void Remember(KungfuSkillLvData __instance, KungfuSkillData __result)
    {
        var scope = active;
        if (scope == null || __instance == null) return;
        scope.Level = __instance.Pointer;
        scope.ManagedDefinition = __result;
    }

    private static IntPtr Lookup(IntPtr level, IntPtr methodInfo)
    {
        var scope = active;
        if (scope == null) return original(level, methodInfo);
        if (scope.Level == level && scope.Definition != IntPtr.Zero) return scope.Definition;
        // Both pointers are owned by the unit/database throughout this call.
        var data = original(level, methodInfo);
        scope.Level = level;
        scope.Definition = data;
        return data;
    }
}
