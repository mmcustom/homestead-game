using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// Slice L2a (Mike, 2026-11-28: every livestock shelter has its own screen with the important details about the animals it shelters): E at a Goat Shed opens it.
// Its own window like the coop screen (own canvas, 1920x1080 scaler, sort order 150). Across the top: the hay, the water and the pen. On the left: every goat, two
// columns of four, each a button showing doe or buck, age and condition; click one to choose it. On the right: Fill the Hay Rack, Fill the Trough, the three
// orders (a starter herd, a doe, a buck) and Sell for the one chosen. Esc or Close shuts it, as does any way out of the Menu state.
// Text is large because Mike cannot read small text: nothing under 26.
public class GoatScreen : MonoBehaviour
{
    public const int MinimumSize = 26;
    public const int TitleSize = 36, StatusSize = 30, RowSize = 28, ButtonSize = 30, BodySize = 28, CloseSize = 28;
    public const int Columns = 2, RowsPerColumn = 4;

    const float PanelWidth = 1560f, PanelHeight = 1000f;
    const float ListX = 32f, ListY = 210f, ColumnWidth = 460f, ColumnGap = 20f, RowHeight = 120f, RowGap = 14f;
    const float ActionX = 1012f, ActionWidth = 516f, ActionHeight = 60f, ActionGap = 4f; // ten buttons since FR2 (the tenth clears the notice line at 4)

    static GoatScreen instance;

    public static bool IsOpen => instance != null && instance.open;

    public static void Open(PlacedStructure shed)
    {
        if (shed == null || GameManager.Instance == null)
            return;
        if (instance == null)
        {
            var go = new GameObject("Goat Screen");
            DontDestroyOnLoad(go);
            instance = go.AddComponent<GoatScreen>();
            instance.Build();
        }
        instance.Show(shed);
    }

    public static void Close()
    {
        if (instance != null)
            instance.Hide(true);
    }

    bool open, subscribed;
    PlacedStructure shed;
    int chosenGoat = -1;
    int page;   // which eight goats the rows show, when the shed is crowded past eight (L2e)
    string notice;
    bool noticeGood;
    GameObject root;
    Text statusLabel, herdLabel, noticeLabel, emptyLabel;
    readonly Button[] rows = new Button[Columns * RowsPerColumn];
    readonly Text[] rowNames = new Text[Columns * RowsPerColumn];
    readonly Text[] rowDetails = new Text[Columns * RowsPerColumn];
    readonly int[] rowGoatIds = new int[Columns * RowsPerColumn];
    Button hayButton, waterButton, doorButton, rangeButton, herdButton, doeButton, buckButton, sellButton, standButton, gambrelButton, pageButton;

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

        Text title = UiKit.Heading(panel, "Title", GoatRules.ShedName, TitleSize, TextAnchor.MiddleLeft);
        Place(title.rectTransform, 32f, 14f, 600f, 60f);
        Button close = UiKit.Button(panel, "Close", "Close", CloseSize, () => Hide(true));
        Place((RectTransform)close.transform, PanelWidth - 32f - 190f, 16f, 190f, 56f);

        Image rule = UiKit.Image(panel, "Rule", new Color(UiKit.Ink.r, UiKit.Ink.g, UiKit.Ink.b, 0.2f));
        Place(rule.rectTransform, 24f, 84f, PanelWidth - 48f, 2f);

        statusLabel = UiKit.Text(panel, "Status", "", StatusSize, UiKit.Ink, TextAnchor.MiddleLeft);
        Place(statusLabel.rectTransform, 32f, 96f, PanelWidth - 64f, 48f);
        herdLabel = UiKit.Text(panel, "Herd", "", StatusSize, UiKit.Ink, TextAnchor.MiddleLeft);
        Place(herdLabel.rectTransform, 32f, 146f, PanelWidth - 64f, 48f);

