using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// Inventory_System.md's Inventory Screen (confirmed 2026-09-25; a grid since 2026-12-22): what the player is carrying, their weight
// against the Encumbered and maximum carry thresholds, and which Tool is held.
// The grid (Mike, 2026-12-22): every kind of item carried is a square with its icon and count, in rows of eight (InventoryGridRules),
// sorted by category then name. Clicking a square selects it; the panel on the right shows it large with everything the old list row
// had: its details, the main use (Equip / Put away, Eat, Drink, Wear / Take off, Sleep here — double-clicking the square does the same),
// ONE quantity stepper (QuantityStepper) that the buttons all use, "Drop n", and the one action it has: "Cook n" / "Boil n" by a burning
// campfire (Cooking, CampfireCooking — progress and a Cancel button while queued), "Split n" with the Axe (AxeTool), "Refill n" for
// Lamp Oil with a Lantern, "Salt n" for raw meat with a Crock Pot and for hides (Salting). A plain click uses the stepper's amount;
// Shift-click keeps the old shortcut (Drop the stack, queue them all, pour as many as fit).
// Under the grid are the ten quick keys (QuickKeyStrip, the same squares the HUD shows): drag a tool, food or water onto one to set that
// key, drag a set square off to clear it, or point at a square and press 1-9 / 0.
// Building and crafting moved to their own Craft and Build screen (CraftingScreen, key B, 2026-10-09) — a button here
// opens it. Storage is filled and emptied in the World, not from this screen.
public class InventoryScreen : GameScreen
{
    const float KgToLb = 2.20462f;

    // The grid's squares and the quick-key strip under it (left side); the header above the grid holds the weight and its bar.
    public const float SquareSize = 104f, SquareGap = 2f, StripSquare = 76f, HeaderHeight = 128f, StripBand = 90f;
    // The selected item's panel (right side), above Craft and Build and the Wearing panel.
    public const float PanelHeight = 420f, PanelIcon = 110f;
    public const int PanelTextSize = 26;

    static readonly Color BarNormal = new Color(0.55f, 0.66f, 0.36f);
    static readonly Color BarEncumbered = new Color(0.84f, 0.63f, 0.3f);
    static readonly Color SquareInUse = new Color(0.72f, 0.81f, 0.58f, 1f); // the held tool and worn clothing
    static readonly Color SelectedEdge = new Color(0.36f, 0.25f, 0.13f, 1f);

    RectTransform grid;
    RectTransform selectedPanel;
    QuickKeyStrip strip;
    Text weightLabel;
    Text statusLabel;
    Text equippedLabel;
    Button craftButton;
    Text noticeLabel;
    // The Wearing panel (tanning slice T5a): one button per clothing slot, naming what is worn there; a click takes it off.
    readonly Button[] wornButtons = new Button[ClothingRules.SlotCount];
    readonly Text[] wornLabels = new Text[ClothingRules.SlotCount];
    public const float WornTop = 536f, WornRowHeight = 32f;
    public const int WornSize = 22;
    readonly ScreenBanner banner = new ScreenBanner();
    RectTransform barFill;
    Image barFillImage;
    RectTransform encumberedTick;
    Text encumberedTickLabel;
    InventoryManager watched;

    // The amount chosen in the panel's stepper, by item id. The panel is rebuilt on every refresh, so the amounts live here; they go back
    // to 1 after a move and are cleared when the screen hides.
    readonly Dictionary<string, int> amounts = new Dictionary<string, int>();

    // A queue (Cook, Boil, Split): the line that shows its progress and the Cancel button that shows only while it is queued.
    class QueueRow
    {
        public ItemDefinition item;
        public bool split;
        public Text info;
        public Button cancel;
        public string idleInfo;
    }

    readonly List<QueueRow> queueRows = new List<QueueRow>();
    bool refreshPending; // a refresh was skipped while the amount box had the keyboard: it happens when the typing ends

    // The selected item, kept across refreshes; cleared (the panel says "Choose an item") once it is no longer carried.
    string selectedId;
    // The grid's squares, for a number key pressed over one and for marking the selection.
    readonly List<(Image square, ItemDefinition item)> gridSquares = new List<(Image, ItemDefinition)>();

    public override string Title => "Inventory";

