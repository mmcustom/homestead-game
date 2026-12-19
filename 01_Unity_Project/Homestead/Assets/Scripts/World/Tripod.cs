using UnityEngine;

// A tripod standing over a fire, with the Cooking Pot or the Potash Kettle hung from it (FireManager owns the saved state on the fire; Campfire
// creates this object as its child and the rest is drawn here). Three lashed poles, a chain and the hung vessel are primitives built in code, like the
// taps, so there is no prefab; the vessel is redrawn only when it changes. It has its own colliders, so looking at the poles or the vessel targets
// the tripod and looking at the ring targets the fire. E hangs the Pot (else the Kettle), swaps one for the other or takes the vessel down; R with
// the Hammer, fire out, dismantles the tripod and everything on it comes back whole.
public class Tripod : MonoBehaviour, IInteractable, ISecondaryInteractable
{
    static readonly Color PoleColor = new Color(0.36f, 0.25f, 0.14f);
    static readonly Color LashColor = new Color(0.55f, 0.47f, 0.3f);
    static readonly Color ChainColor = new Color(0.16f, 0.16f, 0.17f);
    static readonly Color PotColor = new Color(0.13f, 0.13f, 0.15f);
    static readonly Color ClayPotColor = new Color(0.52f, 0.34f, 0.22f);   // the Clay Cooking Pot, the same brown as the Kiln's clay
    static readonly Color ClayRimColor = new Color(0.66f, 0.5f, 0.36f);
    static readonly Color KettleColor = new Color(0.55f, 0.32f, 0.16f);

    const float PoleHeight = 1.6f, PoleSpread = 0.6f, VesselHeight = 0.8f;

    CampfireState state;
    GameObject vesselRoot;
    string drawnVessel = "\u0001"; // nothing is ever this, so the first Refresh always draws
    MaterialPropertyBlock block;

    public CampfireState State => state;

    public void Bind(CampfireState fireState)
    {
        bool first = state == null;
        state = fireState;
        if (first)
        {
            DrawnAsTripod = state.tripod;
            if (DrawnAsTripod)
                BuildFrame();
            else
                BuildHearthHanger(); // the crane or the stove's top (slice H1)
        }
        Refresh();
    }

    // Three poles leaning in to a lashing at the top, and a chain down from it for the vessel to hang on.
    void BuildFrame()
    {
        Vector3 top = new Vector3(0f, PoleHeight, 0f);
        for (int i = 0; i < 3; i++)
        {
            float angle = i * 120f * Mathf.Deg2Rad;
            Vector3 bottom = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * PoleSpread;
            Vector3 along = top - bottom;
            GameObject pole = Piece(transform, PrimitiveType.Cylinder, (top + bottom) * 0.5f, Quaternion.FromToRotation(Vector3.up, along),
                                    new Vector3(0.07f, along.magnitude * 0.5f, 0.07f), PoleColor, true);
            var capsule = pole.GetComponent<CapsuleCollider>();
            if (capsule != null)
                capsule.radius = 1.4f; // about 10 cm across in the world: easy to aim at without a solid wall around the fire
        }

        Piece(transform, PrimitiveType.Cylinder, top + Vector3.down * 0.04f, Quaternion.identity, new Vector3(0.15f, 0.06f, 0.15f), LashColor, false);
        Piece(transform, PrimitiveType.Cylinder, new Vector3(0f, PoleHeight - 0.32f, 0f), Quaternion.identity, new Vector3(0.012f, 0.3f, 0.012f), ChainColor, false);
        UseFrameArt();
    }

    // Wave 3 art (Mike 2026-11-16). The frame: Resources/Art/structure_tripod replaces the drawn poles, lashing and chain (the poles keep their colliders, so aiming
    // is unchanged). The vessel: the hung pot, clay pot or kettle uses its own tool art (Resources/Art/tool_<id>, the one carried in the hands), grown to the drawn
    // vessel's width and hung by its top from the chain's end; the primitive keeps its collider. Without a prefab nothing changes.
    // --- Slice H1: the Cooking Crane, or the Wood Stove's top, holds the pot instead of a tripod ---