        for (int i = 0; i < rows.Length; i++)
        {
            int index = i;
            int column = i / RowsPerColumn, row = i % RowsPerColumn;
            Button button = UiKit.Button(panel, "Goat " + i, "", RowSize, () => ChooseRow(index));
            Place((RectTransform)button.transform, ListX + column * (ColumnWidth + ColumnGap), ListY + row * (RowHeight + RowGap), ColumnWidth, RowHeight);
            rowNames[i] = button.GetComponentInChildren<Text>();
            rowNames[i].fontStyle = FontStyle.Bold;
            rowNames[i].alignment = TextAnchor.MiddleLeft;
            Place(rowNames[i].rectTransform, 16f, 10f, ColumnWidth - 32f, 48f);
            rowDetails[i] = UiKit.Text(button.transform, "Detail", "", RowSize, UiKit.Ink, TextAnchor.MiddleLeft);
            Place(rowDetails[i].rectTransform, 16f, 62f, ColumnWidth - 32f, 46f);
            rows[i] = button;
        }
        pageButton = UiKit.Button(panel, "Page", "", ButtonSize, () => { page++; Refresh(); }); // L2e: more than eight goats
        Place((RectTransform)pageButton.transform, ListX, ListY + RowsPerColumn * (RowHeight + RowGap), ColumnWidth * 2f + ColumnGap, 56f);
        emptyLabel = UiKit.Text(panel, "Empty", "No goats yet. Order a starter herd, or a doe or buck, on the right.", BodySize, UiKit.Ink, TextAnchor.UpperLeft);
        Place(emptyLabel.rectTransform, ListX, ListY, ColumnWidth * 2f + ColumnGap, 120f);

        float y = ListY;
        hayButton = Action(panel, "Fill the Hay Rack", HayClicked, ref y);
        waterButton = Action(panel, "Fill the Trough", WaterClicked, ref y);
        doorButton = Action(panel, "Shut the Door", () => Tell(GoatShed.ToggleDoor(Shed), true), ref y); // L2d
        rangeButton = Action(panel, "Free range: Off", RangeClicked, ref y); // FR2
        herdButton = Action(panel, "", () => OrderClicked(GoatRules.StarterDoes, GoatRules.StarterBucks, GoatRules.StarterHerdCents), ref y);
        doeButton = Action(panel, "", () => OrderClicked(1, 0, GoatRules.DoeCents), ref y);
        buckButton = Action(panel, "", () => OrderClicked(0, 1, GoatRules.BuckCents), ref y);
        sellButton = Action(panel, "", SellClicked, ref y);
        standButton = Action(panel, "", StandClicked, ref y); // L2b
        gambrelButton = Action(panel, "", GambrelClicked, ref y); // L2e

        noticeLabel = UiKit.Text(panel, "Notice", "", BodySize, UiKit.Ink, TextAnchor.UpperLeft);
        Place(noticeLabel.rectTransform, 32f, PanelHeight - 128f, PanelWidth - 64f, 100f);