    public override void Build(RectTransform area)
    {
        RectTransform left = UiKit.Rect("Items", area).Region(0f, 0f, 0.6f, 1f);

        // The weight across the top of the grid.
        weightLabel = UiKit.Text(left, "Weight", "", 30, UiKit.Ink);
        weightLabel.horizontalOverflow = HorizontalWrapMode.Overflow;
        Top(weightLabel.rectTransform, 0f, 44f);
        equippedLabel = UiKit.Text(left, "Equipped", "", 26, UiKit.Ink, TextAnchor.MiddleRight);
        equippedLabel.horizontalOverflow = HorizontalWrapMode.Overflow;
        Top(equippedLabel.rectTransform, 0f, 44f);

        RectTransform bar = UiKit.Image(left, "Bar", new Color(0f, 0f, 0f, 0.5f)).rectTransform;
        Top(bar, 50f, 20f);
        barFillImage = UiKit.Image(bar, "Fill", BarNormal);
        barFill = barFillImage.rectTransform;
        barFill.anchorMin = Vector2.zero;
        barFill.anchorMax = new Vector2(0f, 1f);
        barFill.offsetMin = barFill.offsetMax = Vector2.zero;

        encumberedTick = UiKit.Image(bar, "Encumbered Tick", UiKit.Ink).rectTransform;
        encumberedTick.anchorMin = encumberedTick.anchorMax = new Vector2(0f, 0.5f);
        encumberedTick.sizeDelta = new Vector2(3f, 32f);
        encumberedTickLabel = UiKit.Text(encumberedTick, "Label", "", 16, UiKit.InkMuted, TextAnchor.UpperCenter);
        encumberedTickLabel.horizontalOverflow = HorizontalWrapMode.Overflow;
        encumberedTickLabel.rectTransform.anchorMin = encumberedTickLabel.rectTransform.anchorMax = new Vector2(0.5f, 0f);
        encumberedTickLabel.rectTransform.pivot = new Vector2(0.5f, 1f);
        encumberedTickLabel.rectTransform.sizeDelta = new Vector2(160f, 22f);
        encumberedTickLabel.rectTransform.anchoredPosition = new Vector2(0f, -2f);

        statusLabel = UiKit.Text(left, "Status", "", 21, UiKit.Ink);
        Top(statusLabel.rectTransform, 94f, 34f);

        // The grid: the old list's scroll view, its column layout swapped for squares in rows of eight.
        grid = UiKit.ScrollList(left, "Grid");
        ((RectTransform)grid.parent).Fill(0f, StripBand, 0f, HeaderHeight + 4f);
        DestroyImmediate(grid.GetComponent<VerticalLayoutGroup>()); // one layout group per object: the list's goes before the grid's
        var layout = grid.gameObject.AddComponent<GridLayoutGroup>();
        layout.cellSize = new Vector2(SquareSize, SquareSize);
        layout.spacing = new Vector2(SquareGap, SquareGap);
        layout.padding = new RectOffset(6, 6, 6, 6);
        layout.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
        layout.constraintCount = InventoryGridRules.GridColumns;

        // The ten quick keys along the bottom, editable here.
        strip = QuickKeyStrip.Create(left, StripSquare, true);
        var stripRt = (RectTransform)strip.transform;
        stripRt.anchorMin = stripRt.anchorMax = stripRt.pivot = new Vector2(0.5f, 0f);
        stripRt.anchoredPosition = new Vector2(0f, 4f);

        // The selected item, Craft and Build, the notice line and the Wearing panel on the right.
        RectTransform right = UiKit.Rect("Carrying", area).Region(0.63f, 0f, 1f, 1f);
        selectedPanel = UiKit.Rect("Selected", right);
        Top(selectedPanel, 0f, PanelHeight);

        // Building and crafting live on their own screen now.
        craftButton = UiKit.Button(right, "Craft and Build", "Craft and Build  [B]", 22, OpenCrafting);
        Top((RectTransform)craftButton.transform, PanelHeight + 6f, 50f);
        // The Stored view (2026-12-23): what is in the stores on the property, beside Craft and Build.
        var craftRt = (RectTransform)craftButton.transform;
        craftRt.anchorMax = new Vector2(0.6f, 1f);
        Button storedButton = UiKit.Button(right, "Stored", "Stored", 22, () => storedView.Show());
        var storedRt = (RectTransform)storedButton.transform;
        Top(storedRt, PanelHeight + 6f, 50f);
        storedRt.anchorMin = new Vector2(0.62f, 1f);
        noticeLabel = UiKit.Text(right, "Notice", "", 18, UiKit.InkMuted);
        Top(noticeLabel.rectTransform, PanelHeight + 60f, 52f);

        // What is worn, a line per slot (Head, Upper Body, Lower Body, Hands, Feet). Select clothing and Wear it (or double-click it);
        // click its line here to take it off.
        Heading(right, "Wearing", WornTop);
        for (int i = 0; i < ClothingRules.SlotCount; i++)
        {
            var slot = (ClothingRules.Slot)i;
            Button b = UiKit.Button(right, "Worn " + ClothingRules.SlotName(slot), "", WornSize, () => TakeOffSlot(slot));
            Top((RectTransform)b.transform, WornTop + 38f + i * WornRowHeight, WornRowHeight - 2f);
            wornLabels[i] = b.GetComponentInChildren<Text>();
            wornLabels[i].alignment = TextAnchor.MiddleLeft;
            wornButtons[i] = b;
        }

        storedView = StoredView.Build(area, null); // covers the pack while shown; Back to Pack hides it
        banner.Build(area); // last, so it draws over everything else
    }

    StoredView storedView;

    public override void OnShow()
    {
        watched = InventoryManager.Instance;
        if (watched != null)
        {
            watched.Player.Changed += Refresh;
            watched.EquippedToolChanged += OnEquippedChanged;
            watched.HotkeysChanged += Refresh;
            watched.WornChanged += Refresh;
        }
        Refresh();
    }

    public override void OnHide()
    {
        if (storedView != null)
            storedView.Hide(); // the next open starts on the pack
        banner.Hide();
        Unsubscribe();
        amounts.Clear();
        refreshPending = false;
        QuickKeyStrip.Dragging = null;
        DragGhost.Hide();
        UiKit.ReleaseFocus();
    }

    void OnDestroy() => Unsubscribe();

    void Unsubscribe()
    {
        if (watched == null)
            return;

        watched.Player.Changed -= Refresh;
        watched.EquippedToolChanged -= OnEquippedChanged;
        watched.HotkeysChanged -= Refresh;
        watched.WornChanged -= Refresh;
        watched = null;
    }

    void OnEquippedChanged(ItemDefinition tool) => Refresh();

    // The Cook / Boil / Split buttons count down while their item is queued.
    void Update()
    {
        if (watched != null)
            PollHotkeyAssign();
        if (notice != null && Time.unscaledTime >= noticeUntil)
        {
            notice = null;
            RefreshNotice();
        }
        banner.Tick();

        if (refreshPending && !TypingInRows)
        {
            Refresh();
            return;
        }

        CampfireCooking cooking = CampfireCooking.Instance;
        AxeTool axe = AxeTool.Instance;
        foreach (QueueRow q in queueRows)
        {
            if (q.info == null)
                continue;
            bool queued = q.split ? axe != null && axe.IsSplitQueued(q.item) : cooking != null && cooking.IsQueued(q.item);
            if (q.cancel != null)
                q.cancel.gameObject.SetActive(queued);
            if (!queued)
            {
                q.info.text = q.idleInfo;
                continue;
            }
            float p = q.split ? axe.SplitProgressOf(q.item) : cooking.ProgressOf(q.item);
            int left = q.split ? axe.SplitsLeft(q.item) : cooking.RemainingOf(q.item);
            q.info.text = p >= 0f ? $"{p * 100f:0}%  ({left} left)" : $"Queued ({left})";
        }
    }