    public bool DrawnAsTripod { get; private set; } = true;
    bool OnStove => state != null && !DrawnAsTripod && HearthRules.Has(state.upgrades, HearthRules.Piece.Stove);
    const float StoveTop = 0.72f;   // the cooktop's height above the fire's spot (Campfire.SyncPieces draws the stove; Mike's stove, 2026-12-18)
    const float CranePostX = 0.62f;
    public const string CraneArtPath = "Art/structure_cooking_crane";

    void BuildHearthHanger()
    {
        if (OnStove)
        {
            // Nothing to draw (the stove is the fire's), but something to aim at for E: a box over the cooktop.
            var box = gameObject.AddComponent<BoxCollider>();
            box.center = new Vector3(0f, StoveTop + 0.1f, 0f);
            box.size = new Vector3(0.6f, 0.2f, 0.5f);
            return;
        }
        // The crane: an iron post at the side and an arm swung over the fire, with the chain where the tripod's would be.
        GameObject post = Piece(transform, PrimitiveType.Cylinder, new Vector3(CranePostX, PoleHeight / 2f, 0f), Quaternion.identity,
                                new Vector3(0.05f, PoleHeight / 2f, 0.05f), ChainColor, true);
        var capsule = post.GetComponent<CapsuleCollider>();
        if (capsule != null)
            capsule.radius = 2f;
        Piece(transform, PrimitiveType.Cylinder, new Vector3(CranePostX / 2f, PoleHeight - 0.02f, 0f), Quaternion.Euler(0f, 0f, 90f),
              new Vector3(0.035f, CranePostX / 2f + 0.03f, 0.035f), ChainColor, true);
        Piece(transform, PrimitiveType.Cylinder, new Vector3(0f, PoleHeight - 0.32f, 0f), Quaternion.identity, new Vector3(0.012f, 0.3f, 0.012f), ChainColor, false);
        GameObject prefab = Resources.Load<GameObject>(CraneArtPath);
        if (prefab == null)
            return;
        foreach (MeshRenderer primitive in GetComponentsInChildren<MeshRenderer>(true))
            primitive.enabled = false;
        AddArt(prefab, transform, Vector3.zero);
    }

    public const string FrameArtPath = "Art/structure_tripod";
    public const string VesselArtPrefix = "Art/tool_";
    const float ChainEnd = PoleHeight - 0.62f; // the bottom of the chain, where a vessel's top hangs
    const float LowestVesselBottom = 0.55f;    // a hung vessel's bottom stays above the fire's logs (their tops are about 0.5 m up)

    void UseFrameArt()
    {
        GameObject prefab = Resources.Load<GameObject>(FrameArtPath);
        if (prefab == null)
            return;
        foreach (MeshRenderer primitive in GetComponentsInChildren<MeshRenderer>(true))
            primitive.enabled = false;
        AddArt(prefab, transform, Vector3.zero);
    }

