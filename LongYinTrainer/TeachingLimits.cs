using BepInEx.Configuration;
using HarmonyLib;
using Counts = Il2CppSystem.Collections.Generic.List<int>;
using Interaction = PlayerInteractionTimeType;

internal static class TeachingLimits
{
    internal static ConfigEntry<bool> Enabled = null!;
    private static bool installed;
    private static bool Active => installed && Enabled.Value;

    // PlayerInteractionTimeData.ResetTime gives ForceTeachTime three uses.
    // ForceTeachNPCContinue passes this count to StartWorking as a day count.
    private const int BatchDays = 3;

    internal static void Install(Harmony harmony, ConfigFile config)
    {
        Enabled = config.Bind("Extended", "UnlimitedTeaching", false,
            "Allow repeated skill teaching and coaching. Keep other requirements, costs and elapsed days.");
        if (installed) return;

        void Bind(Type type, string name, string prefix, string restore)
        {
            var method = AccessTools.Method(type, name) ?? throw new MissingMethodException(type.Name, name);
            harmony.Patch(method, prefix: new HarmonyMethod(typeof(TeachingLimits), prefix),
                finalizer: new HarmonyMethod(typeof(TeachingLimits), restore));
        }

        try
        {
            Bind(typeof(PlotInteractController), nameof(PlotInteractController.Update), nameof(BeforeChoice), nameof(AfterChoice));
            var plot = typeof(PlotController);
            Bind(plot, nameof(PlotController.TeachNewSkillToNPC), nameof(BeforeTeachMenu), nameof(Restore));
            Bind(plot, nameof(PlotController.ForceTeachNPCChoosen), nameof(BeforeBatch), nameof(Restore));
            Bind(plot, nameof(PlotController.ForceTeachNPCContinue), nameof(BeforeBatch), nameof(Restore));
            Bind(plot, nameof(PlotController.TeachNewSkillToNPCSure), nameof(BeforeTeach), nameof(Restore));
            Bind(plot, nameof(PlotController.ForceTeachNewSkillToNPCSure), nameof(BeforeTeach), nameof(Restore));
            Bind(plot, nameof(PlotController.TeachNPCSure), nameof(BeforeCoach), nameof(Restore));
            Bind(plot, nameof(PlotController.TeachStudyingNpc), nameof(BeforeCoach), nameof(Restore));
            Bind(plot, nameof(PlotController.ForceTeachNpcOneTime), nameof(BeforeForceCoach), nameof(Restore));
            installed = true;
        }
        catch (Exception ex)
        {
            // No partial bypass on a game version with different teaching methods.
            LongYinTrainerPlugin.Logger.LogWarning("Unlimited teaching unavailable: " + ex.Message);
        }
    }

    internal static bool Available => installed;

    private static bool IsTeaching(Interaction kind) => kind is
        Interaction.TeachNewSkillTime or Interaction.ForceTeachNewSkillTime or
        Interaction.TeachTime or Interaction.ForceTeachTime;

    // Hide only the quota condition during the native button update. Leave
    // the native requirement checks, resource costs and click handling intact.
    private readonly record struct Choice(SinglePlotChoiceData? Data, Interaction Kind);

    private static void BeforeChoice(PlotInteractController __instance, out Choice __state)
    {
        __state = default;
        if (!Active || __instance.choiceData is not { } data) return;
        var kind = data.playerInteractionTimeNeed;
        if (!IsTeaching(kind)) return;
        __state = new Choice(data, kind);
        data.playerInteractionTimeNeed = Interaction.None;
    }

    private static void AfterChoice(Choice __state)
    {
        if (__state.Data is { } data && data.playerInteractionTimeNeed == Interaction.None)
            data.playerInteractionTimeNeed = __state.Kind;
    }

    private readonly record struct Slot(int Index, int Before, int Expected);
    private sealed record Scope(Counts List, Slot First, Slot? Second = null);

    private static void BeforeTeachMenu(PlotController __instance, out Scope? __state)
        => TemporarilyAllow(__instance, Interaction.TeachNewSkillTime, out __state);

    private static void BeforeBatch(PlotController __instance, out Scope? __state)
        => TemporarilyAllow(__instance, Interaction.ForceTeachTime, out __state);

    private static void TemporarilyAllow(PlotController plot, Interaction kind, out Scope? scope)
    {
        scope = null;
        if (!Active) return;
        var list = plot.targetInteractHero?.playerInteractionTimeData?.playerInteractTimeList;
        int i = (int)kind;
        if (list == null || list.Count <= i) return;
        int before = list[i];
        int shown = kind == Interaction.ForceTeachTime ? BatchDays : Math.Max(before, 1);
        if (shown == before) return;
        scope = new Scope(list, new Slot(i, before, shown));
        list[i] = shown;
    }

    // Each native confirmation spends one use from both the ordinary and the
    // sect quota. Capture only that pair on this NPC, even in a multi-day job.
    private static Scope? Capture(HeroData? hero, Interaction first, Interaction second)
    {
        var list = hero?.playerInteractionTimeData?.playerInteractTimeList;
        if (list == null || list.Count <= Math.Max((int)first, (int)second)) return null;
        Slot Spent(Interaction kind)
        {
            int i = (int)kind, before = list[i];
            return new Slot(i, before, unchecked(before - 1));
        }
        return new Scope(list, Spent(first), Spent(second));
    }

    private static void BeforeTeach(PlotController __instance, out Scope? __state)
        => __state = Active ? Capture(__instance.targetInteractHero, Interaction.TeachNewSkillTime, Interaction.ForceTeachNewSkillTime) : null;

    private static void BeforeCoach(PlotController __instance, out Scope? __state)
        => __state = Active ? Capture(__instance.targetInteractHero, Interaction.TeachTime, Interaction.ForceTeachTime) : null;

    private static void BeforeForceCoach(string __0, out Scope? __state)
    {
        __state = null;
        if (!Active || string.IsNullOrEmpty(__0)) return;
        // The working UI may have closed the interaction panel. Native code
        // resolves the NPC from "heroID-skillID" for each individual day.
        int split = __0.IndexOf('-');
        if (split <= 0 || !int.TryParse(__0.AsSpan(0, split), out var id)) return;
        var hero = GameController.Instance?.worldData?.GetHero(id);
        __state = Capture(hero, Interaction.TeachTime, Interaction.ForceTeachTime);
    }

    // Undo only the expected change, including when a call exits exceptionally.
    // No snapshot survives a callback, so native monthly resets remain effective.
    private static void Restore(Scope? __state)
    {
        if (__state == null) return;
        var list = __state.List;
        void Undo(Slot slot)
        {
            if (list.Count > slot.Index && list[slot.Index] == slot.Expected)
                list[slot.Index] = slot.Before;
        }
        Undo(__state.First);
        if (__state.Second is { } other) Undo(other);
    }
}
