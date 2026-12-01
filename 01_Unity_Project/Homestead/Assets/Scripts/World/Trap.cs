using UnityEngine;

// A placed Rabbit Snare, Box Trap or Fish Trap (TrapManager owns its state). Looking at it shows what it is, how good
// the spot is and its condition; E checks it — taking any catch — or baits an empty Box Trap, and R repairs a worn
// trap or picks it back up. A caught animal or fish shows in the trap until it's checked.
public class Trap : MonoBehaviour, IInteractable, ISecondaryInteractable
{
    [Tooltip("Shown while there's a catch waiting.")]
    [SerializeField] GameObject catchVisual;
    [Tooltip("Shown while a Box Trap is baited.")]
    [SerializeField] GameObject baitVisual;
    [Tooltip("Tilted over when the trap is broken.")]
    [SerializeField] Transform body;

    TrapState state;
    Quaternion bodyRest = Quaternion.identity;

    // The art (Mike, 2026-11-15): a prefab at Resources/Art/trap_<item id> replaces the primitive Body. Its children, found by name, take over:
    // "Body" (tilted when broken), "Catch" (shown with a catch), "Bait" (shown while baited) and "State_Set" (shown while set, hidden with a
    // catch: the Box Trap's raised door). Any of them the art lacks stays the prefab's own. Without the art nothing changes.
    public const string ArtPrefix = "Art/trap_";
    public const string ArtBodyName = "Body", ArtCatchName = "Catch", ArtBaitName = "Bait", ArtSetName = "State_Set";
    public const float ColliderPadding = 0.02f, ColliderMinSize = 0.25f;
    GameObject setVisual;
    bool artChecked;

    // A snared rabbit or squirrel (Mike, 2026-12-01: "change the snare catch art with the dead squirrel and rabbits"): the wild animal's own dead pose
    // (Pose_Dead of Resources/Art/animal_<catch>) lies with its head in the noose, in place of the plain catch shape. Without that art, the old catch shows.
    public static readonly Vector3 SnareNoose = new Vector3(0.25f, 0f, 0.19f);
    public const float DeadBodyReach = 0.16f; // how far behind the noose the body's centre lies, before it is slid into place
    public const float DeadHeadInNoose = 0.11f; // how far the body's box reaches past the noose toward the stake (its box is bigger than the body, so the head lands in the loop)
    GameObject deadCatch;
    string deadId;
    // With a catch the standing noose is hidden and the cord is drawn from the stake to a loop drawn tight round the animal's neck.
    public const string ArtCordName = "Snare_Cord";
    public static readonly Vector3 CordTie = new Vector3(0f, 0.03f, 0f); // where the cord leaves the stake
    public const float CordRadius = 0.0025f;
    Renderer standingCord;
    GameObject tightCord;

    public TrapState State => state;

    void Awake()
    {
        if (body != null)
            bodyRest = body.localRotation;
    }

    public void Bind(TrapState trapState)
    {
        state = trapState;
        if (!artChecked)
            UseArt();
        Refresh();
    }

    void UseArt()
    {
        artChecked = true;
        GameObject prefab = Resources.Load<GameObject>(ArtPrefix + TrapManager.ItemFor(state.type));
        if (prefab == null)
            return;

        GameObject art = Instantiate(prefab, transform, false);
        art.name = "Art";
        foreach (Collider c in art.GetComponentsInChildren<Collider>(true))
            Destroy(c);

        Transform artCatch = FindDeep(art.transform, ArtCatchName);
        if (artCatch != null)
        {
            if (catchVisual != null)
                catchVisual.SetActive(false);
            catchVisual = artCatch.gameObject;
        }
        Transform artBait = FindDeep(art.transform, ArtBaitName);
        if (artBait != null)
        {
            if (baitVisual != null)
                baitVisual.SetActive(false);
            baitVisual = artBait.gameObject;
        }
        if (body != null)
            body.gameObject.SetActive(false); // the primitives
        Transform artBody = art.transform.Find(ArtBodyName);
        if (artBody != null)
        {
            body = artBody;
            bodyRest = body.localRotation;
        }
        Transform cord = FindDeep(art.transform, ArtCordName);
        standingCord = cord != null ? cord.GetComponent<Renderer>() : null;
        Transform set = FindDeep(art.transform, ArtSetName);
        setVisual = set != null ? set.gameObject : null;

        FitCollider(art.transform);
    }