    // True while the player is typing in the panel's amount box: a rebuild then would throw the typed amount away.
    bool TypingInRows
    {
        get
        {
            if (!GameScreens.IsTyping || EventSystem.current == null)
                return false;
            GameObject selected = EventSystem.current.currentSelectedGameObject;
            return selected != null && selected.transform.IsChildOf(selectedPanel);
        }
    }

    // Carried items, grouped by category then name.
    static List<(ItemDefinition item, int quantity)> CarriedStacks(InventoryManager inventory)
    {
        var stacks = new List<(ItemDefinition item, int quantity)>();
        var totals = new Dictionary<string, int>();
        foreach (ItemStack stack in inventory.Player.Stacks)
            totals[stack.itemId] = (totals.TryGetValue(stack.itemId, out int n) ? n : 0) + stack.quantity;
        foreach (KeyValuePair<string, int> pair in totals)
        {
            ItemDefinition item = ItemDatabase.Get(pair.Key);
            if (item != null)
                stacks.Add((item, pair.Value));
        }
        stacks.Sort((a, b) => a.item.Category != b.item.Category
            ? a.item.Category.CompareTo(b.item.Category)
            : string.CompareOrdinal(a.item.DisplayName, b.item.DisplayName));
        return stacks;
    }

    void Refresh()
    {
        if (TypingInRows)
        {
            refreshPending = true; // the typed amount must not be lost to a rebuild
            return;
        }

        refreshPending = false;
        UiKit.Clear(grid);
        gridSquares.Clear();
        InventoryManager inventory = InventoryManager.Instance;
        if (inventory == null)
        {
            UiKit.Clear(selectedPanel);
            queueRows.Clear();
            weightLabel.text = statusLabel.text = equippedLabel.text = "";
            return;
        }

        List<(ItemDefinition item, int quantity)> stacks = CarriedStacks(inventory);
        ItemDefinition equipped = inventory.EquippedTool;
        foreach ((ItemDefinition item, int quantity) in stacks)
            AddSquare(item, quantity, item == equipped || inventory.IsWorn(item.Id));
        RefreshPanel(stacks);

        // Weight against the thresholds.
        float carried = inventory.CarriedWeightKg, max = inventory.MaxCarryWeightKg, limit = inventory.EncumberedWeightKg;
        weightLabel.text = $"{carried:0.0} kg <size=27><color=#6B5538>/ {max:0} kg  ({carried * KgToLb:0} / {max * KgToLb:0} lb)</color></size>";
        float fill = max > 0f ? Mathf.Clamp01(carried / max) : 0f;
        barFill.anchorMax = new Vector2(fill, 1f);
        barFillImage.color = inventory.IsEncumbered ? (fill >= 0.999f ? UiKit.InkWarning : BarEncumbered) : BarNormal;
        float tick = max > 0f ? limit / max : 0f;
        encumberedTick.anchorMin = encumberedTick.anchorMax = new Vector2(tick, 0.5f);
        encumberedTickLabel.text = $"Encumbered {limit:0} kg";

        if (carried >= max - 0.001f)
            statusLabel.text = "<color=#AD2E14>At your carrying limit.</color> Nothing more can be picked up.";
        else if (inventory.IsEncumbered)
            statusLabel.text = $"<color=#8A5A06>Encumbered</color> — moving slower and can't sprint at the limit. {max - carried:0.0} kg of room left.";
        else
            statusLabel.text = $"Unencumbered. {limit - carried:0.0} kg before you slow down.";

        equippedLabel.text = equipped != null ? $"Holding: {equipped.DisplayName}" : "<color=#6B5538>Holding nothing</color>";
        for (int i = 0; i < ClothingRules.SlotCount; i++)
        {
            string id = inventory.WornIn((ClothingRules.Slot)i);
            ItemDefinition piece = string.IsNullOrEmpty(id) ? null : ItemDatabase.Get(id);
            wornLabels[i].text = ClothingRules.WornLine((ClothingRules.Slot)i, piece != null ? piece.DisplayName : null);
            wornButtons[i].interactable = piece != null;
        }
        RefreshNotice();
    }

    // Rebuilds only the right-hand panel (a click that selects must not rebuild the grid under the pointer, or a double-click is lost).
    void RefreshPanel(List<(ItemDefinition item, int quantity)> stacks = null)
    {
        UiKit.Clear(selectedPanel);
        queueRows.Clear();
        InventoryManager inventory = InventoryManager.Instance;
        if (inventory == null)
            return;
        if (stacks == null)
            stacks = CarriedStacks(inventory);

        PlayerController player = FindAnyObjectByType<PlayerController>();
        bool atFire = Cooking.FireInReach(player) != null;
        inventoryHasLantern = inventory.Player.Has(PortableLight.LanternId);
        foreach ((ItemDefinition item, int quantity) in stacks)
        {
            if (item.Id != selectedId)
                continue;
            BuildSelectedPanel(item, quantity, item == inventory.EquippedTool, atFire, player);
            MarkSelection();
            return;
        }
        selectedId = null; // gone from the pack (eaten, dropped, stored): nothing is selected
        BuildEmptyPanel(stacks.Count == 0, atFire);
        MarkSelection();
    }

    void Select(ItemDefinition item)
    {
        if (selectedId == item.Id)
            return;
        selectedId = item.Id;
        UiKit.ReleaseFocus();
        RefreshPanel();
        if (AudioManager.Instance != null)
            AudioManager.Instance.Play(SoundCue.UiClick);
    }

    // The selected square gets a dark edge.
    void MarkSelection()
    {
        foreach ((Image square, ItemDefinition item) in gridSquares)
        {
            if (square == null)
                continue;
            Outline edge = square.GetComponent<Outline>();
            if (edge != null)
                edge.enabled = item.Id == selectedId;
        }
    }

