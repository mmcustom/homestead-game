using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// Slice E2 (Mike, 2026-11-28): the powered upgrades (PoweredRules has the numbers and the words).
//   Thermostat Controller: a PlacedStructure fitted on the back wall inside a greenhouse. It hands its look, prompts, E and R to this class. GardenBeds'
//     game hour calls Hour after the vent openers and before the heat, so the controller has the last word on the vents and its heat setting is the heaters'
//     target that hour. It runs only while its greenhouse is wired to the Power Shed and the system has power; otherwise the gear is the player's again.
//   Sink & Faucet: an outdoor utility sink on open ground, plumbed from a Drilled Well (Mike, 2026-11-28: an indoor kitchen sink waits for the larger
//     cabins and modern homes). The Kitchen's Slop Sink can be plumbed too, and then its E runs the tap.
//   Well Pump: a flag on the Drilled Well (fitted with R), which makes the well wireable and lets pipe be laid from it (R there).
// Saved on the controller's pile: on, the fan fitted and running in cropFlags; the heat setting in litres and the vent setting in hopperWater (PoweredRules.Encode).
// THE SWAP POINTS: Resources/Art/structure_thermostatcontroller (a child named Fan, shown when one is fitted), structure_sinkfaucet, and item_well_pump
// (stood beside a Drilled Well with a pump). The Electric Heater is drawn by GreenhouseHeat (structure_electricheater).
public static class PoweredUpgrades
{
    public const int On = 1, Fan = 2, FanRunning = 4;
    public const int PumpFlag = 1 << 8;   // on a Drilled Well's cropFlags
    public const float MountHeight = 1.5f;

    static InventoryManager Inventory => InventoryManager.Instance;
    static int Carried(string id) => Inventory != null ? Inventory.Player.Count(id) : 0;
    static PowerManager Power => PowerManager.Instance;

    public static bool IsKind(PileKind kind) => kind == PileKind.ThermostatController || kind == PileKind.SinkFaucet;
    public static bool PumpFitted(WoodPileState well) => well != null && well.kind == PileKind.DrilledWell && (well.cropFlags & PumpFlag) != 0;
    static bool Has(WoodPileState s, int flag) => (s.cropFlags & flag) != 0;

    // --- The controller ---

    public static int HeatBelow(WoodPileState c) => PoweredRules.Decode(c.litres, PoweredRules.DefaultHeatBelowC);
    public static int VentAbove(WoodPileState c) => PoweredRules.Decode(c.hopperWater, PoweredRules.DefaultVentAboveC);

    // The greenhouse a controller is fitted in (matched by its spot, as the Vent Opener's host is), or null.
    public static WoodPileState HouseOf(WoodPileState controller)
    {
        WoodManager wood = WoodManager.Instance;
        if (wood == null || controller == null)
            return null;
        foreach (WoodPileState pile in wood.Piles)
            if (WoodManager.IsWalkIn(pile.kind) && WoodManager.HeatSlotOf(pile, PileKind.ThermostatController, out Vector3 world, out _) &&
                Vector2.Distance(new Vector2(world.x, world.z), new Vector2(controller.position.x, controller.position.z)) < 0.4f)
                return pile;
        return null;
    }

    public static bool Powered(WoodPileState target) => Power != null && target != null && Power.HasPower(target);

    // A house's controller that is on and has power, or null.
    public static WoodPileState ActiveController(WoodPileState house)
    {
        WoodManager wood = WoodManager.Instance;
        if (wood == null || house == null || !Powered(house))
            return null;
        foreach (WoodPileState pile in wood.Piles)
            if (pile.kind == PileKind.ThermostatController && Has(pile, On) && HouseOf(pile) == house)
                return pile;
        return null;
    }

    // The heaters' target in this house: the controller's heat setting while it runs, otherwise their own.
    public static float HeatTarget(WoodPileState house, float own)
    {
        WoodPileState c = ActiveController(house);
        return c != null ? HeatBelow(c) : own;
    }

    // Whether a controller's fan is running in this house now (it cools the house a little more).
    public static bool FanRunningIn(WoodPileState house)
    {
        WoodPileState c = ActiveController(house);
        return c != null && Has(c, Fan) && Has(c, FanRunning);
    }

