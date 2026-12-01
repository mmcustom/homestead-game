using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// Slice L3 (Mike, 2026-12-01: every livestock shelter has its own screen): E at a Rabbitry opens it. Built like the goat shed's screen (own canvas, 1920x1080
// scaler, sort order 150). Across the top: the food, water, run and droppings. On the left: every weaned rabbit, two columns of four, each a button showing doe or
// buck, age and condition, and a doe's litter; click one to choose it. On the right: Feed and Water (everything useful from the pack), the door, the three
// orders, and for the chosen rabbit: Breed, Treat, Sell and Butcher. Text is large because Mike cannot read small text: nothing under 26.
public class RabbitScreen : MonoBehaviour
{
    public const int MinimumSize = 26;
    public const int TitleSize = 36, StatusSize = 26, RowSize = 28, ButtonSize = 28, BodySize = 28, CloseSize = 28;
    public const int Columns = 2, RowsPerColumn = 4;

    const float PanelWidth = 1560f, PanelHeight = 1000f;
    const float ListX = 32f, ListY = 210f, ColumnWidth = 460f, ColumnGap = 20f, RowHeight = 120f, RowGap = 14f;
    const float ActionX = 1012f, ActionWidth = 516f, ActionHeight = 58f, ActionGap = 6f; // nine buttons

    static RabbitScreen instance;

    public static bool IsOpen => instance != null && instance.open;

