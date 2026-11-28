using UnityEngine;

// The world object for one campfire (FireManager owns its state). A ring of stones with Firewood laid in it; once lit,
// flames, embers, a flickering light and a crackle, all scaled down as the fuel runs low. Burnt out, the logs go and
// only ash is left in the ring until more Firewood is added. The main interaction does whatever the fire needs next —
// light it, or add Firewood — and otherwise reports its state; the second one (R) puts a burning fire out, keeping
// its fuel for relighting, or adds Firewood to one that's out. Going out, the flames stop and the light and crackle
// fade over a moment rather than snapping off.
public class Campfire : MonoBehaviour, IInteractable, ISecondaryInteractable
{
    [SerializeField] GameObject logs;
    [SerializeField] GameObject ash;
    [SerializeField] ParticleSystem flames;
    [SerializeField] ParticleSystem embers;
    [SerializeField] Light fireLight;
    [SerializeField] AudioSource crackle;

    [Tooltip("Light intensity at full strength; it flickers around this and dims as fuel runs low.")]
    [SerializeField, Min(0f)] float lightIntensity = 150f; // candela
    [Tooltip("Below this many hours of fuel the fire visibly dies down.")]
    [SerializeField, Min(0.1f)] float lowFuelHours = 1f;
    [Tooltip("Crackle volume at full strength (Audio_System.md's ambient_campfire_crackle); quieter as the fire dies down.")]
    [SerializeField, Range(0f, 1f)] float crackleVolume = 0.5f;
    [Tooltip("Seconds the light and crackle take to fade when the fire goes out.")]
    [SerializeField, Min(0f)] float fadeOutSeconds = 1.5f;

    CampfireState state;
    float flameRate, emberRate;
    float flickerSeed;
    bool shownLit;
    float fadeStart = -1f, fadeFromIntensity, fadeFromVolume;
    Tripod tripodView;

    public CampfireState State => state;

    // Wave 3 art (Mike 2026-11-16): Resources/Art/effect_campfire, when it exists, replaces the drawn stone ring, ash and logs. Its children Logs and Ash take over
    // the logs and ash this script switches (burning down and going out work as before); the flames, embers, light and sound are untouched. The root's collider
    // stays the prefab's own. Without the art nothing changes.
    public const string ArtPath = "Art/effect_campfire";

    void UseArt()
    {
        GameObject prefab = Resources.Load<GameObject>(ArtPath);
        if (prefab == null)
            return;
        GameObject art = Instantiate(prefab, transform, false);
        art.name = "Art";
        foreach (Collider c in art.GetComponentsInChildren<Collider>(true))
            Destroy(c);
        Transform stones = transform.Find("Stones");
        if (stones != null)
            stones.gameObject.SetActive(false);
        Transform artLogs = art.transform.Find("Logs"), artAsh = art.transform.Find("Ash");
        if (artLogs != null)
        {
            if (logs != null)
                logs.SetActive(false);
            logs = artLogs.gameObject;
        }
        if (artAsh != null)
        {
            if (ash != null)
                ash.SetActive(false);
            ash = artAsh.gameObject;
        }
    }

    void Awake()
    {
        UseArt();
        flameRate = flames != null ? flames.emission.rateOverTime.constant : 0f;
        emberRate = embers != null ? embers.emission.rateOverTime.constant : 0f;
        flickerSeed = Random.value * 100f;
        if (crackle != null)
        {
            if (crackle.clip == null)
                crackle.clip = FireSound.Crackle;
            // Follows the Ambient volume setting, like the world's other ambience.
            if (AudioManager.Instance != null)
                crackle.outputAudioMixerGroup = AudioManager.Instance.GetGroup(AudioChannel.Ambient);
        }
    }

    public void Bind(CampfireState fireState)
    {
        state = fireState;
        Refresh();
    }

