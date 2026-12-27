using System;
using System.Collections.Generic;
using UnityEngine;

// Terrain digging (2026-12-24, docs/superpowers/specs/2026-12-24-terrain-digging-design.md; Mike: "recess into the ground"). The holes dug buildings cut in
// the property's terrain. Every dug kind's pile (a Root Cellar Site once its first Shovel blow lands, a finished Root Cellar) opens its cut's hole cells on
// the play-time terrain copy (RuntimeTerrain, so the TerrainData asset never changes); when the pile goes, the ground closes again. Nothing is saved: the
// cuts are worked out from the saved piles whenever WoodManager reports a change or a load (Reconcile). The dug-out itself (walls, floor, steps) is the
// building's own drawing; GroundCutRules has the shapes.
public class GroundCuts : MonoBehaviour
{
    public static GroundCuts Instance { get; private set; }

    // The kinds that dig into the ground, and their cut's shape. Only the cellar this round (the saw pit, tanning vat and well come later).
    public static readonly int[] DugKinds = { (int)PileKind.RootCellarSite, (int)PileKind.RootCellar, (int)PileKind.SawPitSite, (int)PileKind.SawPit, (int)PileKind.TanningVatSite, (int)PileKind.TanningVat, (int)PileKind.WellSite, (int)PileKind.Well };

    public static string ShapeOf(PileKind kind) =>
        kind == PileKind.RootCellarSite || kind == PileKind.RootCellar ? GroundCutRules.RootCellarShape
        : kind == PileKind.SawPitSite || kind == PileKind.SawPit ? GroundCutRules.SawPitShape
        : kind == PileKind.TanningVatSite || kind == PileKind.TanningVat ? GroundCutRules.TanningVatShape
        : kind == PileKind.WellSite || kind == PileKind.Well ? GroundCutRules.WellShape // the well's shaft (2026-12-26); never the Drilled Well
        : null;

    // A site still being dug (its floor at its dig depth), not a finished building.
    public static bool IsDigSite(PileKind kind) => kind == PileKind.RootCellarSite || kind == PileKind.SawPitSite || kind == PileKind.TanningVatSite || kind == PileKind.WellSite;

    // The play-time terrain data the holes go on (tests give their own copy).
    public static Func<Terrain, TerrainData> DataOf = RuntimeTerrain.Data;

    [Tooltip("The terrain to cut; the active terrain when left empty.")]
    public Terrain terrain;

    // Raised whenever the open cuts change, for what lives on the ground (grass, forage) to hide or show itself.
    public event Action CutsChanged;

    struct Cut
    {
        public int pileId;
        public Vector3 origin;
        public float yaw;
        public string shape;
        public bool site;       // a site being dug: its floor is at its dig depth; a finished cellar's is its steps and room
        public float progress;
        public float fullDepth; // how deep it goes when done: one depth per shape, a well's its own depth to water (GroundCutRules.FullDepth)
        public CutRect[] rects; // the hole's (grown by the margin)
        public CutRect[] dug;   // the dug-out's own (what is inside the cut)
        public CutRect apron;   // what the building covers on the ground (the dirt ring and all inside it)
        public Func<float, float> floorY; // a cut from outside the piles (a trench stretch): its floor below origin.y along local Z; null for a pile's
    }

    // A cut from outside the piles (trenches, 2026-12-27: Earthworks' dug stretches), in its own space as a pile's is: the hole rects, the dug-out, the
    // apron over the hole's edge, and its floor's height below origin.y along local Z (0 or less), so a sloped end can be walked.
    public struct ExternalCut
    {
        public Vector3 origin;
        public float yaw;
        public CutRect[] rects;
        public CutRect[] dug;
        public CutRect apron;
        public Func<float, float> floorY;
    }

    readonly Dictionary<string, List<ExternalCut>> external = new Dictionary<string, List<ExternalCut>>();

