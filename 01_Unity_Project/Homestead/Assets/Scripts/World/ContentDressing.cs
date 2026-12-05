using System.Collections.Generic;
using UnityEngine;

// Real art for the materials structures show (Mike, 2026-12-04: "i want real art for everything"; "realistic looking logs and firewood as well as sticks and
// branches, no 2 are alike"). The builders draw delivered and stored materials as primitives: Logs, Firewood and Branches as bark cylinders lying on their side,
// Stone and Lumber as tinted cubes. After a structure is built, Dress finds those primitives and shows real art in each, fitted to the primitive's place:
//   * Logs, Firewood and Branches come from the wood set (Resources/Art/wood_variants, WoodVariantsBuilder): each piece picks its own variant from where it lies,
//     is turned about its length and maybe end for end, and sized a little differently, so no two in a pile are alike. A log or a branch takes a variant
//     near its length, so it is barely stretched.
//   * Stone and Lumber show their item models (Resources/Art/item_stone, item_lumber).
// The primitive itself stays (its renderer off), so counts, positions and everything the code does with the pieces are unchanged; with no art nothing changes.
//   * A bark cylinder (the builder's bark material, no tint) lying within 60 degrees of flat: 0.2 m across or more is a Log, 0.1 to 0.2 m is Firewood, thinner is
//     a Branch (or a stick). Upright bark cylinders are posts and stakes and stay as they are.
//   * A cube tinted exactly the builders' slab grey is Stone; one tinted exactly their lumber colour is Lumber.
public static class ContentDressing
{
    public const string WoodSetArt = "wood_variants", StoneArt = "item_stone", LumberArt = "item_lumber";
    public const string Log = "Log_", Firewood = "Firewood_", Branch = "Branch_";
    public const string DressName = "Dress";
    public static readonly Color SlabColor = new Color(0.42f, 0.41f, 0.39f);
    public static readonly Color LumberColor = new Color(0.62f, 0.47f, 0.3f);

    sealed class Variant
    {
        public Mesh mesh;
        public Material[] materials;
        public float length;
    }

    static readonly Dictionary<string, GameObject> cache = new Dictionary<string, GameObject>();
    static Dictionary<string, List<Variant>> woodSet;
    static MaterialPropertyBlock block;

    static GameObject Art(string id)
    {
        if (!cache.TryGetValue(id, out GameObject prefab))
        {
            prefab = Resources.Load<GameObject>("Art/" + id);
            cache[id] = prefab;
        }
        return prefab;
    }

    static List<Variant> Wood(string kind)
    {
        if (woodSet == null || woodSet.Count == 0)
        {
            woodSet = new Dictionary<string, List<Variant>>();
            GameObject set = Art(WoodSetArt);
            if (set != null)
                foreach (MeshFilter mf in set.GetComponentsInChildren<MeshFilter>(true))
                {
                    var mr = mf.GetComponent<MeshRenderer>();
                    if (mf.sharedMesh == null || mr == null || mf.name.IndexOf('_') < 0)
                        continue;
                    string key = mf.name.Substring(0, mf.name.IndexOf('_') + 1);
                    if (!woodSet.TryGetValue(key, out List<Variant> list))
                        woodSet[key] = list = new List<Variant>();
                    Vector3 s = mf.sharedMesh.bounds.size;
                    list.Add(new Variant { mesh = mf.sharedMesh, materials = mr.sharedMaterials, length = Mathf.Max(s.x, Mathf.Max(s.y, s.z)) });
                }
        }
        return woodSet.TryGetValue(kind, out List<Variant> found) ? found : null;
    }

    // Which kind a primitive stands for (Log_, Firewood_, Branch_, or an item id), or null.
    public static string ItemFor(MeshFilter filter, Material bark)
    {
        if (filter == null || filter.sharedMesh == null)
            return null;
        var renderer = filter.GetComponent<MeshRenderer>();
        if (renderer == null || !renderer.enabled)
            return null;
        string mesh = filter.sharedMesh.name;
        Transform t = filter.transform;
        block ??= new MaterialPropertyBlock();
        renderer.GetPropertyBlock(block);
        bool tinted = !block.isEmpty;
        Color tint = tinted ? block.GetColor("_BaseColor") : Color.white;
        if (mesh == "Cylinder" && !tinted && bark != null && renderer.sharedMaterial == bark)
        {
            float up = Mathf.Abs(Vector3.Dot(t.localRotation * Vector3.up, Vector3.up));
            if (up > 0.5f)
                return null; // standing: a post or a stake
            float across = Mathf.Max(t.localScale.x, t.localScale.z);
            if (across >= 0.2f)
                return Log;
            if (across >= 0.1f)
                return Firewood;
            return Branch;
        }
        if (mesh == "Cube" && tinted)
        {
            if (Same(tint, SlabColor))
                return StoneArt;
            if (Same(tint, LumberColor))
                return LumberArt;
        }
        return null;
    }