    static Transform FindDeep(Transform root, string childName)
    {
        foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
            if (t != root && t.name == childName)
                return t;
        return null;
    }

    // The interaction box fitted round the art (the prefab's own box was sized for the bigger primitives).
    void FitCollider(Transform art)
    {
        var box = GetComponent<BoxCollider>();
        if (box == null)
            return;
        bool any = false;
        Bounds local = default;
        foreach (MeshFilter mf in art.GetComponentsInChildren<MeshFilter>(true))
        {
            if (mf.sharedMesh == null)
                continue;
            Bounds b = mf.sharedMesh.bounds;
            for (int i = 0; i < 8; i++)
            {
                var corner = new Vector3((i & 1) == 0 ? b.min.x : b.max.x, (i & 2) == 0 ? b.min.y : b.max.y, (i & 4) == 0 ? b.min.z : b.max.z);
                Vector3 p = transform.InverseTransformPoint(mf.transform.TransformPoint(corner));
                if (!any) { local = new Bounds(p, Vector3.zero); any = true; }
                else local.Encapsulate(p);
            }
        }
        if (!any)
            return;
        Vector3 size = local.size + Vector3.one * (2f * ColliderPadding);
        box.center = local.center;
        box.size = Vector3.Max(size, Vector3.one * ColliderMinSize);
    }

    public void Refresh()
    {
        if (state == null)
            return;

        bool caught = state.type == TrapType.FishTrap ? state.catchCount > 0
            : state.result == TrapResult.SuccessfulCatch || state.result == TrapResult.SmallCatch;
        bool dead = caught && state.type == TrapType.RabbitSnare && ShowDead(state.catchItem);
        if (!dead && deadCatch != null)
            deadCatch.SetActive(false);
        if (tightCord != null)
            tightCord.SetActive(dead);
        if (standingCord != null)
            standingCord.enabled = !(dead && tightCord != null);
        if (catchVisual != null)
            catchVisual.SetActive(caught && !dead);
        if (setVisual != null)
            setVisual.SetActive(!caught);
        if (baitVisual != null)
            baitVisual.SetActive(!string.IsNullOrEmpty(state.bait));
        if (body != null)
            body.localRotation = state.condition <= 0f ? bodyRest * Quaternion.Euler(0f, 0f, 25f) : bodyRest;
    }

    // Shows the caught animal's dead pose in the noose; false when there is no art for it.
    bool ShowDead(string animal)
    {
        if (animal != "rabbit" && animal != "squirrel")
            return false;
        if (deadCatch != null && deadId == animal)
        {
            deadCatch.SetActive(true);
            return true;
        }
        if (deadCatch != null)
            Destroy(deadCatch);
        deadCatch = null;
        deadId = animal;
        GameObject prefab = Resources.Load<GameObject>("Art/animal_" + animal);
        Transform pose = prefab != null ? prefab.transform.Find("Pose_Dead") : null;
        if (pose == null)
            return false;
        deadCatch = Instantiate(pose.gameObject, transform, false);
        deadCatch.name = "Dead Catch";
        foreach (Collider c in deadCatch.GetComponentsInChildren<Collider>(true))
            Destroy(c);
        foreach (MeshFilter mf in deadCatch.GetComponentsInChildren<MeshFilter>(true))
            if (mf.GetComponent<MeshRenderer>() == null)
                Destroy(mf); // Animal.FitBody's still mesh, not drawn
        PlaceDead(transform, deadCatch.transform);
        deadCatch.SetActive(true);
        if (tightCord != null)
            Destroy(tightCord);
        tightCord = null;
        if (standingCord != null && Neck(deadCatch.transform, out Vector3 neck, out Vector3 along))
        {
            tightCord = new GameObject("Tight Cord");
            tightCord.transform.SetParent(transform, false);
            tightCord.AddComponent<MeshFilter>().sharedMesh = CordMesh(transform.InverseTransformPoint(neck), transform.InverseTransformDirection(along), animal == "rabbit" ? 0.034f : 0.024f);
            tightCord.AddComponent<MeshRenderer>().sharedMaterial = standingCord.sharedMaterial;
        }
        return true;
    }