    void UseVesselArt(string hung)
    {
        GameObject prefab = Resources.Load<GameObject>(VesselArtPrefix + hung);
        if (prefab == null || vesselRoot == null)
            return;
        float wanted = WidthOf(vesselRoot.GetComponentsInChildren<MeshRenderer>(true)); // the drawn vessel's width, before it is hidden
        foreach (MeshRenderer primitive in vesselRoot.GetComponentsInChildren<MeshRenderer>(true))
            primitive.enabled = false;
        GameObject art = AddArt(prefab, vesselRoot.transform, new Vector3(0f, ChainEnd - VesselHeight, 0f));
        // A carried pot is sized for the hands; on the tripod it is grown to the drawn vessel's width (Mike 2026-11-16: the clay pot looked too small), but never
        // so far that it would reach down into the fire's logs, and it is then hung by its top (not its grip, which on the clay pot is at its middle) from the chain's end.
        MeshRenderer[] shown = art.GetComponentsInChildren<MeshRenderer>(true);
        float have = WidthOf(shown);
        Bounds before = BoundsOf(shown);
        float height = before.size.y / Mathf.Max(0.0001f, transform.lossyScale.y);
        float scale = have > 0.01f && wanted > have ? wanted / have : 1f;
        if (height > 0.001f)
            scale = Mathf.Min(scale, (ChainEnd - LowestVesselBottom) / height);
        art.transform.localScale *= Mathf.Max(1f, scale);
        Bounds after = BoundsOf(shown);
        // Centred under the chain too (the clay pot's grip is at its handle, off to one side): its middle goes straight below the chain's end.
        Vector3 chainEnd = transform.TransformPoint(new Vector3(0f, ChainEnd, 0f));
        if (OnStove)
        {
            Vector3 top = transform.TransformPoint(new Vector3(0f, StoveTop, 0f)); // sitting on the cooktop, not hanging (slice H1)
            art.transform.position += new Vector3(top.x - after.center.x, top.y - after.min.y, top.z - after.center.z);
        }
        else
        {
            art.transform.position += new Vector3(chainEnd.x - after.center.x, chainEnd.y - after.max.y, chainEnd.z - after.center.z);
        }
        foreach (Transform t in art.GetComponentsInChildren<Transform>(true))
            if (t.name == "Fill")
                t.gameObject.SetActive(false); // a carried container's water surface; nothing is filled on the tripod
    }

    static Bounds BoundsOf(MeshRenderer[] renderers)
    {
        Bounds b = default;
        bool any = false;
        foreach (MeshRenderer r in renderers)
        {
            if (r.name.Contains("Fill"))
                continue;
            if (!any) { b = r.bounds; any = true; }
            else b.Encapsulate(r.bounds);
        }
        return b;
    }

    static float WidthOf(MeshRenderer[] renderers)
    {
        float width = 0f;
        foreach (MeshRenderer r in renderers)
            width = Mathf.Max(width, Mathf.Max(r.bounds.size.x, r.bounds.size.z));
        return width;
    }

    static GameObject AddArt(GameObject prefab, Transform parent, Vector3 at)
    {
        GameObject art = Instantiate(prefab, parent, false);
        art.name = "Art";
        art.transform.localPosition = at;
        foreach (Collider c in art.GetComponentsInChildren<Collider>(true))
            Destroy(c);
        return art;
    }

    // Redraws the hung vessel when it has changed.
    public void Refresh()
    {
        if (state == null)
            return;
        string hung = state.vessel ?? "";
        if (hung == drawnVessel)
            return;
        drawnVessel = hung;

        if (vesselRoot != null)
            Destroy(vesselRoot);
        vesselRoot = null;
        if (hung.Length == 0)
            return;

        vesselRoot = new GameObject("Vessel " + hung);
        vesselRoot.transform.SetParent(transform, false);
        vesselRoot.transform.localPosition = new Vector3(0f, OnStove ? StoveTop + 0.12f : VesselHeight, 0f);
        if (hung == TripodRules.KettleId)
            BuildKettle(vesselRoot.transform);
        else
            BuildPot(vesselRoot.transform, hung == TripodRules.ClayPotId);
        UseVesselArt(hung);
    }

    // A squat iron pot with a lighter rim, or the Clay Cooking Pot in clay brown with a paler rim (Pottery P3); the chain's end is at its top.
    void BuildPot(Transform parent, bool clay)
    {
        Piece(parent, PrimitiveType.Cylinder, Vector3.zero, Quaternion.identity, new Vector3(0.36f, 0.12f, 0.36f), clay ? ClayPotColor : PotColor, true);
        Piece(parent, PrimitiveType.Cylinder, new Vector3(0f, 0.12f, 0f), Quaternion.identity, new Vector3(0.4f, 0.014f, 0.4f), clay ? ClayRimColor : ChainColor, false);
    }

