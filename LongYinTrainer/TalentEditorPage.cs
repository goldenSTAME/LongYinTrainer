using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using UnityEngine.UI;

public static partial class TrainerBehaviour
{
    private static void BuildTalentEditor(HeroData hero)
    {
        const int perPage = 14;
        var p = NativePageParent;
        var world = GameController.Instance?.worldData;
        var rows = new List<TalentEditing.Entry>();
        var cells = new Button[perPage];
        TalentEditing.Entry? chosen = null;
        int page = 0;
        bool adding = false;
        string[] groups = { "全部", "武学", "天生", "高级", "技艺", "战法", "志向", "喜好" };
        var filters = new Button[groups.Length];
        int group = 0;
        Button owned = null!, catalog = null!, previous = null!, next = null!, confirm = null!;
        InputField search = null!;
        Text capacity = null!, empty = null!, count = null!, title = null!, meta = null!, detail = null!;

        owned = AddButton(p, "已拥有", new Vector2(0, 55), new Vector2(136, 39), () => Switch(false));
        catalog = AddButton(p, "新增天赋", new Vector2(148, 55), new Vector2(136, 39), () => Switch(true));
        search = AddInput(p, "", new Vector2(310, 55), new Vector2(298, 39));
        var hint = AddText(search.transform, "名称、分类或完整 ID", new Vector2(9, 0), new Vector2(275, 39), 15);
        hint.color = ControlInk;
        search.placeholder = hint;
        AddButton(p, "搜索", new Vector2(620, 55), new Vector2(95, 39), () => Refresh(0));
        AddButton(p, "重置", new Vector2(725, 55), new Vector2(85, 39), () => Switch(adding));
        capacity = AddText(p, "", new Vector2(815, 55), new Vector2(210, 39), 17, TextAnchor.MiddleRight);
        FitButtonLabel(capacity);
        for (int i = 0; i < groups.Length; i++)
        {
            int index = i;
            filters[i] = AddButton(p, groups[i], new Vector2(i * 76, 113), new Vector2(72, 34),
                () => { group = index; Refresh(0); });
        }
        for (int i = 0; i < perPage; i++)
        {
            int cell = i;
            cells[i] = AddButton(p, "", new Vector2(i % 2 * 308, 161 + i / 2 * 53),
                new Vector2(296, 44), () => Select(cell));
        }
        empty = AddText(p, "", new Vector2(0, 235), new Vector2(604, 98), 18, TextAnchor.MiddleCenter);
        previous = AddButton(p, "上一页", new Vector2(0, 544), new Vector2(124, 40), () => Render(page - 1));
        count = AddText(p, "", new Vector2(128, 544), new Vector2(348, 40), 17, TextAnchor.MiddleCenter);
        next = AddButton(p, "下一页", new Vector2(480, 544), new Vector2(124, 40), () => Render(page + 1));

        var card = UiObject("TalentDetail", p, new Vector2(397, 470), new Vector2(632, 113));
        card.AddComponent<Image>().color = FieldPaper;
        title = AddText(card.transform, "", new Vector2(19, 12), new Vector2(360, 43), 22);
        FitButtonLabel(title);
        meta = AddText(card.transform, "", new Vector2(19, 55), new Vector2(360, 32), 16);
        detail = AddText(card.transform, "", new Vector2(19, 98), new Vector2(360, 286), 17, TextAnchor.UpperLeft);
        FitButtonLabel(detail);
        confirm = AddButton(card.transform, "", new Vector2(19, 402), new Vector2(359, 40), Apply);
        AddText(p, "只编辑永久天赋。确认后立即生效，保存游戏后保留。请核对上方角色，建议先另存一档。", new Vector2(0, 593), new Vector2(1030, 36), 16);
        Switch(false);

        void Switch(bool add)
        {
            adding = add;
            Highlight(owned, !add);
            Highlight(catalog, add);
            group = 0;
            search.text = "";
            Refresh(0);
        }

        bool Current()
        {
            if (world != null && GameController.Instance?.worldData?.Pointer == world.Pointer &&
                TargetHero()?.Pointer == hero.Pointer) return true;
            _status = "存档或角色已切换，请核对姓名和 ID 后重新选择。";
            _characterEditor = 0;
            RequestPageRebuild();
            return false;
        }

        void Refresh(int targetPage)
        {
            if (!Current()) return;
            var query = search.text.Trim();
            for (int i = 0; i < groups.Length; i++) Highlight(filters[i], group == i);
            try
            {
                rows.Clear();
                capacity.text = TalentEditing.Slots(hero);
                var source = adding ? TalentEditing.Available(hero) : TalentEditing.Owned(hero);
                foreach (var t in source)
                {
                    if (group != 0 && groups[group] != t.Category) continue;
                    if (query.Length == 0 || t.Name.Contains(query, StringComparison.OrdinalIgnoreCase) ||
                        t.Category.Contains(query, StringComparison.OrdinalIgnoreCase) ||
                        t.Id.ToString(CultureInfo.InvariantCulture) == query)
                        rows.Add(t);
                }
                empty.text = group != 0 || query.Length > 0 ? "没有找到匹配的天赋，点重置可恢复列表。"
                    : adding ? "没有其他可新增的天赋。" : "当前角色没有可移除的永久天赋。";
            }
            catch (Exception ex)
            {
                rows.Clear();
                empty.text = "读取天赋失败，请重新选择角色。";
                _status = ex.Message;
            }
            Render(targetPage);
        }

        void Render(int targetPage)
        {
            int pages = Math.Max(1, (rows.Count + perPage - 1) / perPage);
            page = Math.Clamp(targetPage, 0, pages - 1);
            for (int i = 0; i < cells.Length; i++)
            {
                int index = page * perPage + i;
                cells[i].gameObject.SetActive(index < rows.Count);
                if (index >= rows.Count) continue;
                var item = rows[index];
                cells[i].GetComponentInChildren<Text>().text = $"{item.Name}  ·  {item.Id}";
                Highlight(cells[i], false);
            }
            count.text = $"共 {rows.Count} 项　 第 {page + 1} / {pages} 页";
            empty.gameObject.SetActive(rows.Count == 0);
            previous.gameObject.SetActive(page > 0);
            next.gameObject.SetActive(page + 1 < pages);
            chosen = null;
            title.text = adding ? "新增天赋" : "已拥有的天赋";
            meta.text = "";
            detail.text = adding ? "在左侧选择天赋，查看效果后确认新增。槽位已满或天赋冲突时，保留原有天赋。"
                : "在左侧选择天赋，查看效果后确认移除。限时和装备效果不会列在这里。";
            confirm.gameObject.SetActive(false);
        }

        static void Highlight(Button button, bool selected)
        {
            if (!selected) { StylePaperChoice(button); return; }
            button.GetComponent<Image>().color = ControlInk;
            button.GetComponentInChildren<Text>().color = LightText;
        }

        void Select(int cell)
        {
            if (!Current()) return;
            chosen = rows[page * perPage + cell];
            for (int i = 0; i < cells.Length; i++)
                if (cells[i].gameObject.activeSelf) Highlight(cells[i], i == cell);
            title.text = chosen.Name;
            meta.text = $"{chosen.Category}　ID {chosen.Id}";
            detail.text = TalentEditing.Describe(chosen.Id)
                .Replace("<color=#00B400>", "<color=#26603E>", StringComparison.OrdinalIgnoreCase);
            confirm.gameObject.SetActive(true);
            confirm.GetComponent<Image>().color = ButtonSurface(adding ? "应用" : "删除");
            confirm.GetComponentInChildren<Text>().text = adding ? "确认新增" : "确认移除";
        }

        void Apply()
        {
            if (chosen == null || !Current()) return;
            _status = adding ? TalentEditing.Add(hero, chosen.Id)
                : TalentEditing.Remove(hero, chosen.Id, chosen.Pointer);
            Refresh(page);
        }
    }
}
