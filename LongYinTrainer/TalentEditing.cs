using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using NativeTags = Il2CppSystem.Collections.Generic.List<HeroTagData>;

// Only edit the world's own heroes and definitions from the static database.
// IDs >= 10000 belong to the world's temporary effects. The native permanent
// predicate also excludes the 特效 category and durations other than -1.
internal static class TalentEditing
{
    internal sealed record Entry(int Id, string Name, string Category, int Value, IntPtr Pointer);

    private static bool Editable(int id, HeroTagDataBase? d) =>
        id >= 0 && id < 10000 && d != null && d.category != "特效" && !string.IsNullOrWhiteSpace(d.name);

    private static HeroTagDataBase? Definition(int id)
    {
        var definitions = GameDataController.Instance?.heroTagDataBase;
        if (id < 0 || id >= 10000 || definitions == null || !definitions.ContainsKey(id)) return null;
        var definition = definitions[id];
        return Editable(id, definition) ? definition : null;
    }

    private static Entry Row(int id, HeroTagDataBase d, IntPtr pointer) =>
        new(id, d.name, d.category ?? "", d.value, pointer);

    internal static List<Entry> Owned(HeroData hero)
    {
        var result = new List<Entry>();
        var tags = hero.heroTagData;
        for (int i = 0; tags != null && i < tags.Count; i++)
        {
            var t = tags[i];
            if (t != null && Definition(t.tagID) is { } d && t.IsPermanentTag())
                result.Add(Row(t.tagID, d, t.Pointer));
        }
        return result;
    }

    internal static List<Entry> Available(HeroData hero)
    {
        var result = new List<Entry>();
        var definitions = GameDataController.Instance?.heroTagDataBase;
        var tags = hero.heroTagData;
        if (definitions == null || tags == null) return result;
        var present = new HashSet<int>();
        for (int i = 0; i < tags.Count; i++)
            if (tags[i] is { } tag) present.Add(tag.tagID);
        foreach (var pair in definitions)
            if (!present.Contains(pair.Key) && pair.Value is { } d && Editable(pair.Key, d))
                result.Add(Row(pair.Key, d, IntPtr.Zero));
        result.Sort((a, b) => a.Id.CompareTo(b.Id));
        return result;
    }

    internal static string Describe(int id)
    {
        try
        {
            var text = Definition(id)?.GetDescribe(true) ?? "";
            return Regex.Replace(text, @"\[(?:[a-fA-F0-9]{6}(?:[a-fA-F0-9]{2})?|-)\]", "").Trim();
        }
        catch { return "暂时无法显示效果说明。"; }
    }

    internal static string Slots(HeroData hero)
    {
        int count = hero.GetHeroPermanentTagNum(), limit = hero.GetMaxTagNum();
        return $"永久天赋 {count} / {limit}" + (count >= limit ? "（已满）" : "");
    }

    private static bool Matches(string? a, string? b) =>
        !string.IsNullOrEmpty(a) && string.Equals(a, b, StringComparison.Ordinal);

    private static bool Conflicts(HeroTagDataBase a, HeroTagDataBase b) =>
        Matches(a.sameMeaning, b.sameMeaning) || Matches(a.sameMeaning, b.oppositeMeaning) ||
        Matches(b.sameMeaning, a.oppositeMeaning) ||
        a.replaceTag?.Contains(b.name) == true || b.replaceTag?.Contains(a.name) == true;

    internal static string Add(HeroData hero, int id) => Edit(hero, id, null);
    internal static string Remove(HeroData hero, int id, IntPtr pointer) => Edit(hero, id, pointer);

    private sealed record Saved(HeroTagData Tag, int Id, float Time, string? Source);