    static int OpenFlag(WoodPileState house) => WoodManager.IsHoopHouse(house.kind) ? WoodManager.HoopSidesUp : WoodManager.GlassVentsOpen;

    public static void Hour(WoodManager wood, float airC)
    {
        foreach (WoodPileState pile in new List<WoodPileState>(wood.Piles))
        {
            if (pile.kind != PileKind.ThermostatController)
                continue;
            bool wasRunning = Has(pile, FanRunning);
            pile.cropFlags &= ~FanRunning;
            WoodPileState house = HouseOf(pile);
            if (house == null || !Has(pile, On) || !Powered(house))
            {
                if (wasRunning)
                    wood.NotifyChanged(pile);
                continue;
            }
            Power.AddLoadWh(PoweredRules.ControllerWatts, house.id);
            bool torn = WoodManager.IsHoopHouse(house.kind) && WoodManager.HoopIsTorn(house);
            bool open = GardenBeds.CoverOpen(house);
            if (!torn)
            {
                bool after = PoweredRules.VentsOpenAfter(open, GardenBeds.InsideIf(house, airC, false), VentAbove(pile));
                if (after != open)
                {
                    if (after)
                        house.cropFlags |= OpenFlag(house);
                    else
                        house.cropFlags &= ~OpenFlag(house);
                    house.jobHours = 0f;
                    wood.NotifyChanged(house);
                    open = after;
                }
            }
            if (Has(pile, Fan) && PoweredRules.FanRuns(GardenBeds.InsideIf(house, airC, open), VentAbove(pile)))
            {
                pile.cropFlags |= FanRunning;
                Power.AddLoadWh(PoweredRules.FanWatts, house.id);
            }
            if (Has(pile, FanRunning) != wasRunning)
                wood.NotifyChanged(pile);
        }
    }

    // --- The well pump and the pipes ---

    // The Drilled Well a fitting or sink is plumbed to, if its pump is fitted and powered; else null.
    public static WoodPileState PumpedSource(WoodPileState target)
    {
        if (Power == null)
            return null;
        WoodPileState well = Power.PipedWell(target);
        return well != null && PumpFitted(well) && Powered(well) ? well : null;
    }

    // Takes litres from a pumped well (up to what it has) and charges the pump's watt-hours. Returns what it gave.
    public static int DrawPumped(WoodPileState well, int litres)
    {
        int given = Mathf.Min(litres, Mathf.Max(0, well.litres));
        if (given <= 0)
            return 0;
        well.litres -= given;
        if (Power != null)
            Power.AddLoadWh(PoweredRules.PumpWh(given), well.id);
        if (WoodManager.Instance != null)
            WoodManager.Instance.NotifyChanged(well);
        return given;
    }

    public static string WellLine(WoodPileState well)
    {
        if (!PumpFitted(well))
            return "";
        return PoweredRules.WellPumpLine(true, Power != null && Power.IsWired(well), Powered(well));
    }

    public static string WellSecondaryPrompt(WoodPileState well)
    {
        if (!PumpFitted(well))
            return PoweredRules.FitPumpPrompt(Carried(PoweredRules.PumpId));
        return PoweredRules.PipePrompt;   // a water run in a trench (2026-12-29)
    }

    public static void WellSecondary(WoodPileState well)
    {
        WoodManager wood = WoodManager.Instance;
        if (wood == null || Inventory == null || Power == null)
            return;
        if (!PumpFitted(well))
        {
            if (Carried(PoweredRules.PumpId) <= 0)
                return;
            Inventory.Player.Remove(PoweredRules.PumpId, 1);
            well.cropFlags |= PumpFlag;
            wood.NotifyChanged(well);
            if (JournalManager.Instance != null)
                JournalManager.Instance.NoteHappening(KnowHowRules.Happening.PoweredPlaced);
            ToolStatus.Flash("Fitted the Well Pump and pressure tank - wire the well from the Power Shed, then lay pipe from here (R)", 5f);
            return;
        }
        // Water pipe in trenches (2026-12-29): R stakes a pipe trench from here to the nearest fitting waiting for water (Q the next).
        if (!TrenchStaking.BeginPipeFrom(well.id))
            ToolStatus.Flash(WaterRules.NoFittings, 3.5f);
    }