    public static void Open(PlacedStructure shed)
    {
        if (shed == null || GameManager.Instance == null)
            return;
        if (instance == null)
        {
            var go = new GameObject("Rabbit Screen");
            DontDestroyOnLoad(go);
            instance = go.AddComponent<RabbitScreen>();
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
    int chosen = -1;
    int page;
    string notice;
    bool noticeGood;
    GameObject root;
    Text statusLabel, herdLabel, noticeLabel, emptyLabel;
    readonly Button[] rows = new Button[Columns * RowsPerColumn];
    readonly Text[] rowNames = new Text[Columns * RowsPerColumn];
    readonly Text[] rowDetails = new Text[Columns * RowsPerColumn];
    readonly int[] rowIds = new int[Columns * RowsPerColumn];
    Button feedButton, doorButton, trioButton, doeButton, buckButton, breedButton, treatButton, sellButton, butcherButton, pageButton;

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

        Text title = UiKit.Heading(panel, "Title", RabbitRules.ShedName, TitleSize, TextAnchor.MiddleLeft);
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
            Button button = UiKit.Button(panel, "Rabbit " + i, "", RowSize, () => ChooseRow(index));
            Place((RectTransform)button.transform, ListX + column * (ColumnWidth + ColumnGap), ListY + row * (RowHeight + RowGap), ColumnWidth, RowHeight);
            rowNames[i] = button.GetComponentInChildren<Text>();
            rowNames[i].fontStyle = FontStyle.Bold;
            rowNames[i].alignment = TextAnchor.MiddleLeft;
            Place(rowNames[i].rectTransform, 16f, 10f, ColumnWidth - 32f, 48f);
            rowDetails[i] = UiKit.Text(button.transform, "Detail", "", RowSize, UiKit.Ink, TextAnchor.MiddleLeft);
            Place(rowDetails[i].rectTransform, 16f, 62f, ColumnWidth - 32f, 46f);
            rows[i] = button;
        }
        pageButton = UiKit.Button(panel, "Page", "", ButtonSize, () => { page++; Refresh(); }); // more than eight rabbits
        Place((RectTransform)pageButton.transform, ListX, ListY + RowsPerColumn * (RowHeight + RowGap), ColumnWidth * 2f + ColumnGap, 56f);
        emptyLabel = UiKit.Text(panel, "Empty", "No rabbits yet. Order a starter trio, or a doe or buck, on the right.", BodySize, UiKit.Ink, TextAnchor.UpperLeft);
        Place(emptyLabel.rectTransform, ListX, ListY, ColumnWidth * 2f + ColumnGap, 120f);

        float y = ListY;
        feedButton = Action(panel, "Feed and Water", FeedClicked, ref y);
        doorButton = Action(panel, "Shut the Door", () => Tell(Rabbitry.ToggleDoor(Shed), true), ref y);
        trioButton = Action(panel, "", () => OrderClicked(RabbitRules.StarterDoes, RabbitRules.StarterBucks, RabbitRules.StarterTrioCents), ref y);
        doeButton = Action(panel, "", () => OrderClicked(1, 0, RabbitRules.DoeCents), ref y);
        buckButton = Action(panel, "", () => OrderClicked(0, 1, RabbitRules.BuckCents), ref y);
        breedButton = Action(panel, "", BreedClicked, ref y);
        treatButton = Action(panel, "", TreatClicked, ref y);
        sellButton = Action(panel, "", SellClicked, ref y);
        butcherButton = Action(panel, "", ButcherClicked, ref y);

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
        shed = target;
        chosen = -1;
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
    LivestockManager Stock => LivestockManager.Instance;
    RabbitState Chosen => Stock != null && Shed != null ? Stock.RabbitsIn(Shed.id).Find(r => r.id == chosen) : null;

    // --- Buttons ---

    void ChooseRow(int index)
    {
        chosen = rowIds[index];
        notice = null;
        Refresh();
    }

    // Everything useful from the pack: Hay, Pellets, greens, then water, as much as fits.
    void FeedClicked()
    {
        WoodPileState s = Shed;
        var said = new List<string>();
        for (int guard = 0; guard < 8; guard++)
        {
            string one = Rabbitry.FillRack(s) ?? Rabbitry.FillFeeder(s) ?? Rabbitry.AddGreens(s) ?? Rabbitry.FillWater(s);
            if (one == null)
                break;
            said.Add(one);
        }
        Tell(said.Count > 0 ? string.Join(". ", said) + "." : "Carry Hay, Rabbit Pellets, greens (Tall Grass, Lettuce, Kale, Carrots) or water, with room for them here.", said.Count > 0);
    }

    void OrderClicked(int does, int bucks, long cents)
    {
        if (Stock == null)
            return;
        bool ok = Stock.OrderRabbits(Shed, does, bucks, cents, out string message);
        Tell(message, ok);
    }

    void BreedClicked()
    {
        if (Stock == null)
            return;
        bool ok = Stock.BreedRabbit(Chosen, out string message);
        Tell(message, ok);
    }

    void TreatClicked()
    {
        if (Stock == null)
            return;
        bool ok = Stock.TreatRabbit(Chosen, out string message);
        Tell(message, ok);
    }

    void SellClicked()
    {
        if (Stock == null)
            return;
        bool ok = Stock.SellRabbit(Chosen, out string message);
        if (ok)
            chosen = -1;
        Tell(message, ok);
    }

    void ButcherClicked()
    {
        if (Stock == null)
            return;
        bool ok = Stock.TakeRabbitForProcessing(Chosen, out string message);
        if (ok)
            chosen = -1;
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
        if (s == null || Stock == null)
            return;
        List<RabbitState> all = Stock.RabbitsIn(s.id);
        List<RabbitState> weaned = all.FindAll(r => !RabbitRules.IsKit(r.ageDays));
        int kits = all.Count - weaned.Count;
        int does = weaned.FindAll(r => !r.buck && RabbitRules.IsGrown(r.ageDays)).Count;
        int bucks = weaned.FindAll(r => r.buck && RabbitRules.IsGrown(r.ageDays)).Count;
        int young = weaned.Count - does - bucks;
        float area = Rabbitry.RunArea(s);
        float tray = Rabbitry.TrayKg(s);
        statusLabel.text = $"Hay {Rabbitry.HayKg(s):0}/{RabbitRules.RackCapKg:0} kg   Pellets {Rabbitry.PelletsKg(s):0}/{RabbitRules.FeederCapKg:0} kg   Greens {Rabbitry.GreensKg(s):0.0} kg   Water {Mathf.FloorToInt(Rabbitry.WaterL(s))}/{RabbitRules.WaterCapL} L   " +
                           $"Droppings {tray:0}/{RabbitRules.TrayCapKg:0} kg" + (RabbitRules.TrayFull(tray) ? " (full!)" : "");
        statusLabel.color = RabbitRules.TrayFull(tray) ? UiKit.InkWarning : UiKit.Ink;
        int coming = Stock.RabbitsOnTheWay(s.id);
        int season = TimeManager.Instance != null ? (int)TimeManager.Instance.CurrentSeason : 0;
        bool crowded = weaned.Count > RabbitRules.Capacity;
        string grazing = $"   {RabbitRules.RunWords(area, Rabbitry.GrassKg(s))}" + (RabbitRules.IsRun(area) && season == 3 ? " (winter)" : "") + $"   {RabbitRules.DoorWords(Rabbitry.DoorShut(s))}";
        herdLabel.text = (crowded ? RabbitRules.Crowded(weaned.Count) + "  " : $"{weaned.Count} of {RabbitRules.Capacity} cages: ") + $"{does} doe{(does == 1 ? "" : "s")}, {bucks} buck{(bucks == 1 ? "" : "s")}" + (young > 0 ? $", {young} young" : "") +
                         (kits > 0 ? $", {kits} kits" : "") + (coming > 0 ? $"   {coming} coming" : "") + (s.cropDamage >= RabbitRules.HungryHours ? "   Hungry or thirsty!" : grazing);
        herdLabel.color = s.cropDamage >= RabbitRules.HungryHours || crowded ? UiKit.InkWarning : UiKit.Ink;

        int pages = Mathf.Max(1, (weaned.Count + rows.Length - 1) / rows.Length);
        page %= pages;
        int first = page * rows.Length;
        pageButton.gameObject.SetActive(pages > 1);
        if (pages > 1)
            pageButton.GetComponentInChildren<Text>().text = $"Show the next rabbits  (page {page + 1} of {pages})";

        var numbers = new Dictionary<string, int>();
        var names = new Dictionary<int, string>();
        foreach (RabbitState r in weaned)
        {
            string k = RabbitRules.RabbitName(r.buck, r.ageDays);
            numbers[k] = numbers.TryGetValue(k, out int n) ? n + 1 : 1;
            names[r.id] = $"{k} {numbers[k]}";
        }
        RabbitState pick = weaned.Find(r => r.id == chosen);
        if (pick == null)
            chosen = -1;
        for (int i = 0; i < rows.Length; i++)
        {
            bool shown = first + i < weaned.Count;
            rows[i].gameObject.SetActive(shown);
            if (!shown)
                continue;
            RabbitState r = weaned[first + i];
            rowIds[i] = r.id;
            rowNames[i].text = names[r.id];
            string condition = RabbitRules.Condition(r.health, s.cropDamage);
            List<RabbitState> litter = Stock.KitsOf(r);
            string detail = r.ailment != VetRules.None ? VetRules.AilmentWord(r.ailment) + "! Treat it or call the Vet"
                : condition != "healthy" ? $"{RabbitRules.AgeWords(r.ageDays)}, {condition}"
                : litter.Count > 0 ? RabbitRules.NursingWords(litter.Count) + (r.pregnantDays > 0f ? ", " + RabbitRules.DueWords(r.pregnantDays) : "")
                : r.pregnantDays > 0f ? RabbitRules.DueWords(r.pregnantDays)
                : $"{RabbitRules.AgeWords(r.ageDays)}, {condition}";
            rowDetails[i].text = detail;
            rowDetails[i].color = r.ailment != VetRules.None || condition != "healthy" ? UiKit.InkWarning : UiKit.Ink;
            rows[i].image.color = r.id == chosen ? UiKit.SelectedColor : UiKit.ButtonColor;
        }
        emptyLabel.gameObject.SetActive(weaned.Count == 0);

        long cash = TradingPost.Instance != null ? TradingPost.Instance.Cents : 0;
        bool room1 = RabbitRules.Fits(weaned.Count, coming, 1), roomTrio = RabbitRules.Fits(weaned.Count, coming, RabbitRules.StarterDoes + RabbitRules.StarterBucks);
        Label(trioButton, $"Order a starter trio  ({Money.Format(RabbitRules.StarterTrioCents)})", roomTrio && cash >= RabbitRules.StarterTrioCents);
        Label(doeButton, $"Order a doe  ({Money.Format(RabbitRules.DoeCents)})", room1 && cash >= RabbitRules.DoeCents);
        Label(buckButton, $"Order a buck  ({Money.Format(RabbitRules.BuckCents)})", room1 && cash >= RabbitRules.BuckCents);
        Label(doorButton, Rabbitry.DoorShut(s) ? "Open the Door" : "Shut the Door  (foxes, raccoons)", true);
        string what = pick != null ? RabbitRules.RabbitName(pick.buck, pick.ageDays).ToLowerInvariant() : null;
        bool doe = pick != null && !pick.buck && RabbitRules.IsGrown(pick.ageDays);
        Label(breedButton, doe ? (pick.pregnantDays > 0f ? "Breed her  (she's carrying)" : "Breed her  (put her with the buck)") : "Breed a doe  (choose a grown doe)", doe && pick.pregnantDays <= 0f);
        Label(treatButton, pick != null && pick.ailment != VetRules.None ? $"Treat the {what}  ({(pick.ailment == VetRules.Injured ? "Wound Kit" : "Medicine")})" : "Treat  (choose a sick rabbit)", pick != null && pick.ailment != VetRules.None);
        Label(sellButton, pick != null ? $"Sell the {what}  ({Money.Format(RabbitRules.SellCents(pick.buck, pick.ageDays))})" : "Sell a rabbit  (choose one first)", pick != null);
        Label(butcherButton, pick != null ? $"Butcher the {what}" : "Butcher a rabbit  (choose one)", pick != null);
        feedButton.interactable = true;

        noticeLabel.text = notice ?? "Hay, Rabbit Pellets (Trading Post), Tall Grass and garden greens all feed them. Fence a ring at the door for a run. Shut the door at dusk, and with the Shovel muck out the droppings (R).";
        noticeLabel.color = notice == null ? UiKit.InkMuted : noticeGood ? UiKit.InkAccent : UiKit.InkWarning;
    }

    static void Label(Button button, string text, bool on)
    {
        button.GetComponentInChildren<Text>().text = text;
        button.interactable = on;
    }
}