    private static string Edit(HeroData hero, int id, IntPtr? pointer)
    {
        bool adding = !pointer.HasValue;
        var verb = adding ? "添加" : "移除";
        try
        {
            var world = GameController.Instance?.worldData;
            if (world == null || hero == null || hero.isTempHero || world.GetHero(hero.heroID)?.Pointer != hero.Pointer)
                throw new InvalidOperationException("请重新选择当前存档中的角色。");
            var battle = BattleController.Instance;
            if (battle != null && battle.battleState != BattleState.None && battle.battleState != BattleState.End)
                throw new InvalidOperationException("请在战斗结束后修改天赋。");
            var d = Definition(id) ?? throw new InvalidOperationException("该条目不是可编辑的永久天赋。");
            var tags = hero.heroTagData ?? throw new InvalidOperationException("角色的天赋尚未加载。");
            var before = new List<Saved>(tags.Count);
            for (int i = 0; i < tags.Count; i++)
            {
                var t = tags[i] ?? throw new InvalidOperationException("天赋列表不完整。");
                before.Add(new Saved(t, t.tagID, t.leftTime, t.sourceHero));
                if (!adding) continue;
                if (t.tagID == id) throw new InvalidOperationException("角色已有该天赋或同名临时效果。");
                var current = t.DataBase();
                if (current == null) throw new InvalidOperationException("无法检查现有天赋。");
                if (Conflicts(current, d))
                    throw new InvalidOperationException($"与「{current.name}」冲突，保留了原有效果。");
            }
            if (adding && hero.GetHeroPermanentTagNum() >= hero.GetMaxTagNum())
                throw new InvalidOperationException("永久天赋槽位已满，请先移除一个天赋。");
            int index = adding ? -1 : before.FindIndex(s =>
                s.Id == id && s.Tag.Pointer == pointer && s.Tag.IsPermanentTag());
            if (!adding && index < 0) throw new InvalidOperationException("列表已变化，请重新选择天赋。");
            var success = $"已为{hero.heroName}{verb}「{d.name}」。";
            try
            {
                // UnderstandTag also removes the listed replacements and adds a log.
                // RemoveTag by ID is ambiguous if both a timed and permanent copy exist.
                if (adding) hero.AddTag(id, -1f, null, false, true);
                else if (before.Count(s => s.Id == id) == 1) hero.RemoveTag(id, false);
                else tags.RemoveAt(index);
                Validate(tags, before, id, index, false);
                hero.heroDetailDirty = true;
                hero.CheckHeroDetailDirty(true);
                Validate(hero.heroTagData, before, id, index, true);
                return success;
            }
            catch
            {
                tags.Clear();
                foreach (var s in before)
                {
                    s.Tag.tagID = s.Id;
                    s.Tag.leftTime = s.Time;
                    s.Tag.sourceHero = s.Source;
                    tags.Add(s.Tag);
                }
                hero.heroTagData = tags;
                hero.heroDetailDirty = true;
                throw;
            }
        }
        catch (Exception ex) { return $"未{verb}。{ex.Message}"; }
    }

    // CountHeroData rebuilds equipment/party tags with leftTime == 0.
    // All other native instances and durations must survive the edit unchanged.
    private static void Validate(NativeTags tags, List<Saved> before, int id, int removed, bool recalculated)
    {
        var expected = before.Where((s, i) => i != removed && (!recalculated || s.Time != 0))
            .ToDictionary(s => s.Tag.Pointer);
        int added = 0;
        for (int i = 0; i < tags.Count; i++)
        {
            var t = tags[i];
            if (recalculated && t.leftTime == 0) continue;
            if (expected.Remove(t.Pointer, out var s))
            {
                if (t.tagID == s.Id && t.leftTime == s.Time && t.sourceHero == s.Source) continue;
            }
            else if (removed < 0 && t.tagID == id && t.IsPermanentTag())
            {
                added++;
                continue;
            }
            throw new InvalidOperationException("游戏会改变其他天赋，已撤销本次编辑。");
        }
        if (expected.Count != 0 || added != (removed < 0 ? 1 : 0))
            throw new InvalidOperationException("游戏未接受单项修改，已撤销本次编辑。");
    }
}