    static bool Same(Color a, Color b) => Mathf.Abs(a.r - b.r) < 0.002f && Mathf.Abs(a.g - b.g) < 0.002f && Mathf.Abs(a.b - b.b) < 0.002f;

    // Dresses every matching primitive under parent. Returns how many were dressed.
    public static int Dress(Transform parent, Material bark)
    {
        if (parent == null)
            return 0;
        int dressed = 0;
        foreach (MeshFilter filter in parent.GetComponentsInChildren<MeshFilter>(true))
        {
            if (filter.transform.Find(DressName) != null)
                continue;
            string kind = ItemFor(filter, bark);
            if (kind == null)
                continue;
            var random = new System.Random(Seed(filter.transform));
            if (kind == Log || kind == Firewood || kind == Branch)
            {
                List<Variant> variants = Wood(kind);
                if (variants == null || variants.Count == 0)
                    continue;
                Variant v = Pick(variants, kind != Firewood ? PrimitiveLength(filter) : -1f, random); // logs and branches by length; firewood any of the scanned pieces
                // Logs fit their place (a few per cent wobble across); firewood and branches keep their own shape, sized by length (a branch near its length, so barely).
                bool keepShape = kind != Log;
                float jitter = 1f + ((float)random.NextDouble() - 0.5f) * 0.12f;
                if (Fit(filter, v.mesh, v.materials, keepShape, (float)random.NextDouble() * 360f, random.Next(2) == 0, jitter))
                    dressed++;
            }
            else
            {
                GameObject prefab = Art(kind);
                MeshFilter source = prefab != null ? prefab.GetComponentInChildren<MeshFilter>(true) : null;
                MeshRenderer sourceRenderer = source != null ? source.GetComponent<MeshRenderer>() : null;
                if (source == null || source.sharedMesh == null || sourceRenderer == null)
                    continue;
                if (Fit(filter, source.sharedMesh, sourceRenderer.sharedMaterials, false, kind == StoneArt ? (float)random.NextDouble() * 360f : 0f, random.Next(2) == 0, 1f))
                    dressed++;
            }
        }
        return dressed;
    }

    // The same piece always gets the same look (from where it sits in its structure), and neighbours differ.
    static int Seed(Transform t)
    {
        Vector3 p = t.localPosition;
        unchecked
        {
            int h = 17;
            h = h * 31 + Mathf.RoundToInt(p.x * 1000f);
            h = h * 31 + Mathf.RoundToInt(p.y * 1000f);
            h = h * 31 + Mathf.RoundToInt(p.z * 1000f);
            h = h * 31 + t.GetSiblingIndex();
            if (t.parent != null)
                h = h * 31 + Mathf.RoundToInt(t.parent.position.x * 10f) * 7 + Mathf.RoundToInt(t.parent.position.z * 10f);
            return h;
        }
    }

    static float PrimitiveLength(MeshFilter filter)
    {
        Vector3 s = Vector3.Scale(Unit(filter), Abs(filter.transform.localScale));
        return Mathf.Max(s.x, Mathf.Max(s.y, s.z));
    }

    // A variant: for a wanted length, one of the three nearest in length; otherwise any.
    static Variant Pick(List<Variant> variants, float wantedLength, System.Random random)
    {
        if (wantedLength <= 0f)
            return variants[random.Next(variants.Count)];
        var sorted = new List<Variant>(variants);
        sorted.Sort((a, b) => Mathf.Abs(a.length - wantedLength).CompareTo(Mathf.Abs(b.length - wantedLength)));
        return sorted[random.Next(Mathf.Min(3, sorted.Count))];
    }

    static Vector3 Unit(MeshFilter primitive) => primitive.sharedMesh.name == "Cylinder" ? new Vector3(1f, 2f, 1f) : Vector3.one;