    // Clothing: a click on its row puts it on, or takes it off when it is already on.
    void ToggleWear(ItemDefinition item)
    {
        InventoryManager inventory = InventoryManager.Instance;
        if (inventory == null || !ClothingRules.TryFind(item.Id, out ClothingRules.Piece piece) || piece.notWorn)
            return;
        if (inventory.IsWorn(item.Id))
        {
            inventory.TakeOff(item.Id);
            Notify(ClothingRules.TookOffMessage(piece), warning: false, seconds: 2.5f);
        }
        else if (inventory.Wear(item.Id))
        {
            Notify(ClothingRules.PutOnMessage(piece), warning: false, seconds: 3.5f);
        }
        if (AudioManager.Instance != null)
            AudioManager.Instance.Play(SoundCue.UiClick);
    }

    // The Wearing panel's line: takes that slot's piece off (it stays in the pack).
    void TakeOffSlot(ClothingRules.Slot slot)
    {
        InventoryManager inventory = InventoryManager.Instance;
        string id = inventory != null ? inventory.WornIn(slot) : null;
        if (string.IsNullOrEmpty(id))
            return;
        ItemDefinition item = ItemDatabase.Get(id);
        if (item != null)
            ToggleWear(item);
    }

    // --- Notice ---

    // Two kinds of message, neither going through the HUD's message line (the screen draws over it):
    //  - Information (a drop, a hotkey assignment, a refill): a small status line under the Equipped Tool, for a few
    //    seconds.
    //  - A refusal (a drop that can't happen): a banner across the top of the screen in large type on a solid panel —
    //    Mike found the small line hard to read (2026-10-04); see ScreenBanner.
    string notice;
    float noticeUntil;
    string Notice => notice != null && Time.unscaledTime < noticeUntil ? notice : null;

    void RefreshNotice()
    {
        if (noticeLabel != null)
            noticeLabel.text = Notice ?? "";
    }

    void OpenCrafting()
    {
        GameScreens screens = GetComponentInParent<GameScreens>();
        if (screens != null)
            screens.OpenCrafting();
    }

    void Notify(string message, bool warning = true, float seconds = 4f)
    {
        if (warning)
        {
            banner.Show(message, null, new List<string>());
            return;
        }

        notice = message;
        noticeUntil = Time.unscaledTime + seconds;
        RefreshNotice();
    }

    // Pours Lamp Oil into the Lantern: the stepper's amount, or with Shift-click as many as fit. The tank takes what has room.
    void RefillLantern(int amount, bool all)
    {
        PortableLight light = PortableLight.Instance;
        if (light == null)
            return;
        if (!light.CanRefill)
        {
            Notify("The Lantern's tank is full.");
            return;
        }
        amounts.Remove(PortableLight.LampOilId); // back to 1 once the move has happened
        int used = light.Refill(all ? int.MaxValue : amount);
        Notify($"Poured in {used} Lamp Oil — the Lantern has {light.LanternFuelHours:0.0} h of oil.", warning: false, seconds: 3f);
        if (AudioManager.Instance != null)
            AudioManager.Instance.Play(SoundCue.Pour);
        Refresh();
    }

    bool inventoryHasLantern;

    const float RowHeight = 84f;
    // The row's icon: 72 px tall in the 84 px row, 6 px in from the edges; the row's text starts after it (or 12 px in without one).
    const float IconSize = 72f, IconPad = 6f, IconGap = 10f, TextInset = 12f;
    const float ControlY = 5f; // line two's controls: this far above the row's bottom edge

    // "2 days left" for the oldest batch of a perishable carried (with how many when several batches differ), or null.
    internal static string FreshnessOfPack(ItemDefinition item)
    {
        InventoryManager inventory = InventoryManager.Instance;
        if (item == null || !item.IsPerishable || inventory == null)
            return null;
        var batches = inventory.Player.Batches(item.Id);
        if (batches.Count == 0)
            return null;
        string text = SpoilageManager.FreshnessTag(item, batches[0].day);
        if (text != null && batches.Count > 1)
            text = $"<size=20>{batches[0].quantity}:</size> " + text;
        return text;
    }

    // "2 yrs old - half sprout" for the oldest batch of a seed carried, or null while it is under a year old.
    internal static string SeedAgeOfPack(ItemDefinition item)
    {
        InventoryManager inventory = InventoryManager.Instance;
        if (item == null || inventory == null || !GardenRules.AgesAsSeed(item.Id))
            return null;
        var batches = inventory.Player.Batches(item.Id);
        if (batches.Count == 0)
            return null;
        int today = TimeManager.Instance != null ? TimeManager.Instance.TotalDays : 0;
        int perYear = CalendarRules.Current != null ? CalendarRules.Current.DaysPerYear : 365;
        return GardenRules.AgeTag(GardenRules.ForSeed(item.Id), GardenRules.AgeYears(batches[0].day, today, perYear));
    }

    // One square of the grid: the item's icon (its name when it has none), how many, a green tint while held or worn.
    // Click selects it; double-click does its main use; a tool, food or water can be dragged onto a quick key.
    void AddSquare(ItemDefinition item, int quantity, bool inUse)
    {
        Image square = UiKit.Image(grid, item.Id, inUse ? SquareInUse : UiKit.RaisedColor);
        RectTransform rt = square.rectTransform;
        Outline edge = square.gameObject.AddComponent<Outline>();
        edge.effectColor = SelectedEdge;
        edge.effectDistance = new Vector2(4f, -4f);
        edge.enabled = item.Id == selectedId;

        Sprite icon = ItemIcons.For(item);
        if (icon != null)
        {
            Image picture = UiKit.Image(rt, "Icon", Color.white);
            picture.sprite = icon;
            picture.preserveAspect = true;
            picture.raycastTarget = false;
            picture.rectTransform.Fill(8f, 8f, 8f, 8f);
        }
        else
        {
            Text name = UiKit.Text(rt, "Name", item.DisplayName, PanelTextSize, UiKit.Ink, TextAnchor.MiddleCenter);
            name.rectTransform.Fill(4f, 4f, 4f, 4f);
        }

        if (quantity > 1)
        {
            Text count = UiKit.Text(rt, "Count", quantity.ToString(), 30, UiKit.Ink, TextAnchor.LowerRight, FontStyle.Bold);
            count.horizontalOverflow = HorizontalWrapMode.Overflow;
            count.rectTransform.Fill(0f, 2f, 6f, 0f);
            Outline halo = count.gameObject.AddComponent<Outline>(); // readable over a dark icon
            halo.effectColor = UiKit.RaisedColor;
            halo.effectDistance = new Vector2(2f, -2f);
        }

        HoverTip.Add(square, item.DisplayName);
        var handle = square.gameObject.AddComponent<GridSquare>();
        handle.itemId = item.Id;
        handle.onClick = () => Select(item);
        handle.onDoubleClick = () =>
        {
            Select(item);
            UnityEngine.Events.UnityAction use = MainUseAction(item);
            if (use != null)
                use();
        };
        if (InventoryManager.CanHotkey(item.Id))
            square.gameObject.AddComponent<GridItemDrag>().itemId = item.Id;
        gridSquares.Add((square, item));
    }