    // --- Prompts ---

    public static string Header(WoodPileState s)
    {
        if (s.kind == PileKind.ThermostatController)
        {
            WoodPileState house = HouseOf(s);
            return PoweredRules.ControllerHeader(Has(s, On), house != null && Powered(house), HeatBelow(s), VentAbove(s), Has(s, Fan), Has(s, FanRunning));
        }
        WoodPileState well = Power != null ? Power.PipedWell(s) : null;
        if (well == null && Power != null && Power.IsPiped(s))
            return $"{PoweredRules.SinkName} - {WaterRules.FillToFlow}";
        return PoweredRules.SinkHeader(well != null, PumpedSource(s) != null, well != null ? well.litres : 0);
    }

    public static string Prompt(WoodPileState s) => s.kind == PileKind.ThermostatController ? PoweredRules.ControllerPrompt : PoweredRules.SinkPrompt;

    public static string SecondaryPrompt(WoodPileState s)
    {
        if (WoodManager.HammerEquipped)
            return $"Take the {WoodManager.PileName(s.kind)} out  (it comes back whole)";
        if (s.kind == PileKind.ThermostatController && !Has(s, Fan))
            return PoweredRules.FanPrompt(Carried(PoweredRules.FanId));
        // A sink with water tees a run on to another fitting (water pipe in trenches, 2026-12-29).
        if (s.kind == PileKind.SinkFaucet && Power != null && Power.PipedWell(s) != null)
            return PoweredRules.TeePrompt;
        return "";
    }

    // --- E and R ---

    public static void Interact(WoodPileState s)
    {
        if (s.kind == PileKind.ThermostatController)
        {
            ThermostatPanel.Open(s);
            return;
        }
        Sink(s);
    }

    public static void Secondary(WoodPileState s)
    {
        if (s.kind == PileKind.SinkFaucet && !WoodManager.HammerEquipped && Power != null && Power.PipedWell(s) != null)
        {
            if (!TrenchStaking.BeginPipeFrom(s.id))
                ToolStatus.Flash(WaterRules.NoFittings, 3.5f);
            return;
        }
        if (s.kind != PileKind.ThermostatController || Has(s, Fan) || Carried(PoweredRules.FanId) <= 0 || WoodManager.Instance == null)
            return;
        Inventory.Player.Remove(PoweredRules.FanId, 1);
        s.cropFlags |= Fan;
        WoodManager.Instance.NotifyChanged(s);
        ToolStatus.Flash($"Fitted the Circulation Fan - it runs above {VentAbove(s)} C ({PoweredRules.FanWatts} W)", 3f);
    }

    // Changes a setting from the panel; returns the new values.
    public static void Set(WoodPileState c, int heatDelta, int ventDelta, bool toggle)
    {
        int heat = HeatBelow(c), vent = VentAbove(c);
        if (heatDelta != 0)
            heat = PoweredRules.ClampHeat(heat + heatDelta, vent);
        if (ventDelta != 0)
            vent = PoweredRules.ClampVent(vent + ventDelta, heat);
        c.litres = PoweredRules.Encode(heat);
        c.hopperWater = PoweredRules.Encode(vent);
        if (toggle)
            c.cropFlags ^= On;
        if (WoodManager.Instance != null)
            WoodManager.Instance.NotifyChanged(c);
    }

