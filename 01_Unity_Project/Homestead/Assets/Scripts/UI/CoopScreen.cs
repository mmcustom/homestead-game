using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// Slice L1a (Mike, 2026-11-28: "the coop screen and any livestock shelter should have its own screen with important details about the animals it shelters"): E at a
// Chicken Coop opens it. Its own window like the Workshop screen (own canvas, 1920x1080 scaler, sort order 150). Across the top: the coop's feed, water and eggs. On the
// left: every bird, two columns of six, each a button showing hen or rooster, age and condition; click one to choose it. On the right: Collect Eggs, Fill Feeder,
// Fill Waterer, the three orders (a starter flock, a hen, a rooster) and Sell Bird for the one chosen. Esc or Close shuts it, as does any way out of the Menu state.
// Text is large because Mike cannot read small text: nothing under 26.
public class CoopScreen : MonoBehaviour
{
    public const int MinimumSize = 26;
    public const int TitleSize = 36, StatusSize = 30, RowSize = 28, ButtonSize = 30, BodySize = 28, CloseSize = 28;
    public const int Columns = 2, RowsPerColumn = 6;

    const float PanelWidth = 1560f, PanelHeight = 1000f;
    const float ListX = 32f, ListY = 210f, ColumnWidth = 460f, ColumnGap = 20f, RowHeight = 96f, RowGap = 10f;
    const float ActionX = 1012f, ActionWidth = 516f, ActionHeight = 56f, ActionGap = 3f; // eleven buttons since FR1 (free range)

    static CoopScreen instance;

    public static bool IsOpen => instance != null && instance.open;

    public static void Open(PlacedStructure coop)
    {
        if (coop == null || GameManager.Instance == null)
            return;
        if (instance == null)
        {
            var go = new GameObject("Coop Screen");
            DontDestroyOnLoad(go);
            instance = go.AddComponent<CoopScreen>();
            instance.Build();
        }
        instance.Show(coop);
    }

    public static void Close()
    {
        if (instance != null)
            instance.Hide(true);
    }

    bool open, subscribed;
    PlacedStructure coop;
    int chosenBird = -1;
    string notice;
    bool noticeGood;
    GameObject root;
    Text statusLabel, flockLabel, noticeLabel, emptyLabel;
    readonly Button[] rows = new Button[Columns * RowsPerColumn];
    readonly Text[] rowNames = new Text[Columns * RowsPerColumn];
    readonly Text[] rowDetails = new Text[Columns * RowsPerColumn];
    readonly int[] rowBirdIds = new int[Columns * RowsPerColumn];
    Button collectButton, feedButton, waterButton, doorButton, rangeButton, flockButton, henButton, roosterButton, sellButton, processButton, treatButton;

    // --- Layout ---

