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
        if (seenPanelMoves != panelMoves)
        {
            seenPanelMoves = panelMoves;
            dirty = true;
        }
        if (dirty && works != null && Terrain.activeTerrain != null)
            Rebuild(works);
    }

    // A panel was moved onto its wall (PanelViews, 2026-12-29): the risers into it are drawn again.
    static int panelMoves;
    int seenPanelMoves;
    public static void PanelsMoved() => panelMoves++;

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
            if (ShowsStakes(trench))
            {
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
            }
            DrawStretches(root.transform, t, trench);
            if (trench.laid == "conduit")
                DrawRun(root.transform, t, trench);
            if (trench.piped)
                DrawPex(root.transform, t, trench);
        }
        if (spoilsPending)
        {
            spoilsPending = false;
            RedrawSpoilBanks(works);
        }
    }

    bool spoilsPending = true;

    // The stakes and string stay until the trench is dug and back-filled end to end (Mike, 2026-12-27: "the stakes should disappear after the trench is
    // back filled"); then the run's panels are where it is worked.
    public static bool ShowsStakes(TrenchSave trench) =>
        trench.dug.Count == 0 || trench.dug.Contains(false) || trench.filled.Contains(false);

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

    // --- The conduit run (buried utilities T6, 2026-12-27): grey Schedule 40 PVC on the floor of each open stretch (hidden once filled over), a long
    // sweep 90 up out of the ground at each end, and from there a riser on a strut rail up the wall into the panel: the Power Shed's main panel at one
    // end, the building's own panel (or the well's disconnect) at the other. The risers stay after the trench is filled. Swap points (one each under
    // Resources/Art): util_conduit (modelled 1 m long along +Y, centred, 1 in Schedule 40), util_sweep90 (its foot at the origin, rising +Y, turning
    // toward +Z), util_strut (a 1 m rail along +Y, centred). Grey primitives until the models are in. ---

    public const string ConduitArt = "Art/util_conduit", SweepArt = "Art/util_sweep90", StrutArt = "Art/util_strut";
    const float ConduitRadius = 0.017f;   // 1 in Schedule 40: 1.315 in outside
    static readonly Color Pvc = new Color(0.62f, 0.63f, 0.64f), Steel = new Color(0.55f, 0.56f, 0.58f);

    // The PEX in a pipe trench (water pipe in trenches, 2026-12-29): blue 1 in pipe along the open stretches' floor, and a stub-up out of the ground at
    // each end (WaterRules.StubUpMetres above it).
    static readonly Color PexBlue = new Color(0.16f, 0.36f, 0.78f);
    const float PexRadius = 0.0143f;   // 1 in PEX: 1.125 in outside

    static void DrawPex(Transform root, Terrain t, TrenchSave trench)
    {
        var run = new GameObject("Pex Run").transform;
        run.SetParent(root, false);
        List<TrenchRules.Stretch> stretches = TrenchRules.Stretches(trench.Points);
        for (int i = 0; i < stretches.Count && i < trench.dug.Count; i++)
        {
            if (!trench.dug[i] || trench.filled[i])
                continue;
            TrenchRules.Stretch s = stretches[i];
            Quaternion turn = Quaternion.Euler(0f, s.yaw, 0f);
            Vector3 centre = new Vector3(s.cx, Earthworks.StretchGround(t, s), s.cz);
            int n = Mathf.Max(1, Mathf.CeilToInt(s.length / 0.5f));
            for (int k = 0; k < n; k++)
            {
                float z0 = -s.length / 2f + s.length * k / n, z1 = -s.length / 2f + s.length * (k + 1) / n;
                Vector3 a = centre + turn * new Vector3(0.06f, TrenchRules.FloorY(s, trench.Kind, z0) + PexRadius + 0.01f, z0);
                Vector3 b = centre + turn * new Vector3(0.06f, TrenchRules.FloorY(s, trench.Kind, z1) + PexRadius + 0.01f, z1);
                PexLeg(run, a, b);
            }
        }
        foreach (int end in new[] { 0, trench.xs.Count - 1 })
        {
            Vector3 top = Ground(t, trench.xs[end], trench.zs[end]);
            PexLeg(run, top + Vector3.down * TrenchRules.Depth(trench.Kind), top + Vector3.up * WaterRules.StubUpMetres);
        }
    }

    static void PexLeg(Transform parent, Vector3 a, Vector3 b)
    {
        float length = Vector3.Distance(a, b);
        if (length < 0.01f)
            return;
        GameObject leg = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        leg.name = "PEX";
        Object.Destroy(leg.GetComponent<Collider>());
        leg.transform.SetParent(parent, false);
        leg.transform.SetPositionAndRotation((a + b) * 0.5f, Quaternion.FromToRotation(Vector3.up, (b - a) / length));
        leg.transform.localScale = new Vector3(PexRadius * 2f, length * 0.5f, PexRadius * 2f);
        var block = new MaterialPropertyBlock();
        block.SetColor("_BaseColor", PexBlue);
        leg.GetComponent<MeshRenderer>().SetPropertyBlock(block);
    }

    static void DrawRun(Transform root, Terrain t, TrenchSave trench)
    {
        var run = new GameObject("Conduit Run").transform;
        run.SetParent(root, false);
        List<TrenchRules.Stretch> stretches = TrenchRules.Stretches(trench.Points);
        TrenchRules.Kind kind = trench.Kind;
        const float Slice = 0.5f;
        for (int i = 0; i < stretches.Count && i < trench.dug.Count; i++)
        {
            if (!trench.dug[i] || trench.filled[i])
                continue;
            TrenchRules.Stretch s = stretches[i];
            float ground = Earthworks.StretchGround(t, s);
            Quaternion turn = Quaternion.Euler(0f, s.yaw, 0f);
            Vector3 centre = new Vector3(s.cx, ground, s.cz);
            int n = Mathf.Max(1, Mathf.CeilToInt(s.length / Slice));
            for (int k = 0; k < n; k++)
            {
                float z0 = -s.length / 2f + s.length * k / n, z1 = -s.length / 2f + s.length * (k + 1) / n;
                Vector3 a = centre + turn * new Vector3(0f, TrenchRules.FloorY(s, kind, z0) + ConduitRadius + 0.01f, z0);
                Vector3 b = centre + turn * new Vector3(0f, TrenchRules.FloorY(s, kind, z1) + ConduitRadius + 0.01f, z1);
                Pipe(run, a, b, ConduitArt);
            }
        }
        // The two ends: the sweep up out of the ground and the riser into each panel.
        Vector3 first = Ground(t, trench.xs[0], trench.zs[0]), last = Ground(t, trench.xs[trench.xs.Count - 1], trench.zs[trench.zs.Count - 1]);
        // The source's end is whichever end lies by it (a trench may be staked from either end). The source is the Power Shed, or a building that
        // already has power (Mike), whose own panel the run comes up into.
        bool fromShed = Earthworks.ShedNear != null &&
            (Earthworks.ShedNear(first, UtilityRules.EndReach) == trench.runFrom || Earthworks.ShedNear(last, UtilityRules.EndReach) == trench.runFrom);
        bool sourceAtLast = fromShed
            ? Earthworks.ShedNear(last, UtilityRules.EndReach) == trench.runFrom && Earthworks.ShedNear(first, UtilityRules.EndReach) != trench.runFrom
            : Earthworks.FedNear != null && Mathf.Abs(Earthworks.FedNear(last, UtilityRules.EndReach)) == trench.runFrom &&
              Mathf.Abs(Earthworks.FedNear(first, UtilityRules.EndReach)) != trench.runFrom;
        Vector3 sourceEnd = sourceAtLast ? last : first, farEnd = sourceAtLast ? first : last;
        if (PanelSpot(trench.runFrom, fromShed, sourceEnd, out Vector3 sourcePanel, out float sourceYaw))
        {
            Riser(run, t, sourceEnd, sourcePanel, sourceYaw);
            if (fromShed)
                MainPanel(run, sourcePanel, sourceYaw, trench.id);
            else
                FeedBreaker(run, sourcePanel, sourceYaw, trench.id);
        }
        if (PanelSpot(trench.runTo, false, farEnd, out Vector3 panel, out float yaw))
            Riser(run, t, farEnd, panel, yaw);
    }

    // A run fed from a building's panel: its breaker (a small switch box for now) just under that panel, where the riser comes in. E on it pulls the
    // wire, then flips the fed building's breaker (PanelSwitch, as the shed's main panel).
    static void FeedBreaker(Transform run, Vector3 panelBottom, float yaw, int trenchId)
    {
        GameObject box = GameObject.CreatePrimitive(PrimitiveType.Cube);
        box.name = "Feed Breaker";
        box.transform.SetParent(run, false);
        Vector3 size = new Vector3(0.12f, 0.16f, 0.08f);
        box.transform.localScale = size;
        box.GetComponent<Renderer>().material.color = Steel;
        Quaternion turn = Quaternion.Euler(0f, yaw, 0f);
        box.transform.SetPositionAndRotation(panelBottom + Vector3.down * (size.y / 2f + 0.04f) + turn * Vector3.forward * (size.z / 2f) + turn * Vector3.right * 0.08f, turn);
        PanelSwitch sw = box.AddComponent<PanelSwitch>();
        sw.mainPanel = true;
        sw.trenchId = trenchId;
    }

    // Where a run's end goes into a panel: the building's fitted panel (its bottom), or the Power Shed's main panel on the wall nearest the trench's end.
    static bool PanelSpot(int pileId, bool mainPanel, Vector3 near, out Vector3 at, out float yaw)
    {
        at = Vector3.zero;
        yaw = 0f;
        if (pileId == 0)
            return false;
        if (!mainPanel)
        {
            PanelFit fit = PowerManager.Instance != null ? PowerManager.Instance.PanelOf(pileId) : null;
            if (fit == null)
                return false;
            Vector3 size = PanelViews.SizeOf((UtilityRules.Mount)fit.mount);
            at = new Vector3(fit.x, fit.y - size.y / 2f, fit.z);
            yaw = fit.yaw;
            return true;
        }
        var box = PowerManager.BoxOf(pileId);
        if (!box.exists)
            return false;
        var spot = UtilityRules.Spot(box.centre.x, box.centre.z, box.half.x, box.half.z, box.yaw, near.x, near.z, UtilityRules.Mount.Outdoor);
        Vector3 main = PanelViews.SizeOf(UtilityRules.Mount.Outdoor);
        at = new Vector3(spot.x, box.centre.y - box.half.y + spot.height - main.y / 2f, spot.z);
        yaw = spot.yaw;
        return true;
    }

    // The Power Shed's main panel where this run comes in, on the shed's wall over the riser: E pulls the wire in, then flips the run's breaker
    // (PanelSwitch). The outdoor panel's swap point until the main panel has its own model.
    static void MainPanel(Transform run, Vector3 bottom, float yaw, int trenchId)
    {
        var m = UtilityRules.Mount.Outdoor;
        Vector3 size = PanelViews.SizeOf(m);
        GameObject art = Resources.Load<GameObject>(PanelViews.OutdoorArt);
        GameObject box;
        if (art != null)
            box = Instantiate(art, run);
        else
        {
            box = GameObject.CreatePrimitive(PrimitiveType.Cube);
            box.transform.SetParent(run, false);
            box.transform.localScale = size;
            box.GetComponent<Renderer>().material.color = Steel;
        }
        box.name = "Main Panel";
        PanelViews.Place(box.transform, m, bottom + Vector3.up * (size.y / 2f), yaw);
        if (box.GetComponentInChildren<Collider>() == null)
            box.AddComponent<BoxCollider>();
        PanelSwitch sw = box.AddComponent<PanelSwitch>();
        sw.mainPanel = true;
        sw.trenchId = trenchId;
    }

    // From the trench's end on the ground: the sweep turning up, along the ground to the foot of the wall under the panel, and up a strut rail into it.
    static void Riser(Transform run, Terrain t, Vector3 trenchEnd, Vector3 panelBottom, float yaw)
    {
        Vector3 foot = Ground(t, panelBottom.x, panelBottom.z);
        Vector3 toWall = foot - trenchEnd;
        toWall.y = 0f;
        // The sweep: its long 90 at the trench's end, turning from along the trench floor to straight up.
        GameObject sweepArt = Resources.Load<GameObject>(SweepArt);
        if (sweepArt != null)
        {
            Quaternion face = toWall.sqrMagnitude > 1e-4f ? Quaternion.LookRotation(toWall.normalized) : Quaternion.identity;
            Instantiate(sweepArt, foot + Vector3.down * 0.25f, face, run).name = "Conduit Sweep";
        }
        else
        {
            Pipe(run, trenchEnd + Vector3.down * 0.25f, foot + Vector3.down * 0.15f, null);
            Pipe(run, foot + Vector3.down * 0.15f, foot + Vector3.up * 0.1f, null);
        }
        // Up the wall into the panel, on a strut rail 2 cm out from the wall behind it.
        if (panelBottom.y > foot.y + 0.1f)
        {
            Pipe(run, foot + Vector3.up * 0.1f, panelBottom, ConduitArt);
            Vector3 back = Quaternion.Euler(0f, yaw, 0f) * Vector3.back * 0.03f;
            Vector3 a = foot + Vector3.up * 0.2f + back, b = panelBottom + Vector3.down * 0.05f + back;
            GameObject strutArt = Resources.Load<GameObject>(StrutArt);
            GameObject strut;
            if (strutArt != null)
                strut = Instantiate(strutArt, (a + b) / 2f, Quaternion.Euler(0f, yaw, 0f), run);
            else
            {
                strut = GameObject.CreatePrimitive(PrimitiveType.Cube);
                strut.transform.SetParent(run, false);
                strut.transform.SetPositionAndRotation((a + b) / 2f, Quaternion.Euler(0f, yaw, 0f));
                strut.transform.localScale = new Vector3(0.041f, 1f, 0.021f);
                Destroy(strut.GetComponent<Collider>());
                strut.GetComponent<Renderer>().material.color = Steel;
            }
            strut.name = "Strut Rail";
            strut.transform.localScale = new Vector3(strut.transform.localScale.x, Vector3.Distance(a, b), strut.transform.localScale.z);
        }
    }

    // A length of conduit from a to b: the swap-point stick stretched to length, or a grey cylinder.
    static void Pipe(Transform parent, Vector3 a, Vector3 b, string art)
    {
        float length = Vector3.Distance(a, b);
        if (length < 0.005f)
            return;
        Quaternion along = Quaternion.FromToRotation(Vector3.up, (b - a) / length);
        GameObject model = art != null ? Resources.Load<GameObject>(art) : null;
        GameObject piece;
        if (model != null)
        {
            piece = Instantiate(model, (a + b) / 2f, along, parent);
            piece.transform.localScale = new Vector3(1f, length, 1f);
        }
        else
        {
            piece = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            piece.transform.SetParent(parent, false);
            piece.transform.SetPositionAndRotation((a + b) / 2f, along);
            piece.transform.localScale = new Vector3(ConduitRadius * 2f, length / 2f, ConduitRadius * 2f);
            Destroy(piece.GetComponent<Collider>());
            piece.GetComponent<Renderer>().material.color = Pvc;
        }
        piece.name = "Conduit";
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

// A trench's stake (Playtest A, Mike 2026-12-27): with the trench dug and the building's panel fitted, E lays the conduit and both sweeps, connected
// into the two panels (the wire is then pulled at either panel: PanelSwitch). Otherwise E tells how far along the trench is and what comes next.
// R with the Hammer takes up a trench none of which is dug yet. The Shovel's R on the trench fills it, as before.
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
            Earthworks works = Earthworks.Instance;
            if (t.Kind == TrenchRules.Kind.Pipe)
                return PipePromptFor(t.piped, t.piped ? WaterRules.PipeLaid : works.PipeLayProblem(t.id), Earthworks.NameOf != null ? Earthworks.NameOf(t.plannedTo) : "fitting");
            bool laid = t.laid == "conduit";
            return PromptFor(t.Kind, laid, t.wired, laid ? UtilityRules.Laid : works.LayProblem(t.id), TargetName(works, t));
        }
    }

    // The building the trench's far end joins, by name (for the prompt).
    static string TargetName(Earthworks works, TrenchSave t)
    {
        int target = t.runTo;
        if (target == 0)
            works.RunEnds(t, out _, out target);
        target = Mathf.Abs(target);
        return target != 0 && Earthworks.NameOf != null ? Earthworks.NameOf(target) : "building";
    }

    // The stake lays the conduit; the wire is pulled at either panel (Mike: "we should click on the either panel to pull in the wire").
    public static string PromptFor(TrenchRules.Kind kind, bool laid, bool wired, string layProblem, string target)
    {
        if (!laid && layProblem == null)
            return $"Lay conduit and sweeps to the {target}";
        string label = kind == TrenchRules.Kind.Pipe ? "Trench stake (pipe, 1.0 m)" : "Trench stake (cable, 0.6 m)";
        // Dug but the conduit can't go in: say why on the stake itself (Playtest A: the reason only came on E, and the trench was filled empty).
        bool tells = !laid && layProblem != UtilityRules.TrenchNotDug && kind == TrenchRules.Kind.Cable;
        return tells ? $"{label}: {layProblem}" : label;
    }

    // A pipe trench's stake (water pipe in trenches, 2026-12-29): E lays the pipe once it is dug; otherwise it says what stands in the way.
    public static string PipePromptFor(bool piped, string problem, string target)
    {
        if (!piped && problem == null)
            return $"Lay the pipe to the {target}";
        const string label = "Trench stake (pipe, 1.0 m)";
        return !piped && problem != UtilityRules.TrenchNotDug ? $"{label}: {problem}" : label;
    }

    public static string PipeStatusFor(float totalMetres, float dugMetres, float filledMetres, bool piped, string target)
    {
        string head = $"Pipe trench to the {target}, {totalMetres:0} m";
        string fillPart = filledMetres > 0.01f ? $"; {filledMetres:0} of {totalMetres:0} m filled" : "";
        if (dugMetres <= 0.01f)
            return $"{head}, not dug yet. Dig it with the Shovel: hold click on the line, a metre at a time.";
        if (dugMetres < totalMetres - 0.01f)
            return $"{head}: {dugMetres:0} of {totalMetres:0} m dug. Keep digging with the Shovel.";
        if (!piped)
            return $"{head}, all dug{fillPart}. Next: E on a stake lays the PEX and a {WaterRules.FittingsKitName}.";
        if (filledMetres < totalMetres - 0.01f)
            return $"{head}, pipe laid{fillPart}. Next: fill it with the Shovel (R) and the water runs.";
        return $"{head}, pipe laid and filled: the water runs.";
    }

    public bool CanInteract(PlayerController player) => Trench != null;

    public void Interact(PlayerController player)
    {
        TrenchSave t = Trench;
        Earthworks works = Earthworks.Instance;
        if (t == null || works == null)
            return;
        if (t.Kind == TrenchRules.Kind.Pipe)
        {
            InteractPipe(t, works);
            return;
        }
        bool laid = t.laid == "conduit";
        string why;
        if (!laid && works.LayProblem(t.id) == null)
        {
            if (works.LayConduit(t.id, out why))
                ToolStatus.Flash(UtilityRules.Laid, 5f);
            else
                ToolStatus.Flash(why, 3f);
            return;
        }
        List<TrenchRules.Stretch> stretches = TrenchRules.Stretches(t.Points);
        float dug = 0f, filled = 0f;
        for (int i = 0; i < stretches.Count && i < t.dug.Count; i++)
        {
            if (t.dug[i])
                dug += stretches[i].length;
            if (t.filled[i])
                filled += stretches[i].length;
        }
        string status = StatusFor(t.Kind == TrenchRules.Kind.Pipe ? "pipe" : "cable", TrenchRules.Length(t.Points), dug, filled, laid, t.wired);
        // What stands in the way of the next step, when something does (a panel to fit, parts short, the wrong ends).
        string blocker = !laid ? works.LayProblem(t.id) : !t.wired ? works.PullProblem(t.id) : null;
        if (blocker != null && blocker != UtilityRules.TrenchNotDug && dug >= TrenchRules.Length(t.Points) - 0.01f)
            status += "\n(" + blocker + ")";
        ToolStatus.Flash(status, 6f);
    }

    void InteractPipe(TrenchSave t, Earthworks works)
    {
        if (!t.piped && works.PipeLayProblem(t.id) == null)
        {
            ToolStatus.Flash(works.LayPipe(t.id, out string why) ? WaterRules.PipeLaid : why, 4f);
            return;
        }
        List<TrenchRules.Stretch> stretches = TrenchRules.Stretches(t.Points);
        float dug = 0f, filled = 0f;
        for (int i = 0; i < stretches.Count && i < t.dug.Count; i++)
        {
            if (t.dug[i])
                dug += stretches[i].length;
            if (t.filled[i])
                filled += stretches[i].length;
        }
        float total = TrenchRules.Length(t.Points);
        string status = PipeStatusFor(total, dug, filled, t.piped, Earthworks.NameOf != null ? Earthworks.NameOf(t.plannedTo) : "fitting");
        string blocker = t.piped ? null : works.PipeLayProblem(t.id);
        if (blocker != null && blocker != UtilityRules.TrenchNotDug && dug >= total - 0.01f)
            status += "\n(" + blocker + ")";
        ToolStatus.Flash(status, 6f);
    }

    public static string StatusFor(string kind, float totalMetres, float dugMetres, float filledMetres, bool laid, bool wired)
    {
        string head = $"{char.ToUpperInvariant(kind[0])}{kind.Substring(1)} trench, {totalMetres:0} m";
        string fillPart = filledMetres > 0.01f ? $"; {filledMetres:0} of {totalMetres:0} m filled" : "";
        if (dugMetres <= 0.01f)
            return $"{head}, not dug yet. Dig it with the Shovel: hold click on the line, a metre at a time.";
        if (dugMetres < totalMetres - 0.01f)
            return $"{head}: {dugMetres:0} of {totalMetres:0} m dug. Keep digging with the Shovel.";
        if (!laid)
            return filledMetres > 0.01f
                ? $"{head}, all dug{fillPart}."
                : $"{head}, all dug. Next: fit the building's panel if it has none (Build, Power), then E on a stake lays the conduit and sweeps into the two panels.";
        if (!wired)
            return $"{head}, conduit and sweeps laid and connected{fillPart}. Next: E on either panel to pull the wire.";
        if (filledMetres < totalMetres - 0.01f)
            return $"{head}, wired{fillPart}. Next: fill it with the Shovel (R), then turn on the breaker at both panels.";
        return $"{head}, wired and filled. Turn on the breaker at both panels for power.";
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