    // E at the sink: fill the vessel in hand with the well's Excellent water, or drink.
    static void Sink(WoodPileState sink)
    {
        WoodPileState piped = Power != null ? Power.PipedWell(sink) : null;
        if (piped == null)
        {
            ToolStatus.Flash(Power != null && Power.IsPiped(sink) ? WaterRules.FillToFlow : "No pipe yet - R at a Drilled Well with a Well Pump lays out a water run to it", 3.5f);
            return;
        }
        WoodPileState well = PumpedSource(sink);
        if (well == null)
        {
            ToolStatus.Flash(!PumpFitted(piped) ? PoweredRules.NoPump : "No water: the well pump has no power - pump by hand at the well", 3.5f);
            return;
        }
        if (well.litres <= 0)
        {
            ToolStatus.Flash("The well is pumped dry for now - it recovers in an hour or two", 3f);
            return;
        }
        const WaterQuality quality = WaterQuality.Excellent;
        string itemId = WaterQualities.ItemId(quality);
        string equipped = Inventory.EquippedTool != null ? Inventory.EquippedTool.Id : null;
        if (WaterQualities.IsVessel(equipped))
        {
            ItemDefinition water = ItemDatabase.Get(itemId);
            int room = WaterQualities.Capacity(Inventory.Player) - WaterQualities.LitresCarried(Inventory.Player);
            int fill = water != null ? Mathf.Min(Mathf.Min(room, well.litres), Inventory.Player.SpaceFor(water)) : 0;
            if (fill <= 0)
            {
                ToolStatus.Flash("Your water containers are full", 2.5f);
                return;
            }
            fill = Inventory.AddToPlayer(itemId, fill);
            DrawPumped(well, fill);
            ToolStatus.Flash($"Filled {fill} L of excellent water from the tap", 3f);
            return;
        }
        SurvivalManager survival = SurvivalManager.Instance;
        WellsAndOuthouses w = WellsAndOuthouses.Instance;
        if (survival == null || w == null || survival.Hydration >= SurvivalManager.MaxValue)
        {
            ToolStatus.Flash("You are not thirsty - equip the Bucket or a Canteen to fill it", 3f);
            return;
        }
        DrawPumped(well, w.wellLitresPerDrink);
        survival.Drink(w.wellHydrationPerDrink);
        if (AudioManager.Instance != null)
            AudioManager.Instance.Play(SoundCue.Drink);
    }

    // --- The look ---

    public static void Build(Transform parent, WoodPileState state, List<GameObject> pieces, out Vector3 boxCenter, out Vector3 boxSize)
    {
        bool controller = state.kind == PileKind.ThermostatController;
        if (controller)
        {
            boxCenter = new Vector3(0f, MountHeight, 0.08f);
            boxSize = new Vector3(0.5f, 0.5f, 0.2f);
        }
        else
        {
            boxCenter = new Vector3(0f, 0.5f, 0f);
            boxSize = new Vector3(0.8f, 1f, 0.6f);
        }
        GameObject prefab = Resources.Load<GameObject>("Art/structure_" + state.kind.ToString().ToLowerInvariant());
        if (prefab != null)
        {
            GameObject art = Object.Instantiate(prefab, parent, false);
            art.name = prefab.name;
            if (controller)
                art.transform.localPosition = new Vector3(0f, MountHeight, 0f);
            foreach (Collider c in art.GetComponentsInChildren<Collider>())
                Object.DestroyImmediate(c);
            foreach (Transform t in art.GetComponentsInChildren<Transform>(true))
                if (t.name == "Fan")
                    t.gameObject.SetActive(Has(state, Fan));
            pieces?.Add(art);
            return;
        }
        Color grey = new Color(0.75f, 0.76f, 0.78f), dark = new Color(0.1f, 0.11f, 0.12f), green = new Color(0.2f, 0.8f, 0.3f), steel = new Color(0.62f, 0.64f, 0.66f), wood = new Color(0.45f, 0.33f, 0.2f);
        if (controller)
        {
            Tinted(Piece(parent, pieces, PrimitiveType.Cube, new Vector3(0f, MountHeight, 0.04f), new Vector3(0.22f, 0.3f, 0.08f)), grey);
            Tinted(Piece(parent, pieces, PrimitiveType.Cube, new Vector3(0f, MountHeight + 0.06f, 0.085f), new Vector3(0.14f, 0.08f, 0.01f)), green);
            if (Has(state, Fan))
            {
                Tinted(Piece(parent, pieces, PrimitiveType.Cylinder, new Vector3(0f, MountHeight + 0.75f, 0.12f), new Vector3(0.45f, 0.06f, 0.45f), new Vector3(90f, 0f, 0f)), dark);
            }
            return;
        }
        Tinted(Piece(parent, pieces, PrimitiveType.Cube, new Vector3(0f, 0.42f, 0f), new Vector3(0.7f, 0.84f, 0.5f)), wood);
        Tinted(Piece(parent, pieces, PrimitiveType.Cube, new Vector3(0f, 0.86f, 0f), new Vector3(0.6f, 0.06f, 0.42f)), steel);
        Tinted(Piece(parent, pieces, PrimitiveType.Cylinder, new Vector3(0f, 1.0f, -0.16f), new Vector3(0.04f, 0.12f, 0.04f)), steel);
    }