    // Shows the current state; FireManager calls this whenever the fire is lit, fed or goes out.
    public void Refresh()
    {
        if (state == null)
            return;

        SyncTripod();
        SyncPieces();

        bool lit = state.lit;
        bool open = !HearthRules.Has(state.upgrades, HearthRules.Piece.Stove); // a stove keeps its fire inside (slice H1)
        if (logs != null)
            logs.SetActive(state.fuelHours > 0f && open);
        if (ash != null)
            ash.SetActive((state.fuelHours <= 0f || lit) && open);

        SetPlaying(flames, lit && open);
        SetPlaying(embers, lit && open);

        if (lit)
        {
            fadeStart = -1f;
            if (fireLight != null)
                fireLight.enabled = true;
            if (crackle != null && !crackle.isPlaying)
                crackle.Play();
        }
        else if (shownLit)
        {
            // Just went out: let the light and sound die away (Update finishes the fade).
            fadeStart = Time.time;
            fadeFromIntensity = fireLight != null ? fireLight.intensity : 0f;
            fadeFromVolume = crackle != null ? crackle.volume : 0f;
        }
        else
        {
            // Spawned already out (e.g. loaded from a save).
            if (fireLight != null)
                fireLight.enabled = false;
            if (crackle != null)
                crackle.Stop();
        }

        shownLit = lit;
    }

    // A tripod over the fire (CampfireState.tripod) is a child object with its own prompts; it follows the fire if the fire moves.
    void SyncTripod()
    {
        // A Tripod, or the stove's top or the Cooking Crane (slice H1): the same hanger, drawn for what holds the pot. Rebuilt when that changes.
        bool hanger = state.tripod || HearthRules.Hangs(state.upgrades);
        if (tripodView != null && hanger && tripodView.DrawnAsTripod != state.tripod)
        {
            Destroy(tripodView.gameObject);
            tripodView = null;
        }
        if (hanger)
        {
            if (tripodView == null)
            {
                var go = new GameObject("Tripod");
                go.transform.SetParent(transform, false);
                tripodView = go.AddComponent<Tripod>();
                tripodView.Bind(state);
            }
            else
            {
                tripodView.Refresh();
            }
        }
        else if (tripodView != null)
        {
            Destroy(tripodView.gameObject);
            tripodView = null;
        }
    }

    // --- Hearth pieces (slice H1; HearthRules) ---
    // The stove, fire back, screen and stone ring are drawn here as children, redrawn only when the fitted set changes (the crane is drawn by the hanger, Tripod).
    // Each is primitives unless Resources/Art/structure_<item id> exists (structure_cabin_stove, structure_fire_back, structure_fire_screen, structure_fire_grate).
    static readonly Color IronColor = new Color(0.12f, 0.12f, 0.13f);
    static readonly Color RingStoneColor = new Color(0.5f, 0.48f, 0.45f);
    GameObject piecesRoot;
    int drawnPieces = -1;

