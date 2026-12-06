using System.Runtime.CompilerServices;
using Counts = Il2CppSystem.Collections.Generic.List<int>;

// Run the real Harmony prefixes and finalizers against small managed stand-ins.
// These tests do not exercise IL2CPP marshalling or load a game save.
internal static class Program
{
    static int passed;
    static void Check(bool condition, [CallerArgumentExpression("condition")] string? expression = null)
    {
        if (!condition) throw new InvalidOperationException(expression);
        passed++;
    }

    static void Main()
    {
        TeachingLimits.Install(new HarmonyLib.Harmony("teaching.test"), new BepInEx.Configuration.ConfigFile());
        Check(TeachingLimits.Available && !TeachingLimits.Enabled.Value);
        var plot = new PlotController();
        var menu = new PlotInteractController();
        var other = GameController.Instance.worldData.GetHero(42)!.playerInteractionTimeData.playerInteractTimeList;
        var counts = plot.Counts;
        plot.TeachNewSkillToNPC();
        Check(!plot.Entered);

        TeachingLimits.Enabled.Value = true;
        for (int id = 1; id <= 28; id++)
        {
            menu.choiceData.playerInteractionTimeNeed = (PlayerInteractionTimeType)id;
            menu.RequirementsMet = true;
            menu.Update();
            Check(menu.CanSelect == (id is 4 or 14 or 19 or 20));
            Check((int)menu.choiceData.playerInteractionTimeNeed == id);
            menu.RequirementsMet = false;
            menu.Update();
            Check(!menu.CanSelect);
        }

        foreach (int n in new[] { -3, 0, 1, 2, 3, 7, 100000 })
        {
            counts[4] = counts[14] = counts[19] = counts[20] = n;
            plot.TeachNewSkillToNPC();
            Check(plot.Entered && counts[4] == n);
            plot.ForceTeachNPCChoosen();
            plot.ForceTeachNPCContinue("10");
            Check(plot.BatchDays == 3 && plot.OfferedDays == 3 && counts[20] == n);

            for (int i = 0; i < 3; i++)
            {
                var before = counts[7];
                plot.TeachNewSkillToNPCSure("10");
                plot.ForceTeachNewSkillToNPCSure("10");
                plot.TeachNPCSure("10");
                plot.TeachStudyingNpc();
                Check(counts[4] == n && counts[19] == n && counts[14] == n && counts[20] == n);
                Check(counts[7] == before + 1);
            }

            // An exception after one deduction still restores it and propagates.
            try { plot.TeachNewSkillToNPCSure("interrupt"); throw new Exception("Expected interruption"); }
            catch (OperationCanceledException) { }
            Check(counts[4] == n && counts[19] == n);

            // Daily coaching can target an NPC different from the open dialogue.
            other[14] = n;
            other[20] = 2;
            plot.ForceTeachNpcOneTime("42-10");
            Check(other[14] == n && other[20] == 2 && counts[14] == n);
        }

        TeachingLimits.Enabled.Value = false;
        counts[4] = counts[19] = 1;
        counts[20] = 2;
        plot.TeachNewSkillToNPCSure("10");
        Check(counts[4] == 0 && counts[19] == 0);
        plot.TeachNewSkillToNPC();
        Check(!plot.Entered);
        plot.ForceTeachNPCContinue("10");
        Check(plot.BatchDays == 2);
        menu.RequirementsMet = true;
        menu.choiceData.playerInteractionTimeNeed = PlayerInteractionTimeType.TeachTime;
        menu.Update();
        Check(!menu.CanSelect);
        Console.WriteLine($"Teaching regression passed ({passed} assertions).");
    }
}

namespace BepInEx.Configuration
{
    public class ConfigEntry<T> { public T Value = default!; }
    public class ConfigFile
    {
        public ConfigEntry<T> Bind<T>(string section, string key, T value, string description) => new() { Value = value };
    }
}
namespace Il2CppSystem.Collections.Generic { public class List<T> : System.Collections.Generic.List<T> { } }
public static class LongYinTrainerPlugin
{
    public static class Logger { public static void LogWarning(string s) => Console.Error.WriteLine(s); }
}
public enum PlayerInteractionTimeType
{
    None = 0, TeachNewSkillTime = 4, TeachTime = 14, ForceTeachNewSkillTime = 19, ForceTeachTime = 20
}
public class SinglePlotChoiceData { public PlayerInteractionTimeType playerInteractionTimeNeed; }
public class PlotInteractController
{
    public SinglePlotChoiceData choiceData = new();
    public bool RequirementsMet, CanSelect;
    [MethodImpl(MethodImplOptions.NoInlining)]
    public void Update() => CanSelect = RequirementsMet && choiceData.playerInteractionTimeNeed == 0;
}
public class HeroData { public PlayerInteractionTimeData playerInteractionTimeData = new(); }
public class PlayerInteractionTimeData
{
    public Counts playerInteractTimeList = new();
    public PlayerInteractionTimeData() => playerInteractTimeList.AddRange(new int[29]);
}
public class WorldData
{
    readonly HeroData hero = new();
    public HeroData? GetHero(int id) => id == 42 ? hero : null;
}
public class GameController
{
    public static GameController Instance = new();
    public WorldData worldData = new();
}
public class PlotController
{
    public HeroData targetInteractHero = new();
    public Counts Counts => targetInteractHero.playerInteractionTimeData.playerInteractTimeList;
    public bool Entered;
    public int BatchDays, OfferedDays;
    [MethodImpl(MethodImplOptions.NoInlining)]
    public void TeachNewSkillToNPC() => Entered = Counts[4] > 0;
    [MethodImpl(MethodImplOptions.NoInlining)]
    public void ForceTeachNPCChoosen() => OfferedDays = Counts[20];
    [MethodImpl(MethodImplOptions.NoInlining)]
    public void ForceTeachNPCContinue(string id) => BatchDays = Counts[20];
    [MethodImpl(MethodImplOptions.NoInlining)]
    public void TeachNewSkillToNPCSure(string id)
    {
        Counts[4]--;
        if (id == "interrupt") throw new OperationCanceledException();
        Counts[19]--;
    }
    [MethodImpl(MethodImplOptions.NoInlining)]
    public void ForceTeachNewSkillToNPCSure(string id) { Counts[4]--; Counts[19]--; }
    [MethodImpl(MethodImplOptions.NoInlining)]
    public void TeachNPCSure(string id) { Counts[14]--; Counts[20]--; }
    [MethodImpl(MethodImplOptions.NoInlining)]
    public void TeachStudyingNpc() { Counts[14]--; Counts[20]--; Counts[7]++; }
    [MethodImpl(MethodImplOptions.NoInlining)]
    public void ForceTeachNpcOneTime(string data)
    {
        var hero = GameController.Instance.worldData.GetHero(int.Parse(data.Split('-')[0]))!;
        hero.playerInteractionTimeData.playerInteractTimeList[14]--;
        hero.playerInteractionTimeData.playerInteractTimeList[20]--;
    }
}