    // A round copper kettle with a lid knob and a spout.
    void BuildKettle(Transform parent)
    {
        Piece(parent, PrimitiveType.Sphere, Vector3.zero, Quaternion.identity, new Vector3(0.38f, 0.3f, 0.38f), KettleColor, true);
        Piece(parent, PrimitiveType.Sphere, new Vector3(0f, 0.14f, 0f), Quaternion.identity, new Vector3(0.12f, 0.07f, 0.12f), LashColor, false);
        Piece(parent, PrimitiveType.Cylinder, new Vector3(0.22f, 0.04f, 0f), Quaternion.Euler(0f, 0f, -60f), new Vector3(0.05f, 0.1f, 0.05f), KettleColor, false);
    }

    GameObject Piece(Transform parent, PrimitiveType shape, Vector3 position, Quaternion rotation, Vector3 scale, Color color, bool collider)
    {
        GameObject piece = GameObject.CreatePrimitive(shape);
        if (!collider)
            Destroy(piece.GetComponent<Collider>());
        piece.transform.SetParent(parent, false);
        piece.transform.localPosition = position;
        piece.transform.localRotation = rotation;
        piece.transform.localScale = scale;
        block ??= new MaterialPropertyBlock();
        block.SetColor("_BaseColor", color);
        piece.GetComponent<MeshRenderer>().SetPropertyBlock(block);
        return piece;
    }

    static string NameOf(string itemId) => ItemDatabase.Get(itemId)?.DisplayName ?? itemId;

    TripodRules.Step NextStep()
    {
        InventoryManager inventory = InventoryManager.Instance;
        string pot = inventory != null ? TripodRules.PotToHang(inventory.Player.Has(TripodRules.PotId), inventory.Player.Has(TripodRules.ClayPotId)) : null;
        bool kettle = inventory != null && inventory.Player.Has(TripodRules.KettleId);
        return TripodRules.NextStep(state.vessel, pot, kettle);
    }

    public bool CanInteract(PlayerController player) => state != null && FireManager.Instance != null && InventoryManager.Instance != null;

    public string InteractionPrompt
    {
        get
        {
            if (!CanInteract(null))
                return "";
            string line = TripodRules.StepPrompt(NextStep(), NameOf);
            string job = CampfireCooking.Instance != null ? CampfireCooking.Instance.JobTextFor(state.vessel) : null;
            return job != null ? line + "\n" + NameOf(state.vessel) + " hung: " + job : line;
        }
    }

    public void Interact(PlayerController player)
    {
        if (!CanInteract(player))
            return;
        string message = FireManager.Instance.TripodStep(state);
        if (message.Length > 0)
            ToolStatus.Flash(message, 3f);
    }

    string BackText => string.IsNullOrEmpty(state.vessel) ? "Tripod" : "Tripod, " + NameOf(state.vessel);

    public string SecondaryPrompt
    {
        get
        {
            if (state == null)
                return "";
            if (!DrawnAsTripod)
                return FireManager.Instance != null ? FireManager.Instance.PieceSecondaryPrompt(state) : ""; // the crane or stove (slice H1)
            switch (TripodRules.CanDismantle(state.lit, WoodManager.HammerEquipped))
            {
                case TripodRules.DismantleResult.FireLit: return $"Dismantle the Tripod  (put the fire out first; back: {BackText})";
                case TripodRules.DismantleResult.NoHammer: return $"Dismantle the Tripod  (needs the Hammer; back: {BackText})";
                default: return $"Dismantle the Tripod  (back: {BackText})";
            }
        }
    }

    public void SecondaryInteract(PlayerController player)
    {
        if (state == null || FireManager.Instance == null)
            return;
        if (!DrawnAsTripod)
        {
            FireManager.Instance.PieceSecondary(state); // the crane or stove (slice H1)
            return;
        }
        string message = FireManager.Instance.DismantleTripod(state);
        if (message.Length > 0)
            ToolStatus.Flash(message, 5f);
    }
}