    void SyncPieces()
    {
        int flags = state.upgrades;
        bool stove = HearthRules.Has(flags, HearthRules.Piece.Stove);
        // The stove stands where the open fire was: the ring of stones and the logs are inside it, out of sight.
        Transform art = transform.Find("Art"), stones = transform.Find("Stones");
        if (art != null)
            art.gameObject.SetActive(!stove);
        else if (stones != null)
            stones.gameObject.SetActive(!stove);
        if (flags == drawnPieces)
            return;
        drawnPieces = flags;
        if (piecesRoot != null)
            Destroy(piecesRoot);
        piecesRoot = null;
        if ((flags & ~(int)HearthRules.Piece.Crane) == 0)
            return;
        piecesRoot = new GameObject("Hearth Pieces");
        piecesRoot.transform.SetParent(transform, false);
        Transform root = piecesRoot.transform;
        if (stove && !PieceArt(root, HearthRules.StoveId))
        {
            PiecePart(root, new Vector3(0f, 0.34f, 0f), new Vector3(0.6f, 0.5f, 0.48f), IronColor);                    // the firebox
            PiecePart(root, new Vector3(0f, 0.6f, 0f), new Vector3(0.66f, 0.03f, 0.54f), IronColor * 0.8f);            // the cooktop
            PiecePart(root, new Vector3(0f, 0.34f, 0.245f), new Vector3(0.34f, 0.26f, 0.02f), IronColor * 0.6f);      // the door
            for (int i = 0; i < 4; i++)
                PiecePart(root, new Vector3(i % 2 == 0 ? -0.25f : 0.25f, 0.045f, i < 2 ? -0.19f : 0.19f), new Vector3(0.05f, 0.09f, 0.05f), IronColor);
            PiecePart(root, new Vector3(0f, 1.15f, -0.14f), new Vector3(0.15f, 1.1f, 0.15f), IronColor * 0.7f);       // the stovepipe
        }
        if (HearthRules.Has(flags, HearthRules.Piece.FireBack) && !PieceArt(root, HearthRules.FireBackId))
            PiecePart(root, new Vector3(0f, 0.38f, -0.44f), new Vector3(0.78f, 0.72f, 0.04f), IronColor * 1.3f);
        if (HearthRules.Has(flags, HearthRules.Piece.Screen) && !PieceArt(root, HearthRules.ScreenId))
        {
            for (int i = 0; i < 9; i++)
                PiecePart(root, new Vector3(-0.44f + 0.11f * i, 0.32f, 0.58f), new Vector3(0.012f, 0.6f, 0.012f), IronColor);
            PiecePart(root, new Vector3(0f, 0.62f, 0.58f), new Vector3(0.92f, 0.03f, 0.03f), IronColor);
            PiecePart(root, new Vector3(0f, 0.03f, 0.58f), new Vector3(0.92f, 0.03f, 0.06f), IronColor);
        }
        if (HearthRules.Has(flags, HearthRules.Piece.Ring) && !PieceArt(root, HearthRules.GrateId))
        {
            for (int i = 0; i < 12; i++)
            {
                float a = i * 30f * Mathf.Deg2Rad;
                PiecePart(root, new Vector3(Mathf.Cos(a) * 0.68f, 0.08f, Mathf.Sin(a) * 0.68f), new Vector3(0.24f, 0.16f, 0.2f), RingStoneColor * (0.9f + 0.1f * (i % 3)));
            }
            for (int i = 0; i < 6; i++)
                PiecePart(root, new Vector3(-0.3f + 0.12f * i, 0.56f, 0.12f), new Vector3(0.015f, 0.015f, 0.44f), IronColor);  // the grate's bars, over the front half
            PiecePart(root, new Vector3(0f, 0.56f, 0.34f), new Vector3(0.64f, 0.02f, 0.02f), IronColor);
            PiecePart(root, new Vector3(0f, 0.56f, -0.1f), new Vector3(0.64f, 0.02f, 0.02f), IronColor);
            for (int i = 0; i < 2; i++)
                PiecePart(root, new Vector3(i == 0 ? -0.32f : 0.32f, 0.28f, 0.34f), new Vector3(0.02f, 0.56f, 0.02f), IronColor);
        }
    }

    bool PieceArt(Transform root, string itemId)
    {
        GameObject prefab = Resources.Load<GameObject>("Art/structure_" + itemId);
        if (prefab == null)
            return false;
        GameObject art = Instantiate(prefab, root, false);
        art.name = itemId;
        foreach (Collider c in art.GetComponentsInChildren<Collider>(true))
            Destroy(c);
        return true;
    }

    static void PiecePart(Transform root, Vector3 position, Vector3 scale, Color color)
    {
        GameObject part = GameObject.CreatePrimitive(PrimitiveType.Cube);
        Destroy(part.GetComponent<Collider>());
        part.transform.SetParent(root, false);
        part.transform.localPosition = position;
        part.transform.localScale = scale;
        var block = new MaterialPropertyBlock();
        block.SetColor("_BaseColor", color);
        part.GetComponent<MeshRenderer>().SetPropertyBlock(block);
    }

    static void SetPlaying(ParticleSystem system, bool on)
    {
        if (system == null)
            return;
        if (on && !system.isPlaying)
            system.Play();
        else if (!on && system.isPlaying)
            system.Stop(true, ParticleSystemStopBehavior.StopEmitting);
    }

