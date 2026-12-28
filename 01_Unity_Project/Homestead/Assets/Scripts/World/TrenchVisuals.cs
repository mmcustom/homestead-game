using System.Collections.Generic;
using UnityEngine;

// What a laid-out trench looks like (2026-12-27): a stake at each staked point (art swap point Resources/Art/trench_stake, a plain post until
// then) and a string between them a hand above the ground. Rebuilt whenever the trenches change (Earthworks.TrenchesChanged) or the ground moves.
// A dug stretch shows its walls, floor and sloped ends (GroundCuts opens the terrain under it through its outside cuts); a filled one its ridge.
public class TrenchVisuals : MonoBehaviour
{
    public const string StakeArt = "Art/trench_stake";
    const float StakeHeight = 0.6f, StakeThick = 0.05f, StringHeight = 0.35f;

    Earthworks subscribed;
    readonly List<GameObject> drawn = new List<GameObject>();
    bool dirty = true;
    Material stringMaterial;

    void LateUpdate()
    {
        Earthworks works = Earthworks.Instance;
        if (works != subscribed)
        {
            if (subscribed != null)
            {
                subscribed.TrenchesChanged -= MarkDirty;
                subscribed.GroundChanged -= OnGround;
            }
            subscribed = works;
            if (works != null)
            {
                works.TrenchesChanged += MarkDirty;
                works.GroundChanged += OnGround;
            }
            dirty = true;
        }
        if (dirty && works != null && Terrain.activeTerrain != null)
            Rebuild(works);
    }

    void OnDestroy()
    {
        if (subscribed != null)
        {
            subscribed.TrenchesChanged -= MarkDirty;
            subscribed.GroundChanged -= OnGround;
        }
        Clear();
    }

    void MarkDirty()
    {
        dirty = true;
        spoilsPending = true;
    }
    void OnGround(Bounds _) => dirty = true;

    void Clear()
    {
        foreach (GameObject g in drawn)
            if (g != null)
                Destroy(g);
        drawn.Clear();
    }

    void Rebuild(Earthworks works)
    {
        dirty = false;
        Clear();
        Terrain t = Terrain.activeTerrain;
        foreach (TrenchSave trench in works.Trenches)
        {
            var root = new GameObject($"Trench {trench.id}");
            root.transform.SetParent(transform, false);
            drawn.Add(root);
            var line = new List<Vector3>();
            for (int i = 0; i < trench.xs.Count; i++)
            {
                Vector3 at = Ground(t, trench.xs[i], trench.zs[i]);
                Stake(root.transform, at, trench.id);
                line.Add(at + Vector3.up * StringHeight);
            }
            var lr = root.AddComponent<LineRenderer>();
            lr.useWorldSpace = true;
            lr.widthMultiplier = 0.012f;
            lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            lr.positionCount = line.Count;
            lr.SetPositions(line.ToArray());
            lr.sharedMaterial = StringMaterial();
            DrawStretches(root.transform, t, trench);
        }
        if (spoilsPending)
        {
            spoilsPending = false;
            RedrawSpoilBanks(works);
        }
    }

    bool spoilsPending = true;

    // The spoil banks lie along their trenches' open stretches, so they redraw when a trench changes.
    static void RedrawSpoilBanks(Earthworks works)
    {
        WoodManager wood = WoodManager.Instance;
        if (wood == null)
            return;
        foreach (TrenchSave trench in works.Trenches)
            if (trench.spoilPileId > 0)
                foreach (WoodPileState p in wood.Piles)
                    if (p.id == trench.spoilPileId)
                    {
                        wood.NotifyChanged(p);
                        break;
                    }
    }

