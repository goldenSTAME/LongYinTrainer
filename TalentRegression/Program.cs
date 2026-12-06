// Exercise the real editor with stand-ins for native objects. No game files or saves.
var checks = 0;
void Check(bool condition, string name)
{
    if (!condition) throw new Exception(name);
    checks++;
}
void Accepted(string status) => Check(status.StartsWith("已"), status);
void Rejected(string status) => Check(status.StartsWith("未"), status);

var db = GameDataController.Instance.heroTagDataBase;
db[379] = new("传承", "传承");
db[1] = new("甲") { sameMeaning = "组甲", oppositeMeaning = "组乙", replaceTag = new() { "丙" } };
db[2] = new("乙", "高级");
db[3] = new("增益", "特效");
db[4] = new("限时");
db[5] = new("同组") { sameMeaning = "组甲" };
db[6] = new("反向") { sameMeaning = "组乙" };
db[7] = new("互斥") { oppositeMeaning = "组甲" };
db[8] = new("替换") { replaceTag = new() { "甲" } };
db[9] = new("丙");
db[10000] = new("动态");

var world = GameController.Instance.worldData;
var player = world.heroes[0] = new HeroData(0, 2);
var npc = world.heroes[1] = new HeroData(1, 1);
var owned = new HeroTagData(1, -1);
var timed = new HeroTagData(4, 3, "伙伴");
var effect = new HeroTagData(3, -1);
player.heroTagData.AddRange(new[] { owned, timed, effect, new HeroTagData(10000, 0) });

Check(TalentEditing.Owned(player).Single().Pointer == owned.Pointer, "filter owned");
Check(TalentEditing.Available(player).Select(t => t.Id).SequenceEqual(new[] { 2, 5, 6, 7, 8, 9, 379 }), "filter and sort candidates");
Check(TalentEditing.Describe(2) == "乙", "strip native colors");
foreach (int id in new[] { -1, 1, 3, 4, 5, 6, 7, 8, 9, 10000, 999 })
    Rejected(TalentEditing.Add(player, id));
Rejected(TalentEditing.Remove(player, 4, timed.Pointer));
Rejected(TalentEditing.Remove(player, 3, effect.Pointer));
Check(player.Writes == 0 && player.Refreshes == 0, "preflight must not mutate or refresh");

BattleController.Instance.battleState = BattleState.Fighting;
Rejected(TalentEditing.Add(npc, 379));
Rejected(TalentEditing.Remove(player, 1, owned.Pointer));
BattleController.Instance.battleState = BattleState.End;
Rejected(TalentEditing.Add(new HeroData(1, 1), 379));
npc.isTempHero = true;
Rejected(TalentEditing.Add(npc, 379));
npc.isTempHero = false;

// CountHeroData can rebuild time-zero derived tags even when their effects are unchanged.
player.OnRefresh = () => player.heroTagData[3] = new HeroTagData(10000, 0);
Accepted(TalentEditing.Add(player, 2));
Check(player.Refreshes == 1 && npc.Refreshes == 0 && player.heroTagData.Contains(timed), "refresh only selected hero");
Check(TalentEditing.Slots(player).Contains("已满"), "capacity label");
Rejected(TalentEditing.Add(player, 379));
Accepted(TalentEditing.Add(npc, 2));
Rejected(TalentEditing.Add(npc, 379));
var ptr = TalentEditing.Owned(player).Single(x => x.Id == 2).Pointer;
Rejected(TalentEditing.Remove(npc, 2, ptr));
Accepted(TalentEditing.Remove(player, 2, ptr));
Accepted(TalentEditing.Add(player, 2));
Rejected(TalentEditing.Remove(player, 2, ptr));
Check(TalentEditing.Owned(npc).Single().Id == 2, "player edits leave NPC unchanged");
var duplicate = new HeroTagData(2, 5);
npc.heroTagData.Insert(0, duplicate);
Accepted(TalentEditing.Remove(npc, 2, TalentEditing.Owned(npc).Single().Pointer));
Check(npc.heroTagData.Single() == duplicate && npc.Refreshes == 2, "remove only the permanent instance");
Accepted(TalentEditing.Add(npc, 379));

// An unexpected side effect must restore original objects, order, duration and source.
var original = player.heroTagData.ToArray();
player.OnRefresh = () => { timed.leftTime = 1; timed.sourceHero = null; };
Rejected(TalentEditing.Remove(player, 1, owned.Pointer));
Check(player.heroDetailDirty && player.heroTagData.SequenceEqual(original) &&
    timed.leftTime == 3 && timed.sourceHero == "伙伴", "rollback after refresh");
player.OnRefresh = null;
Accepted(TalentEditing.Remove(player, 1, owned.Pointer));
original = player.heroTagData.ToArray();
player.OnAdd = () => player.heroTagData.RemoveAt(0);
Rejected(TalentEditing.Add(player, 1));
Check(player.heroTagData.SequenceEqual(original), "rollback after unexpected replacement");
Console.WriteLine($"TalentRegression passed {checks} checks.");

namespace Il2CppSystem.Collections.Generic
{
    class List<T> : System.Collections.Generic.List<T> { }
}
class GameController { public static GameController Instance = new(); public WorldData worldData = new(); }
class WorldData
{
    public Dictionary<int, HeroData> heroes = new();
    public HeroData? GetHero(int id) => heroes.GetValueOrDefault(id);
}
enum BattleState { None, Fighting, End }
class BattleController { public static BattleController Instance = new(); public BattleState battleState; }
class GameDataController
{
    public static GameDataController Instance = new();
    public Dictionary<int, HeroTagDataBase> heroTagDataBase = new();
}
record HeroTagDataBase(string name, string category = "基础", int value = 1)
{
    public string sameMeaning = "", oppositeMeaning = "";
    public List<string> replaceTag = new();
    public string GetDescribe(bool showTarget) => $"[ABCDEF]{name}[-]";
}
class NativeObject
{
    private static int next;
    public IntPtr Pointer = new(++next);
}
class HeroTagData : NativeObject
{
    public int tagID;
    public float leftTime;
    public string? sourceHero;
    public HeroTagData(int id, float time, string? source = null) => (tagID, leftTime, sourceHero) = (id, time, source);
    public HeroTagDataBase DataBase() => GameDataController.Instance.heroTagDataBase[tagID];
    public bool IsPermanentTag() => leftTime == -1 && DataBase().category != "特效";
}
class HeroData : NativeObject
{
    public int heroID, limit, Refreshes, Writes;
    public string heroName => $"角色{heroID}";
    public bool isTempHero, heroDetailDirty;
    public Il2CppSystem.Collections.Generic.List<HeroTagData> heroTagData = new();
    public Action? OnRefresh, OnAdd;
    public HeroData(int id, int slots) => (heroID, limit) = (id, slots);
    public int GetMaxTagNum() => limit;
    public int GetHeroPermanentTagNum() => heroTagData.Count(t => t.IsPermanentTag());
    public void AddTag(int id, float time, string? source, bool show, bool dirty)
    {
        Writes++;
        heroTagData.Add(new HeroTagData(id, time, source));
        OnAdd?.Invoke();
    }
    public void RemoveTag(int id, bool show) { Writes++; heroTagData.RemoveAll(t => t.tagID == id); }
    public void CheckHeroDetailDirty(bool force)
    {
        if (!force || !heroDetailDirty) throw new Exception("missing forced refresh");
        Refreshes++;
        heroDetailDirty = false;
        OnRefresh?.Invoke();
    }
}
