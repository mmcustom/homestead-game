using System;
using System.Collections.Generic;
using UnityEngine;

// A modular building's set plan (docs/superpowers/specs/2026-12-11-modular-buildings-design.md): its build steps and every piece, each with
// its own materials, place and art. Pure data, editable in the Inspector once written as an asset (Homestead/Blueprints menu).
[CreateAssetMenu(menuName = "Homestead/Building Blueprint")]
public class BuildingBlueprint : ScriptableObject
{
    public string displayName;
    public string[] stepNames;
    public List<BlueprintPiece> pieces = new List<BlueprintPiece>();
}

[Serializable]
public class BlueprintCost
{
    public string itemId;
    public int count;
}

// One piece of a blueprint. Its place is in "ring" coordinates, the art's Blender frame: X along the front wall, Y front to back, Z up, in
// metres, with (0,0,0) at the front-left corner's centre on the footing top (CabinLayout.RingToLocal turns that into cabin space).
[Serializable]
public class BlueprintPiece
{
    public string id;
    public string name;
    public int step;                 // 0-based index into stepNames
    public bool optional;
    public string addOn;             // an optional piece's add-on ("fireplace"): laid out on the finished building, built in step order
    public string replaces;          // a required piece this one stands in place of once built (the fireplace wall for the window wall)
    public string replacesWith;      // another piece that must also be built before this one stands in (the porch steps: the middle deck, 2026-12-26)
    public string hangsOn;           // the wall a window add-on hangs on (shutters, flower boxes): gone with it if that wall is replaced
    public Vector3 ringPosition;
    public float ringRotZ;           // degrees about Z, Blender's sense
    public string artId;             // Resources/Art/Modular/<artId>.prefab
    public Vector3 fallbackSize;     // the stand-in box while the art is missing
    public List<BlueprintCost> cost = new List<BlueprintCost>();
    public float blowWeight = 1f;
}

// What is saved for each piece of a site: built or not, Hammer progress, and what has been stocked into it so far.
[Serializable]
public class BlueprintPieceState
{
    public string id;
    public bool built;
    public float progress;
    public List<BlueprintCost> stocked = new List<BlueprintCost>();
    public bool closed;              // a built pair of shutters, shut (2026-12-26); false in older saves, so they load open

    public int Count(string itemId)
    {
        int n = 0;
        if (stocked != null)
            foreach (BlueprintCost c in stocked)
                if (c.itemId == itemId)
                    n += c.count;
        return n;
    }
}