    // Each dug, open stretch: earth walls and a floor (its sloped ends walkable), an end wall where the next stretch is not open, and the dirt apron
    // over the terrain hole's edge (GroundSkirt.Ring). A filled stretch: a low ridge of earth, settling over TrenchRules.RidgeSettleDays.
    static void DrawStretches(Transform root, Terrain t, TrenchSave trench)
    {
        List<TrenchRules.Stretch> stretches = TrenchRules.Stretches(trench.Points);
        TrenchRules.Kind kind = trench.Kind;
        for (int i = 0; i < stretches.Count && i < trench.dug.Count; i++)
        {
            if (!trench.dug[i])
                continue;
            TrenchRules.Stretch s = stretches[i];
            var frame = new GameObject(trench.filled[i] ? $"Filled Stretch {i}" : $"Stretch {i}").transform;
            frame.SetParent(root, false);
            frame.SetPositionAndRotation(new Vector3(s.cx, Earthworks.StretchGround(t, s), s.cz), Quaternion.Euler(0f, s.yaw, 0f));
            if (trench.filled[i])
            {
                float settled = Mathf.Clamp01(trench.ridgeDays[i] / TrenchRules.RidgeSettleDays);
                float h = TrenchRules.RidgeHeight * (1f - settled);
                if (h > 0.005f)
                {
                    GameObject ridge = Box(frame, new Vector3(0f, -0.02f, 0f), new Vector3(TrenchRules.Width * 1.6f, h + 0.02f, s.length), false);
                    ridge.GetComponent<MeshFilter>().sharedMesh = DugEarthLook.HeapMesh(i % DugEarthLook.HeapVariants);
                    ridge.transform.localScale = new Vector3(TrenchRules.Width * 1.6f, h + 0.02f, s.length);
                }
                continue;
            }
            bool openBefore = Open(trench, stretches, i, i - 1), openAfter = Open(trench, stretches, i, i + 1);
            float half = TrenchRules.Width / 2f, len = s.length;
            float depth = TrenchRules.Depth(kind);
            const float Wall = 0.06f, Slice = 0.25f;
            // The sides, from below the floor to just over the ground.
            foreach (float side in new[] { -1f, 1f })
                Box(frame, new Vector3(side * (half + Wall / 2f), -depth / 2f + 0.03f, 0f), new Vector3(Wall, depth + 0.1f, len), true);
            // The floor, in slices following the ramps.
            int n = Mathf.Max(1, Mathf.CeilToInt(len / Slice));
            for (int k = 0; k < n; k++)
            {
                float z0 = -len / 2f + len * k / n, z1 = -len / 2f + len * (k + 1) / n;
                float y = TrenchRules.FloorY(s, kind, (z0 + z1) / 2f);
                Box(frame, new Vector3(0f, y - 0.03f, (z0 + z1) / 2f), new Vector3(TrenchRules.Width + 2f * Wall, 0.06f, z1 - z0), true);
            }
            // End walls where the trench stops short (not at its sloped start and end).
            if (!openBefore && !s.startEnd)
                Box(frame, new Vector3(0f, -depth / 2f + 0.03f, -len / 2f - Wall / 2f), new Vector3(TrenchRules.Width + 2f * Wall, depth + 0.1f, Wall), true);
            if (!openAfter && !s.finishEnd)
                Box(frame, new Vector3(0f, -depth / 2f + 0.03f, len / 2f + Wall / 2f), new Vector3(TrenchRules.Width + 2f * Wall, depth + 0.1f, Wall), true);
            GroundSkirt.Ring(frame, new List<GameObject>(), TrenchRules.RingStrips(s, openBefore, openAfter), GroundSkirt.DugEarth);
        }
    }

    // A neighbouring stretch on the same leg, dug and open.
    static bool Open(TrenchSave trench, List<TrenchRules.Stretch> stretches, int i, int j) =>
        j >= 0 && j < stretches.Count && j < trench.dug.Count && stretches[j].leg == stretches[i].leg && trench.dug[j] && !trench.filled[j];

    static GameObject Box(Transform frame, Vector3 local, Vector3 size, bool solid)
    {
        GameObject piece = GameObject.CreatePrimitive(PrimitiveType.Cube);
        piece.name = "Trench Earth";
        piece.transform.SetParent(frame, false);
        piece.transform.localPosition = local;
        piece.transform.localScale = size;
        if (!solid)
            Destroy(piece.GetComponent<Collider>());
        if (!DugEarthLook.Apply(piece, GroundSkirt.DugEarth))
            piece.GetComponent<Renderer>().material.color = GroundSkirt.DugEarth;
        return piece;
    }

    static Vector3 Ground(Terrain t, float x, float z) =>
        new Vector3(x, t.SampleHeight(new Vector3(x, 0f, z)) + t.transform.position.y, z);