    void Update()
    {
        if (state == null)
            return;

        if (!state.lit)
        {
            FadeOut();
            return;
        }

        // Dies down over the last stretch of fuel.
        float strength = Mathf.Lerp(0.35f, 1f, Mathf.Clamp01(state.fuelHours / lowFuelHours));

        if (flames != null)
        {
            ParticleSystem.EmissionModule emission = flames.emission;
            emission.rateOverTime = flameRate * strength;
        }
        if (embers != null)
        {
            ParticleSystem.EmissionModule emission = embers.emission;
            emission.rateOverTime = emberRate * strength;
        }
        if (fireLight != null)
        {
            float t = Time.time * 7f + flickerSeed;
            float flicker = 0.8f + 0.12f * Mathf.PerlinNoise(t, 0.3f) + 0.08f * Mathf.Sin(t * 2.3f);
            fireLight.intensity = lightIntensity * strength * flicker;
        }
        if (crackle != null)
            crackle.volume = crackleVolume * Mathf.Lerp(0.4f, 1f, strength);
    }

    void FadeOut()
    {
        if (fadeStart < 0f)
            return;

        float t = fadeOutSeconds > 0f ? Mathf.Clamp01((Time.time - fadeStart) / fadeOutSeconds) : 1f;
        if (fireLight != null)
            fireLight.intensity = fadeFromIntensity * (1f - t);
        if (crackle != null)
            crackle.volume = fadeFromVolume * (1f - t);

        if (t >= 1f)
        {
            fadeStart = -1f;
            if (fireLight != null)
                fireLight.enabled = false;
            if (crackle != null)
                crackle.Stop();
        }
    }

    // --- Interaction ---

    // A Wood-Fired Grill's fire is named for it (WoodManager.IsGrillFire); any other campfire reads as it always did.
    public string InteractionPrompt
    {
        get
        {
            string prompt = FirePrompt;
            FireManager fires = FireManager.Instance;
            int ash = FireManager.AshReady(state);
            if (prompt.Length > 0 && ash > 0)
                prompt += $"  · G: Collect Ash ({ash})";
            // A plain Campfire that is out can be dismantled with the Hammer in hand; say so to anyone who is not holding one.
            if (prompt.Length > 0 && state != null && !state.lit && fires != null && fires.IsPlain(state) && !WoodManager.HammerEquipped)
                prompt += "  · Equip a Hammer to dismantle";
            if (prompt.Length > 0 && state != null && HearthRules.Has(state.upgrades, HearthRules.Piece.Stove))
                return HearthRules.NameOf(HearthRules.Piece.Stove) + ":  " + prompt; // slice H1
            return prompt.Length > 0 && state != null && WoodManager.Instance != null && WoodManager.Instance.IsGrillFire(state) ? WoodManager.PileName(PileKind.Grill) + ":  " + prompt : prompt;
        }
    }

    string FirePrompt
    {
        get
        {
            FireManager fires = FireManager.Instance;
            if (state == null || fires == null)
                return "";

            string fuel = $"{state.fuelHours:0.0} h of fuel";
            if (!state.lit && state.fuelHours > 0f)
                return FireManager.HasIgnition ? $"Light Fire  ({fuel})"
                     : InventoryManager.Instance != null && InventoryManager.Instance.Player.Has(BowDrill.ItemId)
                         ? "Light Fire  — equip the Bow Drill and hold click"
                         : "Light Fire  — needs Flint and Steel (or a Bow Drill)";
            string cook = state.lit && CarryingCookables
                ? (TripodRules.IsCookingPot(state.vessel) ? "  · Cook or boil from Inventory (I)" : "  · Cook from Inventory (I); boiling needs the Pot hung on a tripod")
                : "";
            string pick = FireManager.SelectedFuel;
            string change = FireManager.CarriedFuelKinds > 1 ? "  · F: change fuel" : "";
            if (fires.CanAddFuel(state))
            {
                string add = $"Add {fires.NextMoisture(pick)}{FireManager.FuelName(pick, false)} (+{fires.NextBurnHours(pick):0.##} h)";
                return (state.lit ? $"{add}  · burning, {fuel}" : add) + change + cook;
            }
            if (state.lit)
                return (pick != null ? $"Burning  ({fuel}, no room for {FireManager.FuelName(pick)})" : $"Burning  ({fuel})") + change + cook;
            return pick != null ? $"Burnt out  — add wood to rebuild it  (no room for {FireManager.FuelName(pick)})" + change
                                : "Burnt out  — add wood to rebuild it";
        }
    }