    // What the item's main use does: sleep in the Sleeping Bag, wear clothing, equip a tool, eat or drink food and water. Nothing for the
    // carried-only things (the Tent, the Weather Station).
    UnityEngine.Events.UnityAction MainUseAction(ItemDefinition item)
    {
        bool isTool = item.Category == ItemCategory.Tool;
        return item.Id == SleepManager.SleepingBagId ? SleepHere
             : InventoryManager.IsCarriedOnly(item.Id) ? null
             : ClothingRules.IsWearable(item.Id) ? () => ToggleWear(item)
             : isTool ? () => ToggleEquip(item)
             : item.IsFood ? () => Food.Consume(item)
             : (UnityEngine.Events.UnityAction)null;
    }

    // The main-use button's word: "Equip"/"Put away", "Eat"/"Drink", "Wear"/"Take off", "Sleep here"; null when there is none.
    string MainUseLabel(ItemDefinition item)
    {
        InventoryManager inventory = InventoryManager.Instance;
        if (MainUseAction(item) == null)
            return null;
        if (item.Id == SleepManager.SleepingBagId)
            return "Sleep here";
        if (ClothingRules.IsWearable(item.Id))
            return inventory != null && inventory.IsWorn(item.Id) ? "Take off" : "Wear";
        if (item.Category == ItemCategory.Tool)
            return inventory != null && inventory.EquippedTool == item ? "Put away" : "Equip";
        return item.HydrationRestored > 0f && item.HungerRestored <= 0f ? "Drink" : "Eat";
    }

    // A line of the panel: text a fixed distance from the panel's top, from x to the right edge.
    Text PanelText(string name, string text, int size, float x, float top, float height, Color color)
    {
        Text label = UiKit.Text(selectedPanel, name, text, size, color);
        RectTransform rt = label.rectTransform;
        rt.anchorMin = new Vector2(0f, 1f);
        rt.anchorMax = new Vector2(1f, 1f);
        rt.pivot = new Vector2(0.5f, 1f);
        rt.offsetMin = new Vector2(x, -top - height);
        rt.offsetMax = new Vector2(0f, -top);
        return label;
    }

    // Nothing selected (or the selection is gone): how the screen works.
    void BuildEmptyPanel(bool nothingCarried, bool atFire)
    {
        PanelText("Choose", nothingCarried ? "You're not carrying anything." : "Choose an item", 32, 0f, 0f, 48f, UiKit.Ink);
        if (nothingCarried)
            return;
        PanelText("Hint",
                  "Click an item to see it here; double-click uses it (equip, eat, drink, wear). " +
                  "Drag a tool, food or water onto a key square below, or point at it and press 1-9 / 0. Drag a key off the bar to clear it. " +
                  (atFire ? "<color=#2E6121>At the fire: Cook; Boil water or sap (Pot) or Lye (Kettle), hung on a tripod.</color>"
                          : "Cook at a burning campfire; split Logs and Branches with the Axe."),
                  PanelTextSize, 0f, 60f, PanelHeight - 60f, UiKit.InkMuted);
    }