    void Build()
    {
        root = new GameObject("Root", typeof(RectTransform));
        root.transform.SetParent(transform, false);
        var canvas = root.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.overrideSorting = true;
        canvas.sortingOrder = 150;
        var scaler = root.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;
        root.AddComponent<GraphicRaycaster>();

        var rootRect = (RectTransform)root.transform;
        Image dim = UiKit.Image(rootRect, "Dim", new Color(0f, 0f, 0f, 0.6f));
        dim.rectTransform.Fill();
        dim.raycastTarget = true;

        Color solid = UiKit.PanelColor;
        solid.a = 1f;
        Image panelImage = UiKit.Image(rootRect, "Panel", solid);
        panelImage.raycastTarget = true;
        RectTransform panel = panelImage.rectTransform;
        panel.anchorMin = panel.anchorMax = new Vector2(0.5f, 0.5f);
        panel.sizeDelta = new Vector2(PanelWidth, PanelHeight);

        Text title = UiKit.Heading(panel, "Title", ChickenRules.CoopName, TitleSize, TextAnchor.MiddleLeft);
        Place(title.rectTransform, 32f, 14f, 600f, 60f);
        Button close = UiKit.Button(panel, "Close", "Close", CloseSize, () => Hide(true));
        Place((RectTransform)close.transform, PanelWidth - 32f - 190f, 16f, 190f, 56f);

        Image rule = UiKit.Image(panel, "Rule", new Color(UiKit.Ink.r, UiKit.Ink.g, UiKit.Ink.b, 0.2f));
        Place(rule.rectTransform, 24f, 84f, PanelWidth - 48f, 2f);

        statusLabel = UiKit.Text(panel, "Status", "", StatusSize, UiKit.Ink, TextAnchor.MiddleLeft);
        Place(statusLabel.rectTransform, 32f, 96f, PanelWidth - 64f, 48f);
        flockLabel = UiKit.Text(panel, "Flock", "", StatusSize, UiKit.Ink, TextAnchor.MiddleLeft);
        Place(flockLabel.rectTransform, 32f, 146f, PanelWidth - 64f, 48f);

        for (int i = 0; i < rows.Length; i++)
        {
            int index = i;
            int column = i / RowsPerColumn, row = i % RowsPerColumn;
            Button button = UiKit.Button(panel, "Bird " + i, "", RowSize, () => ChooseRow(index));
            Place((RectTransform)button.transform, ListX + column * (ColumnWidth + ColumnGap), ListY + row * (RowHeight + RowGap), ColumnWidth, RowHeight);
            rowNames[i] = button.GetComponentInChildren<Text>();
            rowNames[i].fontStyle = FontStyle.Bold;
            rowNames[i].alignment = TextAnchor.MiddleLeft;
            Place(rowNames[i].rectTransform, 16f, 4f, ColumnWidth - 32f, 44f);
            rowDetails[i] = UiKit.Text(button.transform, "Detail", "", RowSize, UiKit.Ink, TextAnchor.MiddleLeft);
            Place(rowDetails[i].rectTransform, 16f, 48f, ColumnWidth - 32f, 42f);
            rows[i] = button;
        }
        emptyLabel = UiKit.Text(panel, "Empty", "No birds yet. Order a starter flock, or a hen or rooster, on the right.", BodySize, UiKit.Ink, TextAnchor.UpperLeft);
        Place(emptyLabel.rectTransform, ListX, ListY, ColumnWidth * 2f + ColumnGap, 120f);

        float y = ListY;
        collectButton = Action(panel, "Collect Eggs", CollectClicked, ref y);
        feedButton = Action(panel, "Fill the Feeder", FeedClicked, ref y);
        waterButton = Action(panel, "Fill the Waterer", WaterClicked, ref y);
        doorButton = Action(panel, "Shut the Door", DoorClicked, ref y);
        rangeButton = Action(panel, "Free range: Off", RangeClicked, ref y); // FR1
        flockButton = Action(panel, "", () => OrderClicked(ChickenRules.StarterHens, ChickenRules.StarterRoosters, ChickenRules.StarterFlockCents), ref y);
        henButton = Action(panel, "", () => OrderClicked(1, 0, ChickenRules.HenCents), ref y);
        roosterButton = Action(panel, "", () => OrderClicked(0, 1, ChickenRules.RoosterCents), ref y);
        sellButton = Action(panel, "", SellClicked, ref y);
        processButton = Action(panel, "", ProcessClicked, ref y);
        treatButton = Action(panel, "", TreatClicked, ref y); // L2f

        noticeLabel = UiKit.Text(panel, "Notice", "", BodySize, UiKit.Ink, TextAnchor.UpperLeft);
        Place(noticeLabel.rectTransform, 32f, PanelHeight - 128f, PanelWidth - 64f, 100f);

        root.SetActive(false);
    }

    Button Action(RectTransform panel, string label, UnityEngine.Events.UnityAction act, ref float y)
    {
        Button b = UiKit.Button(panel, label, label, ButtonSize, act);
        Place((RectTransform)b.transform, ActionX, y, ActionWidth, ActionHeight);
        b.GetComponentInChildren<Text>().fontStyle = FontStyle.Bold;
        y += ActionHeight + ActionGap;
        return b;
    }

