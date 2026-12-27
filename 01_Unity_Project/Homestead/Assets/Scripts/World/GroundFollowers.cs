using System.Collections.Generic;
using UnityEngine;

// Free Shovel digging (2026-12-27): what lies on the ground follows it when it is dug down or heaped up, so nothing floats or sinks. Loose stones,
// sticks and branches, mushrooms, dropped items and carcasses keep the height they had above the ground (noted just before it changed,
// Earthworks.GroundChanging). Tall grass and forage are put away while their spot is bare soil and come back as it grasses over.
public class GroundFollowers : MonoBehaviour
{
    const float BareAbove = 0.5f; // more bare soil than grass: no clump stands there

    Earthworks works;
    Terrain terrain;
    readonly List<(Transform thing, float above)> noted = new List<(Transform, float)>();
    readonly List<GameObject> putAway = new List<GameObject>();

    // Follows these Earthworks' changes on this terrain (null: the active terrain).
    public void Follow(Earthworks earthworks, Terrain ground)
    {
        Unhook();
        works = earthworks;
        terrain = ground;
        if (works == null)
            return;
        works.GroundChanging += Before;
        works.GroundChanged += After;
        works.SoilAged += OnSoilAged;
    }

    void Unhook()
    {
        if (works == null)
            return;
        works.GroundChanging -= Before;
        works.GroundChanged -= After;
        works.SoilAged -= OnSoilAged;
        works = null;
    }

    void LateUpdate()
    {
        if (works == null && Earthworks.Instance != null)
            Follow(Earthworks.Instance, null);
    }

    void OnDestroy() => Unhook();

    Terrain Ground() => terrain != null ? terrain : Terrain.activeTerrain;

    float GroundY(Vector3 at)
    {
        Terrain t = Ground();
        return t != null ? t.SampleHeight(at) + t.transform.position.y : at.y;
    }

    static bool InArea(Bounds area, Vector3 at) => at.x >= area.min.x - 0.5f && at.x <= area.max.x + 0.5f && at.z >= area.min.z - 0.5f && at.z <= area.max.z + 0.5f;

    void Before(Bounds area)
    {
        noted.Clear();
        Note<LooseStone>(area);
        Note<GroundWood>(area);
        Note<WildMushroom>(area);
        Note<ItemPickup>(area);
        Note<Carcass>(area);
    }

    void Note<T>(Bounds area) where T : Component
    {
        foreach (T thing in FindObjectsByType<T>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            if (thing != null && InArea(area, thing.transform.position))
                noted.Add((thing.transform, thing.transform.position.y - GroundY(thing.transform.position)));
    }

    void After(Bounds area)
    {
        foreach ((Transform thing, float above) in noted)
            if (thing != null)
            {
                Vector3 at = thing.position;
                at.y = GroundY(at) + above;
                thing.position = at;
            }
        noted.Clear();
        Shade<TallGrass>(area);
        Shade<ForageNode>(area);
    }

    // A clump on bare soil is put away (and only those this put away come back).
    void Shade<T>(Bounds area) where T : Component
    {
        if (works == null)
            return;
        foreach (T thing in FindObjectsByType<T>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
            if (thing != null && InArea(area, thing.transform.position) && works.SoilAt(thing.transform.position) > BareAbove)
            {
                thing.gameObject.SetActive(false);
                putAway.Add(thing.gameObject);
            }
    }

    void OnSoilAged()
    {
        for (int i = putAway.Count - 1; i >= 0; i--)
        {
            GameObject clump = putAway[i];
            if (clump == null)
                putAway.RemoveAt(i);
            else if (works == null || works.SoilAt(clump.transform.position) <= BareAbove)
            {
                clump.SetActive(true);
                putAway.RemoveAt(i);
            }
        }
    }
}