    // G while looking at the fire, lit or out: take the Ash it has made.
    public void CollectAsh()
    {
        FireManager fires = FireManager.Instance;
        if (state != null && fires != null)
            fires.CollectAsh(state);
    }

    // F while looking at the fire: choose which carried fuel E adds.
    public void CycleFuel()
    {
        string id = FireManager.CycleFuel();
        FireManager fires = FireManager.Instance;
        if (id != null && fires != null)
            ToolStatus.Flash($"Fuel: {fires.NextMoisture(id)}{FireManager.FuelName(id, false)} (+{fires.NextBurnHours(id):0.##} h each)", 2f);
    }

    // Raw meat, fish or water that could be cooked or boiled here.
    static bool CarryingCookables
    {
        get
        {
            InventoryManager inventory = InventoryManager.Instance;
            if (inventory == null)
                return false;
            if (inventory.Player.Count(MapleRules.SapId) >= MapleRules.SapPerSyrup)
                return true; // enough sap for a Syrup
            if (PotashRules.PotashBatches(inventory.Player.Count(PotashRules.LyeId), inventory.Player.Count(AshRules.FirewoodId)) > 0)
                return true; // enough Lye and Firewood for a Potash
            foreach (ItemStack stack in inventory.Player.Stacks)
                if (Cooking.IsCookable(stack.itemId) || Cooking.IsBoilable(stack.itemId))
                    return true;
            return false;
        }
    }

    // Always true so the fire's state shows when looked at, even when there's nothing to do.
    public bool CanInteract(PlayerController player) => state != null && FireManager.Instance != null;

    public void Interact(PlayerController player)
    {
        FireManager fires = FireManager.Instance;
        if (state == null || fires == null)
            return;

        if (fires.Light(state))
            return;

        var keyboard = UnityEngine.InputSystem.Keyboard.current;
        if (keyboard != null && keyboard.shiftKey.isPressed)
            fires.AddFuelUpTo(state);
        else
            fires.AddFuel(state);
    }

    // Second action: put a burning fire out, or feed one that's out but still has wood (so it isn't only "Light").
    public string SecondaryPrompt
    {
        get
        {
            FireManager fires = FireManager.Instance;
            if (state == null || fires == null)
                return "";
            if (state.lit)
                return "Put Out Fire  (keeps the fuel left)";
            string piece = fires.PieceSecondaryPrompt(state); // fit a hearth piece carried, or take one out with the Hammer (slice H1)
            if (piece.Length > 0)
                return piece;
            if (fires.CanDismantle(state, out _))
                return $"Dismantle the Campfire  (back: {fires.RefundText(state)})"; // Hammer in hand and the fire out, like the hearths
            if (state.fuelHours > 0f && fires.CanAddFuel(state))
                return $"Add {fires.NextMoisture(FireManager.SelectedFuel)}{FireManager.FuelName(FireManager.SelectedFuel, false)} (+{fires.NextBurnHours(FireManager.SelectedFuel):0.##} h)";
            return "";
        }
    }

    public void SecondaryInteract(PlayerController player)
    {
        FireManager fires = FireManager.Instance;
        if (state == null || fires == null)
            return;

        if (!state.lit && fires.PieceSecondary(state))
            return; // a hearth piece fitted or taken out (slice H1)

        if (!state.lit && fires.CanDismantle(state, out _))
        {
            ToolStatus.Flash(fires.DismantleCampfire(state), 5f);
            return;
        }

        if (!fires.Extinguish(state) && state.fuelHours > 0f)
            fires.AddFuel(state);
    }
}
