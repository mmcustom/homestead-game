using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// The Inventory screen's Stored view (docs/superpowers/specs/2026-12-23-request-board-design.md; Mike, 2026-12-23: "we'll need a screen to check
// the storage inventory"): everything held in the stores on the property (WoodManager.IsStore), one row per item with the total and where it is,
// nearest store first, grouped by category like the pack, with a Find box. Read-only: things go in and out at the store itself (E).
// It covers the whole Inventory screen while it is shown; Back to Pack hides it again.
public class StoredView
{
    RectTransform root, list;
    InputField find;
    Text summary;
    Action onBack;

    public const float Padding = 22f;   // clear of the frame

    public bool Shown => root != null && root.gameObject.activeSelf;

    public static StoredView Build(RectTransform area, Action onBack)
    {
        var view = new StoredView { onBack = onBack };
        Image cover = UiKit.Image(area, "Stored", UiKit.PanelColor);
        cover.raycastTarget = true;
        view.root = cover.rectTransform;
        view.root.Fill();
        // Everything sits inside the screen's wooden frame, which overlapped the first letters (Mike's playtest, 2026-12-26).
        var inner = (RectTransform)new GameObject("Inner", typeof(RectTransform)).transform;
        inner.SetParent(view.root, false);
        inner.Fill(StoredView.Padding, StoredView.Padding * 0.6f, StoredView.Padding, StoredView.Padding * 0.6f);

        Text title = UiKit.Heading(inner, "Title", "Stored on your property", 30);
        Top(title.rectTransform, 0f, 46f, 0f, 0.45f);
        view.find = UiKit.Input(inner, "Find", "Find…", 22, false);
        Top((RectTransform)view.find.transform, 0f, 46f, 0.47f, 0.77f);
        view.find.onValueChanged.AddListener(_ => view.Refresh());
        Button back = UiKit.Button(inner, "Back to Pack", "Back to Pack", 22, () => view.Hide(true));
        Top((RectTransform)back.transform, 0f, 46f, 0.79f, 1f);

        view.summary = UiKit.Text(inner, "Summary", "", 20, UiKit.InkMuted);
        Top(view.summary.rectTransform, 52f, 30f, 0f, 1f);

        view.list = UiKit.ScrollList(inner, "Rows", 4f, true);
        ((RectTransform)view.list.parent).Fill(0f, 0f, 0f, 88f);

        view.root.gameObject.SetActive(false);
        return view;
    }

    public void Show()
    {
        root.gameObject.SetActive(true);
        root.SetAsLastSibling();
        Refresh();
    }

    public void Hide(bool back = false)
    {
        if (root == null || !root.gameObject.activeSelf)
            return;
        root.gameObject.SetActive(false);
        UiKit.ReleaseFocus();
        if (back)
            onBack?.Invoke();
    }

    public void Refresh()
    {
        if (root == null || !root.gameObject.activeSelf)
            return;
        UiKit.Clear(list);
        if (WoodManager.Instance == null)
            return;

        List<StoreTotals.Row> rows = StoreTotals.Rows(WoodManager.Instance.StoreEntries());
        string filter = find != null ? find.text : "";
        int shown = 0, items = 0;
        foreach (ItemCategory category in Enum.GetValues(typeof(ItemCategory)))
        {
            var inGroup = new List<(string name, StoreTotals.Row row)>();
            foreach (StoreTotals.Row row in rows)
            {
                ItemDefinition item = ItemDatabase.Get(row.itemId);
                ItemCategory group = item != null ? item.Category : ItemCategory.Resource;
                string name = item != null ? item.DisplayName : row.itemId;
                if (group == category && StoreTotals.Matches(name, filter))
                    inGroup.Add((name, row));
            }
            if (inGroup.Count == 0)
                continue;
            inGroup.Sort((a, b) => string.Compare(a.name, b.name, StringComparison.OrdinalIgnoreCase));
            UiKit.Height(UiKit.Text(list, category + " Heading", GroupName(category), 24, UiKit.HeadingColor, TextAnchor.LowerLeft, FontStyle.Bold), 40f);
            foreach ((string name, StoreTotals.Row row) in inGroup)
            {
                string text = $"<b>{name}</b>   {row.total}\n<size=20><color=#6B5538>{StoreTotals.Where(row)}</color></size>";
                Text line = UiKit.Text(list, name, text, 24, UiKit.Ink, TextAnchor.MiddleLeft);
                line.horizontalOverflow = HorizontalWrapMode.Wrap;
                UiKit.Height(line, 62f);
                shown++;
            }
            items += inGroup.Count;
        }

        if (rows.Count == 0)
            summary.text = "Nothing is stored yet. Put things in a barn, bin, cache or shelf with E.";
        else if (shown == 0)
            summary.text = "Nothing stored matches that.";
        else
            summary.text = $"{items} kind{(items == 1 ? "" : "s")} of thing in your stores, nearest store first.";
    }

    static string GroupName(ItemCategory category)
    {
        switch (category)
        {
            case ItemCategory.Resource: return "Resources";
            case ItemCategory.Tool: return "Tools";
            case ItemCategory.Consumable: return "Food and supplies";
            case ItemCategory.Material: return "Materials";
            default: return "Clothing";
        }
    }

    // Top band of the parent, from xMin to xMax of its width, top and height in pixels.
    static void Top(RectTransform rt, float top, float height, float xMin, float xMax)
    {
        rt.anchorMin = new Vector2(xMin, 1f);
        rt.anchorMax = new Vector2(xMax, 1f);
        rt.pivot = new Vector2(0.5f, 1f);
        rt.offsetMin = new Vector2(0f, -top - height);
        rt.offsetMax = new Vector2(0f, -top);
    }
}