    static void Place(RectTransform rt, float x, float y, float width, float height)
    {
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0f, 1f);
        rt.sizeDelta = new Vector2(width, height);
        rt.anchoredPosition = new Vector2(x, -y);
    }

    // --- Showing ---

    void Show(PlacedStructure target)
    {
        if (open || GameManager.Instance == null || !GameManager.Instance.OpenMenu())
            return;
        open = true;
        coop = target;
        chosenBird = -1;
        notice = null;
        root.SetActive(true);
        Subscribe();
        Refresh();
        if (AudioManager.Instance != null)
            AudioManager.Instance.Play(SoundCue.UiClick);
    }

    void Hide(bool closeMenu)
    {
        if (!open)
            return;
        open = false;
        coop = null;
        root.SetActive(false);
        Unsubscribe();
        UiKit.ReleaseFocus();
        if (closeMenu && GameManager.Instance != null && GameManager.Instance.State == GameState.Menu)
            GameManager.Instance.CloseMenu();
        if (AudioManager.Instance != null)
            AudioManager.Instance.Play(SoundCue.UiBack);
    }

    void Subscribe()
    {
        if (subscribed || GameManager.Instance == null)
            return;
        subscribed = true;
        GameManager.Instance.StateChanged += OnStateChanged;
    }

    void Unsubscribe()
    {
        if (!subscribed)
            return;
        subscribed = false;
        if (GameManager.Instance != null)
            GameManager.Instance.StateChanged -= OnStateChanged;
    }

    void OnStateChanged(GameState state)
    {
        if (state != GameState.Menu)
            Hide(false);
    }

    void OnDestroy()
    {
        Unsubscribe();
        if (instance == this)
            instance = null;
    }

    void Update()
    {
        if (open && EventSystem.current != null && EventSystem.current.currentSelectedGameObject != null)
            EventSystem.current.SetSelectedGameObject(null);
    }

    WoodPileState Coop => coop != null ? coop.State : null;

    // --- Buttons ---

    void ChooseRow(int index)
    {
        chosenBird = rowBirdIds[index];
        notice = null;
        Refresh();
    }

    void CollectClicked()
    {
        int eggs = ChickenCoop.CollectEggs(Coop);
        Tell(eggs > 0 ? $"Collected {eggs} egg{(eggs == 1 ? "" : "s")}." : "No eggs in the nest - or no room in the pack.", eggs > 0);
    }

    void FeedClicked()
    {
        string said = ChickenCoop.FillFeeder(Coop);
        Tell(said ?? "No Chicken Feed in your pack or a barn within 50 m, or the feeder is full.", said != null);
    }

    void WaterClicked()
    {
        string said = ChickenCoop.FillWaterer(Coop);
        Tell(said ?? "No water carried or in a barrel or well within 50 m, or the waterer is full.", said != null);
    }

    void DoorClicked() => Tell(ChickenCoop.ToggleDoor(Coop), true); // the pop door (L1c)

    // Free range (FR1): let the birds out into the yard, or keep them in the run. It stays as set until changed.
    void RangeClicked()
    {
        if (Coop == null)
            return;
        bool on = !ChickenCoop.FreeRange(Coop);
        ChickenCoop.SetFreeRange(Coop, on);
        Tell(on ? "Free range: the birds go out into the yard by day and come home at dusk." : "The birds stay in the run.", true);
    }

    void OrderClicked(int hens, int roosters, long cents)
    {
        if (LivestockManager.Instance == null)
            return;
        bool ok = LivestockManager.Instance.Order(Coop, hens, roosters, cents, out string message);
        Tell(message, ok);
    }

    void SellClicked()
    {
        if (LivestockManager.Instance == null || Coop == null)
            return;
        BirdState bird = LivestockManager.Instance.BirdsIn(Coop.id).Find(b => b.id == chosenBird);
        string message;
        bool ok = bird != null && bird.clutch > 0
            ? LivestockManager.Instance.BreakBrood(bird, out message)   // a sitting hen: take her eggs back (L1b)
            : LivestockManager.Instance.SellBird(bird, out message);
        chosenBird = -1;
        Tell(message, ok);
    }

    // Take the chosen bird to the Processing Station (L1d).
    void ProcessClicked()
    {
        if (LivestockManager.Instance == null || Coop == null)
            return;
        BirdState bird = LivestockManager.Instance.BirdsIn(Coop.id).Find(b => b.id == chosenBird);
        bool ok = LivestockManager.Instance.TakeForProcessing(bird, out string message);
        chosenBird = -1;
        Tell(message, ok);
    }

    // Treat the chosen sick or hurt bird with a Wound Kit or Livestock Medicine from the pack (L2f).
    void TreatClicked()
    {
        if (LivestockManager.Instance == null || Coop == null)
            return;
        BirdState bird = LivestockManager.Instance.BirdsIn(Coop.id).Find(b => b.id == chosenBird);
        bool ok = LivestockManager.Instance.TreatBird(bird, out string message);
        Tell(message, ok);
    }

    void Tell(string message, bool good)
    {
        notice = message;
        noticeGood = good;
        if (AudioManager.Instance != null)
            AudioManager.Instance.Play(SoundCue.UiClick);
        Refresh();
    }

    // --- Content ---

    void Refresh()
    {
        WoodPileState s = Coop;
        if (s == null || LivestockManager.Instance == null)
            return;
        var birds = LivestockManager.Instance.BirdsIn(s.id);
        int hens = birds.FindAll(b => !b.rooster && ChickenRules.IsGrown(b.ageDays)).Count;
        int roosters = birds.FindAll(b => b.rooster && ChickenRules.IsGrown(b.ageDays)).Count;
        int young = birds.Count - hens - roosters;
        statusLabel.text = $"Feed {ChickenCoop.FeedKg(s):0.0} of {ChickenRules.FeederCapKg:0} kg     Water {Mathf.FloorToInt(ChickenCoop.WaterL(s))} of {ChickenRules.WatererCapL} L     Eggs: {ChickenCoop.Eggs(s)}     " +
                           ChickenRules.DoorWords(ChickenCoop.DoorShut(s), ChickenCoop.HasAutoDoor(s)) + (ChickenCoop.HasNetting(s) ? ", netted run" : "") + "     " + ChickenRules.FreeRangeWords(ChickenCoop.FreeRange(s));
        int coming = LivestockManager.Instance.OnTheWay(s.id);
        int reserved = LivestockManager.Instance.Reserved(s.id);
        flockLabel.text = $"{birds.Count} of {ChickenRules.Capacity} birds: {hens} hens, {roosters} rooster{(roosters == 1 ? "" : "s")}" + (young > 0 ? $", {young} young" : "") +
                          (reserved > 0 ? $"     room kept for {reserved} chicks" : "") +
                          (coming > 0 ? $"     {coming} on the way" : "") + (s.cropDamage >= ChickenRules.StopLayingHours ? "     Hungry or thirsty: not laying" : "");
        flockLabel.color = s.cropDamage >= ChickenRules.StopLayingHours ? UiKit.InkWarning : UiKit.Ink;

        BirdState chosen = null;
        var numbers = new System.Collections.Generic.Dictionary<string, int>();
        for (int i = 0; i < rows.Length; i++)
        {
            bool shown = i < birds.Count;
            rows[i].gameObject.SetActive(shown);
            if (!shown)
                continue;
            BirdState bird = birds[i];
            rowBirdIds[i] = bird.id;
            string kind = ChickenRules.BirdName(bird.rooster, bird.ageDays);
            numbers[kind] = numbers.TryGetValue(kind, out int n) ? n + 1 : 1;
            rowNames[i].text = $"{kind} {numbers[kind]}";
            string condition = ChickenRules.Condition(bird.health, s.cropDamage);
            rowDetails[i].text = bird.ailment != VetRules.None ? VetRules.AilmentWord(bird.ailment) + "! Treat it or call the Vet" : bird.clutch > 0 ? ChickenRules.Sitting(bird.clutch, bird.sitDays) : $"{ChickenRules.AgeWords(bird.ageDays)}, {condition}";
            rowDetails[i].color = condition == "healthy" && bird.ailment == VetRules.None ? UiKit.Ink : UiKit.InkWarning;
            rows[i].image.color = bird.id == chosenBird ? UiKit.SelectedColor : UiKit.ButtonColor;
            if (bird.id == chosenBird)
                chosen = bird;
        }
        emptyLabel.gameObject.SetActive(birds.Count == 0);

        long cash = TradingPost.Instance != null ? TradingPost.Instance.Cents : 0;
        bool room1 = ChickenRules.Fits(birds.Count, coming + reserved, 1), roomFlock = ChickenRules.Fits(birds.Count, coming + reserved, ChickenRules.StarterHens + ChickenRules.StarterRoosters);
        Label(flockButton, $"Order a starter flock  ({Money.Format(ChickenRules.StarterFlockCents)})", roomFlock && cash >= ChickenRules.StarterFlockCents);
        Label(henButton, $"Order a hen  ({Money.Format(ChickenRules.HenCents)})", room1 && cash >= ChickenRules.HenCents);
        Label(roosterButton, $"Order a rooster  ({Money.Format(ChickenRules.RoosterCents)})", room1 && cash >= ChickenRules.RoosterCents);
        if (chosen != null && chosen.clutch > 0)
            Label(sellButton, $"Take her {chosen.clutch} eggs back", true);
        else
            Label(sellButton, chosen != null ? $"Sell the {ChickenRules.BirdName(chosen.rooster, chosen.ageDays).ToLowerInvariant()}  ({Money.Format(ChickenRules.SellBackCents(chosen.rooster))})" : "Sell a bird  (choose one first)", chosen != null);
        collectButton.interactable = ChickenCoop.Eggs(s) > 0;
        Label(processButton, chosen != null ? $"Process the {ChickenRules.BirdName(chosen.rooster, chosen.ageDays).ToLowerInvariant()}" : "Process a bird  (choose one)", chosen != null);
        string kit = chosen != null ? VetRules.BirdKit(chosen.ailment) : null;
        Label(treatButton, kit == VetRules.WoundKitId ? "Treat the wound  (a Wound Kit)" : kit == VetRules.MedicineId ? "Give medicine  (Livestock Medicine)" : "Treat a sick or hurt bird", kit != null);
        InventoryManager inv = InventoryManager.Instance;
        // From the pack, or a barn, barrel or well within 50 m (LivestockSupply, Mike 2026-12-23).
        feedButton.interactable = inv != null && LivestockSupply.HaveItem(ChickenRules.FeedId, s.position) > 0 && ChickenCoop.FeedKg(s) + ChickenRules.FeedBagKg <= ChickenRules.FeederCapKg + 0.01f;
        int water = LivestockSupply.WaterHave(s.position);
        waterButton.interactable = water > 0 && ChickenCoop.WaterL(s) < ChickenRules.WatererCapL - 0.5f;
        Label(doorButton, ChickenCoop.DoorShut(s) ? "Open the Door" : "Shut the Door", true);
        Label(rangeButton, ChickenCoop.FreeRange(s) ? "Free range: On" : "Free range: Off", true);

        noticeLabel.text = notice ?? "Chicken Feed and water from your pack, or a barn, barrel or well within 50 m, fill the feeder and waterer. Hens lay most in spring and summer.";
        noticeLabel.color = notice == null ? UiKit.InkMuted : noticeGood ? UiKit.InkAccent : UiKit.InkWarning;
    }

    static void Label(Button button, string text, bool on)
    {
        button.GetComponentInChildren<Text>().text = text;
        button.interactable = on;
    }
}