    static void Stake(Transform parent, Vector3 at, int trenchId)
    {
        GameObject art = Resources.Load<GameObject>(StakeArt);
        GameObject stake;
        if (art != null)
            stake = Instantiate(art, at, Quaternion.identity, parent);
        else
        {
            stake = GameObject.CreatePrimitive(PrimitiveType.Cube);
            stake.transform.SetParent(parent, false);
            stake.transform.position = at + Vector3.up * (StakeHeight * 0.5f - 0.1f);
            stake.transform.localScale = new Vector3(StakeThick, StakeHeight, StakeThick);
            var r = stake.GetComponent<Renderer>();
            if (r != null)
                r.material.color = new Color(0.55f, 0.42f, 0.28f);
        }
        stake.name = "Trench Stake";
        if (stake.GetComponentInChildren<Collider>() == null)
            stake.AddComponent<BoxCollider>();
        stake.AddComponent<TrenchStake>().trenchId = trenchId;
    }

    Material StringMaterial()
    {
        if (stringMaterial != null)
            return stringMaterial;
        Shader unlit = Shader.Find("HDRP/Unlit") ?? Shader.Find("Unlit/Color");
        stringMaterial = new Material(unlit) { hideFlags = HideFlags.DontSave };
        var c = new Color(0.92f, 0.88f, 0.75f);
        if (stringMaterial.HasProperty("_UnlitColor"))
            stringMaterial.SetColor("_UnlitColor", c);
        stringMaterial.color = c;
        return stringMaterial;
    }
}

// A trench's stake: R with the Hammer takes up a trench none of which is dug yet.
public class TrenchStake : MonoBehaviour, IInteractable, ISecondaryInteractable
{
    public int trenchId;

    TrenchSave Trench => Earthworks.Instance != null ? Earthworks.Instance.TrenchById(trenchId) : null;

    public string InteractionPrompt
    {
        get
        {
            TrenchSave t = Trench;
            if (t == null)
                return "";
            return t.Kind == TrenchRules.Kind.Pipe ? "Trench stake (pipe, 1.0 m)" : "Trench stake (cable, 0.6 m)";
        }
    }

    public bool CanInteract(PlayerController player) => Trench != null;

    // E: how far along the trench is and what comes next (Playtest A, Mike 2026-12-27: "E does nothing on the trench stake").
    public void Interact(PlayerController player)
    {
        TrenchSave t = Trench;
        if (t == null || Earthworks.Instance == null)
            return;
        List<TrenchRules.Stretch> stretches = TrenchRules.Stretches(t.Points);
        float dug = 0f, filled = 0f;
        for (int i = 0; i < stretches.Count && i < t.dug.Count; i++)
        {
            if (t.dug[i])
                dug += stretches[i].length;
            if (t.filled[i])
                filled += stretches[i].length;
        }
        ToolStatus.Flash(StatusFor(t.Kind == TrenchRules.Kind.Pipe ? "pipe" : "cable", TrenchRules.Length(t.Points), dug, filled, t.laid == "conduit"), 6f);
    }

    public static string StatusFor(string kind, float totalMetres, float dugMetres, float filledMetres, bool laid)
    {
        string head = $"{char.ToUpperInvariant(kind[0])}{kind.Substring(1)} trench, {totalMetres:0} m";
        if (dugMetres <= 0.01f)
            return $"{head}, not dug yet. Dig it with the Shovel: hold click on the line, a metre at a time.";
        if (dugMetres < totalMetres - 0.01f)
            return $"{head}: {dugMetres:0} of {totalMetres:0} m dug. Keep digging with the Shovel.";
        if (!laid && filledMetres <= 0.01f)
            return $"{head}, all dug. Next: lay conduit in it (the Power Shed to a building's panel), then fill it with the Shovel (R).";
        return $"{head}, all dug; {filledMetres:0} of {totalMetres:0} m filled back in.";
    }

    static bool HammerHeld =>
        InventoryManager.Instance != null && InventoryManager.Instance.EquippedTool != null &&
        InventoryManager.Instance.EquippedTool.Id == WoodManager.HammerId;

    public string SecondaryPrompt => HammerHeld && Trench != null && TrenchRules_Undug(Trench) ? "Take Up Trench" : "";

    public void SecondaryInteract(PlayerController player)
    {
        TrenchSave t = Trench;
        if (t == null || !HammerHeld)
            return;
        if (!TrenchRules_Undug(t))
        {
            ToolStatus.Flash("fill it back in first", 2.5f);
            return;
        }
        Earthworks.Instance.RemoveTrench(t.id);
        ToolStatus.Flash("Trench taken up.", 2.5f);
    }

    static bool TrenchRules_Undug(TrenchSave t) => !t.dug.Contains(true);
}
