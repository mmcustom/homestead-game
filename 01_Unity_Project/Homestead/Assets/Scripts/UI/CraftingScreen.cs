using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// Crafting_System.md's Craft and Build screen (approved 2026-10-09, key B; also a button on the Inventory screen). Two
// top tabs share one layout: category tabs and a scrolling list on the left, the selected entry on the right with its
// description, what it makes or needs, a have / need line per ingredient (green when enough, red when short) and an
// action button.
//   Craft — every recipe in Crafting.Recipes, grouped into six categories, the ones makeable right now listed first.
//     Arrows and Cordage have the shared quantity stepper (Quantity_Controls.md, Part 2: - / + / Max or a typed amount, at most what the
//     materials allow, never over 99). Crafting stays instant, with no timer, skill or station.
//   Build — what the Inventory screen's Build area held: the Campfire (FireManager), the shelters and storage piles
//     (WoodManager.Buildable), and the Small Cabin site, which you finish by pounding it with the Hammer at the site.
//     Costs, the Hammer requirement, placement and the CanBuildPile / CanCompleteCabin reasons are unchanged — this
//     screen only asks them. Build closes the screen and starts Placement Mode (PlacementMode), which shows a ghost where the
//     structure will go and builds it only when the player confirms.
// Clicking an action that can't go ahead shows the Inventory screen's missing-materials banner (ScreenBanner). Hovering
// a list row shows its detail in the right panel in place of the selected entry's. The lists refresh live as the pack
// changes and a few times a second for things that move (reach to a cabin site, the equipped Hammer).
public class CraftingScreen : GameScreen
{
    public override string Title => "Craft and Build";

    enum Mode { Craft, Build }

    static readonly string[] CraftCategories =
        { "Tools", "Hunting and Fishing", "Fire, Light and Cooking", "Gear and Sugaring", "Materials and Parts" };
    static readonly string[] BuildCategories =
        { "Home and Shelter", "Storage", "Water and Sanitation", "Kitchen and Food", "Workshops and Industry", "Garden and Greenhouse", "Power",
          "Machinery and Vehicles", "Farming and Livestock" }; // Farming waits for its slice: a group with nothing in it stays hidden

    // Two lines per row (2026-11-19): the name and its HAVE / SHORT / NEED marker on top, the cost below (it wraps to a second line), so long
    // names no longer run into the cost; the picture (item or structure) down the left.
    const float RowHeight = 74f;
    const float RowIconSize = 62f, RowIconPad = 6f;
    const float RefreshSeconds = 0.25f;
    static readonly Color Good = UiKit.InkAccent;   // green ink on the parchment
    static readonly Color Bad = UiKit.InkWarning;

    // A staged site counts as "placed nearby" for the have / need lines when it is this close to the player (metres). Display only.
    const float NearbySiteMetres = 30f;

    // One row of either tab, rebuilt from the game state on every refresh.
    class Entry
    {
        public string key, name, category, help, info, cost, actionLabel, failHeading;
        public bool can, multi;
        public string reason;                              // why not, for Build (Craft's is its have / need lines)
        public string marker = "";                         // HAVE / SHORT / NEED beside the row's name (MaterialCheckRules.RowMarker)
        public List<List<MaterialLine>> sets = new List<List<MaterialLine>>(); // alternatives; one set for most
        // A build in stages (the Covered Kitchen): the same materials as one set, shown stage by stage.
        public List<(string title, List<MaterialLine> lines)> stages;
        public List<(string text, int state)> notes = new List<(string, int)>(); // state: 0 plain, 1 ok, 2 short
        public Crafting.Recipe recipe;
        public int maxCrafts;
        public System.Action act;
    }

    ScreenBanner banner = new ScreenBanner();
    Button[] modeButtons = new Button[2];
    Button[] categoryButtons = new Button[9]; // three rows of three: the Build tab has seven groups
    Text[] categoryLabels = new Text[9];
    RectTransform list;
    Text nameLabel, helpLabel, infoLabel, reqHeading, reqLabel, reasonLabel;
    QuantityStepper quantityStepper; // the amount to craft, for every Craft recipe
    readonly Dictionary<string, int> craftAmounts = new Dictionary<string, int>(); // the amount chosen per recipe while the screen is open
    bool craftMax;                   // Shift-click on Craft: make as many as the materials and the pack allow
    string stepperKey;               // the entry the stepper's amount belongs to: a new selection starts again at 1
    Button actionButton;
    Text actionLabel;

    Mode mode = Mode.Craft;
    readonly int[] categoryIndex = new int[2];
    readonly string[] selectedKey = new string[2];
    string hoverKey;
    string lastSignature, lastVisibleMarker;
    List<Entry> allEntries = new List<Entry>();
    List<Entry> shown = new List<Entry>();
    readonly Dictionary<string, Button> rows = new Dictionary<string, Button>();
    PlayerController player;
    InventoryManager watched;
    float nextRefresh;
    string notice;
    float noticeUntil;

    // --- Building the layout ---

    public override void Build(RectTransform area)
    {
        // The two top tabs.
        string[] modeNames = { "Craft", "Build" };
        for (int i = 0; i < 2; i++)
        {
            var chosen = (Mode)i;
            Button tab = UiKit.Button(area, modeNames[i] + " Mode", modeNames[i], 26, () => SetMode(chosen));
            var rt = (RectTransform)tab.transform;
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0f, 1f);
            rt.sizeDelta = new Vector2(190f, 48f);
            rt.anchoredPosition = new Vector2(i * 200f, 0f);
            modeButtons[i] = tab;
        }

        RectTransform left = UiKit.Rect("Left", area);
        left.anchorMin = Vector2.zero;
        left.anchorMax = new Vector2(0.46f, 1f);
        left.offsetMin = Vector2.zero;
        left.offsetMax = new Vector2(0f, -60f);

        RectTransform right = UiKit.Rect("Right", area);
        right.anchorMin = new Vector2(0.48f, 0f);
        right.anchorMax = Vector2.one;
        right.offsetMin = Vector2.zero;
        right.offsetMax = new Vector2(0f, -60f);

        // Category tabs: three to a row, up to three rows (the Build tab's seven take three, the Craft tab's five two); the list starts under the last row.
        for (int i = 0; i < categoryButtons.Length; i++)
        {
            int index = i;
            Button button = UiKit.Button(left, "Category " + i, "", 16, () => SetCategory(index));
            var rt = (RectTransform)button.transform;
            int column = i % 3, row = i / 3;
            rt.anchorMin = new Vector2(column / 3f, 1f);
            rt.anchorMax = new Vector2((column + 1) / 3f, 1f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.offsetMin = new Vector2(column == 0 ? 0f : 2f, -row * 50f - 46f);
            rt.offsetMax = new Vector2(column == 2 ? 0f : -2f, -row * 50f);
            categoryLabels[i] = button.GetComponentInChildren<Text>();
            categoryLabels[i].rectTransform.Fill(4f, 0f, 4f, 0f);
            categoryLabels[i].lineSpacing = 0.9f;
            categoryButtons[i] = button;
        }

        list = UiKit.ScrollList(left, "List", withScrollbar: true);
        ((RectTransform)list.parent).Fill(0f, 0f, 0f, 108f);

        // The selected entry.
        nameLabel = UiKit.Text(right, "Name", "", 36, UiKit.Ink, TextAnchor.MiddleLeft, FontStyle.Bold);
        Top(nameLabel.rectTransform, 0f, 46f);
        helpLabel = UiKit.Text(right, "Description", "", 20, UiKit.Ink, TextAnchor.UpperLeft);
        Top(helpLabel.rectTransform, 50f, 84f);
        infoLabel = UiKit.Text(right, "Info", "", 19, UiKit.InkMuted, TextAnchor.MiddleLeft);
        Top(infoLabel.rectTransform, 136f, 28f);
        reqHeading = UiKit.Heading(right, "Needs Heading", "", 24, TextAnchor.MiddleLeft);
        Top(reqHeading.rectTransform, 172f, 32f);
        reqLabel = UiKit.Text(right, "Needs", "", 23, UiKit.Ink, TextAnchor.UpperLeft);
        reqLabel.lineSpacing = 1.1f;
        // Down to just above the reason line, so a long list (the Covered Kitchen's two stages) has room without a smaller font.
        reqLabel.rectTransform.anchorMin = Vector2.zero;
        reqLabel.rectTransform.anchorMax = Vector2.one;
        reqLabel.rectTransform.offsetMin = new Vector2(0f, 176f);
        reqLabel.rectTransform.offsetMax = new Vector2(0f, -208f);

        // Reason or notice, the quantity row and the action button, from the bottom.
        reasonLabel = UiKit.Text(right, "Reason", "", 19, UiKit.InkMuted, TextAnchor.LowerLeft);
        reasonLabel.rectTransform.anchorMin = Vector2.zero;
        reasonLabel.rectTransform.anchorMax = new Vector2(1f, 0f);
        reasonLabel.rectTransform.pivot = new Vector2(0.5f, 0f);
        reasonLabel.rectTransform.offsetMin = new Vector2(0f, 116f);
        reasonLabel.rectTransform.offsetMax = new Vector2(0f, 172f);

        quantityStepper = QuantityStepper.Create(right, 1, 1);
        RectTransform stepperRt = quantityStepper.Root;
        stepperRt.anchorMin = stepperRt.anchorMax = stepperRt.pivot = Vector2.zero;
        stepperRt.anchoredPosition = new Vector2(0f, 71f);
        quantityStepper.Changed += () =>
        {
            Entry current = Selected();
            if (current != null)
                craftAmounts[current.key] = quantityStepper.Amount;
            UpdateDetail();
        };

        actionButton = UiKit.Button(right, "Action", "", 28, OnAction);
        var actionRt = (RectTransform)actionButton.transform;
        actionRt.anchorMin = Vector2.zero;
        actionRt.anchorMax = new Vector2(1f, 0f);
        actionRt.pivot = new Vector2(0.5f, 0f);
        actionRt.offsetMin = Vector2.zero;
        actionRt.offsetMax = new Vector2(0f, 56f);
        actionLabel = actionButton.GetComponentInChildren<Text>();

        banner.Build(area); // last, so it draws over everything else
    }

    // A full-width element a fixed distance from the parent's top.
    static void Top(RectTransform rt, float top, float height)
    {
        rt.anchorMin = new Vector2(0f, 1f);
        rt.anchorMax = new Vector2(1f, 1f);
        rt.pivot = new Vector2(0.5f, 1f);
        rt.offsetMin = new Vector2(0f, -top - height);
        rt.offsetMax = new Vector2(0f, -top);
    }

    // --- Showing and refreshing ---

    public override void OnShow()
    {
        player = FindAnyObjectByType<PlayerController>();
        watched = InventoryManager.Instance;
        if (watched != null)
        {
            watched.Player.Changed += Refresh;
            watched.EquippedToolChanged += OnEquippedChanged;
        }
        hoverKey = null;
        notice = null;
        lastSignature = null;
        Refresh();
    }