    // The pressure tank stood beside a Drilled Well with its pump fitted.
    public static void BuildPumpTank(Transform parent, WoodPileState well, List<GameObject> pieces)
    {
        if (!PumpFitted(well))
            return;
        GameObject prefab = Resources.Load<GameObject>("Art/item_well_pump");
        if (prefab != null)
        {
            GameObject art = Object.Instantiate(prefab, parent, false);
            art.name = "Pressure Tank";
            art.transform.localPosition = new Vector3(0.9f, 0f, 0.3f);
            foreach (Collider c in art.GetComponentsInChildren<Collider>())
                Object.DestroyImmediate(c);
            pieces?.Add(art);
            return;
        }
        Tinted(Piece(parent, pieces, PrimitiveType.Cylinder, new Vector3(0.9f, 0.4f, 0.3f), new Vector3(0.4f, 0.4f, 0.4f)), new Color(0.2f, 0.35f, 0.6f));
    }

    static GameObject Piece(Transform parent, List<GameObject> pieces, PrimitiveType shape, Vector3 position, Vector3 scale, Vector3 euler = default)
    {
        GameObject piece = GameObject.CreatePrimitive(shape);
        Object.DestroyImmediate(piece.GetComponent<Collider>());
        piece.transform.SetParent(parent, false);
        piece.transform.localPosition = position;
        piece.transform.localRotation = Quaternion.Euler(euler);
        piece.transform.localScale = scale;
        pieces?.Add(piece);
        return piece;
    }

    static GameObject Tinted(GameObject piece, Color color)
    {
        var block = new MaterialPropertyBlock();
        block.SetColor("_BaseColor", color);
        piece.GetComponent<MeshRenderer>().SetPropertyBlock(block);
        return piece;
    }

}

// The Thermostat Controller's panel (E): heat-below and vent-above with - and + buttons, and on/off. The mouse is free while it is open; E, Esc or walking
// away closes it.
public class ThermostatPanel : MonoBehaviour
{
    static ThermostatPanel instance;
    static int escapeFrame = -1;
    public static bool IsOpen => instance != null;
    public static bool TookEscape => IsOpen || escapeFrame == Time.frameCount;

    WoodPileState controller;
    Text title, heatText, ventText, status, onLabel;
    Font font;
    int openedFrame;