    // The selected item, large, with everything its list row had (the stepper, Drop and its one action, Cancel for a queue, the info line)
    // and its main use.
    void BuildSelectedPanel(ItemDefinition item, int quantity, bool equipped, bool atFire, PlayerController player)
    {
        InventoryManager inv = InventoryManager.Instance;
        bool worn = inv != null && inv.IsWorn(item.Id);
        bool isTool = item.Category == ItemCategory.Tool;

        Sprite icon = ItemIcons.For(item);
        float textX = 0f;
        if (icon != null)
        {
            Image picture = UiKit.Image(selectedPanel, "Icon", Color.white);
            picture.sprite = icon;
            picture.preserveAspect = true;
            picture.raycastTarget = false;
            RectTransform pictureRt = picture.rectTransform;
            pictureRt.anchorMin = pictureRt.anchorMax = pictureRt.pivot = new Vector2(0f, 1f);
            pictureRt.sizeDelta = new Vector2(PanelIcon, PanelIcon);
            pictureRt.anchoredPosition = Vector2.zero;
            textX = PanelIcon + 12f;
        }

        string detail = item.IsFood ? FoodDetail(item) : CategoryName(item.Category);
        string tag = equipped ? "  <color=#2E6121>• Held</color>" : worn ? "  <color=#2E6121>• Worn</color>" : "";
        PortableLight light = PortableLight.Instance;
        if (light != null && item.Id == PortableLight.TorchId && light.TorchHoursLeft > 0f)
            tag += $"  <color=#94520E>{light.TorchHoursLeft:0.0} h</color>";
        else if (light != null && item.Id == PortableLight.LanternId)
            tag += $"  <color=#94520E>{light.LanternFuelHours:0.0} h</color>";
        string risk = Food.RiskTag(item);
        if (risk != null)
            tag += $"  <color=#94520E>{risk}</color>";
        // Spoilage: how long the batch nearest to spoiling has left, in its colour (Food_Spoilage_and_Preservation.md).
        string fresh = FreshnessOfPack(item);
        if (fresh != null)
            tag += "  " + fresh;
        // Seed age (gardening slice GB3a): the oldest packet carried, once it is a year old or more.
        string seedAge = SeedAgeOfPack(item);
        if (seedAge != null)
            tag += $"  <color=#94520E>{seedAge}</color>";

        PanelText("Name", item.DisplayName, 32, textX, 0f, 44f, UiKit.Ink).horizontalOverflow = HorizontalWrapMode.Overflow;
        PanelText("Detail", $"<color=#6B5538>{detail}</color>{tag}", PanelTextSize, textX, 44f, 66f, UiKit.Ink);
        PanelText("Amount", $"×{quantity}    {item.WeightKg * quantity:0.0} kg", PanelTextSize, 0f, 114f, 36f, UiKit.Ink);

        // The main use, and which quick key it is on.
        string useLabel = MainUseLabel(item);
        if (useLabel != null)
        {
            UnityEngine.Events.UnityAction use = MainUseAction(item);
            Button main = UiKit.Button(selectedPanel, "Main Use", useLabel, PanelTextSize, () =>
            {
                UiKit.ReleaseFocus();
                use();
            });
            var mainRt = (RectTransform)main.transform;
            mainRt.anchorMin = mainRt.anchorMax = mainRt.pivot = new Vector2(0f, 1f);
            mainRt.sizeDelta = new Vector2(220f, 50f);
            mainRt.anchoredPosition = new Vector2(0f, -156f);
        }
        if (InventoryManager.CanHotkey(item.Id) && inv != null)
        {
            int slot = inv.HotkeySlotOf(item.Id);
            PanelText("Key", slot >= 0 ? $"On key {InventoryManager.HotkeyLabel(slot)}" : "<color=#6B5538>Not on a key</color>",
                      PanelTextSize, useLabel != null ? 236f : 0f, 156f, 50f, UiKit.Ink);
        }

        // The stepper (the most is what is carried), then the buttons that use it, then what the queue is doing.
        const float StepperTop = 216f, ButtonsTop = 262f, ButtonHeight = 42f, InfoTop = 312f;
        QuantityStepper stepper = QuantityStepper.Create(selectedPanel, amounts.TryGetValue(item.Id, out int chosen) ? chosen : 1, quantity);
        RectTransform stepperRt = stepper.Root;
        stepperRt.anchorMin = stepperRt.anchorMax = stepperRt.pivot = new Vector2(0f, 1f);
        stepperRt.anchoredPosition = new Vector2(0f, -StepperTop);

        Button AddButton(string label, float x, float width, UnityEngine.Events.UnityAction onClick)
        {
            Button b = UiKit.Button(selectedPanel, label, label, 22, onClick);
            QuantityStepper.Style(b);
            var brt = (RectTransform)b.transform;
            brt.anchorMin = brt.anchorMax = brt.pivot = new Vector2(0f, 1f);
            brt.sizeDelta = new Vector2(width, ButtonHeight);
            brt.anchoredPosition = new Vector2(x, -ButtonsTop);
            return b;
        }

        // A button's click: whether Shift was held, the keyboard handed back to the screen, and the stepper's amount.
        UnityEngine.Events.UnityAction Act(System.Action<bool, int> move) => () =>
        {
            bool shift = UiKit.ShiftHeld;
            UiKit.ReleaseFocus();
            move(shift, stepper.Amount);
        };

        Button drop = AddButton("Drop", 0f, 130f, Act((shift, n) => DropItem(item, n, shift)));
        Text dropLabel = drop.GetComponentInChildren<Text>();

        bool cookable = Cooking.IsCookable(item.Id), boilable = Cooking.IsBoilable(item.Id);
        bool sapBoil = Cooking.IsSapBoil(item.Id); // Maple Sap boils down to Syrup in 10 L batches
        bool lyeBoil = Cooking.IsLyeBoil(item.Id); // Lye boils down to Potash in the Potash Kettle, 3 Lye and 2 Firewood a batch
        // (Bark is stripped at the Saw Pit with the Draw Knife since 2026-11-25, not from here.)
        bool splittable = AxeTool.IsSplittable(item.Id) && AxeTool.AxeCarried;
        bool refillable = item.Id == PortableLight.LampOilId && inventoryHasLantern; // Lamp Oil, while a Lantern is carried
        bool cooks = atFire && (cookable || boilable || sapBoil || lyeBoil);
        // Raw meat and fish get a Salt button while a Crock Pot is carried and no fire is in reach to cook them (SaltRules, Salting).
        bool saltable = !cooks && SaltRules.Salts(item.Id) && Salting.CrockCarried;
        // A raw Deer Hide or Small Furs gets a Salt button whenever it shows: salting a hide needs only the Salt (HideRules, Salting.SaltHides).
        bool hideSaltable = HideRules.Salts(item.Id);

        const float ActionX = 140f, ActionWidth = 140f, CancelX = 290f, CancelWidth = 110f;
        Button action = null;
        Text actionLabel = null;
        QueueRow queue = null;
        string idleInfo = "";
        System.Func<string> actionText = null;
        if (refillable)
        {
            PortableLight lantern = PortableLight.Instance;
            int room = lantern != null ? lantern.RefillRoom : 0;
            action = AddButton("Refill", ActionX, ActionWidth, Act((shift, n) => RefillLantern(n, shift)));
            QuantityStepper.SetEnabled(action, lantern != null && lantern.CanRefill);
            actionText = () => room > 0 ? $"Refill {QuantityRules.MaxOf(stepper.Amount, room)}" : "Refill";
            idleInfo = room > 0 ? $"room for {room} in the tank" : "the tank is full";
        }
        else if (splittable)
        {
            AxeTool axe = AxeTool.Instance;
            int splits = axe != null ? axe.SplitCapacity(item) : 0;
            action = AddButton("Split", ActionX, ActionWidth, Act((shift, n) => QueueSplit(item, shift ? int.MaxValue : n)));
            actionText = () => $"Split {Mathf.Min(stepper.Amount, Mathf.Max(1, splits))}";
            idleInfo = splits > 0 ? $"{splits} to split" : "not enough to split";
            queue = new QueueRow { item = item, split = true };
        }
        else if (cooks)
        {
            string verb = boilable || sapBoil || lyeBoil ? "Boil" : "Cook";
            string vesselId = lyeBoil ? TripodRules.KettleId : TripodRules.PotId;
            int firewood = inv != null ? inv.Player.Count(AshRules.FirewoodId) : 0;
            bool potMissing = (boilable || sapBoil || lyeBoil) && Cooking.VesselFireInReach(player, vesselId) == null; // the Pot (the Kettle for Lye) must hang on a tripod at the fire
            // The stepper counts sap in litres (Drop shares it), so a sap Boil makes one Syrup for every 10 L it shows, at least one, and never
            // more than the sap carried allows. Shift-click boils every batch there is.
            System.Func<int, int> batches = n => sapBoil ? Mathf.Max(1, n / MapleRules.SapPerSyrup) : lyeBoil ? Mathf.Max(1, n / PotashRules.LyePerPotash) : n;
            int canDo = sapBoil ? MapleRules.SyrupFrom(quantity) : lyeBoil ? PotashRules.PotashBatches(quantity, firewood) : quantity;
            action = AddButton(verb, ActionX, ActionWidth, Act((shift, n) => QueueCooking(item, shift ? int.MaxValue : batches(n))));
            QuantityStepper.SetEnabled(action, QuantityRules.MaxOf(canDo, potMissing ? 0 : QuantityRules.MaxAmount) > 0); // boiling needs the Pot hung on a tripod
            actionText = () => sapBoil || lyeBoil ? $"Boil {Mathf.Min(batches(stepper.Amount), Mathf.Max(1, canDo))}" : $"{verb} {stepper.Amount}";
            idleInfo = lyeBoil ? PotashRules.RowInfo(potMissing ? Cooking.BoilGate(player, vesselId) : TripodRules.Gate.Ok, quantity, firewood)
                     : potMissing ? TripodRules.RowInfo(Cooking.BoilGate(player, vesselId), Cooking.VesselName(vesselId))
                     : sapBoil ? MapleRules.BoilInfo(quantity) : "";
            queue = new QueueRow { item = item, split = false };
        }
        else if (saltable)
        {
            int salt = inv != null ? inv.Player.Count(SaltRules.SaltId) : 0;
            int canSalt = SaltRules.PiecesFor(quantity, salt, item.WeightKg);
            action = AddButton("Salt", ActionX, ActionWidth, Act((shift, n) => { if (Salting.Salt(item, shift ? int.MaxValue : n) > 0) Refresh(); }));
            QuantityStepper.SetEnabled(action, canSalt > 0);
            actionText = () => $"Salt {Mathf.Min(stepper.Amount, Mathf.Max(1, canSalt))}";
            idleInfo = SaltRules.RowInfo(item.Id, salt, item.WeightKg);
        }
        else if (hideSaltable)
        {
            int salt = inv != null ? inv.Player.Count(HideRules.SaltId) : 0;
            int canSalt = HideRules.PiecesFor(item.Id, quantity, salt);
            action = AddButton("Salt", ActionX, ActionWidth, Act((shift, n) => { if (Salting.SaltHides(item, shift ? int.MaxValue : n) > 0) Refresh(); }));
            QuantityStepper.SetEnabled(action, canSalt > 0);
            actionText = () => $"Salt {Mathf.Min(stepper.Amount, Mathf.Max(1, canSalt))}";
            idleInfo = HideRules.RowInfo(item.Id, salt);
        }

        if (idleInfo.Length == 0)
            idleInfo = KnowHowRules.ItemTip(item.Id); // the next step for an item that leads somewhere (Ash, Lye, the Kettle...)

        if (action != null)
        {
            // Cook and Split are queues that run over time: a separate Cancel button stops one, so it never fights the stepper.
            actionLabel = action.GetComponentInChildren<Text>();
            var brownColors = action.colors;
            brownColors.normalColor = new Color(0.36f, 0.25f, 0.13f, 1f);
            brownColors.selectedColor = brownColors.normalColor;
            brownColors.highlightedColor = new Color(0.5f, 0.34f, 0.16f, 1f);
            action.colors = brownColors;
            actionLabel.color = UiKit.LabelColor(action, action.interactable); // cream on the brown
            actionLabel.text = actionText();
        }

        // What the queue is doing, or the item's next step, wrapping under the buttons.
        Text info = PanelText("Info", idleInfo ?? "", PanelTextSize, 0f, InfoTop, PanelHeight - InfoTop, UiKit.InkMuted);

        if (queue != null)
        {
            Button cancel = AddButton("Cancel", CancelX, CancelWidth, () =>
            {
                UiKit.ReleaseFocus();
                CancelQueue(item, queue.split);
            });
            cancel.gameObject.SetActive(false);
            queue.cancel = cancel;
            queue.info = info;
            queue.idleInfo = idleInfo;
            queueRows.Add(queue);
        }

        void Relabel()
        {
            dropLabel.text = $"Drop {stepper.Amount}";
            if (actionLabel != null)
                actionLabel.text = actionText();
        }

        stepper.Changed += () =>
        {
            amounts[item.Id] = stepper.Amount;
            Relabel();
        };
        Relabel();
    }

