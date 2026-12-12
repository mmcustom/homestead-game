using UnityEngine;

// Mike's tree species (TreeSpeciesRules): adds his Maple, Oak, Birch, Sycamore and Walnut trees (Resources/Art/world_tree_<id>, built by
// Homestead > Art > Build Species Trees) to the play-time copy of the terrain's tree prototypes, as prototypes 5 to 9, after the beech's.
// Called by RuntimeTerrain right after BeechPrototypes. The terrain asset itself is never changed. Without any of the art nothing is
// added; a single missing species is drawn as the plain Hardwood so the others still line up.
public static class SpeciesPrototypes
{
    public static void Add(TerrainData data)
    {
        TreePrototype[] prototypes = data.treePrototypes;
        if (prototypes.Length != TreeSpeciesRules.MaplePrototype)
            return; // the beech wasn't added, not the property's terrain, or already added
        var art = new GameObject[TreeSpeciesRules.ArtIds.Length];
        bool any = false;
        for (int i = 0; i < art.Length; i++)
        {
            art[i] = Resources.Load<GameObject>("Art/world_tree_" + TreeSpeciesRules.ArtIds[i]);
            any |= art[i] != null;
        }
        if (!any)
            return;

        var all = new TreePrototype[TreeSpeciesRules.PrototypeCount];
        prototypes.CopyTo(all, 0);
        float bend = prototypes[0].bendFactor;
        for (int i = 0; i < art.Length; i++)
            all[TreeSpeciesRules.MaplePrototype + i] = new TreePrototype { prefab = art[i] != null ? art[i] : prototypes[0].prefab, bendFactor = bend };
        data.treePrototypes = all;
    }
}