    public static void Open(WoodPileState controller)
    {
        if (instance != null)
        {
            instance.Close();
            return;
        }
        var go = new GameObject("Thermostat Panel");
        instance = go.AddComponent<ThermostatPanel>();
        instance.controller = controller;
        instance.openedFrame = Time.frameCount;
        instance.Build();
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    void Close()
    {
        if (instance == this)
            instance = null;
        Destroy(gameObject);
        if (GameManager.Instance != null && GameManager.Instance.State == GameState.Playing && !PhoneView.IsOpen)
        {
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }
    }

    void Build()
    {
        font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        var canvas = gameObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 36;
        var scaler = gameObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        gameObject.AddComponent<GraphicRaycaster>();
        if (UnityEngine.EventSystems.EventSystem.current == null)
        {
            var es = new GameObject("EventSystem", typeof(UnityEngine.EventSystems.EventSystem), typeof(UnityEngine.InputSystem.UI.InputSystemUIInputModule));
            es.transform.SetParent(transform, false);
        }
        RectTransform panel = Box(transform, new Vector2(0.5f, 0.5f), new Vector2(760f, 540f), Vector2.zero, new Color(0.05f, 0.07f, 0.09f, 0.94f));
        title = Label(panel, new Vector2(0f, 220f), new Vector2(700f, 60f), 38, FontStyle.Bold);
        title.text = PoweredRules.ControllerName;
        heatText = Label(panel, new Vector2(0f, 110f), new Vector2(420f, 70f), 34, FontStyle.Normal);
        Button(panel, new Vector2(-280f, 110f), "-", () => Change(-1, 0, false));
        Button(panel, new Vector2(280f, 110f), "+", () => Change(1, 0, false));
        ventText = Label(panel, new Vector2(0f, 0f), new Vector2(420f, 70f), 34, FontStyle.Normal);
        Button(panel, new Vector2(-280f, 0f), "-", () => Change(0, -1, false));
        Button(panel, new Vector2(280f, 0f), "+", () => Change(0, 1, false));
        onLabel = Button(panel, new Vector2(0f, -110f), "", () => Change(0, 0, true), 300f);
        status = Label(panel, new Vector2(0f, -200f), new Vector2(700f, 80f), 24, FontStyle.Normal);
        Refresh();
    }

    void Change(int heat, int vent, bool toggle)
    {
        if (controller == null)
            return;
        PoweredUpgrades.Set(controller, heat, vent, toggle);
        if (AudioManager.Instance != null)
            AudioManager.Instance.Play(SoundCue.UiClick);
        Refresh();
    }

    void Refresh()
    {
        if (controller == null)
            return;
        heatText.text = $"Heat below  {PoweredUpgrades.HeatBelow(controller)} C";
        ventText.text = $"Vent above  {PoweredUpgrades.VentAbove(controller)} C";
        bool on = (controller.cropFlags & PoweredUpgrades.On) != 0;
        onLabel.text = on ? "On  (click to turn off)" : "Off  (click to turn on)";
        WoodPileState house = PoweredUpgrades.HouseOf(controller);
        bool powered = house != null && PoweredUpgrades.Powered(house);
        string inside = house != null ? $"Inside now {GardenBeds.FrameInsideShown(house):0} C.  " : "";
        status.text = inside + (!powered ? "No power - wire this greenhouse from the Power Shed." : on ? "Running the vents and the heater." : "Off - the vents and heater are yours to work.") + "\nE or Esc closes this.";
    }

    void Update()
    {
        Vector3? at = WoodManager.PlayerSpot;
        bool far = controller == null || at == null || Vector3.Distance(at.Value, controller.position) > 6f;
        var keyboard = UnityEngine.InputSystem.Keyboard.current;
        bool esc = keyboard != null && keyboard.escapeKey.wasPressedThisFrame;
        bool e = keyboard != null && keyboard.eKey.wasPressedThisFrame && Time.frameCount != openedFrame;
        if (esc)
            escapeFrame = Time.frameCount;
        if (far || esc || e || GameManager.Instance == null || GameManager.Instance.State != GameState.Playing)
        {
            Close();
            return;
        }
        if (Time.frameCount % 30 == 0)
            Refresh();
    }

    // --- uGUI helpers ---

    RectTransform Box(Transform parent, Vector2 anchor, Vector2 size, Vector2 pos, Color colour)
    {
        var go = new GameObject("Box", typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);
        var rt = (RectTransform)go.transform;
        rt.anchorMin = rt.anchorMax = anchor;
        rt.sizeDelta = size;
        rt.anchoredPosition = pos;
        go.GetComponent<Image>().color = colour;
        return rt;
    }

    Text Label(RectTransform parent, Vector2 pos, Vector2 size, int fontSize, FontStyle style)
    {
        var go = new GameObject("Label", typeof(RectTransform), typeof(Text));
        go.transform.SetParent(parent, false);
        var rt = (RectTransform)go.transform;
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = size;
        rt.anchoredPosition = pos;
        Text t = go.GetComponent<Text>();
        t.font = font;
        t.fontSize = fontSize;
        t.fontStyle = style;
        t.color = Color.white;
        t.alignment = TextAnchor.MiddleCenter;
        t.horizontalOverflow = HorizontalWrapMode.Wrap;
        t.verticalOverflow = VerticalWrapMode.Overflow;
        return t;
    }

    Text Button(RectTransform parent, Vector2 pos, string text, UnityEngine.Events.UnityAction onClick, float width = 90f)
    {
        RectTransform box = Box(parent, new Vector2(0.5f, 0.5f), new Vector2(width, 80f), pos, new Color(0.22f, 0.36f, 0.5f, 1f));
        var button = box.gameObject.AddComponent<Button>();
        button.onClick.AddListener(onClick);
        Text label = Label(box, Vector2.zero, new Vector2(width, 80f), width > 100f ? 28 : 48, FontStyle.Bold);
        label.text = text;
        return label;
    }
}
