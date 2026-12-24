using System.Collections.Generic;
using UnityEngine;

// The Wall Tool Rack's look (docs/superpowers/specs/2026-12-23-wall-tool-rack-design.md): Mike's rack (Resources/Art/structure_wall_tool_rack),
// then each kind it holds once, in the spot WallRackRules.Layout gives it, as that thing's own model: a tool hung by its grip with its working end
// down (Resources/Art/tool_<id>), the packs, the charger and the pots on the shelf standing (item_<id>, else tool_<id>).
// The rack's frame: x across, y up from the floor, its back at +z (against the wall), the room at -z. The spots are the art's empties named
// Spot_<Hook|Long|Holster|Shelf>_<n> (WallRackRules.SpotName); where the art has none (or no art), Fallback places them.
// Built only when the rack's contents change (WoodPile.Rebuild), never per frame.
public static class WallRackView
{
    const string ArtId = "structure_wall_tool_rack";

    // The most a thing may measure, by its spot: long tools hang tall, hooks take hand tools, holsters the cordless tools, the shelf what sits.
    static float MaxSize(WallRackRules.Spot spot) =>
        spot == WallRackRules.Spot.Long ? 1.6f : spot == WallRackRules.Spot.Hook ? 0.8f : spot == WallRackRules.Spot.Holster ? 0.5f : 0.4f;

    public static void Draw(Transform rack, WoodPileState state, List<GameObject> pieces, BoxCollider box)
    {
        foreach (GameObject piece in pieces)
            if (piece != null)
                Kill(piece);
        pieces.Clear();

        GameObject art = FurnitureView.SpawnArt(PileKind.WallToolRack, rack);
        if (art == null)
            art = Primitive(rack);
        foreach (Collider c in art.GetComponentsInChildren<Collider>(true))
            Kill(c);
        pieces.Add(art);
        if (box != null)
        {
            box.center = new Vector3(0f, WallRackRules.Height / 2f, 0f);
            box.size = new Vector3(WallRackRules.FootX - 0.04f, WallRackRules.Height, WallRackRules.FootZ);
        }

        var kinds = new List<string>();
        foreach (WoodStack stack in state.contents)
            if (stack.count > 0 && !kinds.Contains(stack.itemId))
                kinds.Add(stack.itemId);
        foreach (WallRackRules.Placed p in WallRackRules.Layout(kinds, WoodManager.IsTool))
        {
            GameObject thing = Hang(rack, art.transform, p);
            if (thing != null)
                pieces.Add(thing);
        }
    }

    static GameObject Hang(Transform rack, Transform art, WallRackRules.Placed p)
    {
        bool shelf = p.spot == WallRackRules.Spot.Shelf;
        GameObject prefab = shelf ? ArtSwap.Resolve("item_" + p.itemId) ?? ArtSwap.Resolve("tool_" + p.itemId)
                                  : ArtSwap.Resolve("tool_" + p.itemId) ?? ArtSwap.Resolve("item_" + p.itemId);
        if (prefab == null)
            return null;   // stored, but nothing to draw
        bool toolArt = prefab.name.StartsWith("tool_");
        GameObject thing = Object.Instantiate(prefab, rack, false);
        thing.name = "On Rack " + p.itemId;
        foreach (Collider c in thing.GetComponentsInChildren<Collider>(true))
            Kill(c);
        Show(thing.transform, ArtSwap.StateLit, false);
        Show(thing.transform, ArtSwap.StateUnlit, true);
        Show(thing.transform, "Fill", false);
        // A tool's art has its grip at the origin and its working end along +z: turned so that end hangs straight down, its edge toward the room.
        // On the shelf a thing stands as it was made to stand.
        thing.transform.localRotation = toolArt && !shelf ? Quaternion.Euler(90f, 0f, 0f) : Quaternion.identity;
        thing.transform.localPosition = Vector3.zero;

        if (!LocalBounds(rack, thing, out Bounds b))
            return thing;
        float biggest = Mathf.Max(b.size.x, Mathf.Max(b.size.y, b.size.z));
        float limit = MaxSize(p.spot);
        if (biggest > limit)
        {
            thing.transform.localScale *= limit / biggest;
            LocalBounds(rack, thing, out b);
        }
        Vector3 spot = SpotPosition(rack, art, p);
        // A hung thing never reaches the floor: a long one is shrunk to fit under its hook.
        float room = spot.y - 0.03f;
        if (!shelf && b.size.y > room && room > 0.05f)
        {
            thing.transform.localScale *= room / b.size.y;
            LocalBounds(rack, thing, out b);
        }
        // Hung things: the top of the thing at the hook; on the shelf: its bottom on the board. Front to back, its back against the rack's face.
        float y = shelf ? spot.y - b.min.y : spot.y - b.max.y;
        Vector3 at = new Vector3(spot.x - b.center.x, y, spot.z - b.max.z);
        thing.transform.localPosition += at;
        return thing;
    }