    // Lays a dead pose (a child of the trap) with its head through the noose and its body along the cord's line, away from the stake.
    public static void PlaceDead(Transform trap, Transform dead)
    {
        // Head in the noose, the body stretched out beyond it, away from the stake.
        Vector3 away = new Vector3(SnareNoose.x, 0f, SnareNoose.z).normalized;
        dead.localPosition = SnareNoose + away * DeadBodyReach;
        dead.localRotation = Quaternion.LookRotation(-away, Vector3.up);
        // Each pose lies a little differently (the squirrel curls to one side): slide it so its body's near end is at the noose and it lies along the cord's line.
        bool any = false;
        Bounds b = default;
        foreach (Renderer r in dead.GetComponentsInChildren<Renderer>())
        {
            if (!any) { b = r.bounds; any = true; }
            else b.Encapsulate(r.bounds);
        }
        if (any)
        {
            Vector3 awayWorld = trap.TransformDirection(away), side = Vector3.Cross(Vector3.up, awayWorld);
            Vector3 noose = trap.TransformPoint(SnareNoose);
            float near = Vector3.Dot(b.center - noose, awayWorld) - Mathf.Abs(Vector3.Dot(b.extents, new Vector3(Mathf.Abs(awayWorld.x), Mathf.Abs(awayWorld.y), Mathf.Abs(awayWorld.z))));
            float across = Vector3.Dot(b.center - noose, side);
            dead.position -= awayWorld * (near + DeadHeadInNoose) + side * across;
        }
    }

    // The neck of a dead pose: a little behind the head bone, toward its parent; and the way the neck runs (toward the head).
    public static bool Neck(Transform pose, out Vector3 neck, out Vector3 along)
    {
        neck = along = Vector3.zero;
        foreach (Transform t in pose.GetComponentsInChildren<Transform>(true))
        {
            if (!t.name.EndsWith("Head") || t.parent == null)
                continue;
            neck = Vector3.Lerp(t.parent.position, t.position, 0.6f);
            along = (t.position - t.parent.position).normalized;
            return along.sqrMagnitude > 0f;
        }
        return false;
    }

    // The cord with a catch (in the trap's own space): from the stake's tie, sagging a little, to a loop pulled tight round the neck.
    public static Mesh CordMesh(Vector3 neck, Vector3 along, float loopRadius)
    {
        var verts = new System.Collections.Generic.List<Vector3>();
        var tris = new System.Collections.Generic.List<int>();
        const int Sides = 6;
        // The run from the stake: a few points along a shallow sag, ending at the loop's near side.
        Vector3 side = Vector3.Cross(along, Vector3.up).sqrMagnitude > 1e-4f ? Vector3.Cross(along, Vector3.up).normalized : Vector3.right;
        Vector3 loopUp = Vector3.Cross(side, along).normalized;
        Vector3 start = CordTie, end = neck + loopUp * loopRadius;
        var path = new System.Collections.Generic.List<Vector3>();
        for (int i = 0; i <= 8; i++)
        {
            float f = i / 8f;
            Vector3 p = Vector3.Lerp(start, end, f);
            p.y = Mathf.Max(0.004f, p.y - Mathf.Sin(f * Mathf.PI) * 0.02f);
            path.Add(p);
        }
        Tube(path, false, Sides, verts, tris);
        // The loop: a ring round the neck, square to it.
        var ring = new System.Collections.Generic.List<Vector3>();
        for (int i = 0; i < 16; i++)
        {
            float a = i / 16f * Mathf.PI * 2f;
            ring.Add(neck + (side * Mathf.Cos(a) + loopUp * Mathf.Sin(a)) * loopRadius);
        }
        Tube(ring, true, Sides, verts, tris);
        var mesh = new Mesh { name = "Snare Cord (caught)" };
        mesh.SetVertices(verts);
        mesh.SetTriangles(tris, 0);
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        return mesh;
    }