    // Pointing at a square of the grid and pressing 1-9 or 0 puts that item on the key (tools, food and water only).
    void PollHotkeyAssign()
    {
        if (GameScreens.IsTyping)
            return; // typing a number (the amount box) must not set a key for the item under the pointer

        var keyboard = UnityEngine.InputSystem.Keyboard.current;
        var mouse = UnityEngine.InputSystem.Mouse.current;
        InventoryManager inventory = InventoryManager.Instance;
        if (keyboard == null || mouse == null || inventory == null || gridSquares.Count == 0)
            return;

        int pressed = -1;
        for (int i = 0; i < InventoryManager.HotkeySlots; i++)
        {
            if (keyboard[InventoryManager.HotkeyKeys[i]].wasPressedThisFrame)
                pressed = i;
        }
        if (pressed < 0)
            return;

        Canvas canvas = GetComponentInParent<Canvas>();
        Camera cam = canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay ? canvas.worldCamera : null;
        Vector2 point = mouse.position.ReadValue();
        foreach ((Image square, ItemDefinition item) in gridSquares)
        {
            if (square == null || !RectTransformUtility.RectangleContainsScreenPoint(square.rectTransform, point, cam))
                continue;
            if (!InventoryManager.CanHotkey(item.Id))
            {
                Notify("Only tools, food and water go on a quick key.");
                return;
            }
            inventory.SetHotkey(pressed, item.Id);
            Notify($"{item.DisplayName} is on key {InventoryManager.HotkeyLabel(pressed)}.", warning: false, seconds: 2.5f);
            return;
        }
    }

