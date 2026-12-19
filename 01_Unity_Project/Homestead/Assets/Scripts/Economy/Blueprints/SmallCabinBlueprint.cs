using System.Collections.Generic;
using UnityEngine;

// The Small Cabin's blueprint (docs/superpowers/specs/2026-12-11-modular-buildings-design.md 5): 6 m x 4.5 m inside, built in seven steps
// from 63 pieces, plus the optional Fireplace & Chimney add-on (2 pieces). Positions are where the Blender preview put the art (Art/Blender_Work/mod_log_wall), in ring coordinates. Costs are
// starting values: once written as an asset (Homestead/Blueprints menu) Mike tunes them in the Inspector, and Load() reads the asset.
public static class SmallCabinBlueprint
{
    public const string ResourcePath = "Blueprints/SmallCabin";
    const float X = 6.3f, Y = 4.8f;  // wall centre line to centre line: along the front wall, and front to back

    public static BuildingBlueprint Load()
    {
        BuildingBlueprint asset = Resources.Load<BuildingBlueprint>(ResourcePath);
        return asset != null ? asset : Default();
    }

    public static BuildingBlueprint Default()
    {
        BuildingBlueprint bp = ScriptableObject.CreateInstance<BuildingBlueprint>();
        bp.name = "SmallCabin";
        bp.displayName = "Small Cabin";
        bp.stepNames = new[] { "Foundation", "Floor", "Walls", "Gables", "Roof", "Front steps", "Door" };
        var p = bp.pieces;

        // 1 Foundation: corner blocks (turned to each corner), then the runs between them.
        Vector3[] corners = { new Vector3(0, 0, 0), new Vector3(X, 0, 0), new Vector3(X, Y, 0), new Vector3(0, Y, 0) };
        for (int i = 0; i < 4; i++)
            Add(p, $"footing_corner_{i}", "Footing Corner", 0, corners[i], 90f * i, "mod_footing_corner", new Vector3(0.45f, 0.9f, 0.45f), Cost("stone", 1));
        for (int k = 0; k < 4; k++)
        {
            Add(p, $"footing_front_{k}", "Footing", 0, new Vector3(0.9f + 1.5f * k, 0, 0), 0f, "mod_footing", new Vector3(1.5f, 0.9f, 0.45f), Cost("stone", 1));
            Add(p, $"footing_back_{k}", "Footing", 0, new Vector3(0.9f + 1.5f * k, Y, 0), 180f, "mod_footing", new Vector3(1.5f, 0.9f, 0.45f), Cost("stone", 1));
        }
        for (int k = 0; k < 3; k++)
        {
            Add(p, $"footing_left_{k}", "Footing", 0, new Vector3(0, 0.9f + 1.5f * k, 0), 90f, "mod_footing_side", new Vector3(1.5f, 0.75f, 0.45f), Cost("stone", 1));
            Add(p, $"footing_right_{k}", "Footing", 0, new Vector3(X, 0.9f + 1.5f * k, 0), -90f, "mod_footing_side", new Vector3(1.5f, 0.75f, 0.45f), Cost("stone", 1));
        }

        // 2 Floor: 4 x 3 tiles.
        for (int i = 0; i < 4; i++)
            for (int j = 0; j < 3; j++)
                Add(p, $"floor_{i}_{j}", "Floor", 1, new Vector3(0.9f + 1.5f * i, 0.9f + 1.5f * j, 0), 0f, "mod_floor", new Vector3(1.5f, 0.2f, 1.5f), Cost("branches", 1));

        // 3 Walls: the corners (front logs lowest, so the far end of each front or back wall is the mirror image), then the sections.
        Vector3 cornerSize = new Vector3(0.55f, 3.0f, 0.55f);
        Add(p, "wall_corner_0", "Wall Corner", 2, new Vector3(0, 0, 0), 0f, "mod_log_wall_corner", cornerSize, Cost("logs", 1, "clay", 1));
        Add(p, "wall_corner_1", "Wall Corner", 2, new Vector3(X, 0, 0), 0f, "mod_log_wall_corner_mirror", cornerSize, Cost("logs", 1, "clay", 1));
        Add(p, "wall_corner_2", "Wall Corner", 2, new Vector3(X, Y, 0), 180f, "mod_log_wall_corner", cornerSize, Cost("logs", 1, "clay", 1));
        Add(p, "wall_corner_3", "Wall Corner", 2, new Vector3(0, Y, 0), 180f, "mod_log_wall_corner_mirror", cornerSize, Cost("logs", 1, "clay", 1));
        string[] front = { "mod_window_wall", "mod_door_wall", "mod_log_wall", "mod_window_wall" };
        string[] back = { "mod_log_wall", "mod_window_wall", "mod_log_wall", "mod_log_wall" };
        Vector3 wallSize = new Vector3(1.5f, 2.7f, 0.3f);
        for (int k = 0; k < 4; k++)
        {
            Add(p, $"wall_front_{k}", WallName(front[k]), 2, new Vector3(0.9f + 1.5f * k, 0, 0), 0f, front[k], wallSize, Cost("logs", 1));
            Add(p, $"wall_back_{k}", WallName(back[k]), 2, new Vector3(0.9f + 1.5f * k, Y, 0), 180f, back[k], wallSize, Cost("logs", 1));
        }
        Vector3 sideSize = new Vector3(1.5f, 3.0f, 0.3f);
        for (int k = 0; k < 3; k++)
        {
            string art = k == 1 ? "mod_window_wall_side" : "mod_log_wall_side";
            Add(p, $"wall_left_{k}", WallName(art), 2, new Vector3(0, 0.9f + 1.5f * k, 0), 90f, art, sideSize, Cost("logs", 1));
            Add(p, $"wall_right_{k}", WallName(art), 2, new Vector3(X, 0.9f + 1.5f * k, 0), -90f, art, sideSize, Cost("logs", 1));
        }

        // 4 Gables, on the side walls.
        Vector3 gableSize = new Vector3(4.6f, 1.8f, 0.3f);
        Add(p, "gable_left", "Gable with Window", 3, new Vector3(0, 2.4f, 0), 90f, "mod_gable_window_wall", gableSize, Cost("logs", 2, "clay", 1), 2f);
        Add(p, "gable_right", "Gable", 3, new Vector3(X, 2.4f, 0), -90f, "mod_gable_wall", gableSize, Cost("logs", 2, "clay", 1), 2f);

        // 5 Roof: the frame, four shake panels a slope, and the trim at each gable end.
        Add(p, "roof_frame", "Roof Frame", 4, new Vector3(3.15f, 2.4f, 0), 0f, "mod_roof_frame", new Vector3(7.1f, 1.5f, 3.5f), Cost("logs", 3), 3f);
        for (int i = 0; i < 4; i++)
        {
            Add(p, $"roof_front_{i}", "Roof Panel", 4, new Vector3(0.45f + 1.8f * i, 0, 0), 0f, "mod_roof", new Vector3(1.8f, 2.5f, 3.0f), Cost("logs", 1, "branches", 1));
            Add(p, $"roof_back_{i}", "Roof Panel", 4, new Vector3(0.45f + 1.8f * i, Y, 0), 180f, "mod_roof", new Vector3(1.8f, 2.5f, 3.0f), Cost("logs", 1, "branches", 1));
        }
        Add(p, "trim_left", "Gable Trim", 4, new Vector3(0, 2.4f, 0), -90f, "mod_gable_trim", new Vector3(5.8f, 2.6f, 0.05f), Cost("branches", 1));
        Add(p, "trim_right", "Gable Trim", 4, new Vector3(X, 2.4f, 0), 90f, "mod_gable_trim", new Vector3(5.8f, 2.6f, 0.05f), Cost("branches", 1));

        // 6 Front steps, 7 Door.
        Add(p, "front_steps", "Front Steps", 5, new Vector3(2.4f, 0, 0), 0f, "mod_front_steps", new Vector3(1.3f, 1.0f, 1.5f), Cost("logs", 2));
        Add(p, "door", "Door", 6, new Vector3(1.895f, 0, 0.37f), 0f, "mod_cabin_door", new Vector3(1.0f, 1.94f, 0.06f), Cost("logs", 1));

        // Add-on: the stone Fireplace & Chimney (docs/superpowers/specs/2026-12-19-stone-fireplace-design.md), outside the right gable end on the
        // right wall's middle section. Laid out from the Build tab on the finished cabin; the Hearth & Firebox stands in place of the window wall.
        AddOn(p, AddOnPieces());
        return bp;
    }