    public override void OnHide()
    {
        banner.Hide();
        Unsubscribe();
        stepperKey = null;
        craftAmounts.Clear();
        quantityStepper.SetAmount(1);
        UiKit.ReleaseFocus();
    }

    void OnDestroy() => Unsubscribe();

    void Unsubscribe()
    {
        if (watched == null)
            return;
        watched.Player.Changed -= Refresh;
        watched.EquippedToolChanged -= OnEquippedChanged;
        watched = null;
    }

    void OnEquippedChanged(ItemDefinition tool) => Refresh();

    void Update()
    {
        banner.Tick();
        if (watched == null)
            return;
        if (notice != null && Time.unscaledTime >= noticeUntil)
        {
            notice = null;
            Refresh();
        }
        else if (Time.unscaledTime >= nextRefresh)
        {
            Refresh();
        }
    }

    void SetMode(Mode next)
    {
        if (mode == next)
            return;
        mode = next;
        hoverKey = null;
        lastSignature = null;
        banner.Hide();
        Refresh();
        if (AudioManager.Instance != null)
            AudioManager.Instance.Play(SoundCue.UiClick);
    }

    void SetCategory(int index)
    {
        categoryIndex[(int)mode] = index;
        hoverKey = null;
        lastSignature = null;
        Refresh();
    }

    string[] Categories => mode == Mode.Craft ? CraftCategories : BuildCategories;

    void Refresh()
    {
        nextRefresh = Time.unscaledTime + RefreshSeconds;
        if (nameLabel == null)
            return;

        allEntries = mode == Mode.Craft ? CraftEntries() : BuildEntries();
        string[] categories = Categories;
        int m = (int)mode;
        categoryIndex[m] = Mathf.Clamp(categoryIndex[m], 0, categories.Length - 1);

        // The list starts under the last row of tabs in use.
        int groupsShown = 0;
        for (int k = 0; k < categories.Length; k++)
            if (allEntries.Exists(e => e.category == categories[k]))
                groupsShown = k + 1;
        ((RectTransform)list.parent).Fill(0f, 0f, 0f, ((groupsShown + 2) / 3) * 50f + 8f);
        for (int i = 0; i < categoryButtons.Length; i++)
        {
            bool used = i < categories.Length && allEntries.Exists(e => e.category == categories[i]); // an empty group (Farming, Machinery for now) is hidden
            categoryButtons[i].gameObject.SetActive(used);
            if (!used)
                continue;
            int ready = 0;
            foreach (Entry e in allEntries)
                if (e.category == categories[i] && e.can)
                    ready++;
            categoryLabels[i].text = ready > 0 ? $"{categories[i]}  <color=#2E6121>({ready})</color>" : categories[i];
            UiKit.SetSelected(categoryButtons[i], i == categoryIndex[m]);
        }
        for (int i = 0; i < modeButtons.Length; i++)
            UiKit.SetSelected(modeButtons[i], i == m);

        // This category's entries, the ones that can be done right now first.
        shown = allEntries.FindAll(e => e.category == categories[categoryIndex[m]]);
        var ordered = new List<Entry>();
        ordered.AddRange(shown.FindAll(e => e.can));
        ordered.AddRange(shown.FindAll(e => !e.can));
        shown = ordered;

        if (!shown.Exists(e => e.key == selectedKey[m]))
            selectedKey[m] = shown.Count > 0 ? shown[0].key : null;

        string signature = string.Join("|", shown.ConvertAll(e => e.key + (e.can ? "+" : "-") + e.name + e.marker + e.cost)) + "#" + m + categoryIndex[m];
        if (signature != lastSignature)
        {
            lastSignature = signature;
            RebuildRows();
        }
        foreach (Entry e in shown)
            if (rows.TryGetValue(e.key, out Button row))
                UiKit.SetSelected(row, e.key == selectedKey[m]);
        KeepSelectedVisible(m);

        UpdateDetail();
    }

    void RebuildRows()
    {
        UiKit.Clear(list);
        rows.Clear();
        hoverKey = null;
        if (shown.Count == 0)
            UiKit.Height(UiKit.Text(list, "Empty", "Nothing here.", 21, UiKit.InkMuted), 50f);
        foreach (Entry entry in shown)
        {
            Entry captured = entry;
            Button row = UiKit.Button(list, entry.key, "", 20, () => Select(captured.key));
            UiKit.Height(row, RowHeight);
            Destroy(row.GetComponentInChildren<Text>().gameObject);
            var rt = (RectTransform)row.transform;
            // The item's picture at the row's left, its name on hover (ItemIcons, HoverTip; Mike, 2026-11-19). Only entries that are items have one
            // (every Craft recipe, the Tripod); the Campfire and the piles keep the plain row. A click on the picture selects the row as before.
            float inset = 12f;
            // Build entries show the structure (ItemIcons.ForBuild: the building, the Campfire, the Tripod standing); Craft entries the item.
            Sprite icon = mode == Mode.Build ? ItemIcons.ForBuild(entry.key) ?? ItemIcons.For(entry.key) : ItemIcons.For(entry.key);
            if (icon != null)
            {
                Image picture = UiKit.Image(rt, "Icon", Color.white);
                picture.sprite = icon;
                picture.preserveAspect = true;
                RectTransform pictureRt = picture.rectTransform;
                pictureRt.anchorMin = Vector2.zero;
                pictureRt.anchorMax = new Vector2(0f, 1f);
                pictureRt.pivot = new Vector2(0f, 0.5f);
                pictureRt.sizeDelta = new Vector2(RowIconSize, -RowIconPad * 2f);
                pictureRt.anchoredPosition = new Vector2(RowIconPad, 0f);
                HoverTip.Add(picture, entry.name, () => Select(captured.key));
                inset = RowIconPad + RowIconSize + 8f;
            }
            Text nameText = UiKit.Text(rt, "Name", entry.name + MarkerText(entry.marker), 22, UiKit.Ink, TextAnchor.MiddleLeft);
            nameText.horizontalOverflow = HorizontalWrapMode.Overflow;
            nameText.rectTransform.anchorMin = new Vector2(0f, 0.56f);
            nameText.rectTransform.anchorMax = Vector2.one;
            nameText.rectTransform.offsetMin = new Vector2(inset, 0f);
            nameText.rectTransform.offsetMax = new Vector2(-12f, -2f);
            Text costText = UiKit.Text(rt, "Cost", entry.cost, 15, UiKit.InkMuted, TextAnchor.UpperLeft);
            costText.horizontalOverflow = HorizontalWrapMode.Wrap;
            costText.verticalOverflow = VerticalWrapMode.Truncate;
            costText.rectTransform.anchorMin = Vector2.zero;
            costText.rectTransform.anchorMax = new Vector2(1f, 0.56f);
            costText.rectTransform.offsetMin = new Vector2(inset, 4f);
            costText.rectTransform.offsetMax = new Vector2(-12f, 0f);
            SetAvailable(row, entry.can);

            // Hover only: an EventTrigger here would swallow the mouse wheel and drags before the ScrollRect saw them.
            row.gameObject.AddComponent<RowHover>().Bind(
                () => { hoverKey = captured.key; UpdateDetail(); },
                () => { if (hoverKey == captured.key) { hoverKey = null; UpdateDetail(); } });
            rows[entry.key] = row;
        }
    }

    // Reports the pointer entering and leaving a list row, and nothing else, so scrolling passes through to the ScrollRect.
    class RowHover : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        System.Action enter, exit;

        public void Bind(System.Action onEnter, System.Action onExit)
        {
            enter = onEnter;
            exit = onExit;
        }

        public void OnPointerEnter(PointerEventData eventData) => enter?.Invoke();