    // Where a spot is, in the rack's space: the art's empty of that name, or the fallback layout.
    static Vector3 SpotPosition(Transform rack, Transform art, WallRackRules.Placed p)
    {
        string name = WallRackRules.SpotName(p.spot, p.index);
        foreach (Transform t in art.GetComponentsInChildren<Transform>(true))
            if (t.name == name)
                return rack.InverseTransformPoint(t.position);
        return Fallback(p.spot, p.index);
    }

    static Vector3 Fallback(WallRackRules.Spot spot, int i)
    {
        WallRackRules.FallbackSpot(spot, i, out float x, out float y, out float z);
        return new Vector3(x, y, z);
    }

    // No art yet: a plain board on two uprights, so the rack still shows and can be aimed at.
    static GameObject Primitive(Transform rack)
    {
        var root = new GameObject("Art");
        root.transform.SetParent(rack, false);
        var board = GameObject.CreatePrimitive(PrimitiveType.Cube);
        board.transform.SetParent(root.transform, false);
        board.transform.localPosition = new Vector3(0f, WallRackRules.Height * 0.55f, WallRackRules.FootZ / 2f - 0.03f);
        board.transform.localScale = new Vector3(WallRackRules.FootX, WallRackRules.Height * 0.9f, 0.03f);
        foreach (float x in new[] { -WallRackRules.FootX / 2f + 0.04f, WallRackRules.FootX / 2f - 0.04f })
        {
            var post = GameObject.CreatePrimitive(PrimitiveType.Cube);
            post.transform.SetParent(root.transform, false);
            post.transform.localPosition = new Vector3(x, WallRackRules.Height / 2f, WallRackRules.FootZ / 2f - 0.06f);
            post.transform.localScale = new Vector3(0.06f, WallRackRules.Height, 0.06f);
        }
        var shelf = GameObject.CreatePrimitive(PrimitiveType.Cube);
        shelf.transform.SetParent(root.transform, false);
        shelf.transform.localPosition = new Vector3(0f, 0.4f, 0f);
        shelf.transform.localScale = new Vector3(WallRackRules.FootX - 0.1f, 0.03f, WallRackRules.FootZ);
        return root;
    }

    // Destroy in play, at once in the editor (a preview render, the tests).
    static void Kill(Object o)
    {
        if (Application.isPlaying)
            Object.Destroy(o);
        else
            Object.DestroyImmediate(o);
    }

    static void Show(Transform root, string childName, bool on)
    {
        foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
            if (t.name == childName)
                t.gameObject.SetActive(on);
    }

    // The thing's shown meshes measured in the rack's own space (each mesh's bounds' corners).
    static bool LocalBounds(Transform rack, GameObject thing, out Bounds bounds)
    {
        bounds = default;
        bool any = false;
        foreach (MeshFilter mf in thing.GetComponentsInChildren<MeshFilter>(false))
        {
            if (mf.sharedMesh == null)
                continue;
            Bounds mb = mf.sharedMesh.bounds;
            for (int i = 0; i < 8; i++)
            {
                Vector3 corner = mb.center + Vector3.Scale(mb.extents, new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1));
                Vector3 p = rack.InverseTransformPoint(mf.transform.TransformPoint(corner));
                if (!any) { bounds = new Bounds(p, Vector3.zero); any = true; }
                else bounds.Encapsulate(p);
            }
        }
        return any;
    }
}
