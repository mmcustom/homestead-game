using UnityEngine;
using UnityEngine.Rendering.HighDefinition;

// Puts a blueprint piece's art in the world (docs/superpowers/specs/2026-12-11-modular-buildings-design.md): Mike's modular art from
// Resources/Art/Modular/<artId>.prefab (THE SWAP POINT), or a plain box of the piece's fallback size while that art is missing. Unbuilt
// pieces are drawn as see-through ghosts.
public static class BlueprintArt
{
    static readonly Color GhostNext = new Color(0.78f, 0.88f, 1f, 0.35f);   // the step being worked now
    static readonly Color GhostLater = new Color(0.78f, 0.88f, 1f, 0.15f);  // steps still to come
    static readonly Color GhostAimed = new Color(1f, 0.85f, 0.35f, 0.6f);   // the ghost the player is aiming at
    static Material nextMaterial, laterMaterial, aimedMaterial;

    // The warm, stronger ghost a piece shows while the player aims at it (BlueprintPieceView).
    public static Material Highlight
    {
        get
        {
            if (aimedMaterial != null)
                return aimedMaterial;
            Material ghost = Ghost(true);
            if (ghost == null)
                return null;
            aimedMaterial = new Material(ghost) { name = "BlueprintGhostAimed" };
            aimedMaterial.SetColor("_BaseColor", GhostAimed);
            return aimedMaterial;
        }
    }

    public static GameObject Spawn(BlueprintPiece piece, Transform parent)
    {
        GameObject prefab = string.IsNullOrEmpty(piece.artId) ? null : Resources.Load<GameObject>("Art/Modular/" + piece.artId);
        GameObject go;
        if (prefab != null)
        {
            go = Object.Instantiate(prefab, parent, false);
        }
        else
        {
            go = new GameObject(piece.id);
            go.transform.SetParent(parent, false);
            var box = GameObject.CreatePrimitive(PrimitiveType.Cube);
            box.transform.SetParent(go.transform, false);
            box.transform.localPosition = new Vector3(0f, piece.fallbackSize.y / 2f, 0f);
            box.transform.localScale = piece.fallbackSize;
        }
        go.name = piece.id;
        go.transform.localPosition = CabinLayout.RingToLocal(piece.ringPosition);
        go.transform.localRotation = Quaternion.Euler(0f, CabinLayout.RingRotToYaw(piece.ringRotZ), 0f);
        return go;
    }

    public static Material GhostMaterial => Ghost(true);

    // Every renderer under root becomes the see-through ghost: brighter for the step being worked now, fainter for later ones.
    public static void MakeGhost(GameObject root, bool currentStep = true)
    {
        Material ghost = Ghost(currentStep);
        if (ghost == null)
            return;
        foreach (Renderer r in root.GetComponentsInChildren<Renderer>(true))
        {
            var mats = new Material[r.sharedMaterials.Length];
            for (int i = 0; i < mats.Length; i++)
                mats[i] = ghost;
            r.sharedMaterials = mats;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }
    }

    // A see-through HDRP Lit, made the way PlacementGhost makes its own (Resources/PlacementGhost.mat when it is there).
    static Material Ghost(bool next)
    {
        if (next && nextMaterial != null)
            return nextMaterial;
        if (!next && laterMaterial != null)
            return laterMaterial;
        Material template = Resources.Load<Material>("PlacementGhost");
        Material m;
        if (template != null)
        {
            m = new Material(template);
        }
        else
        {
            Shader shader = Shader.Find("HDRP/Lit");
            if (shader == null)
                return null;
            m = new Material(shader);
            m.SetFloat("_SurfaceType", 1f);
            m.SetFloat("_BlendMode", 0f);
            m.SetFloat("_RenderQueueType", 5f);
            m.SetFloat("_ZWrite", 0f);
            m.SetFloat("_AlphaCutoffEnable", 0f);
            m.SetFloat("_Smoothness", 0.1f);
            m.SetFloat("_Metallic", 0f);
            HDMaterial.ValidateMaterial(m);
        }
        m.SetColor("_BaseColor", next ? GhostNext : GhostLater);
        m.name = next ? "BlueprintGhostNext" : "BlueprintGhostLater";
        if (next) nextMaterial = m; else laterMaterial = m;
        return m;
    }
}
