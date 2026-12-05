using System.Collections.Generic;
using UnityEngine;

// One prop from Resources/Art placed in a structure, for the code that still draws small props as primitives (Mike, 2026-12-04: "i want real art for everything").
// Place returns null when there is no such art, so the caller draws its primitive instead. The prop sits on the ground at the given spot (its pivot is at its
// base), turned about the vertical; xScale -1 mirrors it (a door leaf hung on the other side); zScale flattens it front to back. Colliders in the art are removed: the structure's own box stands.
public static class ArtProps
{
    static readonly Dictionary<string, GameObject> cache = new Dictionary<string, GameObject>();

    public static bool Has(string id) => Load(id) != null;

    static GameObject Load(string id)
    {
        if (!cache.TryGetValue(id, out GameObject prefab))
        {
            prefab = Resources.Load<GameObject>("Art/" + id);
            cache[id] = prefab;
        }
        return prefab;
    }

    public static GameObject Place(Transform parent, List<GameObject> pieces, string id, Vector3 position, float yaw = 0f, float xScale = 1f, float scale = 1f, float zScale = 1f)
    {
        GameObject prefab = Load(id);
        if (prefab == null)
            return null;
        GameObject prop = Object.Instantiate(prefab, parent, false);
        prop.name = id;
        foreach (Collider c in prop.GetComponentsInChildren<Collider>(true))
            Object.DestroyImmediate(c);
        prop.transform.localPosition = position;
        prop.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
        prop.transform.localScale = new Vector3(xScale * scale, scale, zScale * scale);
        pieces?.Add(prop);
        return prop;
    }
}