        public void OnPointerExit(PointerEventData eventData) => exit?.Invoke();
    }

    // Scrolls the list just far enough that the selected row is in view; only when the selection, category or mode changes, so
    // it never fights the player's own scrolling.
    void KeepSelectedVisible(int m)
    {
        string marker = mode + "|" + categoryIndex[m] + "|" + selectedKey[m];
        if (marker == lastVisibleMarker)
            return;

        int index = shown.FindIndex(e => e.key == selectedKey[m]);
        var viewport = (RectTransform)list.parent;
        if (index < 0 || viewport.rect.height <= 0f)
            return; // not laid out yet: try again next refresh
        lastVisibleMarker = marker;

        float top = 6f + index * (RowHeight + 4f);
        float bottom = top + RowHeight + 6f;
        float y = list.anchoredPosition.y;
        if (top < y)
            y = top - 6f;
        else if (bottom > y + viewport.rect.height)
            y = bottom - viewport.rect.height;
        float contentHeight = 12f + shown.Count * (RowHeight + 4f) - 4f;
        list.anchoredPosition = new Vector2(0f, Mathf.Clamp(y, 0f, Mathf.Max(0f, contentHeight - viewport.rect.height)));
    }

    void Select(string key)
    {
        selectedKey[(int)mode] = key;
        if (AudioManager.Instance != null)
            AudioManager.Instance.Play(SoundCue.UiClick);
        Refresh();
    }

    Entry Shown()
    {
        string key = hoverKey ?? selectedKey[(int)mode];
        return shown.Find(e => e.key == key);
    }

    Entry Selected() => shown.Find(e => e.key == selectedKey[(int)mode]);

    // The description takes as many lines as it needs (at least the old three-line box), and the info line, the heading and the list of
    // needs move down under it, so a long description is never cut off (Mike's play-test, 2026-11-27: the Delivery Pad's was).
    void FitDescription()
    {
        Canvas.ForceUpdateCanvases();
        float helpHeight = Mathf.Max(84f, Mathf.Ceil(helpLabel.preferredHeight) + 4f);
        Top(helpLabel.rectTransform, 50f, helpHeight);
        float y = 50f + helpHeight + 2f;
        Top(infoLabel.rectTransform, y, 28f);
        Top(reqHeading.rectTransform, y + 36f, 32f);
        reqLabel.rectTransform.offsetMax = new Vector2(0f, -(y + 72f));
    }

    void UpdateDetail()
    {
        Entry e = Shown();
        Entry chosen = Selected();
        bool none = e == null;
        nameLabel.text = none ? "" : e.name;
        helpLabel.text = none ? "" : e.help;
        infoLabel.text = none ? "" : e.info;
        reqHeading.text = none ? "" : RequirementsHeading(e);
        reqLabel.text = none ? "" : Requirements(e);
        FitDescription();

        string message = Notice;
        if (message == null && e != null && mode == Mode.Build && !e.can && !string.IsNullOrEmpty(e.reason))
            message = $"<color=#AD2E14>{e.reason}</color>";
        reasonLabel.text = message ?? "";

        // The action works on the selected entry (hovering another only previews it).
        bool hasAction = chosen != null;
        actionButton.gameObject.SetActive(hasAction);
        bool showQuantity = hasAction && chosen.multi;
        quantityStepper.Root.gameObject.SetActive(showQuantity);
        if (showQuantity)
        {
            // The most is what the materials allow and the pack can carry (CraftRules, at most 99). Picking another recipe brings back the
            // amount last chosen for it, or 1.
            quantityStepper.SetMax(chosen.maxCrafts);
            if (stepperKey != chosen.key)
            {
                stepperKey = chosen.key;
                quantityStepper.SetAmount(craftAmounts.TryGetValue(chosen.key, out int remembered) ? remembered : 1);
            }
        }
        if (hasAction)
        {
            SetAvailable(actionButton, chosen.can);
            actionLabel.text = chosen.multi ? $"{chosen.actionLabel}  x{CraftTimes(chosen)}" : chosen.actionLabel;
        }
    }

    // How many crafts the button will make: the stepper's amount, no more than the materials allow (at least one, so the
    // button still reads sensibly while it's greyed).
    int CraftTimes(Entry e) => craftMax && e.maxCrafts > 0 ? e.maxCrafts : Mathf.Max(1, Mathf.Min(quantityStepper.Amount, e.maxCrafts));

    string Notice => notice != null && Time.unscaledTime < noticeUntil ? notice : null;

    void Tell(string message, float seconds = 4f)
    {
        notice = message;
        noticeUntil = Time.unscaledTime + seconds;
        UpdateDetail();
    }

    // The sets in the form MaterialCheckRules takes.
    static IList<IList<MaterialLine>> AsSets(Entry e)
    {
        var sets = new List<IList<MaterialLine>>();
        foreach (List<MaterialLine> set in e.sets)
            sets.Add(set);
        return sets;
    }

    // " HAVE" / " SHORT" / " NEED" after a row's name, coloured as the lines are (the word carries the meaning; colour is a bonus).
    static string MarkerText(string marker)
    {
        if (string.IsNullOrEmpty(marker))
            return "";
        string color = marker == "HAVE" ? "#2E6121" : marker == "SHORT" ? "#6B3500" : "#AD2E14";
        return $"  <color={color}><b>{marker}</b></color>";
    }

    static string StatusColor(MaterialStatus status) => status == MaterialStatus.Have ? "#2E6121" : status == MaterialStatus.Short ? "#6B3500" : "#AD2E14";

    // "Missing: 2 of 5 materials" for the closest way to make it (or the whole list for a build in stages); "Needs" when there are only notes.
    static string RequirementsHeading(Entry e)
    {
        if (e.sets.Count == 0)
            return e.notes.Count > 0 ? "Needs" : "";
        IList<IList<MaterialLine>> sets = AsSets(e);
        int closest = MaterialCheckRules.Closest(sets);
        string heading = MaterialCheckRules.Heading(e.sets[closest]);
        if (e.sets.Count == 1)
            return heading;
        return MaterialCheckRules.Covered(e.sets[closest]) ? MaterialCheckRules.CanMakeWithThisSet : heading + "  (closest set)";
    }

    static string LineText(MaterialLine line) =>
        $"<color={StatusColor(line.Status)}><b>{MaterialCheckRules.StatusWord(line)}</b>  {MaterialCheckRules.Counts(line)}</color>\n";

    static string Requirements(Entry e)
    {
        var text = new System.Text.StringBuilder();
        if (e.stages != null)
        {
            // Stage by stage, the lines still missing first within each.
            foreach ((string title, List<MaterialLine> lines) in e.stages)
            {
                text.Append($"<color=#4A3720>{title}</color>\n");
                foreach (MaterialLine l in MaterialCheckRules.MissingFirst(lines))
                    text.Append(LineText(l));
            }
        }
        else
        {
            int closest = MaterialCheckRules.Closest(AsSets(e));
            for (int s = 0; s < e.sets.Count; s++)
            {
                if (e.sets.Count > 1)
                {
                    string tag = "";
                    if (s == closest)
                        tag = MaterialCheckRules.Covered(e.sets[s]) ? "  -  " + MaterialCheckRules.CanMakeWithThisSet : "  -  closest set";
                    text.Append($"<color={(s == closest && tag.Length > 0 && MaterialCheckRules.Covered(e.sets[s]) ? "#2E6121" : "#4A3720")}>{(s == 0 ? "Either" : "or")}{tag}</color>\n");
                }
                foreach (MaterialLine l in MaterialCheckRules.MissingFirst(e.sets[s]))
                    text.Append(LineText(l));
            }
        }
        foreach ((string note, int state) in e.notes)
        {
            string color = state == 1 ? "#2E6121" : state == 2 ? "#AD2E14" : "#6B5538";
            text.Append($"<color={color}>{note}</color>\n");
        }
        return text.ToString().TrimEnd('\n');
    }

    // Craft and Build buttons stay clickable when they can't be used — a click explains why — so "unavailable" is shown
    // by dimming rather than by Button.interactable, which would swallow the click.
    static void SetAvailable(Button button, bool available)
    {
        button.interactable = true;
        CanvasGroup group = button.GetComponent<CanvasGroup>();
        if (group == null)
            group = button.gameObject.AddComponent<CanvasGroup>();
        group.alpha = available ? 1f : 0.72f; // dimmed, but still readable on the parchment
    }

    // --- Craft entries ---

    // The Craft tab's five groups (Mike, 2026-11-28, with the Build tab's regrouping).
    static string CraftCategory(string outputId)
    {
        switch (outputId)
        {
            case "stone_pick_axe":
            case "shovel":
            case "primitive_axe":
            case "knife":
            case "hammer": return CraftCategories[0];
            case "primitive_bow":
            case "arrows":
            case "rabbit_snare":
            case "box_trap":
            case "fish_trap": return CraftCategories[1];
            case "bow_drill":
            case "torch":
            case "lantern":
            case "tripod":
            case "kindling_bundle": return CraftCategories[2];
            case "pouch":
            case "spile":
            case "sap_bucket":
            case ProcessingRules.PillowId: return CraftCategories[3];
            default: return CraftCategories[4]; // cordage, the Wooden Wheel, and anything added later
        }
    }

    static string ItemName(string itemId) => ItemDatabase.Get(itemId)?.DisplayName ?? itemId;

    // "6, 10 or 14": the lining Stone a Well takes at its three depths (WellWaterRules), for the Build tab, where no spot is chosen yet.
    static string WellStoneRange()
    {
        WellWaterRules rules = WellsAndOuthouses.Instance != null ? WellsAndOuthouses.Instance.WellRules() : WellWaterRules.Defaults;
        return $"{rules.shallow.liningStone}, {rules.medium.liningStone} or {rules.deep.liningStone}";
    }

    // The shallowest lining a Well takes (WellWaterRules), the figure its Stone is judged against before a spot is chosen.
    static int WellStoneMin()
    {
        WellWaterRules rules = WellsAndOuthouses.Instance != null ? WellsAndOuthouses.Instance.WellRules() : WellWaterRules.Defaults;
        return rules.shallow.liningStone;
    }

    // What can be spent: the pack, then the shelves of a Pole Barn within 50 m (slice B1b).
    static int Pack(InventoryManager inventory, string itemId) => inventory != null ? WoodManager.Have(itemId) : 0;

    // A line under an entry when a barn nearby holds any of what it takes, so the counts make sense.
    static void NoteBarn(Entry e, IEnumerable<string> itemIds)
    {
        foreach (string id in itemIds)
            if (WoodManager.BarnStockNearPlayer(id) > 0)
            {
                e.notes.Add((BarnRules.FeedNote, 0));
                return;
            }
    }

    // The nearest placed site of this kind within NearbySiteMetres of the player, or null.
    WoodPileState NearestSite(WoodManager wood, PileKind kind)
    {
        if (wood == null || player == null)
            return null;
        WoodPileState nearest = null;
        float best = NearbySiteMetres;
        foreach (WoodPileState p in wood.Piles)
        {
            if (p.kind != kind)
                continue;
            float d = Vector3.Distance(p.position, player.transform.position);
            if (d <= best)
            {
                nearest = p;
                best = d;
            }
        }
        return nearest;
    }

    // One material of a staged build: counted against what is at the nearby site when there is one, otherwise against the pack alone.
    static MaterialLine SiteLine(InventoryManager inventory, WoodPileState site, string itemId, int need) =>
        site != null ? new MaterialLine(ItemName(itemId), Pack(inventory, itemId), site.Count(itemId), need)
                     : new MaterialLine(ItemName(itemId), Pack(inventory, itemId), need);

    List<Entry> CraftEntries()
    {
        var entries = new List<Entry>();
        InventoryManager inventory = InventoryManager.Instance;
        foreach (Crafting.Recipe recipe in Crafting.Recipes)
        {
            Crafting.Recipe r = recipe;
            ItemDefinition item = ItemDatabase.Get(r.outputId);
            var e = new Entry
            {
                key = r.outputId,
                name = Crafting.OutputName(r),
                category = CraftCategory(r.outputId),
                help = Capitalize(CraftHelp(r.outputId)),
                info = item != null ? $"Makes {Mathf.Max(1, r.outputCount)}  ·  weighs {item.WeightKg * Mathf.Max(1, r.outputCount):0.0#} kg" : "",
                cost = Crafting.Cost(r),
                actionLabel = "Craft",
                failHeading = $"Can't make {Crafting.OutputName(r)}",
                recipe = r,
                multi = true, // every Craft recipe is instant, so every one gets the amount stepper
            };
            e.can = Crafting.CanCraft(r, out e.reason);
            e.maxCrafts = CraftRules.StepperMax(Crafting.MaxCrafts(r), Crafting.MaxCraftsFitting(r));
            foreach (Crafting.Ingredient[] set in Crafting.IngredientSets(r))
            {
                var reqs = new List<MaterialLine>();
                foreach (Crafting.Ingredient i in set)
                    reqs.Add(new MaterialLine(ItemName(i.itemId), Pack(inventory, i.itemId), i.quantity));
                e.sets.Add(reqs);
            }
            NoteBarn(e, System.Array.ConvertAll(Crafting.IngredientSets(r)[0], i => i.itemId));
            e.marker = MaterialCheckRules.RowMarker(AsSets(e));
            e.act = () => DoCraft(e);
            entries.Add(e);
        }
        return entries;
    }

    void DoCraft(Entry e)
    {
        if (!e.can)
        {
            banner.NotifyCant(e.failHeading, e.reason);
            return;
        }

        banner.Hide();
        Crafting.LeftOnGround = 0;
        int made = Crafting.Craft(e.recipe, CraftTimes(e));
        if (made <= 0)
            return;
        quantityStepper.SetAmount(1); // back to 1 once the move has happened
        craftAmounts[e.key] = 1;
        int total = made * Mathf.Max(1, e.recipe.outputCount);
        string itemName = ItemName(e.recipe.outputId);
        string text = total == 1 ? $"Made a {itemName}." : $"Made {total} {itemName}.";
        if (Crafting.LeftOnGround > 0)
            text += $" {Crafting.LeftOnGround} left on the ground — no room in the pack.";
        Tell($"<color=#2E6121>{text}</color>");
        Refresh();
    }

    static string Capitalize(string text) => string.IsNullOrEmpty(text) ? text : char.ToUpper(text[0]) + text.Substring(1);

    // --- Build entries ---

    // The Build tab's seven groups (Mike, 2026-11-28: the three old ones had grown to 71 entries, 47 of them under Other). Anything not named is Storage:
    // the piles, bins, sheds, the Tool Rack, the Delivery Pad and the Pole Barns.
    static string BuildCategory(PileKind kind)
    {
        switch (kind)
        {
            // Home and Shelter: the shelters, the Small Cabin and its heaters (H1).
            case PileKind.TarpShelter:
            case PileKind.Tent:
            case PileKind.LeanTo:
            case PileKind.CabinSite:
            case PileKind.CabinBlueprintSite:
            case PileKind.Cabin:
            case PileKind.CabinPropaneHeater:
            case PileKind.CabinElectricHeater:
            case PileKind.StepLadder6:   // the Step Ladders (2026-12-12) are for building: Home and Shelter, beside the cabin
            case PileKind.StepLadder8:
            case PileKind.StepLadder10:
            case PileKind.BedRough:      // the furniture (2026-12-18): Home and Shelter, for the cabin
            case PileKind.BedMattress:
            case PileKind.BedStore:
            case PileKind.RoughStool:
            case PileKind.Chair:
            case PileKind.Table:
            case PileKind.EndTable:
            case PileKind.WallToolRack:   // the Wall Tool Rack (2026-12-23): against a wall in the barn, cabin or shed
            case PileKind.CabinWoodStove:                              // the modular cabin's Wood Stove (2026-12-18)
            case PileKind.CabinFireplace:                              // and its stone Fireplace & Chimney (2026-12-19)
            case PileKind.CabinShutters:                               // and its shutters, flower boxes and porch (2026-12-26)
            case PileKind.CabinFlowerBoxes:
            case PileKind.CabinPorch: return BuildCategories[0];
            // Water and Sanitation: water to drink and wash with, and the Outhouse.
            case PileKind.WaterBarrelSite:
            case PileKind.RainBarrelSite:
            case PileKind.WellSite:
            case PileKind.Well:
            case PileKind.OuthouseSite:
            case PileKind.DrilledWellSite:
            case PileKind.SinkFaucet: return BuildCategories[2];
            // Kitchen and Food: cooking and keeping food (the Campfire and Tripod are added below).
            case PileKind.KitchenSite:
            case PileKind.Countertop:
            case PileKind.Shelving:
            case PileKind.Grill:
            case PileKind.SlopSink:
            case PileKind.SaltBarrel:
            case PileKind.DryingRack:
            case PileKind.SmokehouseSite:
            case PileKind.RootCellarSite: return BuildCategories[3];
            // Workshops and Industry: making things: wood, clay, iron, potash and hides.
            case PileKind.WorkshopSite:
            case PileKind.PotterSite:
            case PileKind.KilnSite:
            case PileKind.CharcoalPitSite:
            case PileKind.BloomerySite:
            case PileKind.SmithySite:
            case PileKind.SawPitSite:
            case PileKind.SawmillSite:
            case PileKind.LeachHopperSite:
            case PileKind.HideFrame:
            case PileKind.TanningVatSite: return BuildCategories[4];
            // Garden and Greenhouse: beds, fences, frames, greenhouses and their fittings.
            case PileKind.GardenBed:
            case PileKind.RaisedBedSite:
            case PileKind.CompostBin:
            case PileKind.WattleFence:
            case PileKind.DeerFence:
            case PileKind.FenceGate:
            case PileKind.SplitRailFence:
            case PileKind.FenceSupply:
            case PileKind.ColdFrameSmall:
            case PileKind.ColdFrameMedium:
            case PileKind.ColdFrameLarge:
            case PileKind.HoopHouseSiteSmall:
            case PileKind.HoopHouseSiteMedium:
            case PileKind.HoopHouseSiteLarge:
            case PileKind.GlassHouseSiteSmall:
            case PileKind.GlassHouseSiteMedium:
            case PileKind.GlassHouseSiteLarge:
            case PileKind.GreenhouseStove:
            case PileKind.PropaneHeater:
            case PileKind.WaterBarrels:
            case PileKind.ElectricHeater:
            case PileKind.ThermostatController:
            case PileKind.HoseBib:
            case PileKind.HoseReel:
            case PileKind.HandPump:
            case PileKind.FuelPump:
            case PileKind.VentOpener: return BuildCategories[5];
            // Power: the power system (E1 to E4).
            case PileKind.PowerShedSite:
            case PileKind.PowerShed:
            case PileKind.SolarRack:
            case PileKind.Generator:
            case PileKind.BatteryCharger: return BuildCategories[6];
            // Machinery and Vehicles: the Hand Cart (Mike, 2026-11-28: like a modern wheelbarrow), and the wagons and machines to come.
            case PileKind.HandCartSite: return BuildCategories[7];
            // Farming and Livestock: the Chicken Coop (L1a), and the goat shed, rabbit hutch and fields to come.
            case PileKind.ChickenCoopSite:
            case PileKind.ChickenCoopKitSite:
            case PileKind.ChickenCoop:
            case PileKind.ProcessingStation:
            case PileKind.GoatShedSite:
            case PileKind.MilkStand:
            case PileKind.RabbitrySite:
            case PileKind.Rabbitry:
            case PileKind.GoatShed: return BuildCategories[8];
            default: return BuildCategories[1];
        }
    }

    List<Entry> BuildEntries()
    {
        var entries = new List<Entry>();
        WoodManager wood = WoodManager.Instance;
        FireManager fires = FireManager.Instance;
        InventoryManager inventory = InventoryManager.Instance;

        if (wood != null)
        {
            // Listed in WoodManager.Buildable's order within each category.
            foreach (PileKind kind in WoodManager.Buildable)
                entries.Add(PileEntry(wood, inventory, kind));
        }
        // Trenches (2026-12-27): laid out free, dug a metre at a time with the Shovel. Cable under Power, pipe under Water and Sanitation.
        if (Earthworks.Instance != null)
            foreach (TrenchRules.Kind trench in new[] { TrenchRules.Kind.Cable, TrenchRules.Kind.Pipe })
            {
                bool pipe = trench == TrenchRules.Kind.Pipe;
                TrenchRules.Kind chosen = trench;
                var t = new Entry
                {
                    key = pipe ? "trench_pipe" : "trench_cable",
                    name = pipe ? "Trench (pipe, 1.0 m)" : "Trench (cable, 0.6 m)",
                    category = BuildCategories[pipe ? 2 : 6],
                    help = pipe ? "A staked line for water and sewer pipe, dug 1.0 m deep (below the frost line). " + TrenchHelp
                                : "A staked line for buried electric cable, dug 0.6 m deep. " + TrenchHelp,
                    info = "Free to lay out. Dig it with the Shovel; earth goes on its spoil bank.",
                    cost = "Free",
                    actionLabel = "Lay Out",
                    failHeading = "Can't lay out a trench",
                    can = true,
                };
                t.act = () =>
                {
                    banner.Hide();
                    Close();
                    TrenchLayout.Begin(chosen);
                };
                entries.Add(t);
            }

        // Buried utilities (2026-12-27): a building's panel, inside or out, and the Drilled Well's disconnect, fitted with the Hammer from the pack.
        if (PowerManager.Instance != null)
            foreach (UtilityRules.Mount mount in new[] { UtilityRules.Mount.Indoor, UtilityRules.Mount.Outdoor, UtilityRules.Mount.Disconnect })
            {
                UtilityRules.Mount chosen = mount;
                string item = UtilityRules.MountItem(mount);
                int carried = WoodManager.Have(item);
                bool hammer = inventory != null && inventory.Player.Has(WoodManager.HammerId);
                var p = new Entry
                {
                    key = "panel_" + item,
                    name = UtilityRules.MountName(mount),
                    category = BuildCategories[6],
                    help = mount == UtilityRules.Mount.Indoor ? "A building's electrical panel on an inside wall (cabins, barns, the Workshop, Potter Shed and Smithy). " + PanelHelp
                         : mount == UtilityRules.Mount.Outdoor ? "A weatherproof panel on a building's outside wall, for any building that can be powered. " + PanelHelp
                         : "The Drilled Well's pump is fed through a fused disconnect on a post by the well. " + PanelHelp,
                    info = "Aim at the building's wall: a ghost shows where it goes.",
                    cost = $"1 {ItemName(item)}",
                    actionLabel = "Fit",
                    failHeading = "Can't fit it yet",
                    can = carried > 0 && hammer,
                    reason = carried <= 0 ? $"Buy a {ItemName(item)} at the Trading Post." : !hammer ? "Carry the Hammer to fit it." : null,
                };
                p.sets.Add(new List<MaterialLine> { new MaterialLine(ItemName(item), carried, 1) });
                p.act = () =>
                {
                    banner.Hide();
                    Close();
                    PanelFitting.Begin(chosen);
                };
                entries.Add(p);
            }

        // Light fixtures (2026-12-28; Mike: "just because a building has electric to it, doesn't mean there are lights in the building"): a building
        // with power is dark until these are mounted, with the Hammer, the part from the pack (then the barns).
        if (PowerManager.Instance != null)
            foreach (LightRules.Kind kind in new[] { LightRules.Kind.Ceiling, LightRules.Kind.Shop, LightRules.Kind.Outdoor, LightRules.Kind.Switch, LightRules.Kind.ThreeWay })
            {
                LightRules.Kind chosen = kind;
                string item = LightRules.ItemOf(kind);
                int carried = WoodManager.Have(item);
                bool hammer = inventory != null && inventory.Player.Has(WoodManager.HammerId);
                var l = new Entry
                {
                    key = "light_" + item,
                    name = LightRules.NameOf(kind),
                    category = BuildCategories[6],
                    help = kind == LightRules.Kind.Ceiling ? "An LED ceiling light, 15 W. Stand inside a building and aim up where it goes. " + LightHelp
                         : kind == LightRules.Kind.Shop ? "A 4 ft LED shop light, 40 W, bright enough for a barn or a shop. Stand inside and aim up. " + LightHelp
                         : kind == LightRules.Kind.Outdoor ? "A wall light for an outside wall, 15 W. It comes on at dusk and goes off at dawn by itself. " + LightHelp
                         : kind == LightRules.Kind.Switch ? "Mount it on an inside wall by the door: E on it turns the lights wired to it on and off. " + LightHelp
                         : "Mount one at each door and wire the two together with 14/3: either one flips the lights wired to them. " + LightHelp,
                    info = LightRules.Overhead(kind) ? "Inside the building, aim up: a ghost shows where it goes." : "Aim at the building's wall: a ghost shows where it goes.",
                    cost = $"1 {LightRules.NameOf(kind)}",
                    actionLabel = "Mount",
                    failHeading = "Can't mount it yet",
                    can = carried > 0 && hammer,
                    reason = carried <= 0 ? $"Buy a {LightRules.NameOf(kind)} at the Trading Post." : !hammer ? "Carry the Hammer to mount it." : null,
                };
                l.sets.Add(new List<MaterialLine> { new MaterialLine(LightRules.NameOf(kind), carried, 1) });
                l.act = () =>
                {
                    banner.Hide();
                    Close();
                    LightFitting.Begin(chosen);
                };
                entries.Add(l);
            }

        // Light switch wiring (2026-12-28; Mike: "lights should come from either a single pole or 3-way switch, which should get wired to the panel").
        if (PowerManager.Instance != null)
        {
            int two = WoodManager.Have(LightWiring.Cable2Id), three = WoodManager.Have(LightWiring.Cable3Id);
            var w = new Entry
            {
                key = "light_wiring",
                name = "Wire lights and switches",
                category = BuildCategories[6],
                help = WireHelp,
                info = "Click a light or a switch, then what it goes to.",
                cost = "14/2 or 14/3 Cable by the foot",
                actionLabel = "Wire",
                failHeading = "Can't wire yet",
                can = two + three > 0,
                reason = two + three > 0 ? null : "Buy 14/2 Cable (and 14/3 for 3-way switches) at the Trading Post.",
            };
            w.sets.Add(new List<MaterialLine> { new MaterialLine(LightWiring.Cable2Name, two, 1), new MaterialLine(LightWiring.Cable3Name, three, 0) });
            w.act = () =>
            {
                banner.Hide();
                Close();
                WireLinking.Begin();
            };
            entries.Add(w);
        }

        if (fires != null)
        {
            var e = new Entry
            {
                key = "campfire",
                name = "Campfire",
                category = BuildCategories[3], // Kitchen and Food
                help = Capitalize(CampfireHelp),
                info = "You choose the spot: a ghost shows where it will go.",
                cost = $"{fires.FirewoodToBuild} Firewood / {fires.CampfireSticksCost} Sticks",
                actionLabel = "Build",
                failHeading = "Can't build a Campfire",
            };
            e.can = fires.CanStartBuild(player, out e.reason);
            e.sets.Add(new List<MaterialLine> { new MaterialLine(ItemName(FireManager.FirewoodId), Pack(inventory, FireManager.FirewoodId), fires.FirewoodToBuild) });
            e.sets.Add(new List<MaterialLine> { new MaterialLine(ItemName(WoodManager.SticksId), Pack(inventory, WoodManager.SticksId), fires.CampfireSticksCost) });
            e.marker = MaterialCheckRules.RowMarker(AsSets(e));
            e.act = () => DoBuildCampfire(fires);
            entries.Add(e);

            // The Tripod is crafted (Craft tab) and set up here on a fire within reach; no Hammer, and it comes back whole when dismantled.
            var tripod = new Entry
            {
                key = "tripod",
                name = "Tripod",
                category = BuildCategories[3],
                help = Capitalize(TripodHelp),
                info = "Aim at a fire within 3 m: a ghost snaps to it. No Hammer needed.",
                cost = "1 Tripod",
                actionLabel = "Set Up",
                failHeading = "Can't set up the Tripod",
            };
            tripod.can = fires.CanStartTripod(player, out tripod.reason);
            tripod.sets.Add(new List<MaterialLine> { new MaterialLine(ItemName(TripodRules.TripodId), Pack(inventory, TripodRules.TripodId), 1) });
            tripod.marker = MaterialCheckRules.RowMarker(AsSets(tripod));
            tripod.act = () => DoBuildTripod(fires);
            entries.Add(tripod);
        }
        return entries;
    }

    Entry PileEntry(WoodManager wood, InventoryManager inventory, PileKind kind)
    {
        var e = new Entry
        {
            key = "pile:" + kind,
            name = WoodManager.PileName(kind),
            category = BuildCategory(kind),
            help = Capitalize(PileHelp(kind)),
            info = "You choose the spot: a ghost shows where it will go.",
            cost = wood.CostText(kind),
            actionLabel = "Build",
            failHeading = $"Can't build {WoodManager.PileName(kind)}",
        };

        e.can = wood.CanStartBuild(kind, player, out e.reason);
        if (kind == PileKind.CabinBlueprintSite)
        {
            // The modular Small Cabin: free to lay out, then each piece is brought its own materials and hammered in. What the whole
            // cabin takes, against the pack; nothing is spent now.
            e.actionLabel = "Place Site";
            e.info = "Free to place. Then bring each piece its materials (R) and hammer it in.";
            var required = new List<MaterialLine>();
            foreach (BlueprintCost c in BlueprintRules.TotalCost(SmallCabinBlueprint.Load(), false))
                required.Add(new MaterialLine(ItemName(c.itemId), Pack(inventory, c.itemId), c.count));
            e.sets.Add(required);
        }
        else if (kind == PileKind.CabinSite)
        {
            e.actionLabel = "Place Site";
            e.info = "Free to place. Then deposit the materials at the site (R).";
            // What the finished cabin takes in total, against the pack and, when a site is placed nearby, what is already at it. Nothing is
            // spent now: placing the site is free.
            WoodPileState site = NearestSite(wood, PileKind.CabinSite);
            var required = new List<MaterialLine>();
            foreach (string itemId in WoodManager.CabinMaterialIds)
                required.Add(SiteLine(inventory, site, itemId, wood.CabinRequired(itemId)));
            e.sets.Add(required);
        }
        else if (WellsAndOuthouses.IsStagedSite(kind))
        {
            // Too heavy for one trip: free to place, then stocked over as many trips as it takes and pounded into shape with the Hammer.
            e.actionLabel = "Place Site";
            e.info = kind == PileKind.LeachHopperSite ? KnowHowRules.SiteBuildInfo
                   : "Free to place, no Hammer. Then deliver the materials at the site (R), over as many trips as it takes.";
            PileKind finished = WellsAndOuthouses.FinalKind(kind);
            if (kind == PileKind.KitchenSite)
            {
                // Two stages, each delivered and then pounded in turn: the hearth, then the roof. One set for the row's marker and heading.
                var all = new List<MaterialLine>();
                e.stages = new List<(string, List<MaterialLine>)>();
                WoodPileState hearthSite = NearestSite(wood, PileKind.KitchenSite);
                WoodPileState roofSite = NearestSite(wood, PileKind.KitchenRoofSite);
                var hearth = new List<MaterialLine>();
                foreach (WoodStack c in WellsAndOuthouses.KitchenHearthCost())
                    hearth.Add(SiteLine(inventory, hearthSite, c.itemId, c.count));
                var roof = new List<MaterialLine>();
                foreach (WoodStack c in WellsAndOuthouses.KitchenRoofCost())
                    roof.Add(SiteLine(inventory, roofSite, c.itemId, c.count));
                e.stages.Add(("Stage 1, the hearth (Stone first, then Clay):", hearth));
                e.stages.Add(("Stage 2, the roof (after the hearth is built):", roof));
                all.AddRange(hearth);
                all.AddRange(roof);
                e.sets.Add(all);
                e.notes.Add(("Pound each stage with the Hammer (hold click) to build it.", 0));
            }
            else
            {
                WoodPileState site = NearestSite(wood, kind);
                var materials = new List<MaterialLine>();
                foreach (WoodStack c in site != null ? WellsAndOuthouses.FinishedCostFor(site) : WellsAndOuthouses.FinishedCost(kind))
                {
                    MaterialLine line = SiteLine(inventory, site, c.itemId, c.count);
                    if (kind == PileKind.WellSite && c.itemId == WoodManager.StoneId && site == null)
                    {
                        // No spot chosen yet, so the lining depends on how deep the water is: judged against the shallowest, worded with all three.
                        line.need = WellStoneMin();
                        line.needText = WellStoneRange() + " by depth";
                    }
                    materials.Add(line);
                }
                e.sets.Add(materials);
                if (kind == PileKind.WellSite)
                    e.notes.Add(("The Stone, the digging and the water supply depend on how deep the water is where you place it; the ghost shows them.", 0));
                e.notes.Add(("Then " + (WellsAndOuthouses.RequiresDig(kind) ? "dig the shaft (Shovel) and " : "") + $"pound it with the Hammer (hold click) to build the {WoodManager.PileName(finished)}.", 0));
                if (kind == PileKind.LeachHopperSite)
                    e.notes.Add(("Once built, loading it takes 1 Ash and 1 L of water each; the worst water goes in first.", 0));
            }
        }
        else if (WoodManager.IsFenceKind(kind))
        {
            // Laying out is free; each section is built later from a Fence Supply, a Pole Barn or the pack within 50 m (Fence_Layout_and_Supply.md).
            e.notes.Add(("Free to lay out. Each " + (kind == PileKind.FenceGate ? "gate" : "section") + " is built with the Hammer from " + wood.CostText(kind).Substring(wood.CostText(kind).IndexOf("takes ") + 6) +
                         ", taken from your pack, a Fence Supply or a Pole Barn within 50 m.", 0));
        }
        else
        {
            var reqs = new List<MaterialLine>();
            foreach (WoodStack c in wood.CostOf(kind))
                reqs.Add(new MaterialLine(ItemName(c.itemId), Pack(inventory, c.itemId), c.count));
            if (reqs.Count > 0)
                e.sets.Add(reqs);
            NoteBarn(e, System.Array.ConvertAll(wood.CostOf(kind), c => c.itemId));
        }
        if (kind == PileKind.CabinWoodStove)
        {
            // The store-bought Wood Stove (2026-12-18), set up whole in a modular cabin's stove spot; its fire comes with it.
            e.actionLabel = "Set Up";
            e.failHeading = $"Can't set up the {WoodManager.PileName(kind)}";
            e.info = "Goes in a finished cabin's stove spot, on the back wall. No Hammer needed.";
        }
        if (kind == PileKind.CabinFireplace)
        {
            // The stone Fireplace & Chimney (2026-12-19): laid out on the cabin for free, then stocked and hammered piece by piece.
            e.actionLabel = "Lay Out";
            e.failHeading = $"Can't lay out the {WoodManager.PileName(kind)}";
            e.info = "Outside a finished cabin's right gable end. Built from Stone and Clay with the Hammer.";
        }
        else if (WoodManager.IsAddOnKind(kind))
        {
            // The shutters, flower boxes and porch (2026-12-26): laid out like the fireplace.
            e.actionLabel = "Lay Out";
            e.failHeading = $"Can't lay out the {WoodManager.PileName(kind)}";
            e.info = CabinAddOns.ById(WoodManager.AddOnOfKind(kind)).Info;
        }
        if (WoodManager.IsSetUpKind(kind))
        {
            // A Step Ladder (2026-12-12), bed, seat or table (2026-12-18) is made elsewhere and set up here, whole: no Hammer, and it comes
            // back whole when picked up.
            e.actionLabel = "Set Up";
            e.failHeading = $"Can't set up the {WoodManager.PileName(kind)}";
            e.info = "Aim where it should stand: the ground or a built floor, all four feet near level. No Hammer needed.";
            if (kind == PileKind.WallToolRack)
                e.info = "Aim at the floor just in front of a wall: it stands there with its back flat against the wall. No Hammer needed.";
        }
        e.marker = MaterialCheckRules.RowMarker(AsSets(e));
        if (WoodManager.NeedsHammerToBuild(kind))
        {
            // The ghost shows either way; without the Hammer it stays red and the click builds nothing.
            bool hammer = WoodManager.HammerEquipped;
            e.notes.Add((hammer ? "Hammer equipped" : "Equip the Hammer to build it (the ghost shows, but stays red)", hammer ? 1 : 2));
        }
        e.act = () => DoBuildPile(wood, kind);
        return e;
    }

    // Build no longer places anything here: it closes the screen and starts Placement Mode, which shows a ghost where the
    // structure will go and builds it (spending the materials) only when the player confirms.
    void DoBuildCampfire(FireManager fires)
    {
        if (!fires.CanStartBuild(player, out string why))
        {
            banner.NotifyCant("Can't build a Campfire", why);
            return;
        }
        banner.Hide();
        Close();
        PlacementMode.BeginCampfire();
    }

    void DoBuildTripod(FireManager fires)
    {
        if (!fires.CanStartTripod(player, out string why))
        {
            banner.NotifyCant("Can't set up the Tripod", why);
            return;
        }
        banner.Hide();
        Close();
        PlacementMode.BeginTripod();
    }

    void DoBuildPile(WoodManager wood, PileKind kind)
    {
        if (!wood.CanStartBuild(kind, player, out string why))
        {
            banner.NotifyCant($"Can't build {WoodManager.PileName(kind)}", why);
            return;
        }
        banner.Hide();
        Close();
        PlacementMode.Begin(kind);
    }

    void OnAction()
    {
        Entry e = Selected();
        if (e == null || e.act == null)
            return;
        if (!e.can && mode == Mode.Craft)
        {
            banner.NotifyCant(e.failHeading, e.reason);
            return;
        }
        // Shift-click on Craft makes as many as the materials and the pack allow.
        var keyboard = UnityEngine.InputSystem.Keyboard.current;
        craftMax = mode == Mode.Craft && keyboard != null && keyboard.shiftKey.isPressed;
        try
        {
            e.act();
        }
        finally
        {
            craftMax = false;
        }
        if (this != null && gameObject.activeInHierarchy)
            Refresh();
    }

    void Close()
    {
        GameScreens screens = GetComponentInParent<GameScreens>();
        if (screens != null)
            screens.Close();
    }

    // --- Descriptions ---

    public const string PanelHelp = "Everything powered in the building runs off it. Then E on the panel (or R at the Power Shed, or on a powered building's " +
                                    "panel) lays out a trench to it: dig it, lay the conduit, pull the wire, fill it and turn on both breakers. Mount lights to light it.";
    // Light fixtures (2026-12-28), wired through a switch to the panel since light switch wiring (2026-12-28).
    public const string LightHelp = "Then wire it (Wire lights and switches): a light to a switch, the switch to the panel. R with the Hammer takes it down.";
    public const string WireHelp = "Click one thing, then the other: a light and a switch (14/2 Cable), a switch and its building's panel (14/2), or two 3-Way " +
                                   "Switches (14/3), so either one flips the lights. The cable runs up to the ceiling, across and down; its length comes from " +
                                   "your pack, then the barns. A light lights only through a switch wired to the panel.";
    public const string TrenchHelp = "Click its start, each bend (up to 8) and its end, up to 150 m; E finishes. Then dig it a metre at a time: Shovel, hold " +
                                     "click on the line. Its earth heaps on a spoil bank beside it (E takes Dirt from it), and R with the Shovel fills a " +
                                     "stretch back in. Walk in and out at its sloped ends. The Hammer takes up a trench not yet dug.";
    public const string CampfireHelp = "builds where you aim. Light it with Flint and Steel, or a Bow Drill.";

    public const string TripodHelp = "stands over a fire (not the Grill's) and carries a Cooking Pot for boiling water and sap. Craft it from 3 Branches and 1 Cordage, then set it up on a fire within 3 m. Aim at it and press E to hang the Pot, swap it, or take it down; R with the Hammer, fire out, dismantles it and everything on it comes back.";

    public static string PileHelp(PileKind kind)
    {
        switch (kind)
        {
            case PileKind.StepLadder6:
            case PileKind.StepLadder8:
            case PileKind.StepLadder10: return "a wooden step ladder for reaching high work, like a cabin's trim. Set it up here, aim at it and press E to climb it; Space climbs down. With the Hammer, E picks it up whole.";
            case PileKind.RockStorage: return "store Stone (R), take it back (E).";
            case PileKind.WaterBarrel: return "pour water in from the Bucket (R), fill the Bucket from it (E). Holds 40 L.";
            case PileKind.RainBarrel: return "stand it under a Small Cabin's eave; it fills from the roof in rain (E draws water, R pours in). Holds 80 L.";
            case PileKind.FoodCache: return "store food (R), take it back (E).";
            case PileKind.SaltBarrel: return SaltBarrelRules.Help;
            case PileKind.GardenBed: return GardenRules.Help;
            case PileKind.HideFrame: return HideFrameRules.Help;
            case PileKind.TanningVat: return TanningVatRules.Help;
            case PileKind.TanningVatSite: return TanningVatRules.SiteHelp;
            case PileKind.RaisedBedSite: return GardenRules.RaisedHelp;
            case PileKind.WattleFence: return FenceRules.WattleHelp;
            case PileKind.DeerFence: return FenceRules.DeerHelp;
            case PileKind.FenceGate: return FenceRules.GateHelp;
            case PileKind.SplitRailFence: return FenceRules.SplitRailHelp;
            case PileKind.FenceSupply: return FenceRules.SupplyHelp;
            case PileKind.ColdFrameSmall: return ColdFrameRules.Help(ColdFrameRules.Size.Small);
            case PileKind.ColdFrameMedium: return ColdFrameRules.Help(ColdFrameRules.Size.Medium);
            case PileKind.ColdFrameLarge: return ColdFrameRules.Help(ColdFrameRules.Size.Large);
            case PileKind.HoopHouseSiteSmall: return HoopHouseRules.SiteHelp(HoopHouseRules.Size.Small);
            case PileKind.HoopHouseSiteMedium: return HoopHouseRules.SiteHelp(HoopHouseRules.Size.Medium);
            case PileKind.HoopHouseSiteLarge: return HoopHouseRules.SiteHelp(HoopHouseRules.Size.Large);
            case PileKind.GlassHouseSiteSmall: return GlassHouseRules.SiteHelp(GlassHouseRules.Size.Small);
            case PileKind.GlassHouseSiteMedium: return GlassHouseRules.SiteHelp(GlassHouseRules.Size.Medium);
            case PileKind.GlassHouseSiteLarge: return GlassHouseRules.SiteHelp(GlassHouseRules.Size.Large);
            case PileKind.GreenhouseStove: return GreenhouseHeatRules.Help(GreenhouseHeatRules.Heat.Stove);
            case PileKind.PropaneHeater: return GreenhouseHeatRules.Help(GreenhouseHeatRules.Heat.Propane);
            case PileKind.WaterBarrels: return GreenhouseHeatRules.Help(GreenhouseHeatRules.Heat.Barrels);
            case PileKind.HoseBib:
            case PileKind.HoseReel:
            case PileKind.HandPump:
            case PileKind.FuelPump: return WateringRules.Help(kind.ToString());
            case PileKind.VentOpener: return VentRules.Help();
            case PileKind.ThermostatController: return PoweredRules.Help("ThermostatController");
            case PileKind.ElectricHeater: return PoweredRules.Help("ElectricHeater");
            case PileKind.SinkFaucet: return PoweredRules.Help("SinkFaucet");
            case PileKind.BatteryCharger: return CordlessRules.Help();
            case PileKind.PowerShedSite: return ElectricRules.SiteHelp();
            case PileKind.ChickenCoopSite: return ChickenRules.SiteHelp(false);   // slice L1a
            case PileKind.ChickenCoopKitSite: return ChickenRules.SiteHelp(true);
            case PileKind.ChickenCoop: return ChickenRules.CoopHelp;
            case PileKind.ProcessingStation: return ProcessingRules.Help + GoatButcherRules.Help; // slice L1d, the Gambrel L2e
            case PileKind.GoatShedSite: return GoatRules.SiteHelp();      // slice L2a
            case PileKind.GoatShed: return GoatRules.ShedHelp;
            case PileKind.RabbitrySite: return RabbitRules.SiteHelp();   // slice L3
            case PileKind.Rabbitry: return RabbitRules.ShedHelp;
            case PileKind.MilkStand: return GoatRules.StandHelp;          // slice L2b
            case PileKind.CabinPropaneHeater: return HearthRules.Help(true);
            case PileKind.CabinElectricHeater: return HearthRules.Help(false);
            case PileKind.DeliveryPad: return DeliveryRules.Help();
            case PileKind.PoleBarnSiteSmall:
            case PileKind.PoleBarnSiteMedium:
            case PileKind.PoleBarnSiteLarge: return BarnRules.SiteHelp(WoodManager.BarnSizeOf(kind));
            case PileKind.DrilledWellSite: return DrillRules.SiteHelp(0f);
            case PileKind.PowerShed: return "a small shed for the power system: the Inverter on its wall (6,000 W) and a rack for up to 8 Battery Modules (5 kWh each; R installs them). Its main panel feeds each building through a conduit run laid in a trench to that building's own panel; E opens its panel.";
            case PileKind.SolarRack: return "a tilted frame on open ground for four 400 W Solar Panels (R mounts them). Trees within about 12 m shade it. Its power goes to the Power Shed.";
            case PileKind.Generator: return "a 5,000 W gasoline generator, the backup: it starts by itself when the batteries fall below 20% and stops at 80%, burning about half a gallon an hour. R loads Gasoline (up to 5 cans).";
            case PileKind.StorageBin: return "store Cordage, hides, furs, arrows and the like (R), take them back (E).";
            case PileKind.CompostBin: return "put in Rot and Tall Grass (R). Every 4 Rot and 2 Tall Grass compost into 1 Fertilizer in about 7 days, slower in the cold and not at all while frozen; take the Fertilizer out (E). The Trading Post buys Fertilizer until there is farming.";
            case PileKind.DryingRack: return "hang up to 12 fresh berries, apples, pawpaws, mushrooms, raw meat or raw fish on it (R). They dry in daylight while it is not raining: about 2 days for fruit and mushrooms, 3 for meat and fish. Dried food is light and keeps for months; take it off (E).";
            case PileKind.ToolRack: return "store Tools you're not carrying for a trip (R), take them back (E).";
            case PileKind.Tent: return "sleep in it (E), pack it up again (R). Keeps off rain, wind and much of the cold.";
            case PileKind.TarpShelter: return "sleep under it (E), take it down for the Tarp and half the Sticks back (R). Keeps off most rain and half the wind, and a little cold. No Hammer needed.";
            case PileKind.LeanTo: return "sleep in it (E), take it down (R). Keeps off most rain and wind, and some cold.";
            case PileKind.Cabin: return "sleep in it (E) — permanent, the best shelter yet. Comes with a hearth to warm up and cook at.";
            case PileKind.WellSite: return $"a hand-dug well, built in stages. Mark the site out (free, no Hammer), dig the shaft with the Shovel (hold click; the number of blows depends on how deep the water is), then deliver the lining Stone ({WellStoneRange()} by depth; the ghost shows it) and 2 Logs and 4 Branches for the cap with R over as many trips as it takes (no Hammer). Fully stocked, equip the Hammer and hold click on the site until the Well is built. Gives a steady supply that recovers by the hour, Good water when clear of the outhouse. Needs high, dry ground 30 m from any outhouse.";
            case PileKind.WaterBarrelSite: return "a hollowed-log barrel, built in stages because its Logs are heavy. Mark the site out (free, no Hammer), deliver 3 Logs with R over as many trips as it takes (no Hammer; E takes them back), then equip the Hammer and hold click on the site until the barrel is built (once you start, the Logs are built in). Holds 40 L.";
            case PileKind.RainBarrelSite: return "a rain barrel, built in stages because its Logs are heavy. Mark the site out under a Small Cabin's eave (it snaps there; free, no Hammer), deliver 3 Logs and 2 Branches with R over as many trips as it takes (no Hammer), then equip the Hammer and hold click on the site until the barrel is built (once you start, the wood is built in). The finished barrel stands where the site is and fills from the roof in rain. Holds 80 L.";
            case PileKind.FoodCacheSite: return "a lidded food cache, built in stages because its Logs are heavy. Mark the site out (free, no Hammer; turn it with the wheel), deliver 2 Logs and 4 Branches with R over as many trips as it takes (no Hammer), then equip the Hammer and hold click on the site until the cache is built (once you start, the wood is built in).";
            case PileKind.WoodShedSite: return "a roofed firewood rack with an open front, built in stages because its wood is heavy. Mark the site out (free, no Hammer; turn it with the wheel so the open front faces away from the wind), deliver 2 Logs and 8 Branches with R over as many trips as it takes (no Hammer), then equip the Hammer and hold click on the site until the shed is built (once you start, the wood is built in). Stores Sticks, Branches, Logs and Firewood (R, E), holds as much as a Wood Pile, and keeps the rain off: fresh wet wood dries in it over about a season, and dry wood burns longer than wet. Needs dry ground at least 3 m from the cabin.";
            case PileKind.WoodShed: return "store Sticks, Branches, Logs and Firewood (R), take them back (E). The roof keeps rain off, so wet wood dries in here in about 28 days.";
            case PileKind.LeachHopperSite: return "a wooden trough that leaches Ash into Lye, built in stages because its materials are heavy. Mark the site out (free, no Hammer), deliver 3 Logs and 4 Tall Grass with R over as many trips as it takes (no Hammer; E takes them back), then equip the Hammer and hold click on the site until the hopper is built (once you start, the materials are built in).";
            case PileKind.LeachHopper: return "R stores the Ash and water you carry, separately and at any time (12 Ash with any Lye waiting, 12 L of water; the worst water goes in first); E starts a batch of as much Ash as there is water, 1 Ash and 1 L per Lye. A batch leaches for 24 game hours (sleep counts), then E collects the Lye. Ash and water added while it leaches wait for the next batch. Boil 3 Lye and 2 Firewood into Potash in the Potash Kettle hung on a tripod at a lit fire. R with the Hammer dismantles it for half its materials back; the Ash and Lye in it come back too.";
            case PileKind.HandCartSite: return "a two-wheeled cart that carries up to 100 kg of Logs, Branches, Firewood, Stone, Clay and Tall Grass, built in stages because its wood is heavy. Mark the site out (free, no Hammer; turn it with the wheel), deliver 2 Wooden Wheels, 3 Logs, 6 Branches and 3 Cordage with R over as many trips as it takes (no Hammer; E takes them back), then equip the Hammer and hold click on the site until the cart is built (once you start, the wood is built in). Craft the Wooden Wheels first (Craft tab, Materials).";
            case PileKind.HandCart: return "holds up to 100 kg of Logs, Branches, Firewood, Stone, Clay and Tall Grass, apart from your pack (R or E opens it). It stays where it is built for now. With the Hammer equipped, the transfer screen's Take Down button dismantles it for half its materials and all its load.";
            case PileKind.WorkshopSite: return "a roofed shed with a Woodworking bench, built in stages because its wood is heavy. Mark the site out (free, no Hammer; turn it with the wheel so the open front faces where you want to work), deliver 5 Logs, 10 Branches, 10 Tall Grass and 3 Cordage with R over as many trips as it takes (no Hammer; E takes them back), then equip the Hammer and hold click on the site until the Workshop is built (once you start, the materials are built in). Then R stocks the bench (up to 6 Logs, 8 Branches and 4 Cordage) and E opens the Workshop screen to choose a piece: a Rough Stool (2 Logs, 2 Branches, 3 game hours), an End Table (1 Log, 3 Branches, 2 h), a Chair (2 Logs, 4 Branches, 1 Cordage, 4 h) or a Table (3 Logs, 4 Branches, 2 Cordage, 5 h); carry an Axe, Primitive Axe or Wood Saw to start one. The job runs while you are away and while you sleep; E collects the piece, and the Trading Post buys it. Needs dry ground at least 3 m from the cabin, with no trees in its footprint.";
            case PileKind.Workshop: return "stock the bench with Logs, Branches and Cordage (R), start a piece (E), and collect it when it is done (E). Needs an Axe, Primitive Axe or Wood Saw in your pack to start. R with the Hammer dismantles it for half its materials back, with the stock and any finished piece, but not while a piece is being made.";
            case PileKind.PotterSite: return "a roofed shed with a shaping table and a drying shelf, built in stages because its wood is heavy. Mark the site out (free, no Hammer; turn it with the wheel so the open front faces where you want to work), deliver 3 Logs, 8 Branches, 8 Tall Grass and 2 Cordage with R over as many trips as it takes (no Hammer; E takes them back), then equip the Hammer and hold click on the site until the Potter's Shed is built (once you start, the materials are built in). Then R stocks the shed with Clay and Sand (up to 16 Clay and 8 Sand) and E opens the Potter screen to shape 1 to 4 Clay Cups, Bowls, Cooking Pots, Crock Pots or Brick Batches. Pieces dry on the shelf (12 spaces) for 1 to 3 game days, even while you are away or asleep. " + PotteryRules.DigHelp + " Needs dry ground at least 3 m from the cabin, with no trees in its footprint.";
            case PileKind.PotterShed: return "stock the shed with Clay and Sand (R), shape pieces (E opens the Potter screen), and collect them when they are dry (E). Dry pieces cannot be sold: fire them in a Kiln first. R with the Hammer dismantles it for half its materials back, with the stock and any dry pieces, but not while it is shaping or a piece is still drying.";
            case PileKind.KilnSite: return "an open-air clay-and-stone kiln, built in stages because its Stone and Clay are heavy (a Hand Cart takes them in one trip). Mark the site out (free, no Hammer; turn it with the wheel so the mouth faces where you want to work), deliver 6 Stone and then 6 Clay with R over as many trips as it takes (no Hammer; E takes them back), then equip the Hammer and hold click on the site until the Kiln is built (once you start, the materials are built in). Needs open sky on dry ground, its edge 3 m clear of every other structure and tree, and it keeps later buildings 3 m clear of it.";
            case PileKind.Kiln: return "fires dry pieces from the Potter's Shed. R loads the dry pieces in your pack (up to 12 spaces: a Cup or Bowl 1, a Cooking Pot or Crock 2, a Brick Batch 4) and then Firewood (10, fixed whatever the load); E lights it once there is a piece and 10 Firewood in. It fires for 24 game hours, even while you are away or asleep, rain or not, and then E collects the fired pieces and 3 Ash. Fired pieces sell at the Trading Post. R with the Hammer takes it down for half its materials back, but only when it is empty and not firing.";
            case PileKind.CharcoalPitSite:
                return $"an open-air earth mound that burns Logs slowly into Charcoal, the fuel iron smelting needs. Mark the site out (free, no Hammer; turn it with the wheel so the little draught hole faces where you want to work), deliver {CharcoalRules.SiteClay} Clay and {CharcoalRules.SiteTallGrass} Tall Grass with R over as many trips as it takes (no Hammer; E takes them back), then equip the Hammer and hold click on the site until the Charcoal Pit is built (once you start, the materials are built in). Needs open sky on dry ground, its edge 3 m clear of every other structure and tree, and it keeps later buildings 3 m clear of it.";
            case PileKind.CharcoalPit:
                return $"burns Logs into Charcoal. Put the Hammer away, then R loads the Logs you carry (up to {CharcoalRules.LogsCap}); E lights it once it holds {CharcoalRules.LogsToLight}. It burns for {CharcoalRules.BurnHours} game hours, even while you are away or asleep, rain or not, and the Logs are used up: 3 or 4 Logs make 2 Charcoal, 5 make 3, 6 make 4. Then E collects the Charcoal, which sells for about $1. R with the Hammer takes it down for half the Clay and Tall Grass back, with any Logs and Charcoal in it, but not while it burns.";
            case PileKind.BloomerySite:
                return $"an open-air stone-and-clay furnace that smelts Iron Ore with Charcoal into Iron Bars, built in stages because its Stone and Clay are heavy (about 61 kg: a Hand Cart takes them in a few trips). Mark the site out (free, no Hammer; turn it with the wheel so the mouth faces where you want to work), deliver {BloomeryRules.SiteStone} Stone and {BloomeryRules.SiteClay} Clay with R over as many trips as it takes (no Hammer; E takes them back), then equip the Hammer and hold click on the site until the Bloomery is built (once you start, the materials are built in). Needs open sky on dry ground, its edge 3 m clear of every other structure and tree, and it keeps later buildings 3 m clear of it.";
            case PileKind.Bloomery:
                return $"smelts Iron Ore with Charcoal into Iron Bars. Put the Hammer away, then R loads the Ore and the Charcoal you carry, separately and at any time (up to {BloomeryRules.OreCap} of each); E starts a smelt once it holds {BloomeryRules.OrePerBar} Ore and {BloomeryRules.CharcoalPerBar} Charcoal. Each {BloomeryRules.OrePerBar} Ore and {BloomeryRules.CharcoalPerBar} Charcoal make 1 Iron Bar, up to {BloomeryRules.MaxBars} Bars a smelt, and a smelt takes {BloomeryRules.SmeltHours} game hours, even while you are away or asleep, rain or not. Ore and Charcoal added while it smelts wait for the next smelt. Then E collects the Bars, which no one buys: forge them into goods at a Smithy. R with the Hammer takes it down for half the Stone and Clay back, with any Ore, Charcoal and Bars in it, but not while it smelts.";
            case PileKind.SmithySite:
                return $"a roofed iron-working shed with a forge and an anvil, built in stages because its materials are heavy (about 61 kg: a Hand Cart takes them in a few trips). Mark the site out (free, no Hammer; turn it with the wheel so the open front faces where you want to work), deliver {SmithyRules.SiteStone} Stone, {SmithyRules.SiteClay} Clay, {SmithyRules.SiteLogs} Logs, {SmithyRules.SiteBranches} Branches and {SmithyRules.SiteTallGrass} Tall Grass with R over as many trips as it takes (no Hammer; E takes them back), then equip the Hammer and hold click on the site until the Smithy is built (once you start, the materials are built in). Needs dry ground, 3 m clear of other buildings like the Workshop, and 3 m clear of trees for the forge fire.";
            case PileKind.SawPitSite:
                return $"a trench with a log frame over it, for sawing Logs lengthwise into Lumber with the Wood Saw: every {SawPitRules.LogsPerPair} Logs make {SawPitRules.LumberPerPair} Lumber, so you need not buy it. Mark the site out (free, no Hammer; turn it with the wheel so the long side faces where you want to stand), dig the trench with the Shovel (hold click), deliver {SawPitRules.SiteLogs} Logs and {SawPitRules.SiteBranches} Branches with R in any order, then equip the Hammer and hold click on the site until it is built. Needs dry ground out of hollows, with no trees on it.";
            case PileKind.SawPit:
                return $"saws Logs into Lumber. Put the Hammer away and press R to lay the Logs you carry on it (up to {SawPitRules.LogsCap}); then equip the Wood Saw and hold click on it. Every {SawPitRules.LogsPerPair} Logs take {SawPitRules.StrokesPerPair} strokes and make {SawPitRules.LumberPerPair} Lumber, stacked beside the pit until E takes it. R with the Hammer takes it down for half its materials, with the Logs and Lumber in it.";
            case PileKind.SawmillSite:
                return SawmillRules.SiteHelp;
            case PileKind.Sawmill:
                return SawmillRules.Help;
            case PileKind.RootCellarSite:
                return $"an earth-covered room you walk into, with shelves for food: anything kept on them ages a third as fast as outdoors, all year, and never freezes (raw meat about 10 days, apples about 6 weeks). It holds {RootCellarRules.CapacityKg:0} kg of food. Mark the site out (free, no Hammer; turn it with the wheel so the door faces where you want to walk in), dig it out with the Shovel (hold click: it goes down into the ground, and the dug Dirt and some Stone pile up beside it), deliver {RootCellarRules.CostText} with R in any order (a Hand Cart takes the Stone, Logs and Dirt), then equip the Hammer and hold click on the site until it is built. Needs dry ground out of hollows, with no trees on it.";
            case PileKind.RootCellar:
                return $"go in through the door and down the steps; E at the shelves at the back opens them (food only, up to {RootCellarRules.CapacityKg:0} kg). Food kept here ages a third as fast as outdoors, all year, and never freezes.";
            case PileKind.SmokehouseSite:
                return $"a small plank-and-log house over a fire pit that smokes raw meat and fish into Smoked Meat and Smoked Fish, the best-paying preserved food. Built in stages because its materials are heavy (about 190 kg: a Hand Cart takes the Logs, Stone and Clay in a few trips). Mark the site out (free, no Hammer; turn it with the wheel so the door faces where you want to work), deliver {SmokeRules.SiteStone} Stone and {SmokeRules.SiteClay} Clay for the fire pit and {SmokeRules.SiteLogs} Logs and {SmokeRules.SiteLumber} Lumber, in any order, with R over as many trips as it takes (no Hammer; E takes them back), then equip the Hammer and hold click on the site until it is built. Needs open sky and 3 m clear of other buildings and trees.";
            case PileKind.Smokehouse:
                return $"smokes raw meat and fish. Put the Hammer away, then R loads the raw meat and fish you carry (up to {SmokeRules.MeatCap} pieces) and Firewood (up to {SmokeRules.FirewoodCap}); E lights it. A load smokes for {SmokeRules.SmokeHours} game hours, even while you are away or asleep, and burns {SmokeRules.FirewoodPerLoad} Firewood; if the wood runs out the smoking stops and the meat starts to age again until you add more. Each piece gives one Smoked Meat or Smoked Fish for every dollar it is worth cooked (a Venison gives 4). Smoked food keeps for half a year and sells for $3 a piece. Then E collects it. R with the Hammer dismantles it for half its materials back, with the food and Firewood in it, but not while a load is in.";
            case PileKind.Smithy:
                return $"stock the forge with Iron Bars, Charcoal, Sticks and Cordage (R; it holds {SmithyRules.BarsCap}, {SmithyRules.CharcoalCap}, {SmithyRules.SticksCap} and {SmithyRules.CordageCap}), choose what to forge on the Smithy screen (E) and collect it when it is done (E). Door Hinges take {SmithyRules.Recipes[0].hours} game hours, a Hook Set {SmithyRules.Recipes[1].hours} and a Box of Nails {SmithyRules.Recipes[2].hours}, each from 1 Iron Bar and 1 Charcoal; an Iron Shovel or Iron Pick Axe takes {SmithyRules.Recipes[3].hours}, from 2 Iron Bars, 2 Charcoal, Sticks and Cordage. A job runs even while you are away or asleep, rain or not; one job runs at a time. The goods sell at the Trading Post; the iron tools are for your own use. R with the Hammer dismantles it for half its materials back, with the stock and any finished item, but not while something is being forged.";
            case PileKind.KitchenSite: return "a roofed outdoor cooking place, built in two stages because its materials are heavy. Mark the site out (free, no Hammer; turn it with the wheel), deliver 4 Stone and then 2 Clay with R over as many trips as it takes, and equip the Hammer and hold click on the site until the hearth is built. Then deliver 2 Logs, 6 Branches and 4 Tall Grass for the plank roof and pound that too (once you start a stage, its materials are built in). The hearth is an ordinary campfire: Cooking, boiling water, Flint and Steel and the Bow Drill all work, and under the roof the Bow Drill catches as well as in calm weather, even in rain or snow. The roof also keeps rain and snow off you, shades you from the sun, and a meal eaten under it is a sheltered meal: Health recovers faster for a few hours. Needs dry ground; the roof edge stays 3 m clear of every other structure and every tree.";
            case PileKind.KitchenRoofSite: return "the hearth is built; deliver the roof materials (R) and pound the roof (Hammer, hold click).";
            case PileKind.Kitchen: return "a roof on posts over a stone hearth. Light and feed the fire as any campfire; cook and boil water there. Rain and snow stay off you under the roof, it shades the sun, and a meal eaten under it is a sheltered meal. It has four fixed slots inside for add-ons (Kitchen-Countertop, Kitchen-Shelves, Kitchen-Grill, Kitchen-Sink). R with the Hammer dismantles it (fire out, add-ons taken down first).";
            case PileKind.Countertop: return "a work surface about 0.9 m high that stands in one of the four fixed slots inside a finished Covered Outdoor Kitchen (the ghost snaps to the nearest free one). Equip the Hammer to build it; nothing to do at it yet. R with the Hammer takes it down for half its materials back.";
            case PileKind.Shelving: return "open shelves that stand in a slot of a finished Covered Outdoor Kitchen, under its roof. Store food and dry goods (R or E opens the transfer screen); every batch keeps its day. Equip the Hammer to build it; take it down from the transfer screen's Remove button when it is empty.";
            case PileKind.Grill: return "a stone-and-clay firebox with a flat stone top and a rack of green sticks, in a slot of a finished Covered Outdoor Kitchen. It comes with its own fire, a second campfire: light it with Flint and Steel or the Bow Drill, feed it Firewood, and cook meat and fish at it from the Inventory. Under the roof the Bow Drill catches as well as in calm weather. Equip the Hammer to build it; R with the Hammer takes it down when its fire is out.";
            case PileKind.SlopSink: return "a clay basin on a table that holds up to 20 L of water of any quality, in a slot of a finished Covered Outdoor Kitchen. R pours carried water in, E fills your Bucket or Canteen from it, and R with nothing to pour drains it onto the ground. Washing has no effect yet. Equip the Hammer to build it; R with the Hammer takes it down when it is empty.";
            case PileKind.OuthouseSite: return "a pit privy, built in stages because its Logs are heavy. Mark the site out (free, no Hammer; turn it with the wheel so the door faces where you want), deliver 2 Logs, 6 Branches and 3 Tall Grass with R over as many trips as it takes (no Hammer), then equip the Hammer and hold click on the site until the shack is built (once you start, the wood is built in). A working outhouse within 60 m of where you sleep makes the homestead sanitary: a little less illness and a little better rest. The pit fills over about a season; then dig a new one with the Shovel (E). Must stand 30 m from water and any well, 7.5 m from buildings, below any well.";
            case PileKind.CabinBlueprintSite: return "Lay out the cabin, then build it piece by piece: bring each piece its materials (R) and hammer it in. Whole cabin: 36 Logs, 22 Branches, 18 Stone, 6 Clay.";
            case PileKind.CabinSite: return "an empty building site — deposit Logs, Branches, Tall Grass, Stone and Clay into it (R) over however many trips it takes, take any of it back any time (E). Fully stocked, equip the Hammer and hold click on the site until the cabin is built (once you start, the materials are built in). Placed one by mistake? With the Hammer equipped, E on it when it's empty, or R with nothing to store, takes it down.";
            default: return "store wood (R), take it back (E).";
        }
    }

    static string CraftHelp(string itemId)
    {
        switch (itemId)
        {
            case "stone_pick_axe": return "mines Stone from the rock outcrop on South Ridge.";
            case "shovel": return "digs out stumps, Clay at the water's edge and in the shallows, and Sand up the creek and pond banks.";
            case "primitive_axe": return "fells trees and splits wood like the Axe, just slower.";
            case "knife": return "carried, it lets you field dress kills and take game from traps.";
            case "pouch": return "carried, it lets you carry 10 kg more.";
            case "cordage": return "twisted from whichever fibre you have.";
            case ProcessingRules.PillowId: return "twenty Feathers sewn into a cover with Cordage. Carry it and you sleep more restfully (health mends faster).";
            case ProcessingRules.FertilizerId: return "Cooked Bones (left from simmering broth) ground to bone meal: rich fertilizer for the garden beds.";
            case "wooden_wheel": return "one Log is cut into two wheels. Two wheels go into a Hand Cart (Build tab); no tool needed.";
            case "hammer": return "equip it to build a Small Cabin, or to dismantle a finished structure for half its materials.";
            case "tripod": return "stands over a fire and carries a Cooking Pot for boiling water and sap. Set it up from the Build tab on a fire within 3 m; it is placed, not used up, and comes back whole when dismantled.";
            case "torch": return "equip it and click to light it (needs Flint and Steel, or stand by a burning Campfire). Burns about 3 hours, then it's gone.";
            case "bow_drill": return "equip it, face a Campfire with fuel and hold click to start a fire without Flint and Steel. Doesn't always catch.";
            case "primitive_bow": return "equip it, hold click to draw and release to shoot. Shorter range and less accurate than a Recurve Bow, but it's made from a Branch.";
            case "arrows": return "shoot them from either bow; a killing arrow can often be recovered when field dressing.";
            case "kindling_bundle": return "sell it at the Trading Post: a cheap way to turn spare Sticks into a little money.";
            case "spile": return "equip it and click a Sugar Maple within reach to tap it (needs a Sap Bucket too). About 1 large hardwood in 7 is a Maple; look at one to see.";
            case "sap_bucket": return "hangs under a tap to catch the sap. It is used up when you tap a tree, and comes back when you take the tap down.";
            case "lantern": return "equip it and click to light it. Burns Lamp Oil (Trading Post) — refill it in the Inventory with the Refill button.";
            default: return "equip it to set it.";
        }
    }
}
