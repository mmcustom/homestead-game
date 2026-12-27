using System.Collections.Generic;
using UnityEngine;

// What a laid-out trench looks like (2026-12-27): a stake at each staked point (art swap point Resources/Art/trench_stake, a plain post until
// then) and a string between them a hand above the ground. Rebuilt whenever the trenches change (Earthworks.TrenchesChanged) or the ground moves.
// The dug stretches' walls, floor and ramps are drawn by the trench digging (T8), through GroundCuts' outside cuts.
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

    void MarkDirty() => dirty = true;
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
        }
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

    public void Interact(PlayerController player) { }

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
