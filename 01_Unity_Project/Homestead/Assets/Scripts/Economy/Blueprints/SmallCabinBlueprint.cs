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
        return asset != null ? WithAddOns(asset) : Default();
    }

    // Adds any add-on piece a saved blueprint asset predates (the shutters, flower boxes and porch, 2026-12-26), by id, in memory only:
    // Mike's tuned values in the asset stay as they are.
    public static BuildingBlueprint WithAddOns(BuildingBlueprint bp)
    {
        foreach (BlueprintPiece piece in AddOnPieces())
        {
            BlueprintPiece saved = bp.pieces.Find(p => p.id == piece.id);
            if (saved == null)
            {
                bp.pieces.Add(piece);
                continue;
            }
            // Where and in what order an add-on piece goes is the code's (the porch's order changed after the final review, 2026-12-26);
            // what it costs and how many blows it takes stay Mike's.
            saved.name = piece.name;
            saved.step = piece.step;
            saved.optional = piece.optional;
            saved.addOn = piece.addOn;
            saved.replaces = piece.replaces;
            saved.replacesWith = piece.replacesWith;
            saved.hangsOn = piece.hangsOn;
            saved.ringPosition = piece.ringPosition;
            saved.ringRotZ = piece.ringRotZ;
            saved.artId = piece.artId;
            saved.fallbackSize = piece.fallbackSize;
        }
        return bp;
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
        list[0].addOn = list[1].addOn = FireplaceRules.AddOn;
        list[0].replaces = FireplaceRules.ReplacedWall;

        // Shutters and flower boxes (2026-12-26): one on each main window, placed as that window's wall section is (the art is drawn in the
        // wall section's frame); the side walls' windows sit half a log higher, so they have their own art.
        var windows = new (string wall, Vector3 ring, float rot, bool side)[]
        {
            ("wall_front_0", new Vector3(0.9f, 0, 0), 0f, false), ("wall_front_3", new Vector3(5.4f, 0, 0), 0f, false),
            ("wall_back_1", new Vector3(2.4f, Y, 0), 180f, false),
            ("wall_left_1", new Vector3(0, 2.4f, 0), 90f, true), ("wall_right_1", new Vector3(X, 2.4f, 0), -90f, true),
        };
        foreach (var w in windows)
        {
            string where = w.wall.Substring("wall_".Length);
            AddWindowPiece(list, ShutterRules.PieceIdPrefix + where, ShutterRules.PieceName, ShutterRules.AddOn, w.wall, w.ring, w.rot,
                w.side ? "mod_window_shutters_side" : "mod_window_shutters", new Vector3(1.4f, 1.1f, 0.06f), Cost("lumber", ShutterRules.LumberPerPair));
            AddWindowPiece(list, FlowerBoxRules.PieceIdPrefix + where, FlowerBoxRules.PieceName, FlowerBoxRules.AddOn, w.wall, w.ring, w.rot,
                w.side ? "mod_window_flowerbox_side" : "mod_window_flowerbox", new Vector3(1.0f, 0.25f, 0.3f), Cost("logs", FlowerBoxRules.Logs, "dirt", FlowerBoxRules.Dirt));
        }

        // The porch (2026-12-26): 2 m deep along the front wall (ring y 0 is the wall's centre line, so the deck runs from -0.15 to -2.15),
        // the deck in three sections, four posts on its outer edge (the ends and either side of the steps' gap in front of the door),
        // three roof sections, then the railings. The steps come first (final review, 2026-12-26): the deck covers the cabin's front steps and
        // stands ~1.2 m up, so a deck without its steps shut the player out of the door. The porch steps stand in for the front steps once
        // they and the middle deck section are both built.
        const float deckY = -1.15f, outerY = -2.05f;
        for (int i = 0; i < PorchRules.DeckSections; i++)
            AddPorch(list, $"porch_deck_{i}", "Porch Deck", 1, new Vector3(1.05f + 2.1f * i, deckY, 0), 0f, "mod_porch_deck", new Vector3(2.1f, 0.2f, 2.0f),
                Cost("logs", PorchRules.DeckLogs, "lumber", PorchRules.DeckLumber), PorchRules.DeckBlowWeight);
        float[] postX = { 0.1f, 1.65f, 3.15f, 6.2f };
        for (int i = 0; i < postX.Length; i++)
            AddPorch(list, $"porch_post_{i}", "Porch Post", 2, new Vector3(postX[i], outerY, 0.2f), 0f, "mod_porch_post", new Vector3(0.2f, PorchRules.RoofLowAboveDeck, 0.2f),
                Cost("logs", PorchRules.PostLogs));
        for (int i = 0; i < PorchRules.DeckSections; i++)
            AddPorch(list, $"porch_roof_{i}", "Porch Roof", 3, new Vector3(1.05f + 2.1f * i, deckY, 0.2f + PorchRules.RoofLowAboveDeck), 0f, "mod_porch_roof", new Vector3(2.1f, 0.6f, 2.3f),
                Cost("logs", PorchRules.RoofLogs, "branches", PorchRules.RoofBranches), PorchRules.RoofBlowWeight);
        AddPorch(list, "porch_rail_left", "Porch Railing", 4, new Vector3(0.1f, deckY, 0.2f), 90f, "mod_porch_rail_end", new Vector3(1.9f, 0.9f, 0.1f), Cost("lumber", PorchRules.RailLumber));
        AddPorch(list, "porch_rail_right", "Porch Railing", 4, new Vector3(6.2f, deckY, 0.2f), -90f, "mod_porch_rail_end", new Vector3(1.9f, 0.9f, 0.1f), Cost("lumber", PorchRules.RailLumber));
        AddPorch(list, "porch_rail_front_0", "Porch Railing", 4, new Vector3(0.875f, outerY, 0.2f), 0f, "mod_porch_rail_short", new Vector3(1.55f, 0.9f, 0.1f), Cost("lumber", PorchRules.RailLumber));
        AddPorch(list, "porch_rail_front_1", "Porch Railing", 4, new Vector3(4.675f, outerY, 0.2f), 0f, "mod_porch_rail_long", new Vector3(3.05f, 0.9f, 0.1f), Cost("lumber", PorchRules.RailLumber));
        AddPorch(list, PorchRules.StepsId, "Porch Steps", 0, new Vector3(2.4f, -2.15f, 0), 0f, "mod_porch_steps", new Vector3(1.3f, 0.2f, 1.0f),
            Cost("logs", PorchRules.StepsLogs, "lumber", PorchRules.StepsLumber));
        list.Find(p => p.id == PorchRules.StepsId).replaces = PorchRules.ReplacedSteps;
        list.Find(p => p.id == PorchRules.StepsId).replacesWith = PorchRules.StepsJoinDeck;

        foreach (BlueprintPiece piece in list)
            piece.optional = true;
        return list;
    }

    static void AddWindowPiece(List<BlueprintPiece> list, string id, string name, string addOn, string wall, Vector3 ring, float rot, string art, Vector3 size, List<BlueprintCost> cost)
    {
        Add(list, id, name, 0, ring, rot, art, size, cost);
        list[list.Count - 1].addOn = addOn;
        list[list.Count - 1].hangsOn = wall;
    }

    static void AddPorch(List<BlueprintPiece> list, string id, string name, int step, Vector3 ring, float rot, string art, Vector3 size, List<BlueprintCost> cost, float weight = 1f)
    {
        Add(list, id, name, step, ring, rot, art, size, cost, weight);
        list[list.Count - 1].addOn = PorchRules.AddOn;
    }

    static void AddOn(List<BlueprintPiece> list, List<BlueprintPiece> pieces) => list.AddRange(pieces);

    static void Add(List<BlueprintPiece> list, string id, string name, int step, Vector3 ring, float rot, string art, Vector3 size, List<BlueprintCost> cost, float weight = 1f) =>
        list.Add(new BlueprintPiece { id = id, name = name, step = step, ringPosition = ring, ringRotZ = rot, artId = art, fallbackSize = size, cost = cost, blowWeight = weight });
}