        root.SetActive(false);
    }

    void RangeClicked()
    {
        if (Shed == null)
            return;
        bool on = !GoatShed.FreeRange(Shed);
        GoatShed.SetFreeRange(Shed, on);
        if (on && !GoatShed.CanFreeRange(Shed))
            Tell("Free range is on, but the pen is deer fence with no gate. Put a Gate in it so the goats can get out.", false);
        else
            Tell(on ? "Free range: the goats go out to browse by day and come home at dusk. Deer fence keeps them out." : "The goats stay in the pen.", true);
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
        shed = target;
        chosenGoat = -1;
        page = 0;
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
        shed = null;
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

    WoodPileState Shed => shed != null ? shed.State : null;

    // --- Buttons ---

    void ChooseRow(int index)
    {
        chosenGoat = rowGoatIds[index];
        notice = null;
        Refresh();
    }

    void HayClicked()
    {
        string said = GoatShed.FillRack(Shed);
        Tell(said ?? "No Hay in your pack or a barn within 50 m, or the rack is full.", said != null);
    }

    void WaterClicked()
    {
        string said = GoatShed.FillTrough(Shed);
        Tell(said ?? "No water carried or in a barrel or well within 50 m, or the trough is full.", said != null);
    }

    void OrderClicked(int does, int bucks, long cents)
    {
        if (LivestockManager.Instance == null)
            return;
        bool ok = LivestockManager.Instance.OrderGoats(Shed, does, bucks, cents, out string message);
        Tell(message, ok);
    }

    void SellClicked()
    {
        if (LivestockManager.Instance == null || Shed == null)
            return;
        GoatState goat = LivestockManager.Instance.GoatsIn(Shed.id).Find(g => g.id == chosenGoat);
        bool ok = LivestockManager.Instance.SellGoat(goat, out string message);
        chosenGoat = -1;
        Tell(message, ok);
    }

    // Send the chosen doe in milk to the Milk Stand (L2b).
    void StandClicked()
    {
        if (LivestockManager.Instance == null || Shed == null)
            return;
        GoatState goat = LivestockManager.Instance.GoatsIn(Shed.id).Find(g => g.id == chosenGoat);
        bool ok = LivestockManager.Instance.TakeToStand(goat, out string message);
        Tell(message, ok);
    }

    // Send the chosen goat to the gambrel at the Processing Station (L2e). She waits there; E at the station leads her back.
    void GambrelClicked()
    {
        if (LivestockManager.Instance == null || Shed == null)
            return;
        GoatState goat = LivestockManager.Instance.GoatsIn(Shed.id).Find(g => g.id == chosenGoat);
        bool ok = LivestockManager.Instance.TakeToGambrel(goat, out string message);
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
        WoodPileState s = Shed;
        if (s == null || LivestockManager.Instance == null)
            return;
        var goats = LivestockManager.Instance.GoatsIn(s.id);
        int does = goats.FindAll(g => !g.buck && GoatRules.IsGrown(g.ageDays)).Count;
        int bucks = goats.FindAll(g => g.buck && GoatRules.IsGrown(g.ageDays)).Count;
        int young = goats.Count - does - bucks;
        float area = GoatShed.PenArea(s);
        statusLabel.text = $"Hay {GoatShed.HayKg(s):0}/{GoatRules.RackCapKg:0} kg   Water {Mathf.FloorToInt(GoatShed.WaterL(s))}/{GoatRules.TroughCapL} L   {GoatRules.PenWords(area, GoatShed.GrassKg(s))}" +
                           (GoatRules.IsPen(area) ? (GoatShed.GoatProof(s) ? ", deer fence" : ", wattle: goats hop it") : "") + $"   {GoatRules.DoorWords(GoatShed.DoorShut(s))}   {GoatRules.FreeRangeWords(GoatShed.FreeRange(s))}";
        int coming = LivestockManager.Instance.GoatsOnTheWay(s.id);
        int season = TimeManager.Instance != null ? (int)TimeManager.Instance.CurrentSeason : 0;
        string grazing = !GoatRules.IsPen(area) ? "" : season == 3 ? "     Winter: no grass grows, they eat Hay" : $"     The pen grazes about {GoatRules.GoatsAPenFeeds(area, season)} goats this season";
        int loose = goats.FindAll(g => g.escaped).Count;
        bool crowded = goats.Count > GoatRules.Capacity;
        herdLabel.text = (crowded ? $"{goats.Count} goats, crowded (the shed is for {GoatRules.Capacity}): " : $"{goats.Count} of {GoatRules.Capacity} goats: ") + $"{does} doe{(does == 1 ? "" : "s")}, {bucks} buck{(bucks == 1 ? "" : "s")}" + (young > 0 ? $", {young} young" : "") + (loose > 0 ? $"     {loose} loose!" : "") +
                         (coming > 0 ? $"     {coming} on the way" : "") + (s.cropDamage >= GoatRules.HungryHours ? "     Hungry or thirsty!" : grazing);
        herdLabel.color = s.cropDamage >= GoatRules.HungryHours || crowded ? UiKit.InkWarning : UiKit.Ink;

        int pages = Mathf.Max(1, (goats.Count + rows.Length - 1) / rows.Length);
        page %= pages;
        int first = page * rows.Length;
        pageButton.gameObject.SetActive(pages > 1);
        if (pages > 1)
            pageButton.GetComponentInChildren<Text>().text = $"Show the next goats  (page {page + 1} of {pages})";

        GoatState chosen = null;
        var numbers = new System.Collections.Generic.Dictionary<string, int>();
        var names = new System.Collections.Generic.Dictionary<int, string>();
        foreach (GoatState g in goats)
        {
            string k = GoatRules.GoatName(g.buck, g.ageDays);
            numbers[k] = numbers.TryGetValue(k, out int n) ? n + 1 : 1;
            names[g.id] = $"{k} {numbers[k]}";
        }
        foreach (GoatState g in goats)
            if (g.id == chosenGoat)
                chosen = g;
        for (int i = 0; i < rows.Length; i++)
        {
            bool shown = first + i < goats.Count;
            rows[i].gameObject.SetActive(shown);
            if (!shown)
                continue;
            GoatState goat = goats[first + i];
            rowGoatIds[i] = goat.id;
            rowNames[i].text = names[goat.id];
            string condition = GoatRules.Condition(goat.health, s.cropDamage);
            string milk = goat.buck ? null : GoatRules.MilkWords(goat.lactating, goat.udderL, goat.pregnantDays);
            string hooves = GoatRules.HoofWords(goat.hoofDays);
            rowDetails[i].text = goat.escaped ? "loose outside the pen!" : goat.ailment != VetRules.None ? VetRules.AilmentWord(goat.ailment) + "! Treat her or call the Vet" : goat.onStand != 0 ? "on the Milk Stand" : goat.atGambrel != 0 ? "tied at the gambrel" : condition != "healthy" ? $"{GoatRules.AgeWords(goat.ageDays)}, {condition}" :
                                 hooves ?? milk ?? $"{GoatRules.AgeWords(goat.ageDays)}, {condition}";
            if (goat.escaped || hooves != null || goat.ailment != VetRules.None)
                condition = "warn";
            rowDetails[i].color = condition == "healthy" ? UiKit.Ink : UiKit.InkWarning;
            rows[i].image.color = goat.id == chosenGoat ? UiKit.SelectedColor : UiKit.ButtonColor;
        }
        emptyLabel.gameObject.SetActive(goats.Count == 0);

        long cash = TradingPost.Instance != null ? TradingPost.Instance.Cents : 0;
        bool room1 = GoatRules.Fits(goats.Count, coming, 1), roomHerd = GoatRules.Fits(goats.Count, coming, GoatRules.StarterDoes + GoatRules.StarterBucks);
        Label(herdButton, $"Order a starter herd  ({Money.Format(GoatRules.StarterHerdCents)})", roomHerd && cash >= GoatRules.StarterHerdCents);
        Label(doeButton, $"Order a doe  ({Money.Format(GoatRules.DoeCents)})", room1 && cash >= GoatRules.DoeCents);
        Label(buckButton, $"Order a buck  ({Money.Format(GoatRules.BuckCents)})", room1 && cash >= GoatRules.BuckCents);
        Label(sellButton, chosen != null ? $"Sell the {GoatRules.GoatName(chosen.buck, chosen.ageDays).ToLowerInvariant()}  ({Money.Format(GoatRules.SellBackCents(chosen.buck))})" : "Sell a goat  (choose one first)", chosen != null);
        Label(doorButton, GoatShed.DoorShut(s) ? "Open the Door" : "Shut the Door  (coyotes)", true);
        Label(rangeButton, GoatShed.FreeRange(s) ? "Free range: On" : "Free range: Off", true);
        bool canMilk = chosen != null && !chosen.buck && chosen.lactating && !chosen.Away && !chosen.escaped;
        bool canTrim = chosen != null && VetRules.GoatNeedsCare(chosen.ailment, chosen.vaxDays, chosen.wormDays, chosen.hoofDays) && !chosen.Away && !chosen.escaped; // L2f: any care
        Label(standButton, canMilk ? "Take her to the Milk Stand" : canTrim ? "To the Milk Stand for care" : "Milk or care  (choose a goat)", canMilk || canTrim);
        bool canButcher = chosen != null && !chosen.Away && !chosen.escaped;
        Label(gambrelButton, canButcher ? $"Butcher the {GoatRules.GoatName(chosen.buck, chosen.ageDays).ToLowerInvariant()}" : "Butcher a goat  (choose one)", canButcher);
        InventoryManager inv = InventoryManager.Instance;
        // From the pack, or a barn, barrel or well within 50 m (LivestockSupply, Mike 2026-12-23).
        hayButton.interactable = inv != null && LivestockSupply.HaveItem(GoatRules.HayId, s.position) > 0 && GoatShed.HayKg(s) + GoatRules.BaleKg <= GoatRules.RackCapKg + 0.01f;
        int water = LivestockSupply.WaterHave(s.position);
        waterButton.interactable = water > 0 && GoatShed.WaterL(s) < GoatRules.TroughCapL - 0.5f;

        noticeLabel.text = notice ?? "Fence a ring around the shed for a pen: the goats graze it from spring to fall. Hay (Trading Post) feeds them in winter.";
        noticeLabel.color = notice == null ? UiKit.InkMuted : noticeGood ? UiKit.InkAccent : UiKit.InkWarning;
    }

    static void Label(Button button, string text, bool on)
    {
        button.GetComponentInChildren<Text>().text = text;
        button.interactable = on;
    }
}