    // Replaces all of one owner's outside cuts (an empty list closes them); they open with the next Reconcile.
    public void SetExternal(string owner, IReadOnlyList<ExternalCut> list)
    {
        if (list == null || list.Count == 0)
            external.Remove(owner);
        else
            external[owner] = new List<ExternalCut>(list);
        dirty = true;
    }

    readonly List<Cut> cuts = new List<Cut>();
    readonly HashSet<(int x, int z)> open = new HashSet<(int x, int z)>();
    bool dirty = true;
    WoodManager wood;
    TerrainData written; // the terrain copy the open cells are on

    public IReadOnlyCollection<(int x, int z)> OpenCells => open;
    public int OpenCutCount => cuts.Count;

    void Awake()
    {
        if (Instance == null)
            Instance = this;
    }

    void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
        Unhook();
    }

    void Start() => Hook();

    void Hook()
    {
        if (wood != null || WoodManager.Instance == null)
            return;
        wood = WoodManager.Instance;
        wood.PileChanged += OnPileChanged;
        wood.Restored += OnRestored;
        dirty = true;
    }

    void Unhook()
    {
        if (wood == null)
            return;
        wood.PileChanged -= OnPileChanged;
        wood.Restored -= OnRestored;
        wood = null;
    }

    void OnPileChanged(WoodPileState pile)
    {
        if (pile == null || ShapeOf(pile.kind) != null || cuts.Exists(c => c.pileId == pile.id))
            dirty = true;
    }

    void OnRestored()
    {
        dirty = true;
        Reconcile();
        PutPlayerOutsideCellars(FindFirstObjectByType<PlayerController>());
    }

    // A save from before the cellars were sunk can have the homesteader standing in the old ground-level room, now over the steps or the room 1.8 m
    // down: one standing in a finished cellar's footprint above its floor is put on the grass 1 m outside its door, facing out.
    void PutPlayerOutsideCellars(PlayerController player)
    {
        if (player == null)
            return;
        Vector3 at = player.transform.position;
        foreach (Cut c in cuts)
        {
            if (c.site || c.shape != GroundCutRules.RootCellarShape)
                continue;
            GroundCutRules.ToLocal(at.x, at.z, c.origin.x, c.origin.z, c.yaw, out float localX, out float localZ);
            if (!RootCellarRules.IsInside(localX, localZ) || at.y < c.origin.y + RootCellarRules.FloorYAt(localZ) + 0.5f)
                continue;
            GroundCutRules.ToWorld(0f, RootCellarRules.DoorFaceZ + 1f, c.origin.x, c.origin.z, c.yaw, out float x, out float z);
            var outside = new Vector3(x, c.origin.y, z);
            Terrain t = terrain != null ? terrain : Terrain.activeTerrain;
            if (t != null)
                outside.y = t.SampleHeight(outside) + t.transform.position.y;
            player.Teleport(outside + Vector3.up * 0.05f, c.yaw);
            return;
        }
    }

    void LateUpdate()
    {
        if (wood == null)
            Hook();
        if (dirty)
            Reconcile();
    }

    // The cuts from WoodManager's piles.
    public void Reconcile()
    {
        if (WoodManager.Instance == null)
            return;
        Reconcile(WoodManager.Instance.Piles);
    }

    // The cuts from these piles: every dug kind's pile that is dug at all, or finished. Only the hole cells that change are written.
    public void Reconcile(IReadOnlyList<WoodPileState> piles) => Reconcile((IEnumerable<WoodPileState>)piles);

    public void Reconcile(List<WoodPileState> piles) => Reconcile((IEnumerable<WoodPileState>)piles);

    public void Reconcile(IEnumerable<WoodPileState> piles)
    {
        dirty = false;
        cuts.Clear();
        if (piles != null)
            foreach (WoodPileState pile in piles)
            {
                string shape = pile != null ? ShapeOf(pile.kind) : null;
                if (shape == null)
                    continue;
                bool site = IsDigSite(pile.kind);
                if (site && pile.digProgress <= 0f)
                    continue; // marked out, not dug yet
                cuts.Add(new Cut { pileId = pile.id, origin = pile.position, yaw = pile.yaw, shape = shape, site = site, progress = site ? pile.digProgress : 1f, fullDepth = GroundCutRules.FullDepth(shape, pile.depthToWater),
                                   rects = GroundCutRules.HoleRects(shape), dug = GroundCutRules.DugRects(shape), apron = GroundCutRules.ApronRect(shape) });
            }
        foreach (List<ExternalCut> owned in external.Values)
            foreach (ExternalCut e in owned)
                cuts.Add(new Cut { pileId = -1, origin = e.origin, yaw = e.yaw, shape = "external", site = false, progress = 1f, rects = e.rects, dug = e.dug, apron = e.apron, floorY = e.floorY });
        HideWhatLivesInCuts();

        Terrain t = terrain != null ? terrain : Terrain.activeTerrain;
        if (t == null)
            return;
        TerrainData data = DataOf(t);
        if (data != written)
        {
            open.Clear(); // a new world (a load, a new game): its terrain copy starts with no holes
            written = data;
        }
        int res = data.holesResolution;
        float cell = data.size.x / res;
        Vector3 corner = t.transform.position;
        var wanted = new HashSet<(int x, int z)>();
        foreach (Cut c in cuts)
            foreach ((int x, int z) cellIndex in GroundCutRules.Cells(c.rects, c.origin.x, c.origin.z, c.yaw, corner.x, corner.z, cell, res))
                wanted.Add(cellIndex);

        var changed = new List<(int x, int z)>();
        foreach ((int x, int z) c in wanted)
            if (!open.Contains(c))
                changed.Add(c);
        bool closing = false;
        foreach ((int x, int z) c in open)
            if (!wanted.Contains(c))
            {
                changed.Add(c);
                closing = true;
            }
        if (changed.Count == 0)
            return;

        int x0 = int.MaxValue, x1 = int.MinValue, z0 = int.MaxValue, z1 = int.MinValue;
        foreach ((int x, int z) c in changed)
        {
            x0 = Math.Min(x0, c.x); x1 = Math.Max(x1, c.x);
            z0 = Math.Min(z0, c.z); z1 = Math.Max(z1, c.z);
        }
        bool[,] block = data.GetHoles(x0, z0, x1 - x0 + 1, z1 - z0 + 1); // [z, x]; true is solid ground
        foreach ((int x, int z) c in changed)
            block[c.z - z0, c.x - x0] = !wanted.Contains(c);
        data.SetHoles(x0, z0, block);

        open.Clear();
        open.UnionWith(wanted);
        if (closing)
            LiftPlayerOut(t);
        CutsChanged?.Invoke();
    }

    // Whether a point is over an open cut's dug-out (its passage, room or pit).
    public bool IsInsideCut(Vector3 world)
    {
        foreach (Cut c in cuts)
            if (Near(c, world) && Inside(c, world, out _, out _))
                return true;
        return false;
    }

    // Whether a point is on ground an open cut covers: its dug-out or the dirt ring round it (or, for a cellar, under its mound).
    public bool IsCovered(Vector3 world)
    {
        foreach (Cut c in cuts)
        {
            if (!Near(c, world))
                continue;
            GroundCutRules.ToLocal(world.x, world.z, c.origin.x, c.origin.z, c.yaw, out float localX, out float localZ);
            if (c.apron.Contains(localX, localZ))
                return true;
        }
        return false;
    }

    // For what walks (wild animals, rabbits, the cart): a step into an open cut's dug-out isn't taken. False, and cheap, when no cut is open.
    public static bool Blocks(Vector3 world) => Instance != null && Instance.cuts.Count > 0 && Instance.IsInsideCut(world);

    // For picking where a free-range bird or goat goes: not anywhere an open cut covers.
    public static bool Covers(Vector3 world) => Instance != null && Instance.cuts.Count > 0 && Instance.IsCovered(world);

    // A cheap first test: within reach of the cut's origin at all.
    static bool Near(Cut c, Vector3 world)
    {
        // The apron's farthest corner (a sunken Saw Pit's rim reaches further than the cellar's ReachMetres), and a little.
        float ax = Mathf.Max(-c.apron.minX, c.apron.maxX), az = Mathf.Max(-c.apron.minZ, c.apron.maxZ);
        float dx = world.x - c.origin.x, dz = world.z - c.origin.z, reach = Mathf.Max(RootCellarRules.ReachMetres, Mathf.Sqrt(ax * ax + az * az)) + 0.5f;
        return dx * dx + dz * dz <= reach * reach;
    }

    // What lives on the ground (tall grass, forage, loose stones) is put away while a cut covers it, and only what this put away comes back when the cut
    // closes: grass the homesteader already cut stays cut. A load makes a new world, so what was put away then is simply gone (null) and forgotten.
    readonly List<GameObject> putAway = new List<GameObject>();

    void HideWhatLivesInCuts()
    {
        for (int i = putAway.Count - 1; i >= 0; i--)
        {
            GameObject go = putAway[i];
            if (go == null)
                putAway.RemoveAt(i);
            else if (!IsCovered(go.transform.position))
            {
                go.SetActive(true);
                putAway.RemoveAt(i);
            }
        }
        if (cuts.Count == 0)
            return;
        PutAway(FindObjectsByType<TallGrass>(FindObjectsInactive.Exclude, FindObjectsSortMode.None));
        PutAway(FindObjectsByType<ForageNode>(FindObjectsInactive.Exclude, FindObjectsSortMode.None));
        PutAway(FindObjectsByType<LooseStone>(FindObjectsInactive.Exclude, FindObjectsSortMode.None));
    }

    void PutAway<T>(T[] found) where T : Component
    {
        foreach (T thing in found)
            if (thing != null && thing.gameObject.activeSelf && IsCovered(thing.transform.position))
            {
                thing.gameObject.SetActive(false);
                putAway.Add(thing.gameObject);
            }
    }

    // The ground's height at a point: the terrain outside the cuts; inside one, its floor (a site's pit at its dig depth, a cellar's steps or room).
    public float GroundY(Vector3 world)
    {
        foreach (Cut c in cuts)
            if (Inside(c, world, out _, out float localZ))
                return c.floorY != null ? c.origin.y + c.floorY(localZ) : c.site
                    ? c.origin.y - GroundCutRules.DepthAt(c.progress, c.fullDepth)
                    : c.shape == GroundCutRules.RootCellarShape ? c.origin.y + RootCellarRules.FloorYAt(localZ) : c.origin.y - c.fullDepth;
        Terrain t = terrain != null ? terrain : Terrain.activeTerrain;
        return t != null ? t.SampleHeight(world) + t.transform.position.y : world.y;
    }

    static bool Inside(Cut c, Vector3 world, out float localX, out float localZ)
    {
        GroundCutRules.ToLocal(world.x, world.z, c.origin.x, c.origin.z, c.yaw, out localX, out localZ);
        foreach (CutRect r in c.dug)
            if (r.Contains(localX, localZ))
                return true;
        return false;
    }

    // A point under the ground and not over an open cut is brought back up to it (the ground closed over it); anything else stays where it is.
    public static Vector3 LiftOut(Vector3 world, float groundY, bool insideOpenCut)
    {
        if (insideOpenCut || world.y >= groundY)
            return world;
        return new Vector3(world.x, groundY + 0.05f, world.z);
    }

    // When a cut closes with the homesteader down in it, they come back up onto the grass.
    void LiftPlayerOut(Terrain t)
    {
        PlayerController player = FindFirstObjectByType<PlayerController>();
        if (player == null)
            return;
        Vector3 at = player.transform.position;
        float ground = t.SampleHeight(at) + t.transform.position.y;
        Vector3 lifted = LiftOut(at, ground - 0.3f, IsInsideCut(at));
        if (lifted != at)
            player.Teleport(new Vector3(at.x, ground + 0.05f, at.z), player.transform.eulerAngles.y);
    }
}
