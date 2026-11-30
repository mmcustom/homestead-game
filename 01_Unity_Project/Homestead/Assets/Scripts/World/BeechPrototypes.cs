using UnityEngine;

// Forest Environment F2: adds the beech and young beech trees (Resources/Art/world_tree_beech and world_tree_beech_young, built by
// Homestead > Art > Build Beech Trees from the NatureManufacture pack's beech) to the play-time copy of the terrain's tree prototypes, as
// prototypes 3 and 4 (BeechRules). Called by RuntimeTerrain as the copy is made, so every reader (WoodManager, SeasonalTrees, the minimap,
// the canopy shade) sees them. The terrain asset itself is never changed. Without the art (the pack isn't in Git) nothing is added and
// beech are drawn as the Hardwoods they are underneath.
public static class BeechPrototypes
{
    public const string BeechPath = "Art/world_tree_beech", YoungPath = "Art/world_tree_beech_young";

    public static void Add(TerrainData data)
    {
        TreePrototype[] prototypes = data.treePrototypes;
        if (prototypes.Length != BeechRules.BeechPrototype)
            return; // not the property's terrain, or already added
        var beech = Resources.Load<GameObject>(BeechPath);
        var young = Resources.Load<GameObject>(YoungPath);
        if (beech == null || young == null)
            return;

        var all = new TreePrototype[prototypes.Length + 2];
        prototypes.CopyTo(all, 0);
        float bend = prototypes.Length > 0 ? prototypes[0].bendFactor : 0f;
        all[BeechRules.BeechPrototype] = new TreePrototype { prefab = beech, bendFactor = bend };
        all[BeechRules.YoungBeechPrototype] = new TreePrototype { prefab = young, bendFactor = bend };
        data.treePrototypes = all;
    }
}