    // Drops the stepper's amount, or with Shift-click the whole stack.
    void DropItem(ItemDefinition item, int amount, bool all)
    {
        PlayerController player = FindAnyObjectByType<PlayerController>();
        InventoryManager inventory = InventoryManager.Instance;
        if (inventory == null)
            return;

        int count = all ? inventory.Player.Count(item.Id) : amount;
        amounts.Remove(item.Id); // back to 1 once the move has happened (the rebuild the drop causes reads it)
        int dropped = DroppedItems.Drop(player, item.Id, count, out string reason);
        Notify(dropped > 0 ? $"Dropped {dropped} {item.DisplayName} on the ground in front of you." : reason, warning: dropped <= 0, seconds: 2.5f);
        if (dropped <= 0)
            Refresh();
    }

    static void ToggleEquip(ItemDefinition tool)
    {
        InventoryManager inventory = InventoryManager.Instance;
        if (inventory == null)
            return;

        if (inventory.EquippedTool == tool)
            inventory.Unequip();
        else
            inventory.Equip(tool.Id);

        if (AudioManager.Instance != null)
            AudioManager.Instance.Play(SoundCue.UiClick);
    }

    // Queues count more at the fire (int.MaxValue: the whole stack). Cancel is its own button.
    void QueueCooking(ItemDefinition item, int count)
    {
        CampfireCooking cooking = CampfireCooking.Instance;
        if (cooking == null)
            return;
        amounts.Remove(item.Id); // back to 1 once it is queued
        if (cooking.Enqueue(item, count) && AudioManager.Instance != null)
            AudioManager.Instance.Play(SoundCue.UiClick);
        Refresh();
    }

    // The Sleeping Bag: sleep right here (SleepManager), back to the world first.
    void SleepHere()
    {
        SleepManager sleep = SleepManager.Instance;
        if (sleep == null)
            return;
        string reason = sleep.CantSleepReason(null);
        if (reason != null)
        {
            ToolStatus.Flash(reason);
            return;
        }
        GameScreens screens = GetComponentInParent<GameScreens>();
        if (screens != null)
            screens.Close();
        sleep.Sleep(null);
    }

    // Queues count more Logs, or lots of Branches, to split into Firewood (int.MaxValue: all of them). Cancel is its own button.
    void QueueSplit(ItemDefinition item, int count)
    {
        AxeTool axe = AxeTool.Instance;
        if (axe == null)
            return;
        amounts.Remove(item.Id); // back to 1 once it is queued
        if (axe.EnqueueSplit(item, count) && AudioManager.Instance != null)
            AudioManager.Instance.Play(SoundCue.UiClick);
        Refresh();
    }

    // Stops a queued cook, boil or split.
    void CancelQueue(ItemDefinition item, bool split)
    {
        if (split)
        {
            if (AxeTool.Instance != null)
                AxeTool.Instance.CancelSplit(item);
        }
        else if (CampfireCooking.Instance != null)
        {
            CampfireCooking.Instance.Cancel(item);
        }
        if (AudioManager.Instance != null)
            AudioManager.Instance.Play(SoundCue.UiClick);
    }

    // What eating or drinking one restores, e.g. "+30 food · +5 water".
    static string FoodDetail(ItemDefinition item)
    {
        string food = item.HungerRestored > 0f ? $"+{item.HungerRestored:0} food" : null;
        string water = item.HydrationRestored > 0f ? $"+{item.HydrationRestored:0} water" : null;
        return food != null && water != null ? $"{food} · {water}" : food ?? water;
    }

    static string CategoryName(ItemCategory category)
    {
        switch (category)
        {
            case ItemCategory.Resource: return "Resource";
            case ItemCategory.Tool: return "Tool";
            case ItemCategory.Consumable: return "Consumable";
            case ItemCategory.Clothing: return "Clothing";
            default: return "Material";
        }
    }

    static Text Column(RectTransform parent, string text, float xMin, float xMax, TextAnchor anchor, Color color, int size,
                       float padLeft, float padRight = 0f, float yMin = 0f)
    {
        Text label = UiKit.Text(parent, "Column", text, size, color, anchor);
        label.horizontalOverflow = HorizontalWrapMode.Overflow;
        label.rectTransform.anchorMin = new Vector2(xMin, yMin);
        label.rectTransform.anchorMax = new Vector2(xMax, 1f);
        label.rectTransform.offsetMin = new Vector2(padLeft, 0f);
        label.rectTransform.offsetMax = new Vector2(-padRight, 0f);
        return label;
    }

    static void Heading(RectTransform parent, string text, float top)
    {
        Text label = UiKit.Heading(parent, text, text, 26, TextAnchor.MiddleLeft);
        Top(label.rectTransform, top, 36f);
    }

    // Places a full-width element a fixed distance from the parent's top.
    static void Top(RectTransform rt, float top, float height)
    {
        rt.anchorMin = new Vector2(0f, 1f);
        rt.anchorMax = new Vector2(1f, 1f);
        rt.pivot = new Vector2(0.5f, 1f);
        rt.offsetMin = new Vector2(0f, -top - height);
        rt.offsetMax = new Vector2(0f, -top);
    }
}