    static string WallName(string art) => art switch
    {
        "mod_door_wall" => "Door Wall",
        "mod_window_wall" => "Window Wall",
        "mod_window_wall_side" => "Side Window Wall",
        "mod_log_wall_side" => "Side Wall",
        _ => "Log Wall",
    };

    static List<BlueprintCost> Cost(string a, int na, string b = null, int nb = 0)
    {
        var list = new List<BlueprintCost> { new BlueprintCost { itemId = a, count = na } };
        if (b != null)
            list.Add(new BlueprintCost { itemId = b, count = nb });
        return list;
    }

    // The add-on pieces, for Default() and for adding to a saved asset that predates them (FireplaceRules has their numbers).
    public static List<BlueprintPiece> AddOnPieces()
    {
        var list = new List<BlueprintPiece>();
        Vector3 ring = new Vector3(X, 0.9f + 1.5f, 0);
        Add(list, FireplaceRules.HearthId, FireplaceRules.HearthName, 0, ring, -90f, "mod_fireplace_hearth", new Vector3(1.6f, 1.4f, 1.2f),
            Cost("stone", FireplaceRules.HearthStone, "clay", FireplaceRules.HearthClay), FireplaceRules.BlowWeight);
        Add(list, FireplaceRules.ChimneyId, FireplaceRules.ChimneyName, 1, ring, -90f, "mod_fireplace_chimney", new Vector3(1.0f, 4.4f, 0.8f),
            Cost("stone", FireplaceRules.ChimneyStone, "clay", FireplaceRules.ChimneyClay), FireplaceRules.BlowWeight);
        foreach (BlueprintPiece piece in list)
            piece.optional = true;
        list[0].addOn = list[1].addOn = FireplaceRules.AddOn;
        list[0].replaces = FireplaceRules.ReplacedWall;
        return list;
    }

    static void AddOn(List<BlueprintPiece> list, List<BlueprintPiece> pieces) => list.AddRange(pieces);

    static void Add(List<BlueprintPiece> list, string id, string name, int step, Vector3 ring, float rot, string art, Vector3 size, List<BlueprintCost> cost, float weight = 1f) =>
        list.Add(new BlueprintPiece { id = id, name = name, step = step, ringPosition = ring, ringRotZ = rot, artId = art, fallbackSize = size, cost = cost, blowWeight = weight });
}