    static void Tube(System.Collections.Generic.List<Vector3> path, bool closed, int sides, System.Collections.Generic.List<Vector3> verts, System.Collections.Generic.List<int> tris)
    {
        int n = path.Count, start = verts.Count;
        for (int i = 0; i < n; i++)
        {
            Vector3 dir = (path[closed ? (i + 1) % n : Mathf.Min(i + 1, n - 1)] - path[closed ? (i - 1 + n) % n : Mathf.Max(i - 1, 0)]).normalized;
            Vector3 u = Vector3.Cross(dir, Vector3.up).sqrMagnitude > 1e-4f ? Vector3.Cross(dir, Vector3.up).normalized : Vector3.right;
            Vector3 w = Vector3.Cross(u, dir).normalized;
            for (int s = 0; s < sides; s++)
            {
                float a = s / (float)sides * Mathf.PI * 2f;
                verts.Add(path[i] + (u * Mathf.Cos(a) + w * Mathf.Sin(a)) * CordRadius);
            }
        }
        int rings = closed ? n : n - 1;
        for (int i = 0; i < rings; i++)
        {
            int a0 = start + i * sides, b0 = start + ((i + 1) % n) * sides;
            for (int s = 0; s < sides; s++)
            {
                int s1 = (s + 1) % sides;
                tris.AddRange(new[] { a0 + s, b0 + s, a0 + s1, a0 + s1, b0 + s, b0 + s1 });
            }
        }
    }

    string Name => TrapManager.NameOf(state.type);

    string Details => state.condition <= 0f
        ? "broken"
        : $"{TrapManager.PlacementWord(state.placement)} spot, {Mathf.RoundToInt(state.condition * 100f)}% condition";

    public string InteractionPrompt
    {
        get
        {
            TrapManager traps = TrapManager.Instance;
            if (state == null || traps == null)
                return "";

            if (state.type == TrapType.FishTrap && state.catchCount > 0)
                return $"Check {Name}  — fish in it!";
            if (state.result == TrapResult.SuccessfulCatch || state.result == TrapResult.SmallCatch)
                return $"Check {Name}  — something's caught!";

            if (traps.NeedsBait(state))
            {
                string bait = TrapManager.CarriedBait();
                if (bait != null)
                    return $"Bait {Name}  with {ItemDatabase.Get(bait)?.DisplayName ?? bait}";
                return $"Check {Name}  (unbaited — carry fruit or greens to bait it; {Details})";
            }

            string baitNote = state.type == TrapType.BoxTrap ? $", baited with {ItemDatabase.Get(state.bait)?.DisplayName ?? state.bait}" : "";
            return $"Check {Name}  ({Details}{baitNote})";
        }
    }

    public bool CanInteract(PlayerController player) => state != null && TrapManager.Instance != null;

    public void Interact(PlayerController player)
    {
        TrapManager traps = TrapManager.Instance;
        if (state == null || traps == null)
            return;

        bool caught = state.catchCount > 0 || state.result == TrapResult.SuccessfulCatch || state.result == TrapResult.SmallCatch;
        if (!caught && traps.NeedsBait(state) && traps.Bait(state))
        {
            ToolStatus.Flash($"Baited the {Name}");
            return;
        }

        ToolStatus.Flash(traps.Check(state));
    }

    public string SecondaryPrompt
    {
        get
        {
            TrapManager traps = TrapManager.Instance;
            if (state == null || traps == null)
                return "";
            if (state.condition < 0.7f && traps.CanRepair(state))
                return $"Repair  (1 {ItemDatabase.Get(TrapManager.RepairItem(state.type))?.DisplayName})";
            return $"Pick Up {Name}";
        }
    }

    public void SecondaryInteract(PlayerController player)
    {
        TrapManager traps = TrapManager.Instance;
        if (state == null || traps == null)
            return;

        if (state.condition < 0.7f && traps.Repair(state))
            ToolStatus.Flash($"Repaired the {Name}");
        else if (traps.PickUp(state))
            ToolStatus.Flash($"Picked up the {Name}");
        else
            ToolStatus.Flash("No room to carry it");
    }
}