    // Puts the mesh in the primitive's place: the primitive's three sides, longest first, take the mesh's three sides, longest first.
    // keepShape: scale the mesh evenly so its length matches (its own thickness kept); otherwise each side is fitted.
    // roll turns the mesh about its own length first; flip turns it end for end; jitter scales it a little.
    static bool Fit(MeshFilter primitive, Mesh mesh, Material[] materials, bool keepShape, float roll, bool flip, float jitter)
    {
        Transform t = primitive.transform;
        Vector3 unit = Unit(primitive);
        Vector3 parentScale = Abs(t.localScale);
        Vector3 size = Vector3.Scale(unit, parentScale);
        if (size.x <= 0f || size.y <= 0f || size.z <= 0f)
            return false;
        int[] target = Order(size);
        Vector3 meshSize = mesh.bounds.size;
        int[] source = Order(meshSize);
        var columns = new Vector3[3];
        for (int i = 0; i < 3; i++)
            columns[source[i]] = Axis(target[i]);
        if (Vector3.Dot(Vector3.Cross(columns[0], columns[1]), columns[2]) < 0f)
            columns[source[2]] = -columns[source[2]];
        var m = new Matrix4x4();
        m.SetColumn(0, columns[0]);
        m.SetColumn(1, columns[1]);
        m.SetColumn(2, columns[2]);
        m.SetColumn(3, new Vector4(0f, 0f, 0f, 1f));
        Vector3 longAxis = Axis(source[0]), shortAxis = Axis(source[2]);
        Quaternion local = Quaternion.AngleAxis(roll, longAxis);
        if (flip)
            local = Quaternion.AngleAxis(180f, shortAxis) * local;
        // The wanted size along each of the mesh's own axes, in metres.
        Vector3 wanted = Vector3.zero;
        float even = size[target[0]] / Mathf.Max(meshSize[source[0]], 1e-5f) * jitter;
        for (int i = 0; i < 3; i++)
        {
            int s = source[i], p = target[i];
            wanted[s] = keepShape ? meshSize[s] * even : size[p] * (i == 0 ? 1f : jitter);
        }
        // A rolled mesh must stay round to stay inside its place: for a fitted one, its two short sides are made equal first (the primitives are round).
        if (!keepShape)
        {
            float across = (wanted[source[1]] + wanted[source[2]]) * 0.5f;
            wanted[source[1]] = across;
            wanted[source[2]] = across;
        }
        // The dress cancels the primitive's uneven scale; under it the mesh is laid along the primitive's axes, rolled and flipped, then sized in metres.
        var dress = new GameObject(DressName);
        dress.transform.SetParent(t, false);
        dress.transform.localScale = new Vector3(1f / parentScale.x, 1f / parentScale.y, 1f / parentScale.z);
        var holder = new GameObject("Mesh");
        holder.transform.SetParent(dress.transform, false);
        holder.transform.localRotation = m.rotation;
        var rolled = new GameObject("Rolled");
        rolled.transform.SetParent(holder.transform, false);
        rolled.transform.localRotation = local;
        Vector3 scale = new Vector3(wanted.x / Mathf.Max(meshSize.x, 1e-5f), wanted.y / Mathf.Max(meshSize.y, 1e-5f), wanted.z / Mathf.Max(meshSize.z, 1e-5f));
        var piece = new GameObject("Piece");
        piece.transform.SetParent(rolled.transform, false);
        piece.transform.localScale = scale;
        piece.transform.localPosition = -Vector3.Scale(mesh.bounds.center, scale);
        piece.AddComponent<MeshFilter>().sharedMesh = mesh;
        piece.AddComponent<MeshRenderer>().sharedMaterials = materials;
        primitive.GetComponent<MeshRenderer>().enabled = false;
        return true;
    }

    static Vector3 Abs(Vector3 v) => new Vector3(Mathf.Abs(v.x), Mathf.Abs(v.y), Mathf.Abs(v.z));
    static Vector3 Axis(int i) => i == 0 ? Vector3.right : i == 1 ? Vector3.up : Vector3.forward;

    static int[] Order(Vector3 v)
    {
        var order = new List<int> { 0, 1, 2 };
        order.Sort((a, b) => v[b].CompareTo(v[a]));
        return order.ToArray();
    }
}
