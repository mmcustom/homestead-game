using System.Collections.Generic;
using UnityEngine;

// What a Well Site, a Well or an Outhouse looks like. Pure meshes from primitives with no colliders and no components, so the same
// builder serves the real structure (PlacedStructure) and Placement Mode's ghost (PlacementGhost.ForPile) without either being
// registered with anything.
public static class StructureVisuals
{
    static readonly Color WaterColor = new Color(0.12f, 0.2f, 0.26f);
    static readonly Color SoilColor = new Color(0.2f, 0.14f, 0.09f);

    // Builds the pieces under parent (appending each to pieces, which may be null) and reports the interaction box to use.
    // THE SWAP POINT: when Resources/Art/<id>.prefab exists for this kind (ArtSwap), the prefab is shown instead and the primitives below are not drawn.
    public static void Build(Transform parent, WoodPileState state, Material bark, List<GameObject> pieces, out Vector3 boxCenter, out Vector3 boxSize)
    {
        if (ArtSwap.TryBuild(parent, state, bark, pieces, out boxCenter, out boxSize))
        {
            if (state != null && state.kind == PileKind.Countertop)
                Dairy.Draw(parent, state, pieces); // the churn and a dairy batch on the counter's art (L2c)
            ContentDressing.Dress(parent, bark);
            DrawSunkenPit(parent, state, pieces);
            return;
        }
        BuildPrimitive(parent, state, bark, pieces, out boxCenter, out boxSize);
        ContentDressing.Dress(parent, bark); // the Logs, Firewood, Stone and Lumber shown as their item models (2026-12-04)
        DrawSunkenPit(parent, state, pieces);
    }

    // How tall the invisible guard rail round an open pit is: above the homesteader's knees, so a step off the rim is stopped.
    public const float GuardHeight = 0.9f;

    // The built well's stone lining (the well's shaft, 2026-12-26): its top a hand under the rim, so the sodded ring lies over it; stone grey to
    // match the ring of stones at the top.
    const float WellLiningBelowRim = 0.03f;
    const int WellLiningSegments = 6;   // per side; each about 0.25 m wide, so on a 30 degree slope the step under the rim stays a hand high
    static readonly Color WellLiningColor = new Color(0.42f, 0.4f, 0.36f);

    // Sunken pits (2026-12-26, docs/superpowers/specs/2026-12-26-sunken-saw-pit-and-vat-design.md): once its first Shovel blow lands, a Saw Pit's trench
    // and a Tanning Vat's pit lie open in the ground (GroundCuts opens the terrain's hole cells): the dirt ring over the hole's edge, earth walls down to
    // the dug depth (a finished one's full depth), the pit's floor, and round an open hole a guard rail nobody walks through. Drawn after the art or the
    // primitives, in the building's own space, so it is the same with or without a prefab. The Root Cellar draws its own (BuildRootCellarSite).
    internal static void DrawSunkenPit(Transform parent, WoodPileState state, List<GameObject> pieces)
    {
        // The placement ghost passes no pieces list: it shows the site marked out, not a pit drawn against the ground at the world's origin (final review).
        if (state == null || pieces == null)
            return;
        string shape = GroundCuts.ShapeOf(state.kind);
        if (shape != GroundCutRules.SawPitShape && shape != GroundCutRules.TanningVatShape && shape != GroundCutRules.WellShape)
            return;
        bool site = GroundCuts.IsDigSite(state.kind);
        // A well goes down to its own depth to water (the well's shaft, 2026-12-26); the pits each have one depth.
        float full = GroundCutRules.FullDepth(shape, state.depthToWater);
        float depth = site ? GroundCutRules.DepthAt(state.digProgress, full) : full;
        if (depth <= 0.001f)
            return; // marked out, not dug yet: the site's outline on the grass
        CutRect d = GroundCutRules.DugRects(shape)[0];
        Color pit = GroundSkirt.DugEarth * 0.8f;
        const float wall = 0.2f;
        // The dirt ring over the terrain hole's edge; a finished pit's is sodded like the field round it.
        GroundSkirt.Ring(parent, pieces, GroundCutRules.RingStrips(shape), GroundSkirt.DugEarth, false, !site);
        if (!site && shape == GroundCutRules.WellShape)
        {
            // A built well is lined with stone from just under its sodded rim down to the water: four stone faces on the shaft's sides (play check,
            // 2026-12-26: an octagon left the square hole's corners open, and earth walls up to the ground showed as a dirt frame round the stone ring).
            // The rim and Mike's ring of stones cover their tops.
            foreach (CutRect side in new[] { new CutRect(d.minX - wall, d.maxX + wall, d.minZ - wall, d.minZ), new CutRect(d.minX - wall, d.maxX + wall, d.maxZ, d.maxZ + wall),
                                             new CutRect(d.minX - wall, d.minX, d.minZ, d.maxZ), new CutRect(d.maxX, d.maxX + wall, d.minZ, d.maxZ) })
            {
                // Laid in narrow segments along the side, each just under its own lowest ground: on a slope none stands up through the rim, and none
                // leaves a gap under the uphill rim (final review, 2026-12-27).
                bool alongX = side.maxX - side.minX >= side.maxZ - side.minZ;
                for (int s = 0; s < WellLiningSegments; s++)
                {
                    float a0 = (float)s / WellLiningSegments, a1 = (float)(s + 1) / WellLiningSegments;
                    CutRect seg = alongX
                        ? new CutRect(Mathf.Lerp(side.minX, side.maxX, a0), Mathf.Lerp(side.minX, side.maxX, a1), side.minZ, side.maxZ)
                        : new CutRect(side.minX, side.maxX, Mathf.Lerp(side.minZ, side.maxZ, a0), Mathf.Lerp(side.minZ, side.maxZ, a1));
                    float top = Mathf.Min(Mathf.Min(GroundSkirt.LocalGround(parent, seg.minX, seg.minZ), GroundSkirt.LocalGround(parent, seg.maxX, seg.minZ)),
                                          Mathf.Min(GroundSkirt.LocalGround(parent, seg.minX, seg.maxZ), GroundSkirt.LocalGround(parent, seg.maxX, seg.maxZ))) - WellLiningBelowRim;
                    GameObject slab = Tinted(Piece(parent, pieces, PrimitiveType.Cube, new Vector3((seg.minX + seg.maxX) / 2f, (top - depth) / 2f, (seg.minZ + seg.maxZ) / 2f), Vector3.zero,
                                                   new Vector3(seg.maxX - seg.minX, top + depth, seg.maxZ - seg.minZ), null), WellLiningColor);
                    slab.name = "WellLining";
                }
            }
        }
        else
        {
            // The earth walls, from the floor up to the ground beside them: the long sides run over the corners.
            EarthWall(parent, pieces, new CutRect(d.minX - wall, d.maxX + wall, d.minZ - wall, d.minZ), -depth, pit);
            EarthWall(parent, pieces, new CutRect(d.minX - wall, d.maxX + wall, d.maxZ, d.maxZ + wall), -depth, pit);
            EarthWall(parent, pieces, new CutRect(d.minX - wall, d.minX, d.minZ, d.maxZ), -depth, pit);
            EarthWall(parent, pieces, new CutRect(d.maxX, d.maxX + wall, d.minZ, d.maxZ), -depth, pit);
        }
        // The floor.
        Earth(Solid(Piece(parent, pieces, PrimitiveType.Cube, new Vector3((d.minX + d.maxX) / 2f, -depth - 0.04f, (d.minZ + d.maxZ) / 2f), Vector3.zero,
                           new Vector3(d.maxX - d.minX, 0.1f, d.maxZ - d.minZ), null)), pit * 0.85f);
        // The guard rail: invisible boxes on the rim, solid to the homesteader and to what walks, on Ignore Raycast so the Shovel, the saw and the prompt
        // aim past them. A built Tanning Vat's trough fills its pit, so it has none (its rim is the logs).
        if (!site && (shape == GroundCutRules.TanningVatShape || shape == GroundCutRules.WellShape))
            return;
        foreach (CutRect g in GroundCutRules.GuardRects(shape))
        {
            float ground = GroundSkirt.HighestGround(parent, g);
            GameObject guard = Solid(Piece(parent, pieces, PrimitiveType.Cube, new Vector3((g.minX + g.maxX) / 2f, ground + GuardHeight / 2f, (g.minZ + g.maxZ) / 2f), Vector3.zero,
                                           new Vector3(g.maxX - g.minX, GuardHeight, g.maxZ - g.minZ), null));
            guard.name = "Solid Guard";
            guard.layer = 2;
            Renderer shown = guard.GetComponent<Renderer>();
            if (shown != null)
                shown.enabled = false;
        }
    }

    // A dug pit site's interaction box: the open pit, aimed at from the rim. False while it is not dug yet.
    static bool SunkenFloorBox(WoodPileState state, out Vector3 boxCenter, out Vector3 boxSize)
    {
        string shape = GroundCuts.ShapeOf(state.kind);
        float depth = GroundCutRules.DepthAt(state.digProgress, GroundCutRules.FullDepth(shape, state.depthToWater));
        boxCenter = Vector3.zero;
        boxSize = Vector3.zero;
        if (shape == null || depth <= 0.001f)
            return false;
        // From the floor up to just under the rim (play check, 2026-12-26: a floor-only box 1.8 m down was barely in sight from behind the guard, past
        // the earth wall's top), so the Shovel and the Hammer find it from the rim; low enough that it is no lid to walk on.
        CutRect d = GroundCutRules.DugRects(shape)[0];
        float bottom = -depth - 0.1f, top = -Mathf.Min(0.3f, depth * 0.5f);
        boxCenter = new Vector3((d.minX + d.maxX) / 2f, (bottom + top) / 2f, (d.minZ + d.maxZ) / 2f);
        boxSize = new Vector3(d.maxX - d.minX, top - bottom, d.maxZ - d.minZ);
        return true;
    }

    // The primitive version of every kind: the default, and what the changing contents of a prefab structure are copied from (ArtSwap).
    internal static void BuildPrimitive(Transform parent, WoodPileState state, Material bark, List<GameObject> pieces, out Vector3 boxCenter, out Vector3 boxSize)
    {
        var random = new System.Random(state.id * 7919);
        switch (state.kind)
        {
            case PileKind.Well: BuildWell(parent, state, bark, pieces, random, out boxCenter, out boxSize); return;
            case PileKind.DrilledWellSite: DrilledWellVisuals.BuildSite(parent, state, pieces, out boxCenter, out boxSize); return; // slice P2
            case PileKind.DrilledWell:
                DrilledWellVisuals.Build(parent, pieces, out boxCenter, out boxSize);
                PoweredUpgrades.BuildPumpTank(parent, state, pieces); // the pressure tank, once a Well Pump is fitted (E2)
                return;
            case PileKind.ThermostatController:
            case PileKind.SinkFaucet: PoweredUpgrades.Build(parent, state, pieces, out boxCenter, out boxSize); return; // powered upgrades (E2)
            case PileKind.BatteryCharger: CordlessTools.Build(parent, state, pieces, out boxCenter, out boxSize); return; // the cordless tools' charger (E3)
            case PileKind.CabinPropaneHeater:
            case PileKind.CabinElectricHeater: CabinHeat.Build(parent, state, pieces, out boxCenter, out boxSize); return; // the cabin heaters (H1)
            case PileKind.PowerShedSite: ElectricianSite.Build(parent, state, pieces, out boxCenter, out boxSize); return; // the electrician's site (E4)
            case PileKind.ChickenCoopSite:
            case PileKind.ChickenCoopKitSite: ChickenCoop.BuildSite(parent, state, pieces, out boxCenter, out boxSize); return; // the coop's sites (L1a)
            case PileKind.ChickenCoop: ChickenCoop.Build(parent, state, pieces, out boxCenter, out boxSize); return;            // the coop, its run and its birds
            case PileKind.ProcessingStation: ProcessingStation.Build(parent, state, pieces, out boxCenter, out boxSize); return; // L1d
            case PileKind.GoatShedSite: GoatShed.BuildSite(parent, state, pieces, out boxCenter, out boxSize); return;          // the goat shed's site (L2a)
            case PileKind.GoatShed: GoatShed.Build(parent, state, pieces, out boxCenter, out boxSize); return;                  // the shed, its rack, trough and goats
            case PileKind.MilkStand: MilkStand.Build(parent, state, pieces, out boxCenter, out boxSize); return;                // the stand, and a doe on it (L2b)
            case PileKind.RabbitrySite: Rabbitry.BuildSite(parent, state, pieces, out boxCenter, out boxSize); return;          // the rabbitry's site (L3)
            case PileKind.Rabbitry: Rabbitry.Build(parent, state, pieces, out boxCenter, out boxSize); return;                  // the rabbitry, its cages and rabbits
            case PileKind.PowerShed:
            case PileKind.SolarRack:
            case PileKind.Generator: PowerStructures.Build(parent, state, pieces, out boxCenter, out boxSize); return; // the power system (E1)
            case PileKind.Outhouse: BuildOuthouse(parent, state, bark, pieces, out boxCenter, out boxSize); return;
            case PileKind.OuthouseSite: BuildOuthouseSite(parent, state, bark, pieces, random, 0.6f, out boxCenter, out boxSize); return;
            case PileKind.WaterBarrelSite:
            case PileKind.RainBarrelSite: BuildOuthouseSite(parent, state, bark, pieces, random, 0.5f, out boxCenter, out boxSize); return;
            case PileKind.FoodCacheSite: BuildOuthouseSite(parent, state, bark, pieces, random, 0.55f, out boxCenter, out boxSize); return;
            case PileKind.WoodShedSite: BuildOuthouseSite(parent, state, bark, pieces, random, 0.9f, out boxCenter, out boxSize); return;
            case PileKind.LeachHopperSite: BuildOuthouseSite(parent, state, bark, pieces, random, 0.7f, out boxCenter, out boxSize); return;
            case PileKind.HandCartSite: BuildHandCartSite(parent, state, bark, pieces, random, out boxCenter, out boxSize); return;
            case PileKind.WorkshopSite: BuildWorkshopSite(parent, state, bark, pieces, random, out boxCenter, out boxSize); return;
            case PileKind.Workshop: BuildWorkshop(parent, state, bark, pieces, random, out boxCenter, out boxSize); return;
            case PileKind.PotterSite: BuildPotterSite(parent, state, bark, pieces, random, out boxCenter, out boxSize); return;
            case PileKind.PotterShed: BuildPotterShed(parent, state, bark, pieces, random, out boxCenter, out boxSize); return;
            case PileKind.KilnSite: BuildKilnSite(parent, state, bark, pieces, random, out boxCenter, out boxSize); return;
            case PileKind.Kiln: BuildKiln(parent, state, bark, pieces, random, out boxCenter, out boxSize); return;
            case PileKind.CharcoalPitSite: BuildCharcoalPitSite(parent, state, bark, pieces, random, out boxCenter, out boxSize); return;
            case PileKind.CharcoalPit: BuildCharcoalPit(parent, state, bark, pieces, out boxCenter, out boxSize); return;
            case PileKind.BloomerySite: BuildBloomerySite(parent, state, bark, pieces, random, out boxCenter, out boxSize); return;
            case PileKind.Bloomery: BuildBloomery(parent, state, pieces, out boxCenter, out boxSize); return;
            case PileKind.SmithySite: BuildSmithySite(parent, state, bark, pieces, random, out boxCenter, out boxSize); return;
            case PileKind.Smithy: BuildSmithy(parent, state, bark, pieces, random, out boxCenter, out boxSize); return;
            case PileKind.SmokehouseSite: BuildSmokehouseSite(parent, state, bark, pieces, random, out boxCenter, out boxSize); return;
            case PileKind.Smokehouse: BuildSmokehouse(parent, state, bark, pieces, out boxCenter, out boxSize); return;
            case PileKind.RootCellarSite: BuildRootCellarSite(parent, state, bark, pieces, random, out boxCenter, out boxSize); return;
            case PileKind.SawPitSite: BuildSawPitSite(parent, state, bark, pieces, random, out boxCenter, out boxSize); return;
            case PileKind.SawPit: BuildSawPit(parent, state, bark, pieces, out boxCenter, out boxSize); return;
            case PileKind.SawmillSite: BuildSawmillSite(parent, state, bark, pieces, random, out boxCenter, out boxSize); return;
            case PileKind.Sawmill: BuildSawmill(parent, state, bark, pieces, out boxCenter, out boxSize); return;
            case PileKind.HideFrame: BuildHideFrame(parent, state, bark, pieces, out boxCenter, out boxSize); return;
            case PileKind.TanningVat: BuildTanningVat(parent, state, bark, pieces, out boxCenter, out boxSize); return;
            case PileKind.TanningVatSite: BuildTanningVatSite(parent, state, bark, pieces, out boxCenter, out boxSize); return;
            case PileKind.RaisedBedSite: BuildRaisedBedSite(parent, state, pieces, out boxCenter, out boxSize); return;
            case PileKind.GardenBed: GardenBeds.Build(parent, state, pieces, out boxCenter, out boxSize); return; // Gardening_Basics.md (GB1)
            case PileKind.WattleFence:
            case PileKind.DeerFence:
            case PileKind.FenceGate:
            case PileKind.SplitRailFence: FenceVisuals.Build(parent, state, bark, pieces, out boxCenter, out boxSize); return; // garden fences (GB4a)
            case PileKind.FenceSite: FenceVisuals.BuildSite(parent, state, pieces, out boxCenter, out boxSize); return; // a laid-out fence section (Fence_Layout_and_Supply.md)
            case PileKind.ColdFrameSmall:
            case PileKind.ColdFrameMedium:
            case PileKind.ColdFrameLarge: ColdFrameVisuals.Build(parent, state, pieces, out boxCenter, out boxSize); return; // Cold Frames (Greenhouses G1)
            case PileKind.HoopHouseSiteSmall:
            case PileKind.HoopHouseSiteMedium:
            case PileKind.HoopHouseSiteLarge: HoopHouseVisuals.BuildSite(parent, state, pieces, out boxCenter, out boxSize); return; // Hoop Houses (Greenhouses G2)
            case PileKind.PoleBarnSiteSmall:
            case PileKind.PoleBarnSiteMedium:
            case PileKind.PoleBarnSiteLarge: PoleBarnVisuals.BuildSite(parent, state, pieces, out boxCenter, out boxSize); return; // the Pole Barn (B1a)
            case PileKind.HoopHouseSmall:
            case PileKind.HoopHouseMedium:
            case PileKind.HoopHouseLarge: HoopHouseVisuals.Build(parent, state, pieces, out boxCenter, out boxSize); return;
            case PileKind.GlassHouseSiteSmall:
            case PileKind.GlassHouseSiteMedium:
            case PileKind.GlassHouseSiteLarge: GlassHouseVisuals.BuildSite(parent, state, pieces, out boxCenter, out boxSize); return; // Glass Greenhouses (Greenhouses G3)
            case PileKind.GlassHouseSmall:
            case PileKind.GlassHouseMedium:
            case PileKind.GlassHouseLarge: GlassHouseVisuals.Build(parent, state, pieces, out boxCenter, out boxSize); return;
            case PileKind.SeedlingBench: GreenhouseBenches.Build(parent, state, pieces, out boxCenter, out boxSize); return;
            case PileKind.GreenhouseStove:
            case PileKind.PropaneHeater:
            case PileKind.ElectricHeater:
            case PileKind.WaterBarrels: GreenhouseHeat.Build(parent, state, pieces, out boxCenter, out boxSize); return; // greenhouse heat (G4; the Electric Heater E2)
            case PileKind.HoseBib:
            case PileKind.HoseReel:
            case PileKind.HandPump:
            case PileKind.FuelPump: WateringFittings.Build(parent, state, pieces, out boxCenter, out boxSize); return; // watering (G5)
            case PileKind.VentOpener: VentOpeners.Build(parent, state, pieces, out boxCenter, out boxSize); return; // automatic venting (G6)
            case PileKind.LeachHopper: BuildLeachHopper(parent, state, bark, pieces, out boxCenter, out boxSize); return;
            case PileKind.KitchenSite:
            case PileKind.KitchenRoofSite: BuildKitchenSite(parent, state, bark, pieces, random, out boxCenter, out boxSize); return;
            case PileKind.Kitchen: BuildKitchen(parent, state, bark, pieces, random, out boxCenter, out boxSize); return;
            case PileKind.Countertop: BuildCountertop(parent, bark, pieces, out boxCenter, out boxSize); Dairy.Draw(parent, state, pieces); return; // the churn and a dairy batch on it (L2c)
            case PileKind.Grill: BuildGrill(parent, bark, pieces, random, out boxCenter, out boxSize); return;
            case PileKind.SlopSink: BuildSlopSink(parent, state, bark, pieces, out boxCenter, out boxSize); return;
            default: BuildSite(parent, state, bark, pieces, random, out boxCenter, out boxSize); return;
        }
    }

    // A marked-out plot: four stakes, a dark shaft that deepens as it is dug, the lining Stone as a ring, the cap timber to one side.
    static void BuildSite(Transform parent, WoodPileState state, Material bark, List<GameObject> pieces, System.Random random, out Vector3 boxCenter, out Vector3 boxSize)
    {
        foreach (Vector2 corner in new[] { new Vector2(-1f, -1f), new Vector2(1f, -1f), new Vector2(-1f, 1f), new Vector2(1f, 1f) })
            Piece(parent, pieces, PrimitiveType.Cylinder, new Vector3(corner.x, 0.25f, corner.y), Vector3.zero, new Vector3(0.04f, 0.25f, 0.04f), bark);

        // A Well Site's shaft opens in the ground once dug (DrawSunkenPit, the well's shaft, 2026-12-26) and its earth goes on its Dirt Heap; any other
        // site drawn here keeps its dark patch and spoil.
        bool shaft = state.kind == PileKind.WellSite;
        if (state.digProgress > 0f && !shaft)
        {
            float r = 0.35f + 0.3f * Mathf.Clamp01(state.digProgress);
            Earth(Piece(parent, pieces, PrimitiveType.Cylinder, new Vector3(0f, 0.012f, 0f), Vector3.zero, new Vector3(r * 2f, 0.01f, r * 2f), null), SoilColor);
        }
        int heap = shaft ? 0 : Mathf.CeilToInt(state.digProgress * 6f);
        for (int i = 0; i < heap; i++)
            Earth(Piece(parent, pieces, PrimitiveType.Sphere, new Vector3(1.2f + (i % 3) * 0.18f, 0.08f + (i / 3) * 0.1f, -0.2f + (i % 2) * 0.2f), Vector3.zero,
                         new Vector3(0.3f, 0.16f, 0.3f), null), SoilColor);

        int stones = Mathf.Min(state.Count(WoodManager.StoneId), 12);
        for (int i = 0; i < stones; i++)
        {
            float a = i / 12f * Mathf.PI * 2f;
            float ring = shaft && state.digProgress > 0f ? 0.95f : 0.62f; // round an open shaft, out past its square edge and guard (play check, 2026-12-26)
            Stone(parent, pieces, new Vector3(Mathf.Cos(a) * ring, 0.1f, Mathf.Sin(a) * ring), 0.26f, random);
        }
        int logs = Mathf.Min(state.Count(WoodManager.LogsId), 4);
        for (int i = 0; i < logs; i++)
            Piece(parent, pieces, PrimitiveType.Cylinder, new Vector3(-1.5f, 0.17f + i * 0.3f, -0.3f + (i % 2) * 0.2f), new Vector3(90f, 0f, 0f), new Vector3(0.32f, 0.85f, 0.32f), bark);
        int branches = Mathf.Min(state.Count(WoodManager.BranchesId), 8);
        for (int i = 0; i < branches; i++)
            Piece(parent, pieces, PrimitiveType.Cylinder, new Vector3(-1.2f + (float)random.NextDouble() * 0.3f, 0.05f + i * 0.035f, 0.6f + (float)random.NextDouble() * 0.3f),
                  new Vector3(90f, (float)random.NextDouble() * 40f - 20f, 0f), new Vector3(0.09f, 0.75f, 0.09f), bark);

        if (!shaft || !SunkenFloorBox(state, out boxCenter, out boxSize))
        {
            boxCenter = new Vector3(0f, 0.3f, 0f);
            boxSize = new Vector3(2.4f, 0.7f, 2.4f);
        }
    }

    // A marked-out plot for the shack, or for a barrel or cache (half = half the plot's side): four stakes round a square of bare earth,
    // with the delivered Logs, Branches and Tall Grass lying beside it.
    static void BuildOuthouseSite(Transform parent, WoodPileState state, Material bark, List<GameObject> pieces, System.Random random, float half, out Vector3 boxCenter, out Vector3 boxSize)
    {
        foreach (Vector2 corner in new[] { new Vector2(-half, -half), new Vector2(half, -half), new Vector2(-half, half), new Vector2(half, half) })
            Piece(parent, pieces, PrimitiveType.Cylinder, new Vector3(corner.x, 0.25f, corner.y), Vector3.zero, new Vector3(0.04f, 0.25f, 0.04f), bark);
        Earth(Piece(parent, pieces, PrimitiveType.Cube, new Vector3(0f, 0.01f, 0f), Vector3.zero, new Vector3(half * 1.85f, 0.01f, half * 1.85f), null), SoilColor);

        int logs = Mathf.Min(state.Count(WoodManager.LogsId), 4);
        for (int i = 0; i < logs; i++)
            Piece(parent, pieces, PrimitiveType.Cylinder, new Vector3(-1.4f, 0.17f + i * 0.3f, -0.3f + (i % 2) * 0.2f), new Vector3(90f, 0f, 0f), new Vector3(0.32f, 0.85f, 0.32f), bark);
        int branches = Mathf.Min(state.Count(WoodManager.BranchesId), 8);
        for (int i = 0; i < branches; i++)
            Piece(parent, pieces, PrimitiveType.Cylinder, new Vector3(-1.1f + (float)random.NextDouble() * 0.3f, 0.05f + i * 0.035f, 0.6f + (float)random.NextDouble() * 0.3f),
                  new Vector3(90f, (float)random.NextDouble() * 40f - 20f, 0f), new Vector3(0.09f, 0.75f, 0.09f), bark);
        int grass = Mathf.Min(state.Count(WoodManager.TallGrassId), 3);
        for (int i = 0; i < grass; i++)
            Tinted(Piece(parent, pieces, PrimitiveType.Sphere, new Vector3(1.2f + i * 0.2f, 0.07f, 0.1f), Vector3.zero, new Vector3(0.3f, 0.14f, 0.3f), null), new Color(0.52f, 0.46f, 0.24f));

        boxCenter = new Vector3(0f, 0.4f, 0f);
        boxSize = new Vector3(1.6f, 0.9f, 1.6f);
    }

    // The Hand Cart's marked-out plot: the usual stakes and soil with the delivered Logs and Branches, plus the Wooden Wheels leaning upright beside them
    // (a delivered wheel is otherwise invisible). Cordage is too small to draw.
    static void BuildHandCartSite(Transform parent, WoodPileState state, Material bark, List<GameObject> pieces, System.Random random, out Vector3 boxCenter, out Vector3 boxSize)
    {
        BuildOuthouseSite(parent, state, bark, pieces, random, 0.7f, out boxCenter, out boxSize);
        int wheels = Mathf.Min(state.Count(CartRules.WheelId), CartRules.CartWheels);
        for (int i = 0; i < wheels; i++)
            Tinted(Piece(parent, pieces, PrimitiveType.Cylinder, new Vector3(1.3f, 0.3f, 0.5f - i * 0.15f), new Vector3(0f, 0f, 90f), new Vector3(0.6f, 0.05f, 0.6f), bark), new Color(0.3f, 0.22f, 0.15f));
    }

    // The Workshop's marked-out plot (3 m by 2.4 m: half = 1.2 is the usual plot's side, enlarged to the roof's footprint): the stakes, bare earth and the delivered
    // Logs, Branches and Tall Grass lying beside it, with a wider interaction box than the small plots.
    static void BuildWorkshopSite(Transform parent, WoodPileState state, Material bark, List<GameObject> pieces, System.Random random, out Vector3 boxCenter, out Vector3 boxSize)
    {
        BuildOuthouseSite(parent, state, bark, pieces, random, 1.2f, out boxCenter, out boxSize);
        boxCenter = new Vector3(0f, 0.4f, 0f);
        boxSize = new Vector3(2.8f, 0.9f, 2.4f);
    }

    // --- The Sawmill (Saw_Pit_Sawmill_and_Salt_Barrel.md 2) ---

    static void BuildSawmillSite(Transform parent, WoodPileState state, Material bark, List<GameObject> pieces, System.Random random, out Vector3 boxCenter, out Vector3 boxSize)
    {
        BuildOuthouseSite(parent, state, bark, pieces, random, 1.6f, out boxCenter, out boxSize);
        boxCenter = new Vector3(0f, 0.4f, 0f);
        boxSize = new Vector3(SawmillRules.HalfWidth * 2f, 0.9f, SawmillRules.HalfDepth * 2f);
    }

    static readonly Color MillStoneColor = new Color(0.45f, 0.44f, 0.41f);
    static readonly Color MillBladeColor = new Color(0.3f, 0.3f, 0.32f);

    // The finished Sawmill: a 4 m by 3 m timber mill on stone footings, open-sided under a plank roof, with the up-and-down saw frame in the middle and a Log on its carriage.
    // The water wheel hangs off one side (WheelSide/Wheel); SawmillWheel turns WheelSide to face the creek and spins the wheel while the mill saws. The Logs wait at the
    // back, the Lumber is stacked at the front.
    static void BuildSawmill(Transform parent, WoodPileState state, Material bark, List<GameObject> pieces, out Vector3 boxCenter, out Vector3 boxSize)
    {
        const float hw = SawmillRules.HalfWidth, hd = SawmillRules.HalfDepth, deck = 0.55f, top = 2.7f;
        foreach (Vector2 c in new[] { new Vector2(-hw + 0.25f, -hd + 0.25f), new Vector2(hw - 0.25f, -hd + 0.25f), new Vector2(-hw + 0.25f, hd - 0.25f), new Vector2(hw - 0.25f, hd - 0.25f) })
            Solid(Tinted(Piece(parent, pieces, PrimitiveType.Cube, new Vector3(c.x, deck / 2f - 0.05f, c.y), new Vector3(0f, 12f * c.x, 0f), new Vector3(0.5f, deck + 0.1f, 0.5f), null), MillStoneColor));
        Solid(Tinted(Piece(parent, pieces, PrimitiveType.Cube, new Vector3(0f, deck, 0f), Vector3.zero, new Vector3(hw * 2f, 0.12f, hd * 2f), null), BenchWoodColor));
        foreach (Vector2 c in new[] { new Vector2(-hw + 0.15f, -hd + 0.15f), new Vector2(hw - 0.15f, -hd + 0.15f), new Vector2(-hw + 0.15f, hd - 0.15f), new Vector2(hw - 0.15f, hd - 0.15f) })
            Solid(Piece(parent, pieces, PrimitiveType.Cylinder, new Vector3(c.x, deck + (top - deck) / 2f, c.y), Vector3.zero, new Vector3(0.2f, (top - deck) / 2f, 0.2f), bark));
        // the roof: two plank slopes meeting over the middle (ridge along X)
        Solid(Tinted(Piece(parent, pieces, PrimitiveType.Cube, new Vector3(0f, top + 0.3f, -hd / 2f - 0.05f), new Vector3(-20f, 0f, 0f), new Vector3(hw * 2f + 0.4f, 0.08f, hd + 0.5f), null), LumberColor));
        Solid(Tinted(Piece(parent, pieces, PrimitiveType.Cube, new Vector3(0f, top + 0.3f, hd / 2f + 0.05f), new Vector3(20f, 0f, 0f), new Vector3(hw * 2f + 0.4f, 0.08f, hd + 0.5f), null), LumberColor));
        // the saw frame: two uprights, a top and bottom rail, and the blade between them
        foreach (float x in new[] { -0.45f, 0.45f })
            Solid(Tinted(Piece(parent, pieces, PrimitiveType.Cube, new Vector3(x, deck + 0.95f, 0f), Vector3.zero, new Vector3(0.12f, 1.8f, 0.12f), null), BenchWoodColor));
        Tinted(Piece(parent, pieces, PrimitiveType.Cube, new Vector3(0f, deck + 1.82f, 0f), Vector3.zero, new Vector3(1.02f, 0.12f, 0.14f), null), BenchWoodColor);
        Tinted(Piece(parent, pieces, PrimitiveType.Cube, new Vector3(0f, deck + 0.15f, 0f), Vector3.zero, new Vector3(1.02f, 0.1f, 0.14f), null), BenchWoodColor);
        Tinted(Piece(parent, pieces, PrimitiveType.Cube, new Vector3(0f, deck + 0.95f, 0f), Vector3.zero, new Vector3(0.03f, 1.6f, 0.2f), null), MillBladeColor);
        // the carriage, a rail along Z with a Log on it
        Tinted(Piece(parent, pieces, PrimitiveType.Cube, new Vector3(0f, deck + 0.12f, 0f), Vector3.zero, new Vector3(0.5f, 0.1f, hd * 2f - 0.3f), null), BenchWoodColor);
        Piece(parent, pieces, PrimitiveType.Cylinder, new Vector3(0f, deck + 0.38f, 0.35f), new Vector3(90f, 0f, 0f), new Vector3(0.38f, 0.9f, 0.38f), bark);

        // the water wheel: WheelSide turns to the creek (SawmillWheel), Wheel spins about its axle (local X)
        var side = new GameObject("WheelSide");
        side.transform.SetParent(parent, false);
        pieces.Add(side);
        var wheel = new GameObject("Wheel");
        wheel.transform.SetParent(side.transform, false);
        wheel.transform.localPosition = new Vector3(hw + 0.45f, 1.05f, 0f);
        // the wheel's own parts are not listed: taking WheelSide away takes them with it
        Tinted(Piece(wheel.transform, null, PrimitiveType.Cylinder, Vector3.zero, new Vector3(0f, 0f, 90f), new Vector3(2.1f, 0.18f, 2.1f), null), BenchWoodColor);
        Piece(side.transform, null, PrimitiveType.Cylinder, new Vector3(hw + 0.15f, 1.05f, 0f), new Vector3(0f, 0f, 90f), new Vector3(0.14f, 0.45f, 0.14f), bark);
        for (int i = 0; i < 8; i++)
        {
            float a = i * 45f;
            Vector3 at = Quaternion.Euler(a, 0f, 0f) * new Vector3(0f, 1.05f, 0f);
            Tinted(Piece(wheel.transform, null, PrimitiveType.Cube, at, new Vector3(a, 0f, 0f), new Vector3(0.42f, 0.06f, 0.32f), null), LumberColor);
        }
        side.AddComponent<SawmillWheel>().Bind(state, wheel.transform);

        // the changing pieces: Logs waiting at the back (one per 2), Lumber stacked at the front (one per 3)
        int logs = state.Count(SawmillRules.LogsId), lumber = state.Count(SawmillRules.LumberId);
        for (int i = 0; i < Mathf.Min(10, (logs + 1) / 2); i++)
            Piece(parent, pieces, PrimitiveType.Cylinder, new Vector3(-1.4f + (i % 5) * 0.32f, 0.17f + (i / 5) * 0.3f, -hd - 0.45f), new Vector3(0f, 0f, 90f), new Vector3(0.3f, 0.75f, 0.3f), bark);
        for (int i = 0; i < Mathf.Min(10, (lumber + 2) / 3); i++)
            Tinted(Piece(parent, pieces, PrimitiveType.Cube, new Vector3(-0.6f, 0.06f + i * 0.09f, hd + 0.5f), new Vector3(0f, (i % 2) * 4f, 0f), new Vector3(1.6f, 0.08f, 0.4f), null), LumberColor);

        boxCenter = new Vector3(0f, 1.3f, 0f);
        boxSize = new Vector3(hw * 2f, 2.6f, hd * 2f);
    }

    static readonly Color ThatchColor = new Color(0.52f, 0.46f, 0.24f);
    static readonly Color BenchWoodColor = new Color(0.33f, 0.25f, 0.17f);

    // The finished Workshop (Workshop W1(a1)): a roofed shed about 3 m wide and 2.4 m deep, open at the front (+Z), with a Woodworking bench against the back wall.
    // Posts, back wall and roof are Solid, so the roof shelters like the Tent's and the posts are walked round; the bench is what is aimed at (the interaction box).
    // The stock lies beside the shed (Logs on the left, Branches on the right); the bench shows a Log while a piece is being made and the finished stool when it waits.
    static void BuildWorkshop(Transform parent, WoodPileState state, Material bark, List<GameObject> pieces, System.Random random, out Vector3 boxCenter, out Vector3 boxSize)
    {
        const float halfW = 1.5f, halfD = 1.2f, top = 2.2f, postX = halfW - 0.12f, postZ = halfD - 0.12f;
        Earth(Piece(parent, pieces, PrimitiveType.Cube, new Vector3(0f, 0.01f, 0f), Vector3.zero, new Vector3(postX * 2f, 0.01f, postZ * 2f), null), SoilColor);

        foreach (Vector2 corner in new[] { new Vector2(-postX, -postZ), new Vector2(postX, -postZ), new Vector2(-postX, postZ), new Vector2(postX, postZ) })
            Solid(Piece(parent, pieces, PrimitiveType.Cylinder, new Vector3(corner.x, top / 2f, corner.y), Vector3.zero, new Vector3(0.18f, top / 2f, 0.18f), bark));
        Solid(Tinted(Piece(parent, pieces, PrimitiveType.Cube, new Vector3(0f, 1.1f, -postZ), Vector3.zero, new Vector3(postX * 2f, 2.1f, 0.08f), bark), BenchWoodColor));

        // Thatch roof: overlapping bundles laid front to back on a gentle slope (higher at the open front so rain runs off the back).
        const int bundles = 7;
        float span = halfD * 2f + 0.4f;
        for (int i = 0; i < bundles; i++)
        {
            float t = i / (float)(bundles - 1);
            float tone = 0.85f + (float)random.NextDouble() * 0.3f;
            Solid(Tinted(Piece(parent, pieces, PrimitiveType.Cube, new Vector3(0f, top + 0.1f + Mathf.Lerp(-0.1f, 0.1f, t), Mathf.Lerp(-span / 2f, span / 2f, t)),
                               new Vector3(-3f, 0f, 0f), new Vector3(halfW * 2f + 0.5f, 0.09f, span / bundles + 0.16f), null),
                         new Color(ThatchColor.r * tone, ThatchColor.g * tone, ThatchColor.b * tone)));
        }

        // The bench: a plank top on four legs against the back wall.
        Vector3 bench = new Vector3(0f, 0f, -postZ + 0.4f);
        WorkTable(parent, pieces, bark, bench, 2.0f, 0.6f, 0.85f, false);

        bool working = !string.IsNullOrEmpty(state.jobItem) && state.jobHours > 0f;
        if (working)
            Piece(parent, pieces, PrimitiveType.Cylinder, new Vector3(-0.4f, 1.02f, bench.z), new Vector3(0f, 0f, 90f), new Vector3(0.26f, 0.45f, 0.26f), bark);
        foreach (WorkshopRules.Recipe recipe in WorkshopRules.AllPieces)
        {
            if (state.Count(recipe.itemId) > 0)
            {
                FinishedPiece(parent, pieces, bark, recipe.itemId, new Vector3(0.4f, 0.85f, bench.z));
                break;
            }
        }

        int logs = Mathf.Min(state.Count(WorkshopRules.LogsId), 4);
        for (int i = 0; i < logs; i++)
            Piece(parent, pieces, PrimitiveType.Cylinder, new Vector3(-halfW - 0.45f, 0.17f + i * 0.3f, -0.3f + (i % 2) * 0.2f), new Vector3(90f, 0f, 0f), new Vector3(0.32f, 0.85f, 0.32f), bark);
        int branches = Mathf.Min(state.Count(WorkshopRules.BranchesId), 8);
        for (int i = 0; i < branches; i++)
            Piece(parent, pieces, PrimitiveType.Cylinder, new Vector3(halfW + 0.35f + (float)random.NextDouble() * 0.2f, 0.05f + i * 0.035f, -0.2f + (float)random.NextDouble() * 0.3f),
                  new Vector3(90f, (float)random.NextDouble() * 40f - 20f, 0f), new Vector3(0.09f, 0.75f, 0.09f), bark);

        boxCenter = new Vector3(0f, 0.55f, bench.z);
        boxSize = new Vector3(2.0f, 1.1f, 0.7f);
    }

    // The Potter's Shed's marked-out plot (about 2.4 m by 2.0 m: half = 1.0): the stakes, bare earth and the delivered Logs, Branches and Tall Grass beside it.
    static void BuildPotterSite(Transform parent, WoodPileState state, Material bark, List<GameObject> pieces, System.Random random, out Vector3 boxCenter, out Vector3 boxSize)
    {
        BuildOuthouseSite(parent, state, bark, pieces, random, 1.0f, out boxCenter, out boxSize);
        boxCenter = new Vector3(0f, 0.4f, 0f);
        boxSize = new Vector3(2.4f, 0.9f, 2.0f);
    }

    static readonly Color WetClayColor = new Color(0.36f, 0.25f, 0.19f);
    static readonly Color DryClayColor = new Color(0.74f, 0.58f, 0.44f);
    static readonly Color SandColor = new Color(0.82f, 0.73f, 0.5f);

    // The finished Potter's Shed (Pottery P1): a roofed shed about 2.4 m wide and 2.0 m deep, open at the front (+Z), with a shaping table on the left and a two-board shelf
    // against the back wall on the right. Pieces on the shelf are dark while wet and pale once dry; a lump of clay on the table shows a job in progress. The stock lies beside
    // the shed (Clay on the left, Sand on the right). Posts, back wall and roof are Solid like the Workshop's; the back wall is what is aimed at (the interaction box).
    static void BuildPotterShed(Transform parent, WoodPileState state, Material bark, List<GameObject> pieces, System.Random random, out Vector3 boxCenter, out Vector3 boxSize)
    {
        const float halfW = 1.2f, halfD = 1.0f, top = 2.1f, postX = halfW - 0.12f, postZ = halfD - 0.12f;
        Earth(Piece(parent, pieces, PrimitiveType.Cube, new Vector3(0f, 0.01f, 0f), Vector3.zero, new Vector3(postX * 2f, 0.01f, postZ * 2f), null), SoilColor);

        foreach (Vector2 corner in new[] { new Vector2(-postX, -postZ), new Vector2(postX, -postZ), new Vector2(-postX, postZ), new Vector2(postX, postZ) })
            Solid(Piece(parent, pieces, PrimitiveType.Cylinder, new Vector3(corner.x, top / 2f, corner.y), Vector3.zero, new Vector3(0.16f, top / 2f, 0.16f), bark));
        Solid(Tinted(Piece(parent, pieces, PrimitiveType.Cube, new Vector3(0f, 1.05f, -postZ), Vector3.zero, new Vector3(postX * 2f, 2.0f, 0.08f), bark), BenchWoodColor));

        const int bundles = 6;
        float span = halfD * 2f + 0.4f;
        for (int i = 0; i < bundles; i++)
        {
            float t = i / (float)(bundles - 1);
            float tone = 0.85f + (float)random.NextDouble() * 0.3f;
            Solid(Tinted(Piece(parent, pieces, PrimitiveType.Cube, new Vector3(0f, top + 0.1f + Mathf.Lerp(-0.1f, 0.1f, t), Mathf.Lerp(-span / 2f, span / 2f, t)),
                               new Vector3(-3f, 0f, 0f), new Vector3(halfW * 2f + 0.5f, 0.09f, span / bundles + 0.16f), null),
                         new Color(ThatchColor.r * tone, ThatchColor.g * tone, ThatchColor.b * tone)));
        }

        // The shaping table on the left, and the two shelf boards on the right (low and high) against the back wall.
        WorkTable(parent, pieces, bark, new Vector3(-0.55f, 0f, -postZ + 0.35f), 0.95f, 0.5f, 0.8f, false);
        float shelfX = 0.5f, shelfZ = -postZ + 0.22f;
        foreach (float shelfY in new[] { 0.55f, 1.15f })
            Tinted(Piece(parent, pieces, PrimitiveType.Cube, new Vector3(shelfX, shelfY, shelfZ), Vector3.zero, new Vector3(0.95f, 0.04f, 0.38f), bark), BenchWoodColor);

        bool working = !string.IsNullOrEmpty(state.jobItem) && state.jobHours > 0f;
        if (working)
            Tinted(Piece(parent, pieces, PrimitiveType.Sphere, new Vector3(-0.55f, 0.9f, -postZ + 0.35f), Vector3.zero, new Vector3(0.3f, 0.2f, 0.3f), null), WetClayColor);

        // The shelf, up to eight pieces drawn (a stack of any size shows as at most four).
        int now = WellsAndOuthouses.PotteryNow();
        int slot = 0;
        foreach (PotteryRules.ShelfEntry entry in WellsAndOuthouses.ShelfOf(state))
        {
            Color tone = PotteryRules.IsDry(entry.ready, now) ? DryClayColor : WetClayColor;
            for (int i = 0; i < Mathf.Min(entry.count, 4) && slot < 8; i++, slot++)
            {
                float y = slot < 4 ? 0.57f : 1.17f;
                Vector3 at = new Vector3(shelfX - 0.36f + (slot % 4) * 0.24f, y, shelfZ);
                switch (entry.itemId)
                {
                    case PotteryRules.DryCupId: Tinted(Piece(parent, pieces, PrimitiveType.Cylinder, at + new Vector3(0f, 0.06f, 0f), Vector3.zero, new Vector3(0.09f, 0.06f, 0.09f), null), tone); break;
                    case PotteryRules.DryBowlId: Tinted(Piece(parent, pieces, PrimitiveType.Sphere, at + new Vector3(0f, 0.05f, 0f), Vector3.zero, new Vector3(0.2f, 0.1f, 0.2f), null), tone); break;
                    case PotteryRules.DryPotId: Tinted(Piece(parent, pieces, PrimitiveType.Sphere, at + new Vector3(0f, 0.1f, 0f), Vector3.zero, new Vector3(0.22f, 0.2f, 0.22f), null), tone); break;
                    case PotteryRules.DryCrockId: Tinted(Piece(parent, pieces, PrimitiveType.Cylinder, at + new Vector3(0f, 0.14f, 0f), Vector3.zero, new Vector3(0.2f, 0.14f, 0.2f), null), tone); break;
                    default: Tinted(Piece(parent, pieces, PrimitiveType.Cube, at + new Vector3(0f, 0.07f, 0f), Vector3.zero, new Vector3(0.22f, 0.14f, 0.18f), null), tone); break;
                }
            }
        }

        int clay = Mathf.Min(state.Count(PotteryRules.ClayId), 5);
        for (int i = 0; i < clay; i++)
            Tinted(Piece(parent, pieces, PrimitiveType.Sphere, new Vector3(-halfW - 0.4f + (i % 2) * 0.22f, 0.1f + (i / 2) * 0.16f, -0.3f + (i % 3) * 0.2f), Vector3.zero, new Vector3(0.26f, 0.2f, 0.26f), null), WetClayColor);
        int sand = Mathf.Min(state.Count(PotteryRules.SandId), 4);
        for (int i = 0; i < sand; i++)
            Tinted(Piece(parent, pieces, PrimitiveType.Sphere, new Vector3(halfW + 0.4f, 0.09f + i * 0.1f, -0.3f + (i % 2) * 0.24f), Vector3.zero, new Vector3(0.34f, 0.18f, 0.3f), null), SandColor);

        boxCenter = new Vector3(0f, 0.7f, -postZ + 0.35f);
        boxSize = new Vector3(2.2f, 1.4f, 0.7f);
    }

    static readonly Color SootColor = new Color(0.16f, 0.13f, 0.12f);
    static readonly Color FiredClayColor = new Color(0.72f, 0.38f, 0.22f);
    static readonly Color EmberColor = new Color(1f, 0.45f, 0.1f);

    // The Kiln's marked-out plot (about 2.4 m square: half = 1.2): the stakes, bare earth, and the delivered Stone and Clay beside it.
    static void BuildKilnSite(Transform parent, WoodPileState state, Material bark, List<GameObject> pieces, System.Random random, out Vector3 boxCenter, out Vector3 boxSize)
    {
        BuildOuthouseSite(parent, state, bark, pieces, random, 1.2f, out boxCenter, out boxSize);
        int stone = Mathf.Min(state.Count(WoodManager.StoneId), PotteryRules.KilnStone);
        for (int i = 0; i < stone; i++)
            Tinted(Piece(parent, pieces, PrimitiveType.Cube, new Vector3(-1.6f + (i % 3) * 0.3f, 0.1f + (i / 3) * 0.2f, -0.5f + (i % 2) * 0.1f), new Vector3(0f, i * 23f, 0f), new Vector3(0.28f, 0.18f, 0.24f), null), SlabColor);
        int clay = Mathf.Min(state.Count(WoodManager.ClayId), PotteryRules.KilnClay);
        for (int i = 0; i < clay; i++)
            Tinted(Piece(parent, pieces, PrimitiveType.Sphere, new Vector3(1.6f, 0.1f + (i / 2) * 0.16f, -0.5f + (i % 2) * 0.28f), Vector3.zero, new Vector3(0.26f, 0.2f, 0.26f), null), ClayColor);
        boxCenter = new Vector3(0f, 0.4f, 0f);
        boxSize = new Vector3(2.4f, 0.9f, 2.4f);
    }

    // The finished Kiln (Pottery P2): a stone pad under a clay dome about 2 m across with a mouth at the front (+Z), open to the sky. It reads at a glance: bare when empty; Firewood
    // stacked and a few dry pieces at the mouth when loaded; a sooty dome, glowing mouth and smoke while it fires; pale, ash-dusted dome, a heap of Ash and the fired pieces (terracotta)
    // set out at the mouth when they are waiting. The shapes are plain pieces coloured here; the smoke is KilnSmoke, a persistent child that Rebuild only switches on and off.
    static void BuildKiln(Transform parent, WoodPileState state, Material bark, List<GameObject> pieces, System.Random random, out Vector3 boxCenter, out Vector3 boxSize)
    {
        PotteryRules.KilnPhase phase = WellsAndOuthouses.KilnPhaseOf(state);
        bool firing = phase == PotteryRules.KilnPhase.Firing, done = phase == PotteryRules.KilnPhase.Done;

        Tinted(Piece(parent, pieces, PrimitiveType.Cylinder, new Vector3(0f, 0.07f, 0f), Vector3.zero, new Vector3(2.4f, 0.07f, 2.4f), null), SlabColor);
        Color dome = firing ? SootColor : done ? Color.Lerp(ClayColor, AshColor, 0.45f) : ClayColor;
        Tinted(Piece(parent, pieces, PrimitiveType.Sphere, new Vector3(0f, 0.15f, 0f), Vector3.zero, new Vector3(2.0f, 1.7f, 2.0f), null), dome);
        for (int i = 0; i < 5; i++) // a ring of stones bedded in the dome's foot
        {
            float angle = (i - 2) * 0.55f + Mathf.PI / 2f;
            Tinted(Piece(parent, pieces, PrimitiveType.Cube, new Vector3(Mathf.Cos(angle) * 0.92f, 0.25f, Mathf.Sin(angle) * 0.92f), new Vector3(0f, -angle * Mathf.Rad2Deg, 0f),
                         new Vector3(0.3f, 0.26f, 0.3f), null), SlabColor);
        }
        Tinted(Piece(parent, pieces, PrimitiveType.Cylinder, new Vector3(0f, 1.0f, 0f), Vector3.zero, new Vector3(0.28f, 0.1f, 0.28f), null), firing ? SootColor : SlabColor); // the vent

        // The mouth: dark and empty, a glowing ember while it fires. Its front face stands at z 1.10, 3 cm proud of the front ring stone's (1.07): at 0.92 the two faces were
        // coplanar and the stone's tan and the ember's orange fought over the same pixels, so they flashed as the view moved.
        Tinted(Piece(parent, pieces, PrimitiveType.Cube, new Vector3(0f, 0.45f, 0.95f), Vector3.zero, new Vector3(0.62f, 0.5f, 0.3f), null), firing ? EmberColor : SootColor);

        int wood = Mathf.Min(state.Count(PotteryRules.FirewoodId), PotteryRules.KilnFirewood);
        if (!firing && !done)
            for (int i = 0; i < wood; i++)
                Piece(parent, pieces, PrimitiveType.Cylinder, new Vector3(-1.45f + (i % 5) * 0.02f, 0.1f + (i / 2) * 0.12f, -0.2f + (i % 2) * 0.35f), new Vector3(90f, 12f * (i % 3), 0f), new Vector3(0.1f, 0.55f, 0.1f), bark);

        if (firing)
        {
            // The smoke is not a piece: KilnSmoke is switched on by PlacedStructure.Rebuild.
        }
        else if (!done)
        {
            // Dry pieces in the load, up to six at the mouth (one small shape for each kind, pale as on the shed's shelf).
            int slot = 0;
            foreach (PotteryRules.ShelfEntry entry in WellsAndOuthouses.KilnLoadOf(state))
                for (int i = 0; i < Mathf.Min(entry.count, 3) && slot < 6; i++, slot++)
                    KilnPiece(parent, pieces, entry.itemId, new Vector3(1.4f - (slot % 3) * 0.25f, 0.06f + (slot / 3) * 0.2f, 0.7f), DryClayColor);
        }
        else
        {
            int slot = 0;
            foreach (PotteryRules.Recipe recipe in PotteryRules.Recipes)
                for (int i = 0; i < Mathf.Min(state.Count(recipe.firedId), 3) && slot < 6; i++, slot++)
                    KilnPiece(parent, pieces, recipe.itemId, new Vector3(1.4f - (slot % 3) * 0.25f, 0.06f + (slot / 3) * 0.2f, 0.7f), FiredClayColor);
            if (state.Count(PotteryRules.AshId) > 0)
                Tinted(Piece(parent, pieces, PrimitiveType.Sphere, new Vector3(-0.5f, 0.1f, 1.25f), Vector3.zero, new Vector3(0.5f, 0.2f, 0.4f), null), AshColor);
        }

        boxCenter = new Vector3(0f, 0.75f, 0f);
        boxSize = new Vector3(2.2f, 1.5f, 2.2f);
    }

    static readonly Color EarthColor = new Color(0.34f, 0.25f, 0.16f);
    static readonly Color CharcoalColor = new Color(0.1f, 0.1f, 0.11f);

    // The Charcoal Pit's marked-out plot (about 1.8 m square: half = 0.9): the stakes, bare earth, the delivered Clay to one side and the Tall Grass to the other.
    static void BuildCharcoalPitSite(Transform parent, WoodPileState state, Material bark, List<GameObject> pieces, System.Random random, out Vector3 boxCenter, out Vector3 boxSize)
    {
        BuildOuthouseSite(parent, state, bark, pieces, random, 0.9f, out boxCenter, out boxSize);
        int clay = Mathf.Min(state.Count(CharcoalRules.ClayId), CharcoalRules.SiteClay);
        for (int i = 0; i < clay; i++)
            Tinted(Piece(parent, pieces, PrimitiveType.Sphere, new Vector3(1.3f, 0.1f + (i / 2) * 0.16f, -0.4f + (i % 2) * 0.28f), Vector3.zero, new Vector3(0.26f, 0.2f, 0.26f), null), ClayColor);
        // The plot already shows the first three Tall Grass as thatch lumps (BuildOuthouseSite); the rest lie as bundles beside them.
        int grass = Mathf.Min(state.Count(CharcoalRules.TallGrassId), CharcoalRules.SiteTallGrass);
        for (int i = 3; i < grass; i++)
            Tinted(Piece(parent, pieces, PrimitiveType.Cylinder, new Vector3(-1.3f + ((i - 3) % 3) * 0.12f, 0.06f, -0.3f + ((i - 3) % 3) * 0.05f),
                         new Vector3(90f, 0f, 20f * ((i - 3) % 3)), new Vector3(0.06f, 0.35f, 0.06f), null), ThatchColor);
        boxCenter = new Vector3(0f, 0.4f, 0f);
        boxSize = new Vector3(1.8f, 0.9f, 1.8f);
    }

    // The finished Charcoal Pit (Metalworking M1): a low clay-coloured earth mound about 1.5 m across and 0.8 m high on a ring of trodden earth, with a small vent on top and a little
    // draught hole at the front (+Z). Logs lie beside it when it is loaded; it darkens and the hole glows dimly (no light, no flicker) while it burns; the Charcoal waiting lies in a
    // small heap at the front. The shapes are plain pieces coloured here; the smoke is KilnSmoke, a persistent child that Rebuild only switches on and off. No two faces share a plane:
    // the draught hole's front face stands at z 0.82, 8 cm clear of the mound's surface there (about 0.74), so nothing z-fights as the view moves.
    static void BuildCharcoalPit(Transform parent, WoodPileState state, Material bark, List<GameObject> pieces, out Vector3 boxCenter, out Vector3 boxSize)
    {
        CharcoalRules.Phase phase = WellsAndOuthouses.PitPhaseOf(state);
        bool burning = phase == CharcoalRules.Phase.Burning, done = phase == CharcoalRules.Phase.Done;

        Earth(Piece(parent, pieces, PrimitiveType.Cylinder, new Vector3(0f, 0.03f, 0f), Vector3.zero, new Vector3(1.9f, 0.03f, 1.9f), null), EarthColor);
        Color mound = burning ? Color.Lerp(ClayColor, SootColor, 0.55f) : done ? Color.Lerp(ClayColor, AshColor, 0.25f) : ClayColor;
        Tinted(Piece(parent, pieces, PrimitiveType.Sphere, Vector3.zero, Vector3.zero, new Vector3(1.5f, 1.6f, 1.5f), null), mound);
        Tinted(Piece(parent, pieces, PrimitiveType.Cylinder, new Vector3(0f, 0.8f, 0f), Vector3.zero, new Vector3(0.16f, 0.07f, 0.16f), null), burning ? SootColor : SlabColor); // the vent
        Tinted(Piece(parent, pieces, PrimitiveType.Cube, new Vector3(0f, 0.14f, 0.72f), Vector3.zero, new Vector3(0.24f, 0.2f, 0.2f), null),
               burning ? Color.Lerp(SootColor, EmberColor, 0.55f) : SootColor); // the draught hole: a dim ember while it burns

        if (!burning && !done)
        {
            int logs = Mathf.Min(state.PitLogs, CharcoalRules.LogsCap);
            for (int i = 0; i < logs; i++)
                Piece(parent, pieces, PrimitiveType.Cylinder, new Vector3(-1.45f + (i % 3) * 0.3f, 0.14f + (i / 3) * 0.26f, 0f), new Vector3(90f, 0f, 0f), new Vector3(0.14f, 0.5f, 0.14f), bark);
        }
        if (done)
        {
            int heap = Mathf.Min(state.PitCharcoal, 6);
            for (int i = 0; i < heap; i++)
                Tinted(Piece(parent, pieces, PrimitiveType.Sphere, new Vector3(0.55f + (i % 3) * 0.2f, 0.07f + (i / 3) * 0.1f, 0.95f), Vector3.zero, new Vector3(0.2f, 0.12f, 0.16f), null), CharcoalColor);
        }

        boxCenter = new Vector3(0f, 0.4f, 0f);
        boxSize = new Vector3(1.7f, 0.9f, 1.7f);
    }

    static readonly Color ForgeStoneColor = new Color(0.27f, 0.265f, 0.26f);
    static readonly Color AnvilColor = new Color(0.27f, 0.28f, 0.31f);

    // The Smithy's marked-out plot (3 m by 2.4 m: half = 1.2, as the Workshop's): the stakes, bare earth, the delivered Logs, Branches and Tall Grass lying beside it, and the Stone and
    // the Clay in front.
    static void BuildSmithySite(Transform parent, WoodPileState state, Material bark, List<GameObject> pieces, System.Random random, out Vector3 boxCenter, out Vector3 boxSize)
    {
        BuildOuthouseSite(parent, state, bark, pieces, random, 1.2f, out boxCenter, out boxSize);
        int stone = Mathf.Min(state.Count(SmithyRules.StoneId), SmithyRules.SiteStone);
        for (int i = 0; i < stone; i++)
            Tinted(Piece(parent, pieces, PrimitiveType.Cube, new Vector3(-1.9f + (i % 3) * 0.3f, 0.1f + (i / 3) * 0.2f, 0.7f + (i % 2) * 0.1f), new Vector3(0f, i * 23f, 0f), new Vector3(0.28f, 0.18f, 0.24f), null), SlabColor);
        int clay = Mathf.Min(state.Count(SmithyRules.ClayId), SmithyRules.SiteClay);
        for (int i = 0; i < clay; i++)
            Tinted(Piece(parent, pieces, PrimitiveType.Sphere, new Vector3(1.9f, 0.1f + (i / 2) * 0.16f, 0.7f + (i % 2) * 0.28f), Vector3.zero, new Vector3(0.26f, 0.2f, 0.26f), null), ClayColor);
        boxCenter = new Vector3(0f, 0.4f, 0f);
        boxSize = new Vector3(2.8f, 0.9f, 2.4f);
    }

    // A finished good lying on the anvil (a small plain shape for each): the hinges' two leaves, the hooks standing in a row, the box of nails.
    static void ForgeGood(Transform parent, List<GameObject> pieces, string itemId, Vector3 at)
    {
        switch (itemId)
        {
            case SmithyRules.HingesId:
                Tinted(Piece(parent, pieces, PrimitiveType.Cube, at + new Vector3(-0.08f, 0.02f, 0f), Vector3.zero, new Vector3(0.12f, 0.03f, 0.2f), null), IronBarColor);
                Tinted(Piece(parent, pieces, PrimitiveType.Cube, at + new Vector3(0.08f, 0.02f, 0f), new Vector3(0f, 12f, 0f), new Vector3(0.12f, 0.03f, 0.2f), null), IronBarColor);
                break;
            case SmithyRules.HooksId:
                for (int i = 0; i < 3; i++)
                    Tinted(Piece(parent, pieces, PrimitiveType.Cylinder, at + new Vector3(-0.1f + i * 0.1f, 0.06f, 0f), Vector3.zero, new Vector3(0.025f, 0.06f, 0.025f), null), IronBarColor);
                break;
            case ToolRules.IronShovelId:
                // A shovel lying along the anvil: a wooden haft and a flat grey blade at one end.
                Tinted(Piece(parent, pieces, PrimitiveType.Cylinder, at + new Vector3(0f, 0.03f, 0f), new Vector3(0f, 0f, 90f), new Vector3(0.03f, 0.25f, 0.03f), null), BenchWoodColor);
                Tinted(Piece(parent, pieces, PrimitiveType.Cube, at + new Vector3(0.26f, 0.025f, 0f), Vector3.zero, new Vector3(0.14f, 0.025f, 0.12f), null), IronBarColor);
                break;
            case ToolRules.IronPickAxeId:
                // A pick axe lying along the anvil: a wooden haft and a grey head across one end.
                Tinted(Piece(parent, pieces, PrimitiveType.Cylinder, at + new Vector3(0f, 0.03f, 0f), new Vector3(0f, 0f, 90f), new Vector3(0.03f, 0.25f, 0.03f), null), BenchWoodColor);
                Tinted(Piece(parent, pieces, PrimitiveType.Cube, at + new Vector3(0.24f, 0.04f, 0f), Vector3.zero, new Vector3(0.05f, 0.04f, 0.3f), null), IronBarColor);
                break;
            default:
                Tinted(Piece(parent, pieces, PrimitiveType.Cube, at + new Vector3(0f, 0.055f, 0f), Vector3.zero, new Vector3(0.22f, 0.1f, 0.14f), null), BenchWoodColor);
                break;
        }
    }

    // The finished Smithy (Metalworking M3): a roofed shed about 3 m wide and 2.4 m deep, open at the front (+Z), like the Workshop but darker and sootier. A stone forge hearth stands
    // against the back wall on the left with a chimney rising through the roof beside it; an anvil on a log stump stands in front, a little right of the middle. Posts, back wall and roof
    // are Solid, so the roof shelters like the Workshop's; the forge and anvil are what is aimed at (the interaction box). Iron Bars (grey) lie outside on the left and Charcoal (black)
    // on the right; a good waiting to be taken lies on the anvil; while a job runs the fire bed and the hearth's mouth glow a dim ember (no light, no flicker) and a hot piece lies on the
    // anvil. The smoke is KilnSmoke, a persistent child at the chimney that Rebuild only switches on and off. No two faces share a plane: the hearth's back is 7 cm off the back wall,
    // its mouth stands 8 cm proud of its front, the chimney starts inside the hearth, the anvil's parts overlap instead of touching, and the horn runs 3 cm into the face plate.
    static void BuildSmithy(Transform parent, WoodPileState state, Material bark, List<GameObject> pieces, System.Random random, out Vector3 boxCenter, out Vector3 boxSize)
    {
        const float halfW = 1.5f, halfD = 1.2f, top = 2.2f, postX = halfW - 0.12f, postZ = halfD - 0.12f;
        bool working = !string.IsNullOrEmpty(state.jobItem) && state.jobHours > 0f;
        Color glow = Color.Lerp(SootColor, EmberColor, 0.55f);

        Earth(Piece(parent, pieces, PrimitiveType.Cube, new Vector3(0f, 0.01f, 0f), Vector3.zero, new Vector3(postX * 2f, 0.01f, postZ * 2f), null), SoilColor);

        foreach (Vector2 corner in new[] { new Vector2(-postX, -postZ), new Vector2(postX, -postZ), new Vector2(-postX, postZ), new Vector2(postX, postZ) })
            Solid(Piece(parent, pieces, PrimitiveType.Cylinder, new Vector3(corner.x, top / 2f, corner.y), Vector3.zero, new Vector3(0.18f, top / 2f, 0.18f), bark));
        Solid(Tinted(Piece(parent, pieces, PrimitiveType.Cube, new Vector3(0f, 1.1f, -postZ), Vector3.zero, new Vector3(postX * 2f, 2.1f, 0.08f), bark), Color.Lerp(SootColor, BenchWoodColor, 0.3f)));

        // Thatch roof, sooty: the Workshop's bundles in a much darker tone.
        const int bundles = 7;
        float span = halfD * 2f + 0.4f;
        for (int i = 0; i < bundles; i++)
        {
            float t = i / (float)(bundles - 1);
            float tone = (0.85f + (float)random.NextDouble() * 0.3f) * 0.55f;
            Solid(Tinted(Piece(parent, pieces, PrimitiveType.Cube, new Vector3(0f, top + 0.1f + Mathf.Lerp(-0.1f, 0.1f, t), Mathf.Lerp(-span / 2f, span / 2f, t)),
                               new Vector3(-3f, 0f, 0f), new Vector3(halfW * 2f + 0.5f, 0.09f, span / bundles + 0.16f), null),
                         new Color(ThatchColor.r * tone, ThatchColor.g * tone, ThatchColor.b * tone)));
        }

        // The forge: a stone hearth 0.9 m wide, 0.8 m high and 0.7 m deep against the back wall on the left (z -0.97 to -0.27), a dark fire bed on top, a mouth in front, and the chimney.
        var hearth = new Vector3(-0.8f, 0f, -0.62f);
        Tinted(Piece(parent, pieces, PrimitiveType.Cube, hearth + new Vector3(0f, 0.4f, 0f), Vector3.zero, new Vector3(0.9f, 0.8f, 0.7f), null), ForgeStoneColor);
        Tinted(Piece(parent, pieces, PrimitiveType.Cube, hearth + new Vector3(0f, 0.83f, 0f), Vector3.zero, new Vector3(0.6f, 0.05f, 0.4f), null), working ? glow : SootColor);
        Tinted(Piece(parent, pieces, PrimitiveType.Cube, hearth + new Vector3(0f, 0.3f, 0.35f), Vector3.zero, new Vector3(0.5f, 0.3f, 0.16f), null), working ? glow : SootColor);
        Tinted(Piece(parent, pieces, PrimitiveType.Cylinder, new Vector3(SmithyRules.ChimneyX, 1.5f, SmithyRules.ChimneyZ), Vector3.zero, new Vector3(0.34f, 1.5f, 0.34f), null), ForgeStoneColor);

        // The anvil on its log stump, in front and a little right of the middle.
        Piece(parent, pieces, PrimitiveType.Cylinder, new Vector3(0.55f, 0.2f, 0.15f), Vector3.zero, new Vector3(0.4f, 0.2f, 0.4f), bark);
        Tinted(Piece(parent, pieces, PrimitiveType.Cube, new Vector3(0.55f, 0.46f, 0.15f), Vector3.zero, new Vector3(0.2f, 0.14f, 0.16f), null), AnvilColor);
        Tinted(Piece(parent, pieces, PrimitiveType.Cube, new Vector3(0.55f, 0.56f, 0.15f), Vector3.zero, new Vector3(0.5f, 0.07f, 0.16f), null), AnvilColor);
        Tinted(Piece(parent, pieces, PrimitiveType.Cylinder, new Vector3(0.92f, 0.55f, 0.15f), new Vector3(0f, 0f, 90f), new Vector3(0.07f, 0.15f, 0.07f), null), AnvilColor);

        if (working)
            Tinted(Piece(parent, pieces, PrimitiveType.Cube, new Vector3(0.45f, 0.62f, 0.15f), Vector3.zero, new Vector3(0.2f, 0.035f, 0.06f), null), EmberColor);
        else
        {
            foreach (SmithyRules.Recipe recipe in SmithyRules.Recipes)
            {
                if (state.Count(recipe.itemId) > 0)
                {
                    ForgeGood(parent, pieces, recipe.itemId, new Vector3(0.6f, 0.6f, 0.15f));
                    break;
                }
            }
        }

        // The stock lies outside: Iron Bars on the left, Charcoal on the right.
        for (int i = 0; i < Mathf.Min(state.SmithyBars, 4); i++)
            Tinted(Piece(parent, pieces, PrimitiveType.Cube, new Vector3(-halfW - 0.4f, 0.06f + (i / 2) * 0.09f, -0.25f + (i % 2) * 0.3f), Vector3.zero, new Vector3(0.14f, 0.07f, 0.4f), null), IronBarColor);
        for (int i = 0; i < Mathf.Min(state.SmithyCharcoal, 6); i++)
            Tinted(Piece(parent, pieces, PrimitiveType.Sphere, new Vector3(halfW + 0.35f + (i % 3) * 0.17f, 0.07f + (i / 3) * 0.11f, -0.2f + (i % 2) * 0.2f), Vector3.zero, new Vector3(0.2f, 0.12f, 0.16f), null), CharcoalColor);

        boxCenter = new Vector3(-0.07f, 0.55f, -0.31f);
        boxSize = new Vector3(2.4f, 1.1f, 1.3f);
    }

    static readonly Color OreColor = new Color(0.45f, 0.24f, 0.16f);
    static readonly Color IronBarColor = new Color(0.42f, 0.43f, 0.46f);

    // The Bloomery's marked-out plot (about 1.6 m square: half = 0.8): the stakes, bare earth, the delivered Stone to one side and the Clay to the other.
    static void BuildBloomerySite(Transform parent, WoodPileState state, Material bark, List<GameObject> pieces, System.Random random, out Vector3 boxCenter, out Vector3 boxSize)
    {
        BuildOuthouseSite(parent, state, bark, pieces, random, 0.8f, out boxCenter, out boxSize);
        int stone = Mathf.Min(state.Count(BloomeryRules.StoneId), BloomeryRules.SiteStone);
        for (int i = 0; i < stone; i++)
            Tinted(Piece(parent, pieces, PrimitiveType.Cube, new Vector3(-1.4f + (i % 3) * 0.3f, 0.1f + (i / 3) * 0.2f, -0.5f + (i % 2) * 0.1f), new Vector3(0f, i * 23f, 0f), new Vector3(0.28f, 0.18f, 0.24f), null), SlabColor);
        int clay = Mathf.Min(state.Count(BloomeryRules.ClayId), BloomeryRules.SiteClay);
        for (int i = 0; i < clay; i++)
            Tinted(Piece(parent, pieces, PrimitiveType.Sphere, new Vector3(1.4f, 0.1f + (i / 2) * 0.16f, -0.5f + (i % 2) * 0.28f), Vector3.zero, new Vector3(0.26f, 0.2f, 0.26f), null), ClayColor);
        boxCenter = new Vector3(0f, 0.4f, 0f);
        boxSize = new Vector3(1.6f, 0.9f, 1.6f);
    }

    // The finished Bloomery (Metalworking M2): a stone-and-clay furnace stack about 1.2 m tall and 0.9 m across, tapering, on a flat stone footing, with a short chimney on top and a mouth at
    // the front (+Z). Four footing stones are bedded round its foot, none in front of the mouth. Ore (rust lumps) lies to the left and Charcoal (black lumps) to the right when loaded; Iron Bars (grey) lie at
    // the front when they wait; while it smelts the clay darkens and the mouth glows a dim ember (no light, no flicker). The smoke is KilnSmoke, a persistent child that Rebuild only
    // switches on and off. No two faces share a plane: the mouth's front face stands at z 0.62, 17 cm clear of the stack's surface there (radius 0.45), and the chimney and the upper stack
    // overlap the pieces below them instead of touching.
    static void BuildBloomery(Transform parent, WoodPileState state, List<GameObject> pieces, out Vector3 boxCenter, out Vector3 boxSize)
    {
        BloomeryRules.Phase phase = WellsAndOuthouses.BloomeryPhaseOf(state);
        bool smelting = phase == BloomeryRules.Phase.Smelting;

        Tinted(Piece(parent, pieces, PrimitiveType.Cylinder, new Vector3(0f, 0.04f, 0f), Vector3.zero, new Vector3(1.4f, 0.04f, 1.4f), null), SlabColor);              // the footing: top at 0.08
        Color lower = smelting ? Color.Lerp(ClayColor, SootColor, 0.5f) : ClayColor;
        Color upper = smelting ? Color.Lerp(FiredClayColor, SootColor, 0.5f) : Color.Lerp(ClayColor, SlabColor, 0.35f);
        Tinted(Piece(parent, pieces, PrimitiveType.Cylinder, new Vector3(0f, 0.4f, 0f), Vector3.zero, new Vector3(0.9f, 0.32f, 0.9f), null), lower);                    // 0.08 to 0.72
        Tinted(Piece(parent, pieces, PrimitiveType.Cylinder, new Vector3(0f, 0.9f, 0f), Vector3.zero, new Vector3(0.64f, 0.22f, 0.64f), null), upper);                 // 0.68 to 1.12, narrower
        Tinted(Piece(parent, pieces, PrimitiveType.Cylinder, new Vector3(0f, 1.12f, 0f), Vector3.zero, new Vector3(0.3f, 0.1f, 0.3f), null), smelting ? SootColor : SlabColor); // the chimney, top at 1.22
        foreach (float around in new[] { -1.5f, -0.9f, 0.9f, 1.5f }) // footing stones round the foot, none in front of the mouth
        {
            float angle = Mathf.PI / 2f + around;
            Tinted(Piece(parent, pieces, PrimitiveType.Cube, new Vector3(Mathf.Cos(angle) * 0.5f, 0.16f, Mathf.Sin(angle) * 0.5f), new Vector3(0f, -angle * Mathf.Rad2Deg, 0f), new Vector3(0.22f, 0.2f, 0.22f), null), SlabColor);
        }
        Tinted(Piece(parent, pieces, PrimitiveType.Cube, new Vector3(0f, 0.28f, 0.5f), Vector3.zero, new Vector3(0.34f, 0.26f, 0.24f), null),
               smelting ? Color.Lerp(SootColor, EmberColor, 0.55f) : SootColor);                                                                                              // the mouth

        for (int i = 0; i < Mathf.Min(state.BloomeryOre, BloomeryRules.OreCap); i++)
            Tinted(Piece(parent, pieces, PrimitiveType.Sphere, new Vector3(-0.85f + (i % 2) * 0.2f, 0.09f + (i / 2) * 0.14f, 0.1f + (i % 2) * 0.08f), Vector3.zero, new Vector3(0.22f, 0.16f, 0.2f), null), OreColor);
        for (int i = 0; i < Mathf.Min(state.BloomeryCharcoal, BloomeryRules.CharcoalCap); i++)
            Tinted(Piece(parent, pieces, PrimitiveType.Sphere, new Vector3(0.85f - (i % 2) * 0.2f, 0.09f + (i / 2) * 0.14f, 0.1f + (i % 2) * 0.08f), Vector3.zero, new Vector3(0.2f, 0.12f, 0.16f), null), CharcoalColor);
        for (int i = 0; i < Mathf.Min(state.BloomeryBars, 4); i++)
            Tinted(Piece(parent, pieces, PrimitiveType.Cube, new Vector3(-0.3f + i * 0.2f, 0.06f, 0.95f), new Vector3(0f, 8f * i, 0f), new Vector3(0.14f, 0.07f, 0.4f), null), IronBarColor);

        boxCenter = new Vector3(0f, 0.65f, 0f);
        boxSize = new Vector3(1.2f, 1.4f, 1.2f);
    }

    static readonly Color RawMeatColor = new Color(0.55f, 0.16f, 0.14f);
    static readonly Color SmokedMeatColor = new Color(0.36f, 0.17f, 0.08f);
    static readonly Color LumberColor = new Color(0.62f, 0.47f, 0.3f);

    // The Smokehouse's marked-out plot (2 m square: half = 1): the stakes and bare earth with the delivered Logs (the usual site drawing), the Stone and Clay for the
    // fire pit at the back, and the Lumber laid flat at the front left.
    static void BuildSmokehouseSite(Transform parent, WoodPileState state, Material bark, List<GameObject> pieces, System.Random random, out Vector3 boxCenter, out Vector3 boxSize)
    {
        BuildOuthouseSite(parent, state, bark, pieces, random, 1f, out boxCenter, out boxSize);
        int stone = Mathf.Min(state.Count(SmokeRules.StoneId), SmokeRules.SiteStone);
        for (int i = 0; i < stone; i++)
            Tinted(Piece(parent, pieces, PrimitiveType.Cube, new Vector3(-0.6f + (i % 5) * 0.3f, 0.1f + (i / 5) * 0.2f, -1.45f), new Vector3(0f, i * 23f, 0f), new Vector3(0.28f, 0.18f, 0.24f), null), SlabColor);
        int clay = Mathf.Min(state.Count(SmokeRules.ClayId), SmokeRules.SiteClay);
        for (int i = 0; i < clay; i++)
            Tinted(Piece(parent, pieces, PrimitiveType.Sphere, new Vector3(1.0f + (i % 2) * 0.28f, 0.1f + (i / 2) * 0.16f, -1.45f), Vector3.zero, new Vector3(0.26f, 0.2f, 0.26f), null), ClayColor);
        int lumber = Mathf.Min(state.Count(SmokeRules.LumberId), SmokeRules.SiteLumber);
        for (int i = 0; i < lumber; i++)
            Tinted(Piece(parent, pieces, PrimitiveType.Cube, new Vector3(-0.5f + (i % 3) * 0.26f, 0.04f + (i / 3) * 0.06f, 1.45f), Vector3.zero, new Vector3(0.22f, 0.05f, 1.6f), null), LumberColor);
        boxCenter = new Vector3(0f, 0.4f, 0f);
        boxSize = new Vector3(2.2f, 0.9f, 3.2f);
    }

    // The finished Smokehouse (Food_Spoilage_and_Preservation.md 5): a 2 m square log house about 2.4 m to its ridge, door in the front (+Z), over a ring of stones round a
    // fire pit, with a small vent at the ridge. Raw meat (red) hangs inside where the doorway shows it, darkening to smoked brown when it is done; Firewood is stacked against
    // the right wall outside. While the fire burns the doorway glows (StructureGlow) and smoke rises from the vent (KilnSmoke). No two faces share a plane: the walls overlap at
    // the corners and the roof boards overhang them.
    static void BuildSmokehouse(Transform parent, WoodPileState state, Material bark, List<GameObject> pieces, out Vector3 boxCenter, out Vector3 boxSize)
    {
        SmokeRules.Phase phase = WellsAndOuthouses.SmokePhaseOf(state);
        bool burning = phase == SmokeRules.Phase.Smoking;
        const float half = 1f, wall = 1.7f, thick = 0.12f;
        Earth(Piece(parent, pieces, PrimitiveType.Cube, new Vector3(0f, 0.01f, 0f), Vector3.zero, new Vector3(2.1f, 0.02f, 2.1f), null), SoilColor);
        // The walls: back, left and right whole; the front in two leaves round a 0.7 m doorway, with a lintel.
        Piece(parent, pieces, PrimitiveType.Cube, new Vector3(0f, wall / 2f, -half), Vector3.zero, new Vector3(2f * half + thick, wall, thick), bark);
        Piece(parent, pieces, PrimitiveType.Cube, new Vector3(-half, wall / 2f, 0f), Vector3.zero, new Vector3(thick, wall, 2f * half - 0.02f), bark);
        Piece(parent, pieces, PrimitiveType.Cube, new Vector3(half, wall / 2f, 0f), Vector3.zero, new Vector3(thick, wall, 2f * half - 0.02f), bark);
        Piece(parent, pieces, PrimitiveType.Cube, new Vector3(-0.68f, wall / 2f, half), Vector3.zero, new Vector3(0.66f, wall, thick), bark);
        Piece(parent, pieces, PrimitiveType.Cube, new Vector3(0.68f, wall / 2f, half), Vector3.zero, new Vector3(0.66f, wall, thick), bark);
        Piece(parent, pieces, PrimitiveType.Cube, new Vector3(0f, wall - 0.2f, half), Vector3.zero, new Vector3(0.72f, 0.4f, thick * 0.9f), bark);
        // The roof: two boards meeting at the ridge, overhanging the walls, and the vent cap on top.
        Tinted(Piece(parent, pieces, PrimitiveType.Cube, new Vector3(-0.55f, wall + 0.33f, 0f), new Vector3(0f, 0f, 33f), new Vector3(1.35f, 0.06f, 2.4f), null), Color.Lerp(BenchWoodColor, SootColor, 0.3f));
        Tinted(Piece(parent, pieces, PrimitiveType.Cube, new Vector3(0.55f, wall + 0.33f, 0f), new Vector3(0f, 0f, -33f), new Vector3(1.35f, 0.06f, 2.4f), null), Color.Lerp(BenchWoodColor, SootColor, 0.3f));
        Tinted(Piece(parent, pieces, PrimitiveType.Cube, new Vector3(0f, wall + 0.78f, 0f), Vector3.zero, new Vector3(0.36f, 0.14f, 0.5f), null), SootColor);
        // The fire pit: a ring of stones, its bed glowing while it burns.
        for (int i = 0; i < 8; i++)
        {
            float a = i * Mathf.PI / 4f;
            Tinted(Piece(parent, pieces, PrimitiveType.Cube, new Vector3(Mathf.Cos(a) * 0.32f, 0.08f, Mathf.Sin(a) * 0.32f), new Vector3(0f, -a * Mathf.Rad2Deg, 0f), new Vector3(0.16f, 0.14f, 0.2f), null), SlabColor);
        }
        Tinted(Piece(parent, pieces, PrimitiveType.Cylinder, new Vector3(0f, 0.03f, 0f), Vector3.zero, new Vector3(0.46f, 0.02f, 0.46f), null), burning ? Color.Lerp(SootColor, EmberColor, 0.6f) : SootColor);
        // The meat on its rails: what is loaded (raw red), or what waits (smoked brown), up to 10 shown, hanging where the doorway shows them.
        int raw = state.SmokeRaw, smoked = state.SmokedMeat + state.SmokedFish + state.SmokedHides;
        int shown = Mathf.Min(10, raw > 0 ? raw : smoked);
        Color meat = raw > 0 ? (state.SmokeRunning ? Color.Lerp(RawMeatColor, SmokedMeatColor, 0.5f) : RawMeatColor) : SmokedMeatColor;
        for (int i = 0; i < shown; i++)
            Tinted(Piece(parent, pieces, PrimitiveType.Cylinder, new Vector3(-0.6f + (i % 5) * 0.3f, 1.25f, -0.35f + (i / 5) * 0.5f), Vector3.zero, new Vector3(0.12f, 0.14f, 0.12f), null), meat);
        // Firewood stacked against the right wall, outside.
        for (int i = 0; i < Mathf.Min(state.SmokeFirewood, SmokeRules.FirewoodCap); i++)
            Piece(parent, pieces, PrimitiveType.Cylinder, new Vector3(half + 0.2f + (i % 2) * 0.15f, 0.08f + (i / 2) * 0.13f, -0.5f + (i % 3) * 0.02f), new Vector3(90f, 0f, 0f), new Vector3(0.12f, 0.3f, 0.12f), bark);
        boxCenter = new Vector3(0f, 1.2f, 0f);
        boxSize = new Vector3(2.1f, 2.4f, 2.1f);
    }

    // The Root Cellar's plot (Food_Spoilage_and_Preservation.md 6; sunk into the ground, terrain digging 2026-12-24): stakes at the dug-out's corners and, as
    // it is dug, a pit going down to GroundCutRules.DepthAt - earth walls round the passage and the room, a flat floor under the room and a ramp up the
    // passage to the door face - with the dirt ring (RootCellarRules.ApronStrips) covering the terrain hole's ragged edge. The terrain is opened under it by
    // GroundCuts; the floor, walls, ramp and ring are Solid (the terrain's own collider has a hole there). The dug earth is its own Dirt Heap beside it
    // (WellsAndOuthouses.AddDigYield); the Stone, Logs and Lumber delivered lie on the ring.
    static void BuildRootCellarSite(Transform parent, WoodPileState state, Material bark, List<GameObject> pieces, System.Random random, out Vector3 boxCenter, out Vector3 boxSize)
    {
        float ph = RootCellarRules.PassageHalfWidth, hw = RootCellarRules.InnerHalfWidth, door = RootCellarRules.DoorFaceZ;
        float mid = RootCellarRules.PassageBackZ, back = RootCellarRules.RoomBackZ;
        float depth = GroundCutRules.DepthAt(state.digProgress, RootCellarRules.FloorDepth);
        foreach (Vector2 corner in new[] { new Vector2(-hw, back), new Vector2(hw, back), new Vector2(-ph, door), new Vector2(ph, door) })
            Piece(parent, pieces, PrimitiveType.Cylinder, new Vector3(corner.x * 1.15f, 0.25f, corner.y + (corner.y > 0f ? 0.1f : -0.1f)), Vector3.zero, new Vector3(0.04f, 0.25f, 0.04f), bark);

        if (depth <= 0.001f)
        {
            // Marked out, not dug yet: the outline in bare earth on the grass.
            Earth(Piece(parent, pieces, PrimitiveType.Cube, new Vector3(0f, 0.012f, (door + mid) / 2f), Vector3.zero, new Vector3(ph * 2f, 0.01f, door - mid), null), SoilColor);
            Earth(Piece(parent, pieces, PrimitiveType.Cube, new Vector3(0f, 0.012f, (mid + back) / 2f), Vector3.zero, new Vector3(hw * 2f, 0.01f, mid - back), null), SoilColor);
            boxCenter = new Vector3(0f, 0.15f, (door + back) / 2f);
            boxSize = new Vector3(hw * 2f, 0.3f, door - back);
        }
        else
        {
            Color pit = GroundSkirt.DugEarth * 0.8f;
            const float wall = 0.2f;
            // The dirt ring over the terrain hole's edge, lying on the ground (GroundSkirt; solid).
            GroundSkirt.Ring(parent, pieces, RootCellarRules.ApronStrips(), GroundSkirt.DugEarth);
            // The earth walls, from the pit's floor up to the ground beside them (higher than the site's own level on a slope): either side of the passage
            // and of the room, the room's back, and the shoulders where the room is wider than the passage.
            foreach (float side in new[] { -1f, 1f })
            {
                EarthWall(parent, pieces, new CutRect(side * ph + (side < 0f ? -wall : 0f), side * ph + (side < 0f ? 0f : wall), mid, door), -depth, pit);
                EarthWall(parent, pieces, new CutRect(side * hw + (side < 0f ? -wall : 0f), side * hw + (side < 0f ? 0f : wall), back, mid), -depth, pit);
                EarthWall(parent, pieces, side < 0f ? new CutRect(-hw - wall, -ph, mid, mid + wall) : new CutRect(ph, hw + wall, mid, mid + wall), -depth, pit);
            }
            EarthWall(parent, pieces, new CutRect(-hw - wall, hw + wall, back - wall, back), -depth, pit);
            // The ramp up the passage, from the pit's floor at the room to the ground at the door face.
            Earth(Solid(Sloped(parent, pieces, new Vector3(0f, GroundSkirt.LocalGround(parent, 0f, door), door), new Vector3(0f, -depth, mid), ph * 2f, 0.3f, null)), pit);
            // The room's floor is the interaction box (what the Shovel and the Hammer are aimed at, from the edge or from down in the pit).
            Earth(Piece(parent, pieces, PrimitiveType.Cube, new Vector3(0f, -depth - 0.04f, (mid + back) / 2f), Vector3.zero, new Vector3(hw * 2f, 0.1f, mid - back), null), pit * 0.85f);
            boxCenter = new Vector3(0f, -depth - 0.05f, (mid + back) / 2f);
            boxSize = new Vector3(hw * 2f, 0.1f, mid - back);
        }

        // What has been delivered, on the ring: the Stone on the left, the Logs on the right, the Lumber across the front.
        int stone = Mathf.Min(state.Count(RootCellarRules.StoneId), RootCellarRules.SiteStone);
        for (int i = 0; i < stone; i++)
            Tinted(Piece(parent, pieces, PrimitiveType.Cube, new Vector3(-1.75f - (i / 5) * 0.3f, GroundSkirt.LocalGround(parent, -1.75f - (i / 5) * 0.3f, -3.3f + (i % 5) * 0.34f) + 0.12f, -3.3f + (i % 5) * 0.34f), new Vector3(0f, i * 23f, 0f), new Vector3(0.28f, 0.18f, 0.24f), null), SlabColor);
        int logs = Mathf.Min(state.Count(RootCellarRules.LogsId), RootCellarRules.SiteLogs);
        for (int i = 0; i < logs; i++)
            Piece(parent, pieces, PrimitiveType.Cylinder, new Vector3(1.6f + (i % 2) * 0.32f, GroundSkirt.LocalGround(parent, 1.75f, -2.3f) + 0.18f + (i / 2) * 0.3f, -2.3f), new Vector3(90f, 0f, 0f), new Vector3(0.3f, 1.2f, 0.3f), bark);
        int lumber = Mathf.Min(state.Count(RootCellarRules.LumberId), RootCellarRules.SiteLumber);
        for (int i = 0; i < lumber; i++)
            Tinted(Piece(parent, pieces, PrimitiveType.Cube, new Vector3(1.5f, GroundSkirt.LocalGround(parent, 1.5f, 1.75f + i * 0.12f) + 0.06f + i * 0.05f, 1.75f + i * 0.12f), Vector3.zero, new Vector3(1.6f, 0.05f, 0.22f), null), LumberColor);
    }

    // A solid earth wall filling a rectangle of the dug-out's edge (local), from the bottom up to the highest ground beside it.
    static void EarthWall(Transform parent, List<GameObject> pieces, CutRect r, float bottom, Color color)
    {
        float top = GroundSkirt.HighestGround(parent, r) + 0.03f;
        Earth(Solid(Piece(parent, pieces, PrimitiveType.Cube, new Vector3((r.minX + r.maxX) / 2f, (top + bottom) / 2f, (r.minZ + r.maxZ) / 2f), Vector3.zero,
                           new Vector3(r.maxX - r.minX, top - bottom, r.maxZ - r.minZ), null)), color);
    }

    // A slab whose top face runs from `from` to `to` (local), hanging `depth` below that line: a ramp, a sloped roof or wall.
    static GameObject Sloped(Transform parent, List<GameObject> pieces, Vector3 from, Vector3 to, float width, float depth, Material material)
    {
        Vector3 run = to - from;
        Quaternion turn = Quaternion.LookRotation(run.normalized, Vector3.up);
        Vector3 center = (from + to) / 2f - turn * Vector3.up * (depth / 2f);
        return Piece(parent, pieces, PrimitiveType.Cube, center, turn.eulerAngles, new Vector3(width, depth, run.magnitude), material);
    }

    // The Saw Pit's plot: stakes at the trench's corners, the trench darkening and deepening as it is dug, the spoil heaped along the back, and the Logs
    // and Branches delivered at the ends.
    static void BuildSawPitSite(Transform parent, WoodPileState state, Material bark, List<GameObject> pieces, System.Random random, out Vector3 boxCenter, out Vector3 boxSize)
    {
        float hl = SawPitRules.HalfLength, hw = SawPitRules.HalfWidth;
        foreach (Vector2 corner in new[] { new Vector2(-hl, -hw), new Vector2(hl, -hw), new Vector2(-hl, hw), new Vector2(hl, hw) })
            Piece(parent, pieces, PrimitiveType.Cylinder, new Vector3(corner.x, 0.25f, corner.y), Vector3.zero, new Vector3(0.04f, 0.25f, 0.04f), bark);
        // Marked out, not dug yet: the trench's outline in bare earth on the grass. Once dug it lies open (DrawSunkenPit) and its earth goes on the
        // site's Dirt Heap beside it (WellsAndOuthouses.AddDigYield).
        if (state.digProgress <= 0f)
            Earth(Piece(parent, pieces, PrimitiveType.Cube, new Vector3(0f, 0.012f, 0f), Vector3.zero, new Vector3(2f * hl, 0.01f, 1.1f), null), SoilColor);
        float end = 2.2f; // on the rim at the ends, past the trench's earth walls
        int logs = Mathf.Min(state.Count(SawPitRules.LogsId), SawPitRules.SiteLogs);
        for (int i = 0; i < logs; i++)
        {
            float x = end + (i % 2) * 0.32f;
            Piece(parent, pieces, PrimitiveType.Cylinder, new Vector3(x, GroundSkirt.LocalGround(parent, x, 0f) + 0.16f + (i / 2) * 0.3f, 0f), new Vector3(90f, 0f, 0f), new Vector3(0.3f, 1.1f, 0.3f), bark);
        }
        int branches = Mathf.Min(state.Count(SawPitRules.BranchesId), SawPitRules.SiteBranches);
        for (int i = 0; i < branches; i++)
            Piece(parent, pieces, PrimitiveType.Cylinder, new Vector3(-end, GroundSkirt.LocalGround(parent, -end, 0f) + 0.06f + i * 0.1f, 0f), new Vector3(90f, i * 12f, 0f), new Vector3(0.09f, 0.9f, 0.09f), bark);
        if (!SunkenFloorBox(state, out boxCenter, out boxSize))
        {
            boxCenter = new Vector3(0f, 0.3f, 0f);
            boxSize = new Vector3(2f * hl + 0.4f, 0.7f, 2f * hw + 0.4f);
        }
    }

    static readonly Color SawdustColor = new Color(0.78f, 0.64f, 0.42f);
    static readonly Color SawnLogColor = new Color(0.66f, 0.5f, 0.3f);

    // The finished Saw Pit: a dark trench 3 m long, two sill logs along its edges and a cross log at each end, a log laid along it on the cross logs when
    // there are Logs to saw (its cut end pale), sawdust under it, and the Lumber stacked at the front. 8 static pieces: two sills, two cross logs, the
    // sawdust down on the trench floor, and three stakes for the log stops. The trench itself is the ground's (DrawSunkenPit, 2026-12-26).
    static void BuildSawPit(Transform parent, WoodPileState state, Material bark, List<GameObject> pieces, out Vector3 boxCenter, out Vector3 boxSize)
    {
        float hl = SawPitRules.HalfLength, hw = SawPitRules.HalfWidth;
        foreach (float side in new[] { -1f, 1f })
            Piece(parent, pieces, PrimitiveType.Cylinder, new Vector3(0f, 0.14f, side * 0.62f), new Vector3(0f, 0f, 90f), new Vector3(0.26f, hl + 0.1f, 0.26f), bark);
        foreach (float end in new[] { -1f, 1f })
            Piece(parent, pieces, PrimitiveType.Cylinder, new Vector3(end * (hl - 0.25f), 0.3f, 0f), new Vector3(90f, 0f, 0f), new Vector3(0.22f, 0.8f, 0.22f), bark);
        Tinted(Piece(parent, pieces, PrimitiveType.Cylinder, new Vector3(0f, -SawPitRules.PitDepth + 0.025f, 0f), Vector3.zero, new Vector3(1.3f, 0.01f, 0.7f), null), SawdustColor);
        for (int i = 0; i < 3; i++)
            Piece(parent, pieces, PrimitiveType.Cylinder, new Vector3(-0.6f + i * 0.6f, 0.35f, -0.8f), Vector3.zero, new Vector3(0.05f, 0.35f, 0.05f), bark);
        // The log being sawn, when there are Logs, and the rest piled at the back end.
        int logs = state.Count(SawPitRules.LogsId) + state.Count(SawPitRules.PeeledLogId);
        if (logs > 0)
        {
            Piece(parent, pieces, PrimitiveType.Cylinder, new Vector3(0f, 0.55f, 0f), new Vector3(0f, 0f, 90f), new Vector3(0.3f, hl - 0.1f, 0.3f), bark);
            Tinted(Piece(parent, pieces, PrimitiveType.Cylinder, new Vector3(hl - 0.08f, 0.55f, 0f), new Vector3(0f, 0f, 90f), new Vector3(0.28f, 0.01f, 0.28f), null), SawnLogColor);
        }
        for (int i = 1; i < Mathf.Min(logs, SawPitRules.LogsCap); i++)
            Piece(parent, pieces, PrimitiveType.Cylinder, new Vector3(-0.8f + (i % 3) * 0.5f, 0.16f + ((i - 1) / 3) * 0.3f, -hw - 0.35f), new Vector3(0f, 0f, 90f), new Vector3(0.28f, 0.4f, 0.28f), bark);
        // The Lumber stacked at the front, up to 12 boards shown.
        int lumber = Mathf.Min(state.Count(SawPitRules.LumberId), 12);
        for (int i = 0; i < lumber; i++)
            Tinted(Piece(parent, pieces, PrimitiveType.Cube, new Vector3(-0.4f + (i % 3) * 0.28f, 0.04f + (i / 3) * 0.06f, hw + 0.4f), Vector3.zero, new Vector3(1.6f, 0.05f, 0.24f), null), LumberColor);
        boxCenter = new Vector3(0f, 0.45f, 0f);
        boxSize = new Vector3(2f * hl + 0.2f, 0.9f, 2f * hw + 0.3f);
    }

    // --- The Hide Frame (HideFrameRules, Tanning_Hides_and_Furs.md 3) ---

    static readonly Color HideHairColor = new Color(0.42f, 0.27f, 0.15f);
    static readonly Color FurHairColor = new Color(0.4f, 0.36f, 0.3f);
    static readonly Color ScrapedHideColor = new Color(0.86f, 0.78f, 0.62f);
    static readonly Color RawhideColor = new Color(0.78f, 0.62f, 0.38f);
    static readonly Color CordageColor = new Color(0.55f, 0.45f, 0.3f);
    static readonly Color SoftHideColor = new Color(0.93f, 0.9f, 0.82f);

    // A square pole frame about 2 m tall: two uprights set in the ground, a top and a bottom crossbar, and two braces at the foot. 6 static pieces.
    // The hide laced in it shows as a panel: hair-brown while it is being scraped, pale once scraped and drying, golden when it is Rawhide; furs as
    // up to four small panels side by side.
    static void BuildHideFrame(Transform parent, WoodPileState state, Material bark, List<GameObject> pieces, out Vector3 boxCenter, out Vector3 boxSize)
    {
        const float half = 0.75f, top = 1.9f, low = 0.3f;
        foreach (float side in new[] { -1f, 1f })
        {
            Piece(parent, pieces, PrimitiveType.Cylinder, new Vector3(side * half, top / 2f + 0.05f, 0f), Vector3.zero, new Vector3(0.08f, top / 2f + 0.05f, 0.08f), bark);
            Piece(parent, pieces, PrimitiveType.Cylinder, new Vector3(side * half, 0.25f, -0.3f), new Vector3(-50f, 0f, 0f), new Vector3(0.05f, 0.4f, 0.05f), bark);
        }
        foreach (float y in new[] { low, top - 0.05f })
            Piece(parent, pieces, PrimitiveType.Cylinder, new Vector3(0f, y, 0f), new Vector3(0f, 0f, 90f), new Vector3(0.06f, half + 0.08f, 0.06f), bark);

        HideFrameRules.Kind kind = HideFrameKindOf(state, out int pieceCount, out string outputId, out int outputCount);
        HideFrameRules.Phase phase = HideFramePhaseOf(state);
        float inner = 2f * half - 0.2f, height = top - low - 0.2f, mid = (top + low) / 2f;
        if (phase != HideFrameRules.Phase.Empty)
        {
            bool furs = kind == HideFrameRules.Kind.Furs;
            bool soft = outputId == HideFrameRules.SoftHideId || outputId == HideFrameRules.SoftFursId;
            Color tone = phase == HideFrameRules.Phase.Scraping ? (furs ? FurHairColor : HideHairColor)
                       : phase == HideFrameRules.Phase.Drying ? ScrapedHideColor
                       : phase == HideFrameRules.Phase.Softening ? Color.Lerp(RawhideColor, SoftHideColor, 0.5f)
                       : soft ? SoftHideColor : RawhideColor;
            // A deer or goat hide shows its own picture (fresh, rawhide or soft), as big as fits the frame with its shape kept; without the art, the tinted panel.
            string hideArt = HideFrameRules.HideArtId(kind, phase, outputId);
            Material hideMat = hideArt != null ? Resources.Load<Material>("Art/" + hideArt) : null;
            Texture hideTex = hideMat != null ? hideMat.GetTexture("_BaseColorMap") : null;
            if (!furs && hideTex != null)
            {
                float maxW = inner, maxH = height * 1.08f, aspect = (float)hideTex.width / hideTex.height; // stretched out to the lacing, bar to bar
                float w = Mathf.Min(maxW, maxH * aspect), h = w / aspect;
                Piece(parent, pieces, PrimitiveType.Quad, new Vector3(0f, mid, 0f), Vector3.zero, new Vector3(w, h, 1f), hideMat);
            }
            else if (!furs)
                Tinted(Piece(parent, pieces, PrimitiveType.Cube, new Vector3(0f, mid, 0f), Vector3.zero, new Vector3(inner * 0.92f, height * 0.9f, 0.02f), null), tone);
            else
            {
                int n = Mathf.Clamp(phase == HideFrameRules.Phase.Scraping ? pieceCount : outputCount, 1, HideFrameRules.FursPerBundle);
                float w = inner / HideFrameRules.FursPerBundle;
                for (int i = 0; i < n; i++)
                {
                    // Each fur its own picture (rabbit, squirrel, fox in turn), hung side by side; without the art, the tinted panel.
                    Material furMat = Resources.Load<Material>("Art/" + HideFrameRules.FurArtId(phase, outputId, i));
                    Texture furTex = furMat != null ? furMat.GetTexture("_BaseColorMap") : null;
                    if (furTex != null)
                    {
                        float aspect = (float)furTex.width / furTex.height, fh = Mathf.Min(height * 0.8f, w * 0.95f / aspect);
                        Piece(parent, pieces, PrimitiveType.Quad, new Vector3(-inner / 2f + w * (i + 0.5f), mid + 0.1f, 0f), Vector3.zero, new Vector3(fh * aspect, fh, 1f), furMat);
                    }
                    else
                        Tinted(Piece(parent, pieces, PrimitiveType.Cube, new Vector3(-inner / 2f + w * (i + 0.5f), mid + 0.15f, 0f), Vector3.zero, new Vector3(w * 0.8f, 0.55f, 0.02f), null), tone);
                }
            }
            // The lacing to the uprights, one cord each side.
            foreach (float side in new[] { -1f, 1f })
                Tinted(Piece(parent, pieces, PrimitiveType.Cube, new Vector3(side * (half - 0.07f), mid, 0f), Vector3.zero, new Vector3(0.1f, height * 0.85f, 0.01f), null), CordageColor);
        }
        boxCenter = new Vector3(0f, top / 2f, -0.1f);
        boxSize = new Vector3(2f * half + 0.2f, top + 0.1f, 0.7f);
    }

    // --- The Tanning Vat (TanningVatRules, Tanning_Hides_and_Furs.md 5) ---

    static readonly Color TanWaterColor = new Color(0.11f, 0.06f, 0.025f);   // strong bark tea, darker than the logs
    static readonly Color TanbarkColor = new Color(0.35f, 0.2f, 0.1f);
    static readonly Color LeatherColor = new Color(0.3f, 0.17f, 0.08f);
    static readonly Color BuckskinFoldColor = new Color(0.72f, 0.55f, 0.34f);

    // A log trough sunk in the ground, about 1.6 x 0.9 m: four side logs, two end logs and a plank lid leaning on one side. 7 static pieces. Inside, the
    // dark bark water when there is water, the hides' edges showing while they soak, and the Leather folded on the lid when it is done; Tanbark heaped beside.
    static void BuildTanningVat(Transform parent, WoodPileState state, Material bark, List<GameObject> pieces, out Vector3 boxCenter, out Vector3 boxSize)
    {
        const float hl = 0.8f, hw = 0.45f;
        // Sunk in its pit (2026-12-26): every piece of the trough, and what is in it, is let down by the same amount (ArtSwap moves the art the same).
        float sink = TanningVatRules.SinkOffset;
        foreach (float side in new[] { -1f, 1f })
            for (int row = 0; row < 2; row++)
                Piece(parent, pieces, PrimitiveType.Cylinder, new Vector3(0f, sink + 0.12f + row * 0.2f, side * hw), new Vector3(0f, 0f, 90f), new Vector3(0.2f, hl + 0.1f, 0.2f), bark);
        foreach (float end in new[] { -1f, 1f })
            Piece(parent, pieces, PrimitiveType.Cylinder, new Vector3(end * hl, sink + 0.22f, 0f), new Vector3(90f, 0f, 0f), new Vector3(0.22f, hw + 0.05f, 0.22f), bark);
        Tinted(Piece(parent, pieces, PrimitiveType.Cube, new Vector3(0f, sink + 0.25f, -hw - 0.35f), new Vector3(-70f, 0f, 0f), new Vector3(2f * hl, 0.05f, 0.7f), null), BenchWoodColor);

        int hides = VatHides(state), water = state.Count(TanningVatRules.WaterId), tanbark = state.Count(TanningVatRules.TanbarkId), leather = VatLeather(state);
        bool soaking = state.jobItem == TanningVatRules.SoakMarker;
        // The bark water is a dark glossy liquid inside the trough, rising with the litres in (full is 80) - VatLiquorTests.
        float liquorFill = Mathf.Clamp01(water / (float)(TanningVatRules.HidesCap * TanningVatRules.WaterPerHide));
        if (soaking)
            liquorFill = Mathf.Max(liquorFill, 0.6f);
        float liquorY = sink + 0.18f + 0.16f * liquorFill;
        if (water > 0 || soaking)
            Liquid(Piece(parent, pieces, PrimitiveType.Cube, new Vector3(0f, liquorY, 0f), Vector3.zero, new Vector3(2f * hl - 0.15f, 0.02f, 2f * hw - 0.15f), null), TanWaterColor);
        for (int i = 0; i < Mathf.Min(hides, TanningVatRules.HidesCap); i++)
            Tinted(Piece(parent, pieces, PrimitiveType.Cube, new Vector3(-0.45f + i * 0.3f, sink + 0.4f, 0.05f * (i % 2)), new Vector3(0f, 0f, 20f), new Vector3(0.25f, 0.02f, 0.5f), null), RawhideColor);
        for (int i = 0; i < Mathf.Min(leather, TanningVatRules.HidesCap); i++)
            Tinted(Piece(parent, pieces, PrimitiveType.Cube, new Vector3(0f, sink + 0.32f + i * 0.03f, -hw - 0.4f), new Vector3(-70f, 0f, 0f), new Vector3(0.7f, 0.025f, 0.45f), null), LeatherColor);
        // The Tanbark heaped beside it, on the rim past the pit's earth wall, so on the ground (not sunk; and not GroundSkirt.LocalGround: with art, the
        // contents are drawn in a scratch object at the world's origin, ArtSwap.BuildContents).
        if (tanbark > 0)
            Tinted(Piece(parent, pieces, PrimitiveType.Sphere, new Vector3(hl + 0.45f, 0.08f, 0.2f), Vector3.zero, new Vector3(0.35f, 0.12f + Mathf.Min(tanbark, 16) * 0.01f, 0.35f), null), TanbarkColor);
        boxCenter = new Vector3(0f, (sink + TanningVatRules.BoxTop) / 2f, 0f);
        boxSize = new Vector3(1.9f, TanningVatRules.BoxTop - sink, 1.2f);                // the logs' length and width plus a little room; ArtSwap's spec matches it exactly
    }

    // The Tanning Vat's site: four stakes at the trough's corners, the pit darkening and widening as it is dug with its spoil heaped beside, and the Logs
    // and Clay delivered laid out at the side (2026-11-25).
    static void BuildTanningVatSite(Transform parent, WoodPileState state, Material bark, List<GameObject> pieces, out Vector3 boxCenter, out Vector3 boxSize)
    {
        const float hl = 0.8f, hw = 0.45f;
        foreach (Vector2 corner in new[] { new Vector2(-hl, -hw), new Vector2(hl, -hw), new Vector2(-hl, hw), new Vector2(hl, hw) })
            Piece(parent, pieces, PrimitiveType.Cylinder, new Vector3(corner.x, 0.2f, corner.y), Vector3.zero, new Vector3(0.04f, 0.2f, 0.04f), bark);
        // Marked out, not dug yet: the pit's outline in bare earth. Once dug it lies open (DrawSunkenPit), its earth on the site's Dirt Heap.
        if (state.digProgress <= 0f)
            Earth(Piece(parent, pieces, PrimitiveType.Cube, new Vector3(0f, 0.012f, 0f), Vector3.zero, new Vector3(2f * hl, 0.01f, 2f * hw), null), SoilColor);
        int logs = Mathf.Min(state.Count(TanningVatRules.LogsId), TanningVatRules.Logs);
        for (int i = 0; i < logs; i++)
        {
            float z = -hw - 0.75f - (i % 2) * 0.24f; // on the rim behind it, past the earth wall and the guard
            Piece(parent, pieces, PrimitiveType.Cylinder, new Vector3(0f, GroundSkirt.LocalGround(parent, 0f, z) + 0.12f + (i / 2) * 0.22f, z), new Vector3(0f, 0f, 90f), new Vector3(0.22f, hl + 0.1f, 0.22f), bark);
        }
        int clay = Mathf.Min(state.Count(TanningVatRules.ClayId), TanningVatRules.Clay);
        for (int i = 0; i < clay; i++)
        {
            float x = hl + 0.75f;
            Tinted(Piece(parent, pieces, PrimitiveType.Sphere, new Vector3(x, GroundSkirt.LocalGround(parent, x, -0.2f + i * 0.4f) + 0.1f, -0.2f + i * 0.4f), Vector3.zero, new Vector3(0.35f, 0.22f, 0.35f), null), ClaySiteColor);
        }
        if (!SunkenFloorBox(state, out boxCenter, out boxSize))
        {
            boxCenter = new Vector3(0f, 0.25f, 0f);
            boxSize = new Vector3(2f * hl + 0.4f, 0.5f, 2f * hw + 0.4f);
        }
    }

    static readonly Color ClaySiteColor = new Color(0.55f, 0.38f, 0.26f);

    // A Raised Bed's site (Gardening GB2): four corner stakes on the square and the Lumber delivered laid beside it.
    static void BuildRaisedBedSite(Transform parent, WoodPileState state, List<GameObject> pieces, out Vector3 boxCenter, out Vector3 boxSize)
    {
        float h = GardenRules.BedSize / 2f;
        foreach (Vector2 c in new[] { new Vector2(-h, -h), new Vector2(h, -h), new Vector2(h, h), new Vector2(-h, h) })
            Tinted(Piece(parent, pieces, PrimitiveType.Cube, new Vector3(c.x, 0.15f, c.y), Vector3.zero, new Vector3(0.04f, 0.3f, 0.04f), null), LumberColor);
        int lumber = Mathf.Min(state.Count(SawPitRules.LumberId), GardenRules.RaisedBedLumber);
        for (int i = 0; i < lumber; i++)
            Tinted(Piece(parent, pieces, PrimitiveType.Cube, new Vector3(0f, 0.03f + i * 0.06f, -h - 0.3f), Vector3.zero, new Vector3(1.6f, 0.05f, 0.24f), null), LumberColor);
        boxCenter = new Vector3(0f, 0.15f, 0f);
        boxSize = new Vector3(GardenRules.BedSize, 0.3f, GardenRules.BedSize);
    }

    // The hides in a Tanning Vat and the Leather it has made: a deer's and a goat's together (L2e).
    internal static int VatHides(WoodPileState s) => s.Count(TanningVatRules.RawhideId) + s.Count(TanningVatRules.GoatRawhideId);
    internal static int VatLeather(WoodPileState s) => s.Count(TanningVatRules.LeatherId) + s.Count(TanningVatRules.GoatLeatherId);

    // What is on a Hide Frame: the kind of hide laced in and how many pieces, or what it has become.
    internal static HideFrameRules.Kind HideFrameKindOf(WoodPileState state, out int pieces, out string outputId, out int outputCount)
    {
        HideFrameRules.Kind kind = HideFrameRules.Kind.None;
        pieces = 0; outputId = null; outputCount = 0;
        foreach (WoodStack stack in state.contents)
        {
            if (stack.count <= 0)
                continue;
            HideFrameRules.Kind k = HideFrameRules.KindOf(stack.itemId);
            if (k != HideFrameRules.Kind.None)
            {
                kind = k;
                pieces += stack.count;
            }
            else if (HideFrameRules.IsOutput(stack.itemId))
            {
                outputId = stack.itemId;
                outputCount += stack.count;
            }
        }
        return kind != HideFrameRules.Kind.None ? kind : HideFrameRules.KindOfOutput(outputId);
    }

    public static HideFrameRules.Phase HideFramePhaseOf(WoodPileState state)
    {
        HideFrameKindOf(state, out int pieces, out string outputId, out int outputCount);
        return HideFrameRules.PhaseOf(pieces > 0, outputCount > 0, state.jobItem);
    }

    // One small piece, by its dry id's shape (the same shapes as on the Potter's Shed's shelf).
    static void KilnPiece(Transform parent, List<GameObject> pieces, string dryId, Vector3 at, Color tone)
    {
        switch (dryId)
        {
            case PotteryRules.DryCupId: Tinted(Piece(parent, pieces, PrimitiveType.Cylinder, at + new Vector3(0f, 0.06f, 0f), Vector3.zero, new Vector3(0.09f, 0.06f, 0.09f), null), tone); break;
            case PotteryRules.DryBowlId: Tinted(Piece(parent, pieces, PrimitiveType.Sphere, at + new Vector3(0f, 0.05f, 0f), Vector3.zero, new Vector3(0.2f, 0.1f, 0.2f), null), tone); break;
            case PotteryRules.DryPotId: Tinted(Piece(parent, pieces, PrimitiveType.Sphere, at + new Vector3(0f, 0.1f, 0f), Vector3.zero, new Vector3(0.22f, 0.2f, 0.22f), null), tone); break;
            case PotteryRules.DryCrockId: Tinted(Piece(parent, pieces, PrimitiveType.Cylinder, at + new Vector3(0f, 0.14f, 0f), Vector3.zero, new Vector3(0.2f, 0.14f, 0.2f), null), tone); break;
            default: Tinted(Piece(parent, pieces, PrimitiveType.Cube, at + new Vector3(0f, 0.07f, 0f), Vector3.zero, new Vector3(0.22f, 0.14f, 0.18f), null), tone); break;
        }
    }

    // A finished Workshop piece standing on the bench (a2-1), a small plain shape for each: the stool's round seat on three legs, the End Table's square top on four legs,
    // the Chair's seat with a back, the Table's long top on four legs. `at` is the bench top where it stands.
    static void FinishedPiece(Transform parent, List<GameObject> pieces, Material bark, string itemId, Vector3 at)
    {
        void Plank(Vector3 offset, Vector3 size) => Tinted(Piece(parent, pieces, PrimitiveType.Cube, at + offset, Vector3.zero, size, bark), BenchWoodColor);
        void Leg(float x, float z, float height) => Piece(parent, pieces, PrimitiveType.Cylinder, at + new Vector3(x, height / 2f, z), Vector3.zero, new Vector3(0.05f, height / 2f, 0.05f), bark);

        // A finished leather piece (tanning slice T5a): folded on the bench, buckskin tan, or fur brown for the fur goods.
        if (ClothingRules.IsPiece(itemId))
        {
            bool fur = itemId == ClothingRules.HatId || itemId == ClothingRules.MittensId;
            Tinted(Piece(parent, pieces, PrimitiveType.Cube, at + new Vector3(0f, 0.04f, 0f), new Vector3(0f, 8f, 0f), new Vector3(0.42f, 0.07f, 0.32f), null), fur ? HideHairColor : BuckskinFoldColor);
            Tinted(Piece(parent, pieces, PrimitiveType.Cube, at + new Vector3(0.02f, 0.1f, 0.01f), new Vector3(0f, -5f, 0f), new Vector3(0.36f, 0.05f, 0.26f), null), fur ? HideHairColor : BuckskinFoldColor);
            return;
        }

        switch (itemId)
        {
            case WorkshopRules.EndTableId:
                Plank(new Vector3(0f, 0.34f, 0f), new Vector3(0.42f, 0.04f, 0.42f));
                foreach (Vector2 leg in new[] { new Vector2(-0.17f, -0.17f), new Vector2(0.17f, -0.17f), new Vector2(-0.17f, 0.17f), new Vector2(0.17f, 0.17f) })
                    Leg(leg.x, leg.y, 0.32f);
                Plank(new Vector3(0f, 0.14f, 0f), new Vector3(0.34f, 0.03f, 0.34f)); // the low shelf
                break;
            case WorkshopRules.ChairId:
                Plank(new Vector3(0f, 0.24f, 0f), new Vector3(0.38f, 0.04f, 0.38f));
                foreach (Vector2 leg in new[] { new Vector2(-0.15f, -0.15f), new Vector2(0.15f, -0.15f), new Vector2(-0.15f, 0.15f), new Vector2(0.15f, 0.15f) })
                    Leg(leg.x, leg.y, 0.22f);
                Plank(new Vector3(0f, 0.5f, -0.17f), new Vector3(0.38f, 0.48f, 0.04f)); // the back
                break;
            case WorkshopRules.TableId:
                Plank(new Vector3(0.05f, 0.4f, 0f), new Vector3(0.9f, 0.05f, 0.5f));
                foreach (Vector2 leg in new[] { new Vector2(-0.35f, -0.2f), new Vector2(0.45f, -0.2f), new Vector2(-0.35f, 0.2f), new Vector2(0.45f, 0.2f) })
                    Leg(leg.x, leg.y, 0.38f);
                break;
            default: // the Rough Stool
                Tinted(Piece(parent, pieces, PrimitiveType.Cylinder, at + new Vector3(0f, 0.17f, 0f), Vector3.zero, new Vector3(0.34f, 0.025f, 0.34f), bark), BenchWoodColor);
                foreach (Vector2 leg in new[] { new Vector2(-0.1f, -0.1f), new Vector2(0.1f, -0.1f), new Vector2(0f, 0.12f) })
                    Piece(parent, pieces, PrimitiveType.Cylinder, at + new Vector3(leg.x, 0.08f, leg.y), Vector3.zero, new Vector3(0.05f, 0.08f, 0.05f), bark);
                break;
        }
    }

    static readonly Color AshColor = new Color(0.55f, 0.55f, 0.52f);
    static readonly Color LyeColor = new Color(0.62f, 0.5f, 0.28f);

    // The Leach Hopper (Potash B): four legs, a wooden trough of Ash with water dripping through it into a clay pot beneath. The fill rises with what it
    // holds and is grey while the Ash is leaching, brown once it is Lye.
    static void BuildLeachHopper(Transform parent, WoodPileState state, Material bark, List<GameObject> pieces, out Vector3 boxCenter, out Vector3 boxSize)
    {
        foreach (Vector2 corner in new[] { new Vector2(-0.42f, -0.42f), new Vector2(0.42f, -0.42f), new Vector2(-0.42f, 0.42f), new Vector2(0.42f, 0.42f) })
            Piece(parent, pieces, PrimitiveType.Cylinder, new Vector3(corner.x, 0.45f, corner.y), Vector3.zero, new Vector3(0.1f, 0.45f, 0.1f), bark);
        Piece(parent, pieces, PrimitiveType.Cube, new Vector3(0f, 0.92f, 0f), Vector3.zero, new Vector3(1.05f, 0.1f, 1.05f), bark);
        foreach (Vector2 side in new[] { new Vector2(0f, -0.5f), new Vector2(0f, 0.5f) })
            Piece(parent, pieces, PrimitiveType.Cube, new Vector3(side.x, 1.15f, side.y), Vector3.zero, new Vector3(1.05f, 0.4f, 0.08f), bark);
        foreach (Vector2 side in new[] { new Vector2(-0.5f, 0f), new Vector2(0.5f, 0f) })
            Piece(parent, pieces, PrimitiveType.Cube, new Vector3(side.x, 1.15f, side.y), Vector3.zero, new Vector3(0.08f, 0.4f, 1.05f), bark);
        // The catch crock is drawn with the fixed pieces, before the changing water, ash and drip (ArtSwap structure_leachhopper, staticPieces 10).
        Tinted(Piece(parent, pieces, PrimitiveType.Cylinder, new Vector3(0f, 0.2f, 0f), Vector3.zero, new Vector3(0.5f, 0.2f, 0.5f), null), ClayColor);

        // The water and the fill are round (a Cylinder is 2 high, so its y scale is half the height) so they sit inside the barrel art's mouth (LeachBarrelArtTests).
        if (state.hopperWater > 0)
            Tinted(Piece(parent, pieces, PrimitiveType.Cylinder, new Vector3(0f, 0.975f, 0f), Vector3.zero,
                         new Vector3(0.95f, (0.02f + 0.04f * Mathf.Clamp01(state.hopperWater / (float)PotashRules.HopperWaterCapacity)) / 2f, 0.95f), null), new Color(0.2f, 0.28f, 0.34f));
        int held = state.Total;
        if (held > 0)
        {
            float level = 0.04f + 0.3f * Mathf.Clamp01(held / (float)PotashRules.HopperCapacity);
            Color fill = state.Count(PotashRules.LyeId) > 0 && state.leachHours <= 0f ? LyeColor : AshColor;
            Tinted(Piece(parent, pieces, PrimitiveType.Cylinder, new Vector3(0f, 0.97f + level / 2f, 0f), Vector3.zero, new Vector3(0.95f, level / 2f, 0.95f), null), fill);
        }

        if (state.leachHours > 0f)
            Tinted(Piece(parent, pieces, PrimitiveType.Sphere, new Vector3(0f, 0.55f, 0f), Vector3.zero, new Vector3(0.06f, 0.3f, 0.06f), null), new Color(0.2f, 0.28f, 0.34f));

        boxCenter = new Vector3(0f, 0.7f, 0f);
        boxSize = new Vector3(1.2f, 1.4f, 1.2f);
    }

    static readonly Color ClayColor = new Color(0.52f, 0.34f, 0.22f);
    static readonly Color SlabColor = new Color(0.42f, 0.41f, 0.39f);

    // Marks a piece as solid: PlacedStructure gives it a collider (the ghost never does), so a roof can shelter and a post can be walked into.
    static GameObject Solid(GameObject piece)
    {
        piece.name = "Solid " + piece.name;
        return piece;
    }

    // The Covered Outdoor Kitchen's hearth: a flat stone slab with a clay-and-stone backing wall behind where the fire sits (the fire itself
    // is a Campfire, FireManager). Shown from the hearth stage on.
    static void BuildKitchenHearth(Transform parent, List<GameObject> pieces, System.Random random)
    {
        Vector3 at = Setbacks.KitchenLayout.HearthLocal;
        Tinted(Piece(parent, pieces, PrimitiveType.Cube, new Vector3(at.x, at.y / 2f, at.z), Vector3.zero, new Vector3(1.5f, at.y, 1.5f), null), SlabColor);
        Tinted(Piece(parent, pieces, PrimitiveType.Cube, new Vector3(at.x, at.y + 0.38f, at.z - 0.72f), Vector3.zero, new Vector3(1.5f, 0.76f, 0.14f), null), ClayColor);
        for (int i = 0; i < 5; i++)
            Stone(parent, pieces, new Vector3(at.x - 0.62f + i * 0.31f, at.y + 0.08f, at.z + 0.7f), 0.26f, random);
        for (int i = 0; i < 4; i++)
            Stone(parent, pieces, new Vector3(at.x - 0.55f + i * 0.37f, at.y + 0.84f, at.z - 0.72f), 0.22f, random);
    }

    // A hearth-stage or roof-stage site: a marked-out plot the size of the roof, four stakes, bare earth, the delivered Stone and Clay beside it;
    // once the hearth is built (the roof stage) the hearth stands on its slab and the Logs, Branches and Tall Grass for the roof lie at the side.
    static void BuildKitchenSite(Transform parent, WoodPileState state, Material bark, List<GameObject> pieces, System.Random random, out Vector3 boxCenter, out Vector3 boxSize)
    {
        const float x = Setbacks.KitchenLayout.HalfWidth - 0.1f, z = Setbacks.KitchenLayout.HalfDepth - 0.1f;
        foreach (Vector2 corner in new[] { new Vector2(-x, -z), new Vector2(x, -z), new Vector2(-x, z), new Vector2(x, z) })
            Piece(parent, pieces, PrimitiveType.Cylinder, new Vector3(corner.x, 0.25f, corner.y), Vector3.zero, new Vector3(0.04f, 0.25f, 0.04f), bark);
        Earth(Piece(parent, pieces, PrimitiveType.Cube, new Vector3(0f, 0.01f, 0f), Vector3.zero, new Vector3(x * 1.85f, 0.01f, z * 1.85f), null), SoilColor);

        bool roofStage = state.kind == PileKind.KitchenRoofSite;
        if (roofStage)
            BuildKitchenHearth(parent, pieces, random);

        // Delivered hearth materials lie beside the plot until the first blow; the roof stage shows the roof timber.
        int stones = Mathf.Min(state.Count(WoodManager.StoneId), 4);
        for (int i = 0; i < stones; i++)
            Stone(parent, pieces, new Vector3(-1.1f + i * 0.34f, 0.12f, 1.0f), 0.34f, random);
        int clay = Mathf.Min(state.Count(WoodManager.ClayId), 2);
        for (int i = 0; i < clay; i++)
            Tinted(Piece(parent, pieces, PrimitiveType.Sphere, new Vector3(0.9f + i * 0.4f, 0.1f, 1.0f), Vector3.zero, new Vector3(0.36f, 0.2f, 0.3f), null), ClayColor);
        int logs = Mathf.Min(state.Count(WoodManager.LogsId), 4);
        for (int i = 0; i < logs; i++)
            Piece(parent, pieces, PrimitiveType.Cylinder, new Vector3(1.3f, 0.17f + i * 0.3f, -0.4f + (i % 2) * 0.2f), new Vector3(90f, 0f, 0f), new Vector3(0.32f, 0.85f, 0.32f), bark);
        int branches = Mathf.Min(state.Count(WoodManager.BranchesId), 8);
        for (int i = 0; i < branches; i++)
            Piece(parent, pieces, PrimitiveType.Cylinder, new Vector3(1.0f + (float)random.NextDouble() * 0.3f, 0.05f + i * 0.035f, -1.1f + (float)random.NextDouble() * 0.3f),
                  new Vector3(90f, (float)random.NextDouble() * 40f - 20f, 0f), new Vector3(0.09f, 0.75f, 0.09f), bark);
        int grass = Mathf.Min(state.Count(WoodManager.TallGrassId), 4);
        for (int i = 0; i < grass; i++)
            Tinted(Piece(parent, pieces, PrimitiveType.Sphere, new Vector3(-1.3f, 0.07f, -0.9f + i * 0.2f), Vector3.zero, new Vector3(0.3f, 0.14f, 0.3f), null), new Color(0.52f, 0.46f, 0.24f));

        boxCenter = new Vector3(0f, 0.125f, 0f);
        boxSize = new Vector3(x * 1.8f, 0.25f, z * 1.8f);
    }

    // The finished kitchen: four posts, a plank roof set well above the fire (higher at the open front so rain runs off the back), a prep table at
    // the back, and the hearth on its slab. Posts, roof and table are Solid, so the roof shelters like the Tent's and the posts are walked round.
    static void BuildKitchen(Transform parent, WoodPileState state, Material bark, List<GameObject> pieces, System.Random random, out Vector3 boxCenter, out Vector3 boxSize)
    {
        const float postX = Setbacks.KitchenLayout.HalfWidth - 0.15f, postZ = Setbacks.KitchenLayout.HalfDepth - 0.15f, top = Setbacks.KitchenLayout.RoofHeight;
        Earth(Piece(parent, pieces, PrimitiveType.Cube, new Vector3(0f, 0.01f, 0f), Vector3.zero, new Vector3(postX * 2f, 0.01f, postZ * 2f), null), SoilColor);
        BuildKitchenHearth(parent, pieces, random);

        foreach (Vector2 corner in new[] { new Vector2(-postX, -postZ), new Vector2(postX, -postZ), new Vector2(-postX, postZ), new Vector2(postX, postZ) })
            Solid(Piece(parent, pieces, PrimitiveType.Cylinder, new Vector3(corner.x, top / 2f, corner.y), Vector3.zero, new Vector3(0.2f, top / 2f, 0.2f), bark));

        // Roof: overlapping planks laid side by side front to back on a gentle slope, with a beam along each edge.
        const int planks = 8;
        float span = Setbacks.KitchenLayout.HalfDepth * 2f + 0.3f;
        for (int i = 0; i < planks; i++)
        {
            float t = i / (float)(planks - 1);
            float z = Mathf.Lerp(-span / 2f, span / 2f, t);
            float y = top + 0.12f + Mathf.Lerp(-0.1f, 0.1f, t);
            float tone = 0.85f + (float)random.NextDouble() * 0.3f;
            Solid(Tinted(Piece(parent, pieces, PrimitiveType.Cube, new Vector3(0f, y, z), new Vector3(-3f, 0f, 0f), new Vector3(Setbacks.KitchenLayout.HalfWidth * 2f + 0.4f, 0.07f, span / planks + 0.14f), bark),
                         new Color(0.36f * tone, 0.27f * tone, 0.18f * tone)));
        }
        foreach (float z in new[] { -postZ, postZ })
            Piece(parent, pieces, PrimitiveType.Cylinder, new Vector3(0f, top + (z > 0f ? 0.1f : -0.02f), z), new Vector3(0f, 0f, 90f), new Vector3(0.16f, postX, 0.16f), bark);

        // Prep table at the back right, clear of the fire.
        WorkTable(parent, pieces, bark, new Vector3(0.95f, 0f, -postZ + 0.35f), 1.1f, 0.6f, 0.85f, true);

        boxCenter = new Vector3(0f, top / 2f, 0f);
        boxSize = new Vector3(0.1f, 0.1f, 0.1f); // unused: the finished kitchen's own pieces are what is aimed at and bumped into
    }

    // A work table: a plank top on four legs, centred at (at.x, at.z) with its top at topY. The finished kitchen's prep table (solid: it is the
    // kitchen's own collider) and the Countertop (not solid: the Countertop has its own interaction box) are both drawn with it.
    static void WorkTable(Transform parent, List<GameObject> pieces, Material bark, Vector3 at, float width, float depth, float topY, bool solid)
    {
        var wood = new Color(0.33f, 0.25f, 0.17f);
        GameObject top = Tinted(Piece(parent, pieces, PrimitiveType.Cube, new Vector3(at.x, topY, at.z), Vector3.zero, new Vector3(width, 0.07f, depth), bark), wood);
        if (solid)
            Solid(top);
        float legHeight = topY - 0.03f;
        foreach (Vector2 leg in new[] { new Vector2(-1f, -1f), new Vector2(1f, -1f), new Vector2(-1f, 1f), new Vector2(1f, 1f) })
        {
            GameObject post = Piece(parent, pieces, PrimitiveType.Cube,
                                    new Vector3(at.x + leg.x * (width / 2f - 0.07f), legHeight / 2f, at.z + leg.y * (depth / 2f - 0.06f)), Vector3.zero,
                                    new Vector3(0.07f, legHeight, 0.07f), bark);
            if (solid)
                Solid(post);
        }
    }

    // --- Kitchen add-ons, batch 1. Each is drawn about its slot's middle, facing local +Z (the middle of the kitchen), 0.88 m wide and
    // 0.5 m deep at most, and every collider stays under 1.5 m so it never reads as a roof to OverheadCover (shelter, shade, Bow Drill cover). ---

    // A work surface about 0.9 m high with a lower board, a back lip and a chopping board on top.
    static void BuildCountertop(Transform parent, Material bark, List<GameObject> pieces, out Vector3 boxCenter, out Vector3 boxSize)
    {
        WorkTable(parent, pieces, bark, Vector3.zero, 0.88f, 0.5f, 0.9f, false);
        Tinted(Piece(parent, pieces, PrimitiveType.Cube, new Vector3(0f, 0.3f, 0f), Vector3.zero, new Vector3(0.78f, 0.04f, 0.42f), bark), new Color(0.3f, 0.23f, 0.15f));
        Tinted(Piece(parent, pieces, PrimitiveType.Cube, new Vector3(0f, 0.97f, -0.23f), Vector3.zero, new Vector3(0.88f, 0.1f, 0.04f), bark), new Color(0.33f, 0.25f, 0.17f));
        Tinted(Piece(parent, pieces, PrimitiveType.Cube, new Vector3(-0.15f, 0.945f, 0.02f), new Vector3(0f, 8f, 0f), new Vector3(0.36f, 0.025f, 0.24f), null), new Color(0.55f, 0.43f, 0.28f));

        boxCenter = new Vector3(0f, 0.5f, 0f);
        boxSize = new Vector3(0.88f, 1f, 0.5f);
    }

    // A stone-and-clay firebox with a flat stone top either side of the fire (the fire itself is a second Campfire, FireManager, standing on the
    // firebox at WoodManager.GrillFireSpot) and a rack of green sticks over it. The collider is the firebox only, so the fire above has its own.
    static void BuildGrill(Transform parent, Material bark, List<GameObject> pieces, System.Random random, out Vector3 boxCenter, out Vector3 boxSize)
    {
        const float height = WoodManager.GrillFireHeight;
        Tinted(Piece(parent, pieces, PrimitiveType.Cube, new Vector3(0f, height / 2f, 0f), Vector3.zero, new Vector3(0.88f, height, 0.5f), null), ClayColor);
        foreach (float x in new[] { -0.33f, 0.33f })
            Tinted(Piece(parent, pieces, PrimitiveType.Cube, new Vector3(x, height + 0.015f, 0f), Vector3.zero, new Vector3(0.2f, 0.03f, 0.5f), null), SlabColor); // flat stone top
        foreach (float x in new[] { -0.44f, 0.44f })
            for (int i = 0; i < 2; i++)
                Stone(parent, pieces, new Vector3(x, 0.07f, -0.17f + i * 0.34f), 0.2f, random);

        // The rack: two forked posts either side of the fire and green sticks laid across them.
        var green = new Color(0.34f, 0.4f, 0.2f);
        foreach (float x in new[] { -0.4f, 0.4f })
            Piece(parent, pieces, PrimitiveType.Cylinder, new Vector3(x, height + 0.17f, 0.18f), Vector3.zero, new Vector3(0.04f, 0.17f, 0.04f), bark);
        for (int i = 0; i < 5; i++)
            Tinted(Piece(parent, pieces, PrimitiveType.Cylinder, new Vector3(0f, height + 0.32f, -0.12f + i * 0.08f), new Vector3(0f, 0f, 90f), new Vector3(0.025f, 0.43f, 0.025f), bark), green);

        boxCenter = new Vector3(0f, height / 2f, 0f);
        boxSize = new Vector3(0.88f, height, 0.5f);
    }

    // A work-height table with a clay basin sunk in the top: a rim of boards, the water showing at its level, and a spout at the front.
    static void BuildSlopSink(Transform parent, WoodPileState state, Material bark, List<GameObject> pieces, out Vector3 boxCenter, out Vector3 boxSize)
    {
        WorkTable(parent, pieces, bark, Vector3.zero, 0.88f, 0.5f, 0.85f, false);
        var wood = new Color(0.33f, 0.25f, 0.17f);
        Tinted(Piece(parent, pieces, PrimitiveType.Cube, new Vector3(0f, 0.895f, 0f), Vector3.zero, new Vector3(0.64f, 0.03f, 0.36f), null), ClayColor);
        foreach (float z in new[] { -0.19f, 0.19f })
            Tinted(Piece(parent, pieces, PrimitiveType.Cube, new Vector3(0f, 0.93f, z), Vector3.zero, new Vector3(0.7f, 0.1f, 0.04f), bark), wood);
        foreach (float x in new[] { -0.33f, 0.33f })
            Tinted(Piece(parent, pieces, PrimitiveType.Cube, new Vector3(x, 0.93f, 0f), Vector3.zero, new Vector3(0.04f, 0.1f, 0.4f), bark), wood);

        // The drain spout is drawn with the fixed pieces, before the water (ArtSwap structure_slopsink, staticPieces 11).
        Tinted(Piece(parent, pieces, PrimitiveType.Cylinder, new Vector3(0f, 0.8f, 0.28f), new Vector3(90f, 0f, 0f), new Vector3(0.05f, 0.05f, 0.05f), null), ClayColor); // drain spout

        int capacity = WellsAndOuthouses.Instance != null ? WellsAndOuthouses.Instance.slopSinkLitres : 20;
        float fill = Mathf.Clamp01(state.Total / (float)Mathf.Max(1, capacity));
        if (fill > 0f)
            Tinted(Piece(parent, pieces, PrimitiveType.Cube, new Vector3(0f, 0.905f + 0.03f * fill, 0f), Vector3.zero, new Vector3(0.6f, 0.004f, 0.32f), null), WaterColor);

        boxCenter = new Vector3(0f, 0.5f, 0f);
        boxSize = new Vector3(0.88f, 1f, 0.5f);
    }

    // A stone-lined shaft with the water showing at its level, two posts, a windlass beam and a small plank roof.
    static void BuildWell(Transform parent, WoodPileState state, Material bark, List<GameObject> pieces, System.Random random, out Vector3 boxCenter, out Vector3 boxSize)
    {
        for (int layer = 0; layer < 2; layer++)
            for (int i = 0; i < 12; i++)
            {
                float a = (i + layer * 0.5f) / 12f * Mathf.PI * 2f;
                Stone(parent, pieces, new Vector3(Mathf.Cos(a) * 0.62f, 0.12f + layer * 0.22f, Mathf.Sin(a) * 0.62f), 0.3f, random);
            }

        foreach (float x in new[] { -0.8f, 0.8f })
            Piece(parent, pieces, PrimitiveType.Cylinder, new Vector3(x, 0.75f, 0f), Vector3.zero, new Vector3(0.1f, 0.75f, 0.1f), bark);
        Piece(parent, pieces, PrimitiveType.Cylinder, new Vector3(0f, 1.2f, 0f), new Vector3(0f, 0f, 90f), new Vector3(0.09f, 0.8f, 0.09f), bark); // windlass beam
        Piece(parent, pieces, PrimitiveType.Cube, new Vector3(0f, 1.62f, 0f), new Vector3(0f, 0f, 0f), new Vector3(1.9f, 0.05f, 1.3f), bark);       // plank roof
        Tinted(Piece(parent, pieces, PrimitiveType.Cylinder, new Vector3(0.2f, 0.95f, 0f), Vector3.zero, new Vector3(0.18f, 0.12f, 0.18f), null),
               new Color(0.35f, 0.25f, 0.15f)); // the bucket on its rope

        // The water is drawn last so a Well with art keeps it as its one changing piece (ArtSwap structure_well, staticPieces 29).
        int buffer = WellsAndOuthouses.WellNumbers(state).bufferLitres; // this well's own (Shallow 200, Medium and old wells 150, Deep 120)
        float fill = Mathf.Clamp01(state.litres / (float)Mathf.Max(1, buffer));
        float contaminated = state.contaminatedHours > 0f ? 1f : 0f;
        Color water = Color.Lerp(WaterColor, new Color(0.3f, 0.22f, 0.12f), contaminated);
        // Down at the well's own depth to water since the shaft was sunk (2026-12-26), a little higher as it fills.
        Tinted(Piece(parent, pieces, PrimitiveType.Cylinder, new Vector3(0f, -GroundCutRules.FullDepth(GroundCutRules.WellShape, state.depthToWater) + 0.03f + 0.3f * fill, 0f), Vector3.zero, new Vector3(1f, 0.01f, 1f), null), water);

        boxCenter = new Vector3(0f, 0.6f, 0f);
        boxSize = new Vector3(1.9f, 1.2f, 1.7f);
    }

    // A small shack, door toward +Z (the way the ghost is turned), darker as the pit fills.
    static void BuildOuthouse(Transform parent, WoodPileState state, Material bark, List<GameObject> pieces, out Vector3 boxCenter, out Vector3 boxSize)
    {
        float fill = WellsAndOuthouses.Instance != null ? WellsAndOuthouses.Instance.PitFill(state) : 0f;
        float shade = Mathf.Lerp(1f, 0.55f, fill);
        var wood = new Color(0.3f * shade, 0.22f * shade, 0.15f * shade);

        Tinted(Piece(parent, pieces, PrimitiveType.Cube, new Vector3(0f, 0.03f, 0f), Vector3.zero, new Vector3(1.2f, 0.06f, 1.2f), bark), wood);
        Tinted(Piece(parent, pieces, PrimitiveType.Cube, new Vector3(0f, 1f, -0.55f), Vector3.zero, new Vector3(1.1f, 1.9f, 0.08f), bark), wood);   // back
        Tinted(Piece(parent, pieces, PrimitiveType.Cube, new Vector3(-0.55f, 1f, 0f), Vector3.zero, new Vector3(0.08f, 1.9f, 1.1f), bark), wood);   // left
        Tinted(Piece(parent, pieces, PrimitiveType.Cube, new Vector3(0.55f, 1f, 0f), Vector3.zero, new Vector3(0.08f, 1.9f, 1.1f), bark), wood);    // right
        Tinted(Piece(parent, pieces, PrimitiveType.Cube, new Vector3(0.12f, 0.95f, 0.55f), new Vector3(0f, -35f, 0f), new Vector3(0.7f, 1.8f, 0.06f), bark), wood); // door, ajar
        Tinted(Piece(parent, pieces, PrimitiveType.Cube, new Vector3(0f, 2.0f, 0f), new Vector3(8f, 0f, 0f), new Vector3(1.4f, 0.08f, 1.5f), bark),
               new Color(0.52f, 0.46f, 0.24f)); // thatch roof

        boxCenter = new Vector3(0f, 1f, 0f);
        boxSize = new Vector3(1.3f, 2.1f, 1.3f);
    }

    // A structure's stones (Mike, 2026-12-27: the well site's grey balls and the other drawn stone rings) are the pack's forest stones, the same
    // ones the Rock Storage and Dirt Heap use (WoodPile.MakeStone), still one piece each so ArtSwap's staticPieces counts hold. The ghost passes no list.
    static void Stone(Transform parent, List<GameObject> pieces, Vector3 position, float size, System.Random random) =>
        WoodPile.MakeStone(parent, position, size, random, pieces ?? new List<GameObject>());

    // Bare earth: the real soil (DugEarthLook, 2026-12-27), or the flat colour without it.
    static GameObject Earth(GameObject piece, Color color) => DugEarthLook.Apply(piece, color) ? piece : Tinted(piece, color);

    static GameObject Tinted(GameObject piece, Color color)
    {
        var block = new MaterialPropertyBlock();
        block.SetColor("_BaseColor", color);
        piece.GetComponent<MeshRenderer>().SetPropertyBlock(block);
        return piece;
    }

    // Like Tinted, but glossy, so a liquid surface catches the sky instead of reading as a painted board.
    static GameObject Liquid(GameObject piece, Color color)
    {
        var block = new MaterialPropertyBlock();
        block.SetColor("_BaseColor", color);
        block.SetFloat("_Smoothness", 0.92f);
        block.SetFloat("_Metallic", 0f);
        piece.GetComponent<MeshRenderer>().SetPropertyBlock(block);
        return piece;
    }

    static GameObject Piece(Transform parent, List<GameObject> pieces, PrimitiveType shape, Vector3 position, Vector3 euler, Vector3 scale, Material material)
    {
        GameObject piece = GameObject.CreatePrimitive(shape);
        Object.DestroyImmediate(piece.GetComponent<Collider>());
        piece.transform.SetParent(parent, false);
        piece.transform.localPosition = position;
        piece.transform.localRotation = Quaternion.Euler(euler);
        piece.transform.localScale = scale;
        if (material != null)
            piece.GetComponent<MeshRenderer>().sharedMaterial = material;
        pieces?.Add(piece);
        return piece;
    }
}

// A Well Site, a Well or an Outhouse standing in the World (WoodManager owns the saved state; this draws it and is what the player
// looks at). Structures Slice 1, phase A.
//   Well Site  Shovel (hold click) digs the shaft; R stores the lining Stone then the cap Logs and Branches and E takes them back, both
//              free of the Hammer. Fully stocked, the Hammer (hold click, AxeTool.UpdateHammering) pounds it into the Well; the Hammer
//              also fills in an empty site. (Building and destroying are the Hammer's; digging is the Shovel's.)
//   Well       E fills a Bucket or Canteen, or drinks, from the buffer. R with the Hammer dismantles it.
//   Outhouse Site  The same staged mechanism with no dig stage (WellsAndOuthouses.IsStagedSite/DeliveryOrder/FinishedCost): R stores
//              2 Logs, 6 Branches and 3 Tall Grass over any number of trips, E takes them back (until the Hammer begins), the Hammer pounds it into the Outhouse. The barrel and cache sites work the same.
//   Outhouse   The Shovel (hold click, real time only) digs a new pit and moves the shack once the pit is full. R with the Hammer dismantles it.
public class PlacedStructure : MonoBehaviour, IInteractable, ISecondaryInteractable, IPromptHeader
{
    WoodPileState state;
    Material bark;
    BoxCollider box;
    readonly List<GameObject> pieces = new List<GameObject>();
    KilnSmoke kilnSmoke; // a Kiln's smoke, kept across Rebuild so its particles are not restarted every game hour
    KilnSmoke pitSmoke;  // a Charcoal Pit's, the same smoke made smaller
    KilnSmoke bloomerySmoke; // a Bloomery's, likewise
    KilnSmoke smithySmoke;   // a Smithy's, from its chimney
    KilnSmoke smokehouseSmoke; // a Smokehouse's, from its roof vent
    SwingDoor smokehouseDoor;  // a Smokehouse's plank door, swinging open as the player comes up to it (Mike, 2026-11-23)
    SwingDoor gateLeaf;        // a garden Gate's leaf (GB4a), the same swinging door
    float gateLeafHeight;      // the gate height it was hung for: a new height (a section built beside it) hangs a new leaf

    public WoodPileState State => state;

    static InventoryManager Inventory => InventoryManager.Instance;
    static WellsAndOuthouses Rules => WellsAndOuthouses.Instance;
    string Name => WoodManager.PileName(state.kind);

    public void Bind(WoodPileState pileState, Material barkMaterial)
    {
        state = pileState;
        bark = barkMaterial;
        box = gameObject.AddComponent<BoxCollider>();
        Rebuild();
    }

    public void Rebuild()
    {
        foreach (GameObject piece in pieces)
            if (piece != null)
                Destroy(piece);
        pieces.Clear();
        if (state == null)
            return;

        StructureVisuals.Build(transform, state, bark, pieces, out Vector3 center, out Vector3 size);
        if (state.kind == PileKind.Kiln && ArtSwap.DriveSmoke(transform, state, ref kilnSmoke))
        {
            // A prefab Kiln: its Anchor_Smoke carries the smoke (ArtSwap), so nothing here.
        }
        else if (state.kind == PileKind.Kiln)
        {
            if (kilnSmoke == null)
                kilnSmoke = KilnSmoke.Create(transform);
            kilnSmoke.SetFiring(WellsAndOuthouses.KilnPhaseOf(state) == PotteryRules.KilnPhase.Firing);
        }
        else if (state.kind == PileKind.CharcoalPit)
        {
            if (pitSmoke == null)
            {
                pitSmoke = KilnSmoke.Create(transform);
                pitSmoke.gameObject.name = "Pit Smoke";
                pitSmoke.height = CharcoalRules.SmokeHeight;
                pitSmoke.spreadRadius = CharcoalRules.SmokeSpread;
                pitSmoke.startSizeMin = CharcoalRules.SmokeSizeMin;
                pitSmoke.startSizeMax = CharcoalRules.SmokeSizeMax;
                pitSmoke.puffsPerSecond = CharcoalRules.SmokePuffsPerSecond;
                pitSmoke.riseSpeed = CharcoalRules.SmokeRiseSpeed;
                pitSmoke.maxPuffs = CharcoalRules.SmokeMaxPuffs;
                pitSmoke.Apply();
            }
            pitSmoke.SetFiring(state.PitBurning);
        }
        else if (state.kind == PileKind.Bloomery)
        {
            if (bloomerySmoke == null)
            {
                bloomerySmoke = KilnSmoke.Create(transform);
                bloomerySmoke.gameObject.name = "Bloomery Smoke";
                bloomerySmoke.height = BloomeryRules.SmokeHeight;
                bloomerySmoke.spreadRadius = BloomeryRules.SmokeSpread;
                bloomerySmoke.startSizeMin = BloomeryRules.SmokeSizeMin;
                bloomerySmoke.startSizeMax = BloomeryRules.SmokeSizeMax;
                bloomerySmoke.puffsPerSecond = BloomeryRules.SmokePuffsPerSecond;
                bloomerySmoke.riseSpeed = BloomeryRules.SmokeRiseSpeed;
                bloomerySmoke.maxPuffs = BloomeryRules.SmokeMaxPuffs;
                bloomerySmoke.Apply();
            }
            bloomerySmoke.SetFiring(state.SmeltRunning);
        }
        else if (state.kind == PileKind.Smithy)
        {
            if (smithySmoke == null)
            {
                var chimney = new GameObject("Chimney");
                chimney.transform.SetParent(transform, false);
                chimney.transform.localPosition = new Vector3(SmithyRules.ChimneyX, 0f, SmithyRules.ChimneyZ);
                smithySmoke = KilnSmoke.Create(chimney.transform);
                smithySmoke.gameObject.name = "Smithy Smoke";
                smithySmoke.height = SmithyRules.SmokeHeight;
                smithySmoke.spreadRadius = SmithyRules.SmokeSpread;
                smithySmoke.startSizeMin = SmithyRules.SmokeSizeMin;
                smithySmoke.startSizeMax = SmithyRules.SmokeSizeMax;
                smithySmoke.puffsPerSecond = SmithyRules.SmokePuffsPerSecond;
                smithySmoke.riseSpeed = SmithyRules.SmokeRiseSpeed;
                smithySmoke.maxPuffs = SmithyRules.SmokeMaxPuffs;
                smithySmoke.Apply();
            }
            smithySmoke.SetFiring(SmithyWorking);
        }
        else if (state.kind == PileKind.Smokehouse)
        {
            if (smokehouseSmoke == null)
            {
                smokehouseSmoke = KilnSmoke.Create(transform);
                smokehouseSmoke.gameObject.name = "Smokehouse Smoke";
                smokehouseSmoke.height = SmokeRules.SmokeHeight;
                smokehouseSmoke.spreadRadius = SmokeRules.SmokeSpread;
                smokehouseSmoke.startSizeMin = SmokeRules.SmokeSizeMin;
                smokehouseSmoke.startSizeMax = SmokeRules.SmokeSizeMax;
                smokehouseSmoke.puffsPerSecond = SmokeRules.SmokePuffsPerSecond;
                smokehouseSmoke.riseSpeed = SmokeRules.SmokeRiseSpeed;
                smokehouseSmoke.maxPuffs = SmokeRules.SmokeMaxPuffs;
                smokehouseSmoke.Apply();
            }
            smokehouseSmoke.SetFiring(WellsAndOuthouses.SmokePhaseOf(state) == SmokeRules.Phase.Smoking);
            if (smokehouseDoor == null)
                smokehouseDoor = SwingDoor.Create(transform, new Vector3(-SmokeRules.DoorHalfWidth, SmokeRules.DoorSill, SmokeRules.DoorZ), SmokeRules.DoorHalfWidth * 2f,
                                                  SmokeRules.DoorHeight, 0.045f, Resources.Load<Material>("Art/structure_smokehouse_planks"));
        }
        if (state.kind == PileKind.FenceGate)
        {
            float gateHeight = FenceVisuals.HeightOf(state);
            if (gateLeaf != null && !Mathf.Approximately(gateLeafHeight, gateHeight))
            {
                Destroy(gateLeaf.gameObject);
                gateLeaf = null;
            }
            if (gateLeaf == null)
            {
                gateLeaf = FenceVisuals.GateLeaf(transform, state, gateHeight);
                gateLeafHeight = gateHeight;
            }
        }
        // Wave 8: a flickering glow and embers in the mouth while it burns (the Smithy's and Bloomery's breathe with the bellows).
        if (state.kind == PileKind.Kiln)
            StructureGlow.Drive(transform, state.kind, WellsAndOuthouses.KilnPhaseOf(state) == PotteryRules.KilnPhase.Firing);
        else if (state.kind == PileKind.CharcoalPit)
            StructureGlow.Drive(transform, state.kind, state.PitBurning);
        else if (state.kind == PileKind.Bloomery)
            StructureGlow.Drive(transform, state.kind, state.SmeltRunning);
        else if (state.kind == PileKind.Smithy)
            StructureGlow.Drive(transform, state.kind, SmithyWorking);
        else if (state.kind == PileKind.Smokehouse)
            StructureGlow.Drive(transform, state.kind, WellsAndOuthouses.SmokePhaseOf(state) == SmokeRules.Phase.Smoking);
        box.center = center;
        box.size = size;
        // The finished kitchen has no interaction box (it would be a solid block to walk into): its roof, posts and table are the colliders,
        // so OverheadCover finds the roof and the prompt shows when any of them is aimed at.
        bool kitchen = state.kind == PileKind.Kitchen;
        box.enabled = !kitchen;
        // The Workshop keeps its interaction box (the bench) and also has solid posts, back wall and roof. The Root Cellar's pit is walked down into: its
        // floor, walls, ramp and dirt ring stand in for the terrain's collider, which has a hole there (GroundCuts).
        if (!kitchen && state.kind != PileKind.Workshop && state.kind != PileKind.PotterShed && state.kind != PileKind.Smithy && state.kind != PileKind.RootCellarSite
            && GroundCuts.ShapeOf(state.kind) != GroundCutRules.SawPitShape && GroundCuts.ShapeOf(state.kind) != GroundCutRules.TanningVatShape && GroundCuts.ShapeOf(state.kind) != GroundCutRules.WellShape
            && !WoodManager.IsWalkIn(state.kind))
            return;
        foreach (GameObject piece in pieces)
        {
            if (piece == null || !piece.name.StartsWith("Solid"))
                continue;
            BoxCollider solid = piece.AddComponent<BoxCollider>();
            MeshFilter filter = piece.GetComponent<MeshFilter>();
            if (filter != null && filter.sharedMesh != null && filter.sharedMesh.name.StartsWith("Cylinder"))
                solid.size = new Vector3(1f, 2f, 1f); // the primitive cylinder is two units tall
        }
    }

    static bool Equipped(string itemId) => Inventory != null && Inventory.EquippedTool != null && Inventory.EquippedTool.Id == itemId;

    // Any shovel in hand, stone or iron (ToolRules is the one place that lists them).
    static bool EquippedShovel => Inventory != null && Inventory.EquippedTool != null && ToolRules.IsShovel(Inventory.EquippedTool.Id);

    // --- Prompts ---

    public bool CanInteract(PlayerController player) => state != null && Inventory != null && Rules != null;

    public string InteractionPrompt
    {
        get
        {
            if (state == null || Rules == null)
                return "";
            if (WellsAndOuthouses.IsStagedSite(state.kind))
                return SitePrompt();
            switch (state.kind)
            {
                case PileKind.Well: return WellPrompt();
                case PileKind.DrilledWell: { string pump = PoweredUpgrades.WellLine(state); return WellPrompt() + (pump.Length > 0 ? "\n" + pump : ""); } // slice P2; its pump (E2)
                case PileKind.ThermostatController:
                case PileKind.SinkFaucet: return PoweredUpgrades.Prompt(state); // powered upgrades (E2)
                case PileKind.BatteryCharger: return CordlessTools.Prompt(state); // take the charged packs (E3)
                case PileKind.CabinPropaneHeater:
                case PileKind.CabinElectricHeater: return CabinHeat.Prompt(state); // on or off (H1)
                case PileKind.PowerShedSite: return ElectricianSite.Prompt(state); // book the electrician (E4)
                case PileKind.ChickenCoop: return ChickenCoop.Prompt(state); // the coop screen (L1a)
                case PileKind.ProcessingStation: return ProcessingStation.Prompt(state); // scald, or what to do next (L1d)
                case PileKind.GoatShed: return GoatShed.Prompt(state); // the shed screen (L2a)
                case PileKind.MilkStand: return MilkStand.Prompt(state); // send her back (L2b)
                case PileKind.Rabbitry: return Rabbitry.Prompt(state); // the rabbitry screen (L3)
                case PileKind.DrilledWellSite: return DrilledSitePrompt();
                case PileKind.PowerShed:
                case PileKind.SolarRack:
                case PileKind.Generator: return PowerStructures.Prompt(state);
                case PileKind.Kitchen: return KitchenPrompt();
                case PileKind.Countertop: return Dairy.Prompt(state, Name); // cheese, cream and butter (L2c)
                case PileKind.Grill: return GrillPrompt();
                case PileKind.SlopSink: return SinkPrompt();
                case PileKind.LeachHopper: return HopperPrompt();
                case PileKind.Workshop: return WorkshopPrompt();
                case PileKind.PotterShed: return PotteryPrompt();
                case PileKind.Kiln: return KilnPromptText();
                case PileKind.CharcoalPit: return PitPromptText();
                case PileKind.Bloomery: return BloomeryPromptText();
                case PileKind.Smithy: return SmithyPromptText();
                case PileKind.Smokehouse: return SmokehousePromptText();
                case PileKind.SawPit: return SawPitRules.ActionE(state.Count(SawPitRules.LumberId), state.Count(SawPitRules.TanbarkId), state.Count(SawPitRules.LogsId), state.Count(SawPitRules.PeeledLogId));
                case PileKind.Sawmill: return SawmillPromptText();
                case PileKind.HideFrame: return HideFrameActionE();
                case PileKind.TanningVat: return TanningVatRules.ActionE(VatPhaseNow);
                case PileKind.GardenBed: return GardenBeds.ActionE(state);
                case PileKind.WattleFence:
                case PileKind.DeerFence:
                case PileKind.FenceGate:
                case PileKind.SplitRailFence: return null; // a fence has nothing for E (GB4a)
                // A laid-out site not yet started swaps between a section and a gate (Fence_Layout_and_Supply.md).
                case PileKind.FenceSite: return state.buildProgress > 0f ? null : WoodManager.SiteTypeOf(state) == FenceRules.Type.Gate ? "Make it a section" : "Make it a gate";
                case PileKind.ColdFrameSmall:
                case PileKind.ColdFrameMedium:
                case PileKind.ColdFrameLarge: return ColdFrameRules.LidPrompt(WoodManager.FrameLidIsOpen(state)); // the lid (G1)
                case PileKind.HoopHouseSmall:
                case PileKind.HoopHouseMedium:
                case PileKind.HoopHouseLarge: return HoopPrompt(); // the sides, the snow or new plastic (G2)
                case PileKind.GlassHouseSmall:
                case PileKind.GlassHouseMedium:
                case PileKind.GlassHouseLarge: return GlassHouseRules.VentsPrompt(WoodManager.GlassVentsAreOpen(state)); // the vents (G3)
                case PileKind.SeedlingBench: return GreenhouseBenches.Prompt(state); // sow, take up or clear a tray (G3)
                case PileKind.GreenhouseStove:
                case PileKind.PropaneHeater:
                case PileKind.ElectricHeater:
                case PileKind.WaterBarrels: return GreenhouseHeat.Prompt(state); // light it, or turn it on (G4)
                case PileKind.HoseBib:
                case PileKind.HoseReel:
                case PileKind.HandPump:
                case PileKind.FuelPump: return WateringFittings.Prompt(state); // water the beds, fit the drip kit, or pump (G5)
                case PileKind.VentOpener: return VentOpeners.Prompt(state); // it works by itself (G6)
                default: return OuthousePrompt();
            }
        }
    }

    string SitePrompt()
    {
        string stage = StageNeeds();
        if (!state.IsEmpty)
            return (WellsAndOuthouses.MaterialsLocked(state) ? Name + "  (" + Describe() + ")" : "Take Materials  (" + Describe() + ")") + "\n" + stage;
        // Taking an empty site down is destroying a built structure: the Hammer's job, like Dismantle.
        string removal = !WoodManager.HammerEquipped ? "Equip the Hammer to take the site down"
                       : state.digProgress > 0f ? "E fills the site in (the digging is lost)" : "E removes the site";
        if (state.kind == PileKind.KitchenRoofSite)
            removal = WoodManager.HammerEquipped ? "R dismantles the hearth (fire out)" : "Equip the Hammer to dismantle the hearth (R)";
        // (Name is "Well Site" / "Outhouse Site".)
        return Name + "\n" + stage + "\n" + removal;
    }

    // What the site needs next.
    // compact: one line for a flash (items joined with "; "), otherwise one line per material for the look prompt.
    string StageNeeds(bool compact = false)
    {
        WellsAndOuthouses w = Rules;
        string sep = compact ? "; " : "\n";
        int PackCount(string id) => Inventory != null ? Inventory.Player.Count(id) : 0;
        string Line(string id, int need) => MaterialCheckRules.SiteProgress(ItemDatabase.Get(id)?.DisplayName ?? id, state.Count(id), need, PackCount(id));
        if (WellsAndOuthouses.SiteNeeds(state) == null)
        {
            // Fully stocked: the Hammer finishes it (hold click). Once it has begun the materials are built in.
            string percent = $"{state.buildProgress * 100f:0}%";
            string locked = WellsAndOuthouses.MaterialsLocked(state) ? "\nThe materials are built in - E no longer takes them back" : "";
            string what = state.kind == PileKind.KitchenSite ? " the hearth" : state.kind == PileKind.KitchenRoofSite ? " the roof" : "";
            return (WoodManager.HammerEquipped ? $"Hold click with the Hammer to build{what} ({percent})" : $"Fully stocked - equip the Hammer to build{what} ({percent})") + locked;
        }
        if (WellsAndOuthouses.RequiresDig(state.kind) && state.digProgress < 1f)
        {
            string what = state.kind == PileKind.RootCellarSite ? "Dig out the cellar" : state.kind == PileKind.SawPitSite ? "Dig the saw pit" : state.kind == PileKind.TanningVatSite ? "Dig the vat pit" : "Dig the shaft";
            return EquippedShovel ? $"{what}: hold click ({state.digProgress * 100f:0}%)" : $"{what}: equip the Shovel, hold click ({state.digProgress * 100f:0}%)";
        }
        if (state.kind == PileKind.WellSite)
        {
            int lining = WellsAndOuthouses.NeedOf(state, WoodManager.StoneId); // this well's own: its depth to water sets it
            if (state.Count(WoodManager.StoneId) < lining)
                return "Line it with Stone (R stores Stone you carry)" + (compact ? " - " : sep) + Line(WoodManager.StoneId, lining);
            return "Cap and windlass (R stores them)" + (compact ? " - " : sep)
                   + string.Join(sep, Line(WoodManager.LogsId, w.wellCapLogs), Line(WoodManager.BranchesId, w.wellCapBranches));
        }
        // Any other staged site: what it holds against what it needs, material by material, with what the pack could add.
        var parts = new List<string>();
        foreach (WoodStack c in WellsAndOuthouses.FinishedCostFor(state))
            parts.Add(Line(c.itemId, c.count));
        string stageName = state.kind == PileKind.KitchenSite ? "Hearth stage" : state.kind == PileKind.KitchenRoofSite ? "Hearth built. Roof stage" : "Needs";
        return stageName + " (R stores what you carry)" + (compact ? " - " : sep) + string.Join(sep, parts);
    }

    string Describe()
    {
        var parts = new List<string>();
        foreach (string id in WellsAndOuthouses.DeliveryIds(state.kind))
        {
            int n = state.Count(id);
            if (n > 0)
                parts.Add($"{n} {ItemDatabase.Get(id)?.DisplayName ?? id}");
        }
        return string.Join(", ", parts);
    }

    string KitchenFire()
    {
        CampfireState hearth = WoodManager.Instance != null ? WoodManager.Instance.KitchenHearthOf(state) : null;
        if (hearth == null)
            return "no hearth fire";
        return hearth.lit ? $"hearth lit, {hearth.fuelHours:0.#} h of fuel" : hearth.fuelHours > 0f ? $"hearth out, {hearth.fuelHours:0.#} h of fuel" : "hearth out";
    }

    string KitchenPrompt() => $"{Name}  ({KitchenFire()})\nCook and boil water at the fire; a meal eaten under the roof is a sheltered meal";

    // --- Kitchen add-ons: the Wood-Fired Grill and the Slop Sink ---

    string GrillFire()
    {
        CampfireState fire = WoodManager.Instance != null ? WoodManager.Instance.GrillFireOf(state) : null;
        if (fire == null)
            return "no fire";
        return fire.lit ? $"lit, {fire.fuelHours:0.#} h of fuel" : fire.fuelHours > 0f ? $"out, {fire.fuelHours:0.#} h of fuel" : "out";
    }

    string GrillPrompt() => $"{Name}  ({GrillFire()})\nLight and feed the fire on top; cook meat and fish at it from the Inventory";

    // Water in the sink is kept by quality in the pile's contents, like a barrel's; best quality first when drawn.
    static readonly string[] WaterOrder = { Cooking.PurifiedWaterId, "water_excellent", "water_good", "water_questionable", "water_unsafe" };
    static float lastDrainTime = -10f;

    int SinkCapacity => WoodManager.Instance != null ? WoodManager.Instance.CapacityOf(PileKind.SlopSink) : 20;

    static int ContainerRoom() =>
        Inventory == null ? 0 : Mathf.Max(0, WaterQualities.Capacity(Inventory.Player) - WaterQualities.LitresCarried(Inventory.Player));

    string SinkPrompt()
    {
        // Plumbed from a Drilled Well whose pump has power (E2): the tap runs.
        WoodPileState pumped = PoweredUpgrades.PumpedSource(state);
        if (pumped != null)
            return $"Fill up, or drink  (running water from the well, {pumped.litres} L in it)";
        int litres = state.Total;
        if (litres <= 0)
            return $"{Name}  (empty, holds {SinkCapacity} L)";
        return ContainerRoom() > 0 ? $"Draw water  ({litres} of {SinkCapacity} L in the {Name})" : $"{Name}  ({litres} of {SinkCapacity} L of water)";
    }

    string SinkSecondaryPrompt()
    {
        int carried = Inventory != null ? WaterQualities.LitresCarried(Inventory.Player) : 0;
        int room = SinkCapacity - state.Total;
        if (carried > 0 && room > 0)
            return $"Pour In Water  ({Mathf.Min(room, carried)} L)";
        if (state.Total > 0)
            return $"Drain the {Name}  (empties it onto the ground)";
        return WoodManager.HammerEquipped ? $"Dismantle the {Name}  ({RefundText()})"
                                          : $"Dismantle the {Name}  (needs the Hammer; half the materials back, rounded down)";
    }

    // E: fills the carried Buckets and Canteens, best quality first, as the Water Barrel does.
    void DrawFromSink()
    {
        if (PoweredUpgrades.PumpedSource(state) != null)
        {
            PoweredUpgrades.Interact(state); // the tap (E2)
            return;
        }
        if (state.Total <= 0)
        {
            ToolStatus.Flash($"The {Name} is empty.", 2.5f);
            return;
        }
        int room = ContainerRoom();
        if (room <= 0)
        {
            ToolStatus.Flash(WaterQualities.Capacity(Inventory.Player) > 0 ? "Your water containers are full." : "Needs a Bucket or Canteen to carry water.", 3f);
            return;
        }

        int drawn = 0;
        foreach (string id in WaterOrder)
        {
            if (room <= 0)
                break;
            ItemDefinition water = ItemDatabase.Get(id);
            int n = water != null ? Mathf.Min(Mathf.Min(room, state.Count(id)), Inventory.Player.SpaceFor(water)) : 0;
            if (n <= 0)
                continue;
            int added = Inventory.AddToPlayer(id, n);
            state.Take(id, added);
            room -= added;
            drawn += added;
        }
        if (drawn <= 0)
        {
            ToolStatus.Flash("Too heavy - no room to carry any of it", 3f);
            return;
        }
        WoodManager.Instance.NotifyChanged(state);
        ToolStatus.Flash($"Filled {drawn} L from the {Name}  ({state.Total} L left)", 3f);
    }

    // R: pours carried water in (up to the cap), else drains what is in it onto the ground, else (empty) dismantles it with the Hammer.
    void SinkSecondary()
    {
        int carried = WaterQualities.LitresCarried(Inventory.Player);
        int room = SinkCapacity - state.Total;
        if (carried > 0 && room > 0)
        {
            int poured = 0;
            foreach (string id in WaterOrder)
            {
                if (room <= 0)
                    break;
                int n = Mathf.Min(room, Inventory.Player.Count(id));
                if (n <= 0)
                    continue;
                int removed = Inventory.RemoveFromPlayer(id, n);
                state.Add(id, removed);
                room -= removed;
                poured += removed;
            }
            if (poured > 0)
            {
                if (AudioManager.Instance != null)
                    AudioManager.Instance.Play(SoundCue.Pour);
                WoodManager.Instance.NotifyChanged(state);
                ToolStatus.Flash($"Poured in {poured} L - the {Name} holds {state.Total} L", 3f);
            }
            return;
        }

        if (state.Total > 0)
        {
            state.contents.Clear();
            lastDrainTime = Time.unscaledTime;
            if (AudioManager.Instance != null)
                AudioManager.Instance.Play(SoundCue.Pour);
            WoodManager.Instance.NotifyChanged(state);
            ToolStatus.Flash($"Drained the {Name}.", 3f);
            return;
        }

        if (Time.unscaledTime - lastDrainTime < 1.5f)
            return; // the press that drained it must not also take the empty sink down
        Dismantle();
    }

    // --- The Leach Hopper (Potash B): R stocks Ash and water (separately, any time), E collects the Lye or starts a batch, R with the Hammer dismantles ---

    bool Leaching => state.leachHours > 0f;

    // The Ash in the running batch, and the Ash waiting for the next one (all of it when nothing leaches).
    int HopperBatchAsh => Leaching ? PotashRules.RunningBatch(state.Count(AshRules.ItemId), state.hopperBatch) : 0;
    int HopperAshStock => PotashRules.AshStock(state.Count(AshRules.ItemId), Leaching, state.hopperBatch);
    int HopperAshRoom => PotashRules.Room(state.Total);

    int[] CarriedWater()
    {
        var litres = new int[PotashRules.WaterWorstFirst.Length];
        for (int i = 0; i < litres.Length; i++)
            litres[i] = Inventory.Player.Count(PotashRules.WaterWorstFirst[i]);
        return litres;
    }

    int CarriedWaterLitres()
    {
        int total = 0;
        foreach (int litres in CarriedWater())
            total += litres;
        return total;
    }

    PotashRules.StockPlan CarriedStock() =>
        PotashRules.PlanStock(Inventory.Player.Count(AshRules.ItemId), CarriedWater(), HopperAshRoom, PotashRules.WaterRoom(state.hopperWater));

    string HopperPrompt()
    {
        int ready = state.Count(PotashRules.LyeId), stock = HopperAshStock, water = state.hopperWater;
        if (Leaching)
            return PotashRules.LeachingPrompt(Name, HopperBatchAsh, state.leachHours, ready, stock, water);
        if (ready > 0)
            return $"Collect Lye  ({ready} ready in the {Name})";
        if (stock <= 0 && water <= 0)
            return KnowHowRules.HopperEmptyPrompt(Name, WoodManager.HammerEquipped);
        string line = PotashRules.StockedPrompt(Name, stock, water);
        return WoodManager.HammerEquipped ? line + ". Put the Hammer away to load more" : line;
    }

    string HopperSecondaryPrompt()
    {
        if (WoodManager.HammerEquipped)
            return $"Dismantle the {Name}  (half the Logs and Tall Grass back, rounded down; the Ash and Lye in it come back, the water is lost)";
        PotashRules.StockPlan plan = CarriedStock();
        if (plan.ash <= 0 && plan.litres <= 0 && Inventory.Player.Count(AshRules.ItemId) <= 0 && CarriedWaterLitres() <= 0)
            return KnowHowRules.HopperLoadHelp();
        return PotashRules.LoadPrompt(plan, Inventory.Player.Count(AshRules.ItemId), CarriedWaterLitres(), HopperAshRoom, PotashRules.WaterRoom(state.hopperWater));
    }

    // E: Lye that is ready comes first (even while a batch leaches or stock waits); otherwise it starts a batch when there is Ash and water, or says what is missing.
    void HopperInteract()
    {
        PotashRules.HopperAction action = PotashRules.ActionFor(state.Count(PotashRules.LyeId), Leaching, HopperAshStock, state.hopperWater);
        switch (action)
        {
            case PotashRules.HopperAction.CollectLye: CollectLye(); break;
            case PotashRules.HopperAction.StillLeaching: ToolStatus.Flash(PotashRules.StillLeachingMessage(state.leachHours), 3f); break;
            case PotashRules.HopperAction.Start: HopperStart(); break;
            default: ToolStatus.Flash(PotashRules.NeedToStartMessage(action, HopperAshStock, state.hopperWater), 3.5f); break;
        }
    }

    // Starts a batch of min(Ash stock, stored litres) Lye. Its Ash stays in the hopper (marked as the batch), its water is used up, and the rest stays as stock for the next batch.
    void HopperStart()
    {
        int stock = HopperAshStock;
        int batch = PotashRules.NextBatch(stock, state.hopperWater);
        if (batch <= 0)
            return;
        state.hopperBatch = batch;
        state.hopperWater -= PotashRules.WaterFor(batch);
        state.leachHours = PotashRules.LeachGameHours;
        if (AudioManager.Instance != null)
            AudioManager.Instance.Play(SoundCue.Pour);
        WoodManager.Instance.NotifyChanged(state);
        ToolStatus.Flash(PotashRules.StartedMessage(batch, stock - PotashRules.AshFor(batch), state.hopperWater), 5f);
    }

    // E: the Lye that has finished leaching, as much as the pack can carry.
    void CollectLye()
    {
        int ready = state.Count(PotashRules.LyeId);
        if (ready <= 0)
        {
            ToolStatus.Flash(Leaching ? PotashRules.StillLeachingMessage(state.leachHours) : $"The {Name} has no Lye ready.", 3f);
            return;
        }
        ItemDefinition lye = ItemDatabase.Get(PotashRules.LyeId);
        int fits = lye != null ? Mathf.Min(ready, Inventory.Player.SpaceFor(lye)) : 0;
        if (fits <= 0)
        {
            ToolStatus.Flash("Too heavy - no room to carry any of it", 3f);
            return;
        }
        int added = Inventory.AddToPlayer(PotashRules.LyeId, fits);
        state.Take(PotashRules.LyeId, added);
        WoodManager.Instance.NotifyChanged(state);
        ToolStatus.Flash(added < ready ? $"Took {added} Lye  ({ready - added} left in the {Name}, no room). " + KnowHowRules.LyeTaken
                                       : $"Took {added} Lye. " + KnowHowRules.LyeTaken, 5f);
    }

    // R: with the Hammer it dismantles; without, it stocks Ash and water from the pack, each up to its cap, at any time (a batch that runs keeps going; the new stock waits for the next).
    void HopperSecondary()
    {
        if (WoodManager.HammerEquipped)
        {
            Dismantle();
            return;
        }

        int ashCarried = Inventory.Player.Count(AshRules.ItemId), litresCarried = CarriedWaterLitres();
        int ashRoom = HopperAshRoom, waterRoom = PotashRules.WaterRoom(state.hopperWater);
        PotashRules.StockPlan plan = PotashRules.PlanStock(ashCarried, CarriedWater(), ashRoom, waterRoom);
        if (plan.ash <= 0 && plan.litres <= 0)
        {
            ToolStatus.Flash(PotashRules.LoadRefusedMessage(ashCarried, litresCarried, ashRoom, waterRoom), 4f);
            return;
        }

        if (AudioManager.Instance != null)
            AudioManager.Instance.SilenceNextRemoval();
        int ashTaken = plan.ash > 0 ? Inventory.RemoveFromPlayer(AshRules.ItemId, plan.ash) : 0;
        int litresTaken = 0;
        for (int i = 0; i < plan.water.Length; i++)
        {
            if (plan.water[i] <= 0)
                continue;
            litresTaken += Inventory.RemoveFromPlayer(PotashRules.WaterWorstFirst[i], plan.water[i]);
        }
        state.Add(AshRules.ItemId, ashTaken);
        state.hopperWater += litresTaken;
        if (AudioManager.Instance != null)
            AudioManager.Instance.Play(SoundCue.Pour);
        WoodManager.Instance.NotifyChanged(state);
        var done = new PotashRules.StockPlan { ash = ashTaken, litres = litresTaken, water = plan.water };
        ToolStatus.Flash(PotashRules.LoadedMessage(done, state.Count(AshRules.ItemId), state.hopperWater, ashCarried, litresCarried), 5f);
    }

    // --- The Workshop (Workshop W1(a1)): R stocks the bench, E starts a piece or collects the finished one, R with the Hammer dismantles ---

    bool WorkshopWorking => !string.IsNullOrEmpty(state.jobItem) && state.jobHours > 0f;

    // The piece being made. False when the bench is idle, or when the job names a piece this build does not know.
    bool WorkshopMade(out WorkshopRules.Recipe made)
    {
        made = default;
        return WorkshopWorking && WorkshopRules.TryFind(state.jobItem, out made);
    }

    // The Workshop screen (WorkshopScreen) reads the bench through these: the running piece, a waiting piece, and why a piece can or cannot start now.
    public bool WorkshopRunning(out WorkshopRules.Recipe made) => WorkshopMade(out made);
    public bool WorkshopWaiting(out WorkshopRules.Recipe piece) => WorkshopProduct(out piece, out _);
    public WorkshopRules.Gate WorkshopGateFor(WorkshopRules.Recipe recipe) => WorkshopGate(recipe);

    // A finished piece waiting to be collected.
    bool WorkshopProduct(out WorkshopRules.Recipe piece, out int count)
    {
        foreach (WorkshopRules.Recipe recipe in WorkshopRules.AllPieces)
        {
            int n = state.Count(recipe.itemId);
            if (n > 0)
            {
                piece = recipe;
                count = n;
                return true;
            }
        }
        piece = default;
        count = 0;
        return false;
    }

    // Any felling tool in the pack opens the bench (checked when a job starts, never while it runs).
    static bool CarriesFellingTool() =>
        Inventory != null && AxeRules.FastestCarried(Inventory.Player.Has(AxeRules.AxeId), Inventory.Player.Has(AxeRules.PrimitiveAxeId), Inventory.Player.Has(AxeRules.SawId),
                                                       AxeRules.DefaultPrimitiveFactor, AxeRules.DefaultSawFactor) > 0f;

    WorkshopRules.Gate WorkshopGate(WorkshopRules.Recipe recipe) =>
        WorkshopRules.CanStart(recipe, CarriesFellingTool(), WorkshopWorking, WorkshopProduct(out _, out _),
                               state.Count(WorkshopRules.LogsId), state.Count(WorkshopRules.BranchesId), state.Count(WorkshopRules.CordageId));

    string WorkshopPrompt()
    {
        if (WorkshopProduct(out WorkshopRules.Recipe piece, out _))
            return WorkshopRules.DonePrompt(piece);
        if (WorkshopMade(out WorkshopRules.Recipe made))
            return WorkshopRules.WorkingPrompt(made, state.jobHours);
        return WorkshopRules.OpenPrompt;
    }

    // The stock materials the pack carries that the bench still has room for.
    int WorkshopCarried(out string what)
    {
        what = "";
        int total = 0;
        var names = new List<string>();
        foreach (string id in WorkshopRules.AllStockIds)
        {
            if (!state.Accepts(id))
                continue;
            int n = Inventory.Player.Count(id);
            if (n <= 0)
                continue;
            total += n;
            names.Add(ItemDatabase.Get(id)?.DisplayName ?? id);
        }
        what = string.Join(", ", names);
        return total;
    }

    string WorkshopSecondaryPrompt()
    {
        if (WoodManager.HammerEquipped)
            return WorkshopRules.DismantlePrompt(WorkshopWorking, state.jobHours);
        return WorkshopCarried(out string what) > 0 ? WorkshopRules.StorePrompt(what) : WorkshopRules.DeliverHelp;
    }

    // E: collect a finished piece, or else open the Workshop screen (a job starts there, through TryStartJob).
    void WorkshopInteract()
    {
        if (WorkshopProduct(out WorkshopRules.Recipe piece, out int waiting))
        {
            ItemDefinition item = ItemDatabase.Get(piece.itemId);
            int fits = item != null ? Mathf.Min(waiting, Inventory.Player.SpaceFor(item)) : 0;
            if (fits <= 0)
            {
                ToolStatus.Flash("Too heavy - no room to carry it", 3f);
                return;
            }
            int added = Inventory.AddToPlayer(piece.itemId, fits);
            state.Take(piece.itemId, added);
            WoodManager.Instance.NotifyChanged(state);
            ToolStatus.Flash(added < waiting ? $"Took {added} {piece.name} ({waiting - added} left in the Workshop, no room)." : $"Took the {piece.name}. Sell it at the Trading Post, or keep it.", 4f);
            return;
        }

        WorkshopScreen.Open(this);
    }

    // The one way a job starts (the Workshop screen's Start button calls it): the gate is worked out again on the bench as it is now, so a stale click does nothing. On
    // success it takes the stock, sets the job and returns true with the "Started" message; otherwise false with the reason.
    public bool TryStartJob(WorkshopRules.Recipe recipe, out string message)
    {
        message = "";
        if (state == null || state.kind != PileKind.Workshop || Inventory == null || WoodManager.Instance == null)
            return false;
        int logs = state.Count(WorkshopRules.LogsId), branches = state.Count(WorkshopRules.BranchesId), cordage = state.Count(WorkshopRules.CordageId);
        WorkshopRules.Gate gate = WorkshopGate(recipe);
        if (gate != WorkshopRules.Gate.Ok)
        {
            WorkshopMade(out WorkshopRules.Recipe made);
            message = WorkshopRules.ReasonText(gate, recipe, made, logs, branches, cordage, state.jobHours);
            return false;
        }

        state.Take(WorkshopRules.LogsId, recipe.logs);
        state.Take(WorkshopRules.BranchesId, recipe.branches);
        if (recipe.cordage > 0)
            state.Take(WorkshopRules.CordageId, recipe.cordage);
        state.jobItem = recipe.itemId;
        state.jobHours = recipe.hours;
        WoodManager.Instance.NotifyChanged(state);
        message = WorkshopRules.StartedMessage(recipe);
        return true;
    }

    // --- Leatherwork at the same bench (tanning slice T5a): a leather piece takes its materials when it starts, needs the Knife, and then runs as the bench's job. Since
    // Mike's play-test (2026-11-25) the bench holds leather goods as stock too (WorkshopRules.LeatherStockIds, stored with R), and a piece takes from the bench first ---

    static int PackCount(string itemId) => Inventory != null ? Inventory.Player.Count(itemId) : 0;

    // What the bench holds of a leather good (0 for anything it does not stock, such as a finished Lashing).
    public int LeatherBenchCount(string itemId) => state != null && WorkshopRules.IsLeatherStockId(itemId) ? state.Count(itemId) : 0;

    // The bench and the pack together: what a leather piece can draw on.
    public int LeatherCount(string itemId) => LeatherBenchCount(itemId) + PackCount(itemId);

    public WorkshopRules.Gate LeatherGateFor(ClothingRules.Piece piece) =>
        ClothingRules.CanStart(piece, Inventory != null && Inventory.Player.Has(ClothingRules.KnifeId), WorkshopWorking, WorkshopProduct(out _, out _), LeatherCount);

    // Whether the pack has any bench material to store (the Leatherwork screen's stock button; it stores wood and leather alike, as R does).
    public WorkshopRules.StockGate LeatherStockGateNow() =>
        state == null || Inventory == null ? WorkshopRules.StockGate.NothingCarried
            : WorkshopRules.StockStateOf(WorkshopRules.AllStockIds, PackCount, id => state.Count(id));

    // The one way a leather piece starts (the Leatherwork screen's Start button calls it): the gate is worked out again now; on success the pack's materials are taken and the
    // bench's job set, and the message is the woodwork's "Started" one.
    public bool TryStartLeather(ClothingRules.Piece piece, out string message)
    {
        message = "";
        if (state == null || state.kind != PileKind.Workshop || Inventory == null || WoodManager.Instance == null)
            return false;
        WorkshopRules.Gate gate = LeatherGateFor(piece);
        if (gate != WorkshopRules.Gate.Ok)
        {
            WorkshopMade(out WorkshopRules.Recipe made);
            message = ClothingRules.ReasonText(gate, piece, made, LeatherCount, state.jobHours);
            return false;
        }

        // The bench's stock first, then the pack for the rest.
        foreach (ClothingRules.Need need in piece.needs)
        {
            int fromBench = ClothingRules.TakeFromBench(need.count, LeatherBenchCount(need.itemId));
            if (fromBench > 0)
                state.Take(need.itemId, fromBench);
            if (need.count - fromBench > 0)
                Inventory.RemoveFromPlayer(need.itemId, need.count - fromBench);
        }
        WorkshopRules.Recipe recipe = ClothingRules.AsBenchRecipe(piece);
        state.jobItem = recipe.itemId;
        state.jobHours = recipe.hours;
        WoodManager.Instance.NotifyChanged(state);
        message = WorkshopRules.StartedMessage(recipe);
        return true;
    }

    // R: with the Hammer it dismantles; without, it stocks the bench from the pack (StockFromPack, which the Workshop screen's button and R key share).
    void WorkshopSecondary()
    {
        if (WoodManager.HammerEquipped)
        {
            Dismantle();
            return;
        }

        StockFromPack(out string message);
        ToolStatus.Flash(message, 4f);
    }

    // What the pack could put in the bench now (the pure rule decides: nothing carried, the bench full of what is carried, or something to move).
    public WorkshopRules.StockGate StockGateNow() =>
        state == null || Inventory == null ? WorkshopRules.StockGate.NothingCarried
            : WorkshopRules.StockState(Inventory.Player.Count(WorkshopRules.LogsId), Inventory.Player.Count(WorkshopRules.BranchesId), Inventory.Player.Count(WorkshopRules.CordageId),
                                       state.Count(WorkshopRules.LogsId), state.Count(WorkshopRules.BranchesId), state.Count(WorkshopRules.CordageId));

    // Puts what the pack carries of Logs, Branches and Cordage into the bench, up to the caps (wood keeps its wet or dry day). Works while a job runs. Returns whether anything
    // moved, with the message R flashes. Never dismantles: that is the Hammer's R in the world.
    public bool StockFromPack(out string message)
    {
        message = "Nothing you carry fits. " + WorkshopRules.DeliverHelp;
        if (state == null || state.kind != PileKind.Workshop || Inventory == null || WoodManager.Instance == null)
            return false;

        int stored = 0;
        var names = new List<string>();
        foreach (string id in WorkshopRules.AllStockIds)
        {
            if (!state.Accepts(id))
                continue;
            int n = Mathf.Min(WorkshopRules.CapOf(id) - state.Count(id), Inventory.Player.Count(id));
            if (n <= 0)
                continue;
            if (AudioManager.Instance != null)
                AudioManager.Instance.SilenceNextRemoval();
            var days = new List<(int day, int count)>();
            int removed = Inventory.Player.RemoveBatches(id, n, (day, count) => days.Add((day, count)));
            foreach ((int day, int count) in days)
                state.Add(id, count, WoodManager.IsWood(id) ? day : 0);
            if (removed > 0)
            {
                stored += removed;
                names.Add($"{removed} {ItemDatabase.Get(id)?.DisplayName ?? id}");
            }
        }

        if (stored <= 0)
            return false;
        WoodManager.Instance.NotifyChanged(state);
        message = $"Stored {string.Join(", ", names)}  (the bench holds {state.Count(WorkshopRules.LogsId)} Logs, {state.Count(WorkshopRules.BranchesId)} Branches, {state.Count(WorkshopRules.CordageId)} Cordage)";
        return true;
    }

    // --- The Potter's Shed (Pottery P1): R stocks Clay and Sand, E collects dry pieces or else opens the Potter screen, R with the Hammer dismantles ---

    bool PotteryWorking => !string.IsNullOrEmpty(state.jobItem) && state.jobHours > 0f;

    // The Potter screen (PotteryScreen) reads the shed through these: the running job, the shelf, and why a job can or cannot start now.
    public bool PotteryRunning(out PotteryRules.Recipe made, out int count)
    {
        count = PotteryRules.SavedCount(state.jobCount);
        made = default;
        return PotteryWorking && PotteryRules.TryFind(state.jobItem, out made);
    }

    public List<PotteryRules.ShelfEntry> PotteryShelf() => WellsAndOuthouses.ShelfOf(state);

    public PotteryRules.Gate PotteryGateFor(PotteryRules.Recipe recipe, int count) =>
        PotteryRules.CanStart(recipe, count, PotteryWorking, state.Count(PotteryRules.ClayId), state.Count(PotteryRules.SandId), PotteryRules.FreeSpace(PotteryShelf()));

    string PotteryPrompt()
    {
        int dry = PotteryRules.DryPieces(PotteryShelf(), WellsAndOuthouses.PotteryNow());
        if (dry > 0)
            return PotteryRules.CollectPrompt(dry);
        if (PotteryRunning(out PotteryRules.Recipe made, out int count))
            return PotteryRules.WorkingPrompt(made, count, state.jobHours);
        return PotteryRules.OpenPrompt;
    }

    // The Clay and Sand the pack carries that the shed still has room for.
    int PotteryCarried(out string what)
    {
        what = "";
        int total = 0;
        var names = new List<string>();
        foreach (string id in PotteryRules.StockIds)
        {
            if (!state.Accepts(id))
                continue;
            int n = Inventory.Player.Count(id);
            if (n <= 0)
                continue;
            total += n;
            names.Add(ItemDatabase.Get(id)?.DisplayName ?? id);
        }
        what = string.Join(", ", names);
        return total;
    }

    string PotterySecondaryPrompt()
    {
        if (WoodManager.HammerEquipped)
            return PotteryRules.DismantlePrompt(PotteryWorking, state.jobHours, PotteryRules.WetPieces(PotteryShelf(), WellsAndOuthouses.PotteryNow()));
        return PotteryCarried(out string what) > 0 ? PotteryRules.StorePrompt(what) : PotteryRules.DeliverHelp;
    }

    // E: if any piece on the shelf is dry, take them all (what does not fit stays); otherwise open the Potter screen (a job starts there, through PotteryStartJob).
    void PotteryInteract()
    {
        int now = WellsAndOuthouses.PotteryNow();
        if (PotteryRules.DryPieces(PotteryShelf(), now) <= 0)
        {
            PotteryScreen.Open(this);
            return;
        }

        int took = 0, stayed = 0;
        foreach (PotteryRules.Recipe recipe in PotteryRules.Recipes)
        {
            int dry = 0;
            foreach (PotteryRules.ShelfEntry entry in PotteryShelf())
                if (entry.itemId == recipe.itemId && PotteryRules.IsDry(entry.ready, now))
                    dry += entry.count;
            if (dry <= 0)
                continue;
            ItemDefinition item = ItemDatabase.Get(recipe.itemId);
            int fits = item != null ? Mathf.Min(dry, Inventory.Player.SpaceFor(item)) : 0;
            int added = fits > 0 ? Inventory.AddToPlayer(recipe.itemId, fits) : 0;
            state.Take(recipe.itemId, added); // the lowest day first, which is the dry stacks (their hour is already past)
            took += added;
            stayed += dry - added;
        }
        if (took <= 0)
        {
            ToolStatus.Flash("Too heavy - no room to carry them", 3f);
            return;
        }
        WoodManager.Instance.NotifyChanged(state);
        ToolStatus.Flash(PotteryRules.TookMessage(took, stayed), 4f);
    }

    // The one way a job starts (the Potter screen's Start button calls it): the gate is worked out again on the shed as it is now, so a stale click does nothing. On success it
    // takes the Clay and Sand, sets the job and returns true with the "Started" message; otherwise false with the reason.
    public bool PotteryStartJob(PotteryRules.Recipe recipe, int count, out string message)
    {
        message = "";
        if (state == null || state.kind != PileKind.PotterShed || Inventory == null || WoodManager.Instance == null)
            return false;
        count = PotteryRules.ClampCount(count);
        int clay = state.Count(PotteryRules.ClayId), sand = state.Count(PotteryRules.SandId);
        int free = PotteryRules.FreeSpace(PotteryShelf());
        PotteryRules.Gate gate = PotteryGateFor(recipe, count);
        if (gate != PotteryRules.Gate.Ok)
        {
            PotteryRunning(out PotteryRules.Recipe made, out int madeCount);
            message = PotteryRules.ReasonText(gate, recipe, count, clay, sand, free, state.jobHours, made, madeCount);
            return false;
        }

        state.Take(PotteryRules.ClayId, PotteryRules.ClayFor(recipe, count));
        state.Take(PotteryRules.SandId, PotteryRules.SandFor(recipe, count));
        state.jobItem = recipe.itemId;
        state.jobCount = count;
        state.jobHours = PotteryRules.HoursFor(recipe, count);
        WoodManager.Instance.NotifyChanged(state);
        message = PotteryRules.StartedMessage(recipe, count);
        return true;
    }

    // R: with the Hammer it dismantles; without, it stocks the shed from the pack (PotteryStockFromPack, which the Potter screen's button and R key share).
    void PotterySecondary()
    {
        if (WoodManager.HammerEquipped)
        {
            Dismantle();
            return;
        }

        PotteryStockFromPack(out string message);
        ToolStatus.Flash(message, 4f);
    }

    public PotteryRules.StockGate PotteryStockGateNow() =>
        state == null || Inventory == null ? PotteryRules.StockGate.NothingCarried
            : PotteryRules.StockState(Inventory.Player.Count(PotteryRules.ClayId), Inventory.Player.Count(PotteryRules.SandId),
                                      state.Count(PotteryRules.ClayId), state.Count(PotteryRules.SandId));

    // Puts what the pack carries of Clay and Sand into the shed, up to the caps. Works while a job runs. Returns whether anything moved, with the message R flashes.
    public bool PotteryStockFromPack(out string message)
    {
        message = "Nothing you carry fits. " + PotteryRules.DeliverHelp;
        if (state == null || state.kind != PileKind.PotterShed || Inventory == null || WoodManager.Instance == null)
            return false;

        int stored = 0;
        var names = new List<string>();
        foreach (string id in PotteryRules.StockIds)
        {
            if (!state.Accepts(id))
                continue;
            int n = Mathf.Min(PotteryRules.CapOf(id) - state.Count(id), Inventory.Player.Count(id));
            if (n <= 0)
                continue;
            if (AudioManager.Instance != null)
                AudioManager.Instance.SilenceNextRemoval();
            int removed = Inventory.Player.RemoveBatches(id, n, (day, count) => state.Add(id, count, 0));
            if (removed > 0)
            {
                stored += removed;
                names.Add($"{removed} {ItemDatabase.Get(id)?.DisplayName ?? id}");
            }
        }

        if (stored <= 0)
            return false;
        WoodManager.Instance.NotifyChanged(state);
        message = $"Stored {string.Join(", ", names)}  (the shed holds {state.Count(PotteryRules.ClayId)} Clay, {state.Count(PotteryRules.SandId)} Sand)";
        return true;
    }

    // --- The Kiln (Pottery P2): R loads dry pieces then Firewood from the pack, E lights it or collects what was fired, R with the Hammer takes it down. No screen: prompts only. ---

    PotteryRules.KilnPhase KilnPhaseNow => WellsAndOuthouses.KilnPhaseOf(state);

    string KilnPromptText() =>
        PotteryRules.KilnPrompt(KilnPhaseNow, WellsAndOuthouses.KilnPiecesIn(state), state.Count(PotteryRules.FirewoodId), KilnFiredPieces(), state.Count(PotteryRules.AshId), state.jobHours);

    int KilnFiredPieces()
    {
        int n = 0;
        foreach (PotteryRules.Recipe recipe in PotteryRules.Recipes)
            n += state.Count(recipe.firedId);
        return n;
    }

    // What the pack carries that the kiln would take now (dry pieces in the space left, Firewood to 10), and a short name for it.
    int KilnCarriedLoadable(out string what)
    {
        what = "";
        int total = 0;
        bool pieces = false, wood = false;
        int used = state.KilnSpaceUsed(), fire = state.Count(PotteryRules.FirewoodId);
        foreach (string id in PotteryRules.LoadOrder)
        {
            int n = Mathf.Min(PotteryRules.KilnRoomFor(id, used, fire), Inventory.Player.Count(id));
            if (n <= 0)
                continue;
            total += n;
            if (id == PotteryRules.FirewoodId)
                wood = true;
            else
                pieces = true;
        }
        what = pieces && wood ? "dry pieces and Firewood" : pieces ? "dry pieces" : "Firewood";
        return total;
    }

    string KilnSecondaryPrompt()
    {
        PotteryRules.KilnPhase phase = KilnPhaseNow;
        if (WoodManager.HammerEquipped)
            return PotteryRules.KilnDismantlePrompt(phase, state.jobHours);
        int loadable = KilnCarriedLoadable(out string what);
        return PotteryRules.KilnLoadPrompt(PotteryRules.LoadGate(phase, loadable), what);
    }

    // E: light it when it is ready, say what is missing when it is not, show the hours while it fires, and collect what was fired.
    void KilnInteract()
    {
        PotteryRules.KilnPhase phase = KilnPhaseNow;
        int pieces = WellsAndOuthouses.KilnPiecesIn(state), firewood = state.Count(PotteryRules.FirewoodId);
        switch (phase)
        {
            case PotteryRules.KilnPhase.Firing:
                ToolStatus.Flash(KilnPromptText(), 3f);
                return;
            case PotteryRules.KilnPhase.Done:
                KilnCollect();
                return;
            case PotteryRules.KilnPhase.Ready:
                KilnStartFiring(out string started);
                ToolStatus.Flash(started, 4f);
                return;
            default:
                ToolStatus.Flash(PotteryRules.KilnNotReady(pieces, firewood), 4f);
                return;
        }
    }

    // Lights the kiln: takes the fixed 10 Firewood and starts the 24 hours. The firing marker is jobItem; jobHours is the hours left.
    public bool KilnStartFiring(out string message)
    {
        message = "";
        if (state == null || state.kind != PileKind.Kiln || WoodManager.Instance == null || !PotteryRules.CanFire(KilnPhaseNow))
            return false;
        int pieces = WellsAndOuthouses.KilnPiecesIn(state);
        state.Take(PotteryRules.FirewoodId, PotteryRules.KilnFirewood);
        state.jobItem = PotteryRules.FiringMarker;
        state.jobCount = 0;
        state.jobHours = PotteryRules.KilnFireHours;
        WoodManager.Instance.NotifyChanged(state);
        message = PotteryRules.KilnStarted(pieces);
        return true;
    }

    // Everything fired and the Ash go to the pack; whatever does not fit stays in the kiln.
    void KilnCollect()
    {
        int took = 0, ashTook = 0, stayed = 0;
        var ids = new List<string>();
        foreach (PotteryRules.Recipe recipe in PotteryRules.Recipes)
            ids.Add(recipe.firedId);
        ids.Add(PotteryRules.AshId);
        foreach (string id in ids)
        {
            int n = state.Count(id);
            if (n <= 0)
                continue;
            ItemDefinition item = ItemDatabase.Get(id);
            int fits = item != null ? Mathf.Min(n, Inventory.Player.SpaceFor(item)) : 0;
            int added = fits > 0 ? Inventory.AddToPlayer(id, fits) : 0;
            state.Take(id, added);
            if (id == PotteryRules.AshId)
                ashTook += added;
            else
                took += added;
            stayed += n - added;
        }
        if (took + ashTook > 0)
            WoodManager.Instance.NotifyChanged(state);
        ToolStatus.Flash(PotteryRules.KilnTook(took, ashTook, stayed), 4f);
    }

    // R: with the Hammer it takes the kiln down; without, it loads from the pack (KilnLoadFromPack).
    void KilnSecondary()
    {
        if (WoodManager.HammerEquipped)
        {
            Dismantle();
            return;
        }
        PotteryRules.KilnGate gate = PotteryRules.LoadGate(KilnPhaseNow, KilnCarriedLoadable(out _));
        if (gate != PotteryRules.KilnGate.Ok)
        {
            ToolStatus.Flash(PotteryRules.KilnLoadRefusal(gate), 4f);
            return;
        }
        KilnLoadFromPack(out string message);
        ToolStatus.Flash(message, 4f);
    }

    // Puts the dry pieces first (in the recipe order, up to the 12 space units) and then the Firewood (up to 10) from the pack into the kiln. Returns whether anything moved.
    public bool KilnLoadFromPack(out string message)
    {
        message = PotteryRules.KilnLoadRefusal(PotteryRules.KilnGate.NothingFits);
        if (state == null || state.kind != PileKind.Kiln || Inventory == null || WoodManager.Instance == null || !state.KilnOpen)
            return false;

        int used = state.KilnSpaceUsed(), fire = state.Count(PotteryRules.FirewoodId);
        int moved = 0;
        var names = new List<string>();
        foreach (string id in PotteryRules.LoadOrder)
        {
            int n = Mathf.Min(PotteryRules.KilnRoomFor(id, used, fire), Inventory.Player.Count(id));
            if (n <= 0)
                continue;
            if (AudioManager.Instance != null)
                AudioManager.Instance.SilenceNextRemoval();
            int removed = Inventory.Player.RemoveBatches(id, n, (day, count) => state.Add(id, count, 0));
            if (removed <= 0)
                continue;
            moved += removed;
            names.Add($"{removed} {ItemDatabase.Get(id)?.DisplayName ?? id}");
            if (id == PotteryRules.FirewoodId)
                fire += removed;
            else if (PotteryRules.TryFind(id, out PotteryRules.Recipe recipe))
                used += recipe.space * removed;
        }

        if (moved <= 0)
            return false;
        WoodManager.Instance.NotifyChanged(state);
        message = PotteryRules.KilnLoaded(string.Join(", ", names), WellsAndOuthouses.KilnPiecesIn(state), state.Count(PotteryRules.FirewoodId));
        return true;
    }

    // --- The Smithy (Metalworking M3, as the Workshop): R stocks the forge, E collects a finished good or else opens the Smithy screen, R with the Hammer dismantles ---

    bool SmithyWorking => !string.IsNullOrEmpty(state.jobItem) && state.jobHours > 0f;

    // The good being forged. False when the forge is idle, or when the job names a good this build does not know.
    bool SmithyMade(out SmithyRules.Recipe made)
    {
        made = default;
        return SmithyWorking && SmithyRules.TryFind(state.jobItem, out made);
    }

    // The Smithy screen (SmithyScreen) reads the forge through these: the running good, a waiting good, and why a good can or cannot start now.
    public bool SmithyRunning(out SmithyRules.Recipe made) => SmithyMade(out made);
    public bool SmithyWaiting(out SmithyRules.Recipe good) => SmithyProduct(out good, out _);
    public SmithyRules.Gate SmithyGateFor(SmithyRules.Recipe recipe) => SmithyGate(recipe);

    // A finished good waiting to be collected.
    bool SmithyProduct(out SmithyRules.Recipe good, out int count)
    {
        foreach (SmithyRules.Recipe recipe in SmithyRules.Recipes)
        {
            int n = state.Count(recipe.itemId);
            if (n > 0)
            {
                good = recipe;
                count = n;
                return true;
            }
        }
        good = default;
        count = 0;
        return false;
    }

    SmithyRules.Gate SmithyGate(SmithyRules.Recipe recipe) =>
        SmithyRules.CanStart(recipe, SmithyWorking, SmithyProduct(out _, out _), state.Count(SmithyRules.BarId), state.Count(SmithyRules.CharcoalId),
                             state.Count(SmithyRules.SticksId), state.Count(SmithyRules.CordageId));

    string SmithyPromptText()
    {
        if (SmithyProduct(out SmithyRules.Recipe good, out _))
            return SmithyRules.DonePrompt(good);
        if (SmithyMade(out SmithyRules.Recipe made))
            return SmithyRules.WorkingPrompt(made, state.jobHours);
        return SmithyRules.OpenPrompt;
    }

    // The stock materials the pack carries that the forge still has room for.
    int SmithyCarried(out string what)
    {
        what = "";
        int total = 0;
        var names = new List<string>();
        foreach (string id in SmithyRules.StockIds)
        {
            if (!state.Accepts(id))
                continue;
            int n = Inventory.Player.Count(id);
            if (n <= 0)
                continue;
            total += n;
            names.Add(ItemDatabase.Get(id)?.DisplayName ?? id);
        }
        what = string.Join(", ", names);
        return total;
    }

    string SmithySecondaryPrompt()
    {
        if (WoodManager.HammerEquipped)
            return SmithyRules.DismantlePrompt(SmithyWorking, state.jobHours);
        return SmithyCarried(out string what) > 0 ? SmithyRules.StorePrompt(what) : SmithyRules.DeliverHelp;
    }

    // E: collect a finished good, or else open the Smithy screen (a job starts there, through TryStartForge).
    void SmithyInteract()
    {
        if (SmithyProduct(out SmithyRules.Recipe good, out int waiting))
        {
            ItemDefinition item = ItemDatabase.Get(good.itemId);
            int fits = item != null ? Mathf.Min(waiting, Inventory.Player.SpaceFor(item)) : 0;
            if (fits <= 0)
            {
                ToolStatus.Flash("Too heavy - no room to carry it", 3f);
                return;
            }
            int added = Inventory.AddToPlayer(good.itemId, fits);
            state.Take(good.itemId, added);
            WoodManager.Instance.NotifyChanged(state);
            ToolStatus.Flash(SmithyRules.TookMessage(good, added, waiting - added), 4f);
            return;
        }

        SmithyScreen.Open(this);
    }

    // The one way a job starts (the Smithy screen's Start button calls it): the gate is worked out again on the forge as it is now, so a stale click does nothing. On success it takes
    // the Bar and the Charcoal, sets the job and returns true with the "Started" message; otherwise false with the reason.
    public bool TryStartForge(SmithyRules.Recipe recipe, out string message)
    {
        message = "";
        if (state == null || state.kind != PileKind.Smithy || Inventory == null || WoodManager.Instance == null)
            return false;
        int bars = state.Count(SmithyRules.BarId), charcoal = state.Count(SmithyRules.CharcoalId);
        int sticks = state.Count(SmithyRules.SticksId), cordage = state.Count(SmithyRules.CordageId);
        SmithyRules.Gate gate = SmithyGate(recipe);
        if (gate != SmithyRules.Gate.Ok)
        {
            SmithyMade(out SmithyRules.Recipe made);
            message = SmithyRules.ReasonText(gate, recipe, made, bars, charcoal, state.jobHours, sticks, cordage);
            return false;
        }

        state.Take(SmithyRules.BarId, recipe.bars);
        state.Take(SmithyRules.CharcoalId, recipe.charcoal);
        state.Take(SmithyRules.SticksId, recipe.sticks);
        state.Take(SmithyRules.CordageId, recipe.cordage);
        state.jobItem = recipe.itemId;
        state.jobHours = recipe.hours;
        WoodManager.Instance.NotifyChanged(state);
        message = SmithyRules.StartedMessage(recipe);
        return true;
    }

    // R: with the Hammer it dismantles; without, it stocks the forge from the pack (ForgeStockFromPack, which the Smithy screen's button and R key share).
    void SmithySecondary()
    {
        if (WoodManager.HammerEquipped)
        {
            Dismantle();
            return;
        }

        ForgeStockFromPack(out string message);
        ToolStatus.Flash(message, 4f);
    }

    // What the pack could put in the forge now (the pure rule decides: nothing carried, the forge full of what is carried, or something to move).
    public SmithyRules.StockGate ForgeStockGateNow() =>
        state == null || Inventory == null ? SmithyRules.StockGate.NothingCarried
            : SmithyRules.StockState(Inventory.Player.Count(SmithyRules.BarId), Inventory.Player.Count(SmithyRules.CharcoalId), state.Count(SmithyRules.BarId), state.Count(SmithyRules.CharcoalId),
                                     Inventory.Player.Count(SmithyRules.SticksId), Inventory.Player.Count(SmithyRules.CordageId), state.Count(SmithyRules.SticksId), state.Count(SmithyRules.CordageId));

    // Puts what the pack carries of Iron Bars and Charcoal into the forge, up to the caps. Works while a job runs. Returns whether anything moved, with the message R flashes. Never
    // dismantles: that is the Hammer's R in the world.
    public bool ForgeStockFromPack(out string message)
    {
        message = "Nothing you carry fits. " + SmithyRules.DeliverHelp;
        if (state == null || state.kind != PileKind.Smithy || Inventory == null || WoodManager.Instance == null)
            return false;

        int stored = 0;
        var names = new List<string>();
        foreach (string id in SmithyRules.StockIds)
        {
            if (!state.Accepts(id))
                continue;
            int n = Mathf.Min(SmithyRules.CapOf(id) - state.Count(id), Inventory.Player.Count(id));
            if (n <= 0)
                continue;
            if (AudioManager.Instance != null)
                AudioManager.Instance.SilenceNextRemoval();
            int removed = Inventory.Player.RemoveBatches(id, n, (day, count) => state.Add(id, count, 0));
            if (removed > 0)
            {
                stored += removed;
                names.Add($"{removed} {ItemDatabase.Get(id)?.DisplayName ?? id}");
            }
        }

        if (stored <= 0)
            return false;
        WoodManager.Instance.NotifyChanged(state);
        message = SmithyRules.Stored(string.Join(", ", names), state.Count(SmithyRules.BarId), state.Count(SmithyRules.CharcoalId), state.Count(SmithyRules.SticksId), state.Count(SmithyRules.CordageId));
        return true;
    }

    // --- The Saw Pit (Saw_Pit_Sawmill_and_Salt_Barrel.md 1); AxeTool saws with the Wood Saw ---

    static bool SawEquipped => InventoryManager.Instance != null && InventoryManager.Instance.EquippedTool != null && InventoryManager.Instance.EquippedTool.Id == SawPitRules.SawId;

    static bool DrawKnifeEquipped => InventoryManager.Instance != null && InventoryManager.Instance.EquippedTool != null && InventoryManager.Instance.EquippedTool.Id == SawPitRules.DrawKnifeId;

    int SawPitLogsOn => state.Count(SawPitRules.LogsId) + state.Count(SawPitRules.PeeledLogId);

    string SawPitPromptText() => SawPitHeader();

    // Its status (IPromptHeader): what is on it and stacked by it, and what the tool in hand does there. The draw-knife strokes so far are the pit's
    // buildProgress (a finished pit's is otherwise unused), the saw's its jobHours.
    string SawPitHeader() => SawPitRules.Header(state.Count(SawPitRules.LogsId), state.Count(SawPitRules.PeeledLogId), state.Count(SawPitRules.LumberId),
        state.Count(SawPitRules.TanbarkId), state.jobHours, state.buildProgress, SawEquipped, DrawKnifeEquipped);

    // Logs carried (plain and peeled) and how many of them fit on the pit.
    int SawPitLoadable(out int carried)
    {
        carried = Inventory.Player.Count(SawPitRules.LogsId) + Inventory.Player.Count(SawPitRules.PeeledLogId);
        return Mathf.Min(carried, SawPitRules.LogRoom(SawPitLogsOn));
    }

    string SawPitSecondaryPrompt()
    {
        if (WoodManager.HammerEquipped)
            return SawPitRules.DismantlePrompt;
        int canLoad = SawPitLoadable(out int carried);
        return SawPitRules.LoadPrompt(canLoad, carried);
    }

    // E: takes the Tanbark and then the Lumber stacked by the pit to the pack; with neither, says what to do.
    void SawPitInteract()
    {
        int tanbark = state.Count(SawPitRules.TanbarkId);
        if (tanbark > 0)
        {
            ItemDefinition bark = ItemDatabase.Get(SawPitRules.TanbarkId);
            int fitsBark = bark != null ? Mathf.Min(tanbark, Inventory.Player.SpaceFor(bark)) : 0;
            int tookBark = fitsBark > 0 ? Inventory.AddToPlayer(SawPitRules.TanbarkId, fitsBark) : 0;
            if (tookBark > 0)
            {
                state.Take(SawPitRules.TanbarkId, tookBark);
                WoodManager.Instance.NotifyChanged(state);
            }
            if (state.Count(SawPitRules.LumberId) <= 0)
            {
                ToolStatus.Flash(tookBark > 0 ? $"Took {tookBark} Tanbark." : "No room to carry the Tanbark", 4f);
                return;
            }
        }
        int lumber = state.Count(SawPitRules.LumberId);
        if (lumber <= 0)
        {
            SawPitTakeLogs();
            return;
        }
        ItemDefinition item = ItemDatabase.Get(SawPitRules.LumberId);
        int fits = item != null ? Mathf.Min(lumber, Inventory.Player.SpaceFor(item)) : 0;
        int took = fits > 0 ? Inventory.AddToPlayer(SawPitRules.LumberId, fits) : 0;
        if (took > 0)
        {
            state.Take(SawPitRules.LumberId, took);
            WoodManager.Instance.NotifyChanged(state);
        }
        ToolStatus.Flash(SawPitRules.Took(took, lumber - took), 4f);
    }

    // Nothing stacked beside the pit: E takes the Logs on it back to the pack, the Peeled Logs first, as many as fit (Mike, 2026-12-24).
    void SawPitTakeLogs()
    {
        int onPit = SawPitLogsOn;
        if (onPit <= 0)
        {
            ToolStatus.Flash(SawPitHeader(), 4f);
            return;
        }
        int took = 0;
        foreach (string id in new[] { SawPitRules.PeeledLogId, SawPitRules.LogsId })
        {
            int have = state.Count(id);
            ItemDefinition log = have > 0 ? ItemDatabase.Get(id) : null;
            int fits = log != null ? Mathf.Min(have, Inventory.Player.SpaceFor(log)) : 0;
            int got = fits > 0 ? Inventory.AddToPlayer(id, fits) : 0;
            if (got > 0)
            {
                state.Take(id, got);
                took += got;
            }
        }
        if (took > 0)
            WoodManager.Instance.NotifyChanged(state);
        ToolStatus.Flash(SawPitRules.TookLogs(took, onPit - took), 4f);
    }

    // R: with the Hammer it takes the pit down; without, it lays the Logs carried on it.
    void SawPitSecondary()
    {
        if (WoodManager.HammerEquipped)
        {
            Dismantle();
            return;
        }
        int canLoad = SawPitLoadable(out int carried);
        if (canLoad <= 0)
        {
            ToolStatus.Flash(SawPitRules.LoadPrompt(canLoad, carried) ?? "You're not carrying any Logs", 4f);
            return;
        }
        if (AudioManager.Instance != null)
            AudioManager.Instance.SilenceNextRemoval();
        // Peeled Logs go on as Peeled Logs (so their bark is not stripped twice), then plain Logs.
        int laid = Inventory.Player.RemoveBatches(SawPitRules.PeeledLogId, Mathf.Min(canLoad, Inventory.Player.Count(SawPitRules.PeeledLogId)), (day, count) => state.Add(SawPitRules.PeeledLogId, count, day));
        if (laid < canLoad)
            laid += Inventory.Player.RemoveBatches(SawPitRules.LogsId, canLoad - laid, (day, count) => state.Add(SawPitRules.LogsId, count, day));
        if (laid <= 0)
            return;
        WoodManager.Instance.NotifyChanged(state);
        ToolStatus.Flash(SawPitRules.Loaded(laid, SawPitLogsOn), 4f);
    }

    // --- The Sawmill (Saw_Pit_Sawmill_and_Salt_Barrel.md 2): R loads Logs, the water wheel saws them hour by hour (WellsAndOuthouses.OnHour), E takes the Lumber ---

    static bool CreekInFlood => StreamManager.State == StreamState.FlashFlood;

    string SawmillPromptText() => SawmillRules.Prompt(state.Count(SawmillRules.LogsId), state.Count(SawmillRules.LumberId), CreekInFlood);

    int SawmillLoadable(out int carried)
    {
        carried = Inventory.Player.Count(SawmillRules.LogsId);
        return Mathf.Min(carried, SawmillRules.LogRoom(state.Count(SawmillRules.LogsId)));
    }

    string SawmillSecondaryPrompt()
    {
        if (WoodManager.HammerEquipped)
            return SawmillRules.DismantlePrompt;
        int canLoad = SawmillLoadable(out int carried);
        return SawmillRules.LoadPrompt(canLoad, carried);
    }

    // E: takes the Lumber waiting in the mill to the pack; with none, says what the mill is doing.
    void SawmillInteract()
    {
        int lumber = state.Count(SawmillRules.LumberId);
        if (lumber <= 0)
        {
            ToolStatus.Flash(SawmillRules.NothingToTake(state.Count(SawmillRules.LogsId), CreekInFlood), 4f);
            return;
        }
        ItemDefinition item = ItemDatabase.Get(SawmillRules.LumberId);
        int fits = item != null ? Mathf.Min(lumber, Inventory.Player.SpaceFor(item)) : 0;
        int took = fits > 0 ? Inventory.AddToPlayer(SawmillRules.LumberId, fits) : 0;
        if (took > 0)
        {
            state.Take(SawmillRules.LumberId, took);
            WoodManager.Instance.NotifyChanged(state);
        }
        ToolStatus.Flash(SawmillRules.Took(took, lumber - took), 4f);
    }

    // R: with the Hammer it takes the mill down; without, it loads the Logs carried.
    void SawmillSecondary()
    {
        if (WoodManager.HammerEquipped)
        {
            Dismantle();
            return;
        }
        int canLoad = SawmillLoadable(out int carried);
        if (canLoad <= 0)
        {
            ToolStatus.Flash(SawmillRules.LoadPrompt(canLoad, carried), 4f);
            return;
        }
        if (AudioManager.Instance != null)
            AudioManager.Instance.SilenceNextRemoval();
        int laid = Inventory.Player.RemoveBatches(SawmillRules.LogsId, canLoad, (day, count) => state.Add(SawmillRules.LogsId, count, day));
        if (laid <= 0)
            return;
        WoodManager.Instance.NotifyChanged(state);
        ToolStatus.Flash(SawmillRules.Loaded(laid, state.Count(SawmillRules.LogsId)), 4f);
    }

    // --- The Hide Frame (HideFrameRules, Tanning_Hides_and_Furs.md 3); MeleeAttack scrapes with the Knife through ScrapeHideFrame ---

    static HideFrameRules.Kind HideFrameKindOf(WoodPileState s, out int pieces, out string outputId, out int outputCount) =>
        StructureVisuals.HideFrameKindOf(s, out pieces, out outputId, out outputCount);
    static HideFrameRules.Phase HideFramePhaseOf(WoodPileState s) => StructureVisuals.HideFramePhaseOf(s);

    static bool KnifeEquipped => InventoryManager.Instance != null && InventoryManager.Instance.EquippedTool != null && KnifeRules.IsKnife(InventoryManager.Instance.EquippedTool.Id);

    string HideFramePromptText()
    {
        HideFrameRules.Kind kind = HideFrameKindOf(state, out int pieces, out string outputId, out int outputCount);
        ItemDefinition output = outputId != null ? ItemDatabase.Get(outputId) : null;
        bool dryingNow = SpoilageManager.Instance == null || SpoilageManager.Instance.DriesNow;
        return HideFrameRules.Prompt(HideFramePhaseOf(state), kind, pieces, state.jobHours, KnifeEquipped, dryingNow, output != null ? output.DisplayName : outputId, outputCount,
                                     outputId != null && HideFrameRules.Softens(outputId));
    }

    // E's line: what E does at this step, or nothing.
    string HideFrameActionE()
    {
        HideFrameKindOf(state, out _, out string outputId, out _);
        ItemDefinition output = outputId != null ? ItemDatabase.Get(outputId) : null;
        return HideFrameRules.ActionE(HideFramePhaseOf(state), state.jobHours, output != null ? output.DisplayName : outputId);
    }

    // R's line: with the Hammer, take the frame down; on an empty frame, lace in the hide R would take; otherwise R does nothing (no line).
    string HideFrameSecondaryPrompt()
    {
        if (WoodManager.HammerEquipped)
            return HideFrameRules.DismantlePrompt;
        if (HideFramePhaseOf(state) != HideFrameRules.Phase.Empty)
            return null;
        string next = NextHideCarried(out _, out int count);
        if (next == null)
            return HideFrameRules.NoHide;
        ItemDefinition item = ItemDatabase.Get(next);
        string name = item != null ? item.DisplayName : next;
        return HideFrameRules.LacePrompt(count > 1 ? $"{count} {name}" : name);
    }

    static readonly string[] LaceOrder =
        { HideRules.DeerHideId, HideRules.SaltedDeerHideId, HideRules.GoatHideId, HideRules.SaltedGoatHideId, HideRules.SmallFursId, HideRules.SaltedFursId, HideFrameRules.RawhideId, HideFrameRules.DriedFursId };

    // The hide R would lace in: a Deer Hide before furs, raw before salted (the raw one spoils), and how many.
    static string NextHideCarried(out HideFrameRules.Kind kind, out int count)
    {
        kind = HideFrameRules.Kind.None; count = 0;
        if (Inventory == null)
            return null;
        foreach (string id in LaceOrder)
        {
            int have = Inventory.Player.Count(id);
            if (have <= 0)
                continue;
            kind = HideFrameRules.LacesToSoften(id) ? HideFrameRules.KindOfOutput(id) : HideFrameRules.KindOf(id);
            count = Mathf.Min(have, HideFrameRules.MaxOn(kind));
            return id;
        }
        return null;
    }

    // R: with the Hammer it takes the frame down; otherwise it laces a hide in (a bundle of furs may mix raw and salted).
    void HideFrameSecondary()
    {
        if (WoodManager.HammerEquipped)
        {
            Dismantle();
            return;
        }
        if (HideFramePhaseOf(state) != HideFrameRules.Phase.Empty)
        {
            ToolStatus.Flash(HideFrameRules.Busy, 3f);
            return;
        }
        string first = NextHideCarried(out HideFrameRules.Kind kind, out int count);
        if (first == null)
        {
            ToolStatus.Flash(HideFrameRules.NoHide, 4f);
            return;
        }
        if (AudioManager.Instance != null)
            AudioManager.Instance.SilenceNextRemoval();
        int laced = 0;
        bool toSoften = HideFrameRules.LacesToSoften(first);
        if (toSoften)
            laced = Inventory.Player.RemoveBatches(first, count, (day, n) => state.Add(first, n, 0)); // Rawhide or Dried Furs: ready to soften
        else
            foreach (string id in new[] { HideRules.DeerHideId, HideRules.SaltedDeerHideId, HideRules.GoatHideId, HideRules.SaltedGoatHideId, HideRules.SmallFursId, HideRules.SaltedFursId })
            {
                if (laced >= count || HideFrameRules.KindOf(id) != kind)
                    continue;
                laced += Inventory.Player.RemoveBatches(id, Mathf.Min(count - laced, Inventory.Player.Count(id)), (day, n) => state.Add(id, n, day));
            }
        if (laced <= 0)
            return;
        state.jobHours = 0f;
        state.jobItem = null;
        WoodManager.Instance.NotifyChanged(state);
        ToolStatus.Flash(toSoften ? HideFrameRules.LacedToSoften(kind, laced) : HideFrameRules.Laced(kind, laced), 4f);
    }

    // E: takes Rawhide or Dried Furs off the frame; an unscraped hide comes back off whole; otherwise it says where the frame is.
    void HideFrameInteract()
    {
        HideFrameRules.Phase phase = HideFramePhaseOf(state);
        HideFrameRules.Kind kind = HideFrameKindOf(state, out int pieces, out string outputId, out int outputCount);
        if (phase == HideFrameRules.Phase.Scraping && state.jobHours <= 0f)
        {
            int back = 0;
            for (int i = state.contents.Count - 1; i >= 0; i--)
            {
                WoodStack stack = state.contents[i];
                if (!HideFrameRules.Laces(stack.itemId) || stack.count <= 0)
                    continue;
                int got = Inventory.AddToPlayer(stack.itemId, stack.count, stack.day);
                back += got;
                stack.count -= got;
                if (stack.count <= 0)
                    state.contents.RemoveAt(i);
            }
            if (back > 0)
                WoodManager.Instance.NotifyChanged(state);
            ToolStatus.Flash(back > 0 ? HideFrameRules.TookBack(kind, back) : "No room in your pack", 3f);
            return;
        }
        if (phase != HideFrameRules.Phase.Done)
        {
            ToolStatus.Flash(HideFramePromptText(), 4f);
            return;
        }
        ItemDefinition item = ItemDatabase.Get(outputId);
        int fits = item != null ? Mathf.Min(outputCount, Inventory.Player.SpaceFor(item)) : 0;
        int took = fits > 0 ? Inventory.AddToPlayer(outputId, fits) : 0;
        if (took > 0)
        {
            state.Take(outputId, took);
            WoodManager.Instance.NotifyChanged(state);
        }
        ToolStatus.Flash(HideFrameRules.Took(took, item != null ? item.DisplayName : outputId, outputCount - took), 4f);
    }

    // One Knife blow aimed at a Hide Frame within reach (MeleeAttack, at the click): a scraping stroke if a hide is on it to scrape. Returns false
    // when the blow did not land on a frame that needed it, so the Knife goes on to strike as usual.
    public static bool ScrapeHideFrame(PlayerController player)
    {
        if (player == null || !player.AimRaycast(HideFrameRules.ReachMetres, out RaycastHit hit))
            return false;
        PlacedStructure frame = hit.collider.GetComponentInParent<PlacedStructure>();
        if (frame == null || frame.state == null || frame.state.kind != PileKind.HideFrame)
            return false;
        WoodPileState s = frame.state;
        HideFrameRules.Phase phase = HideFramePhaseOf(s);
        if (phase == HideFrameRules.Phase.Softening || phase == HideFrameRules.Phase.Done)
        {
            SoftenStroke(frame, s, phase);
            return true;
        }
        if (phase != HideFrameRules.Phase.Scraping)
        {
            ToolStatus.Flash(frame.HideFramePromptText(), 3f);
            return true;
        }
        HideFrameRules.Kind kind = HideFrameKindOf(s, out int pieces, out _, out _);
        s.jobHours = HideFrameRules.AfterStroke(s.jobHours, kind, out bool done);
        if (done)
        {
            string outputId = HideFrameRules.OutputFor(kind);
            int count = HideFrameRules.OutputCount(kind, pieces);
            s.contents.RemoveAll(stack => HideFrameRules.Laces(stack.itemId));
            s.Add(outputId, count, 0);
            s.jobItem = HideFrameRules.DryingMarker;
            s.jobHours = 0f;
            ToolStatus.Banner(HideFrameRules.Scraped(kind), 5f);
            ToolEvents.JobFinished();
        }
        WoodManager.Instance.NotifyChanged(s);
        return true;
    }

    // Brain tanning (slice T3): one Knife stroke working Rawhide or Dried Furs soft. The first stroke mixes the brains with water in the Crock Pot
    // (WaterLitres taken from the pack, the worst water first); when the strokes are done it is a Soft Hide or Soft Furs, ready for the Smokehouse.
    static void SoftenStroke(PlacedStructure frame, WoodPileState s, HideFrameRules.Phase phase)
    {
        HideFrameKindOf(s, out _, out string outputId, out int outputCount);
        if (outputId == null || !HideFrameRules.TrySoften(outputId, out string softId))
        {
            ToolStatus.Flash(frame.HideFramePromptText(), 3f);
            return;
        }
        HideFrameRules.Kind kind = HideFrameRules.KindOfOutput(outputId);
        if (phase == HideFrameRules.Phase.Done)
        {
            InventoryContainer pack = InventoryManager.Instance != null ? InventoryManager.Instance.Player : null;
            int litres = pack != null ? WaterQualities.LitresCarried(pack) : 0;
            string refusal = HideFrameRules.SoftenRefusal(Salting.CrockCarried, litres);
            if (refusal != null)
            {
                ToolStatus.Flash(refusal, 4f);
                return;
            }
            int need = HideFrameRules.WaterLitres;
            for (int i = WaterQualities.AllItemIds.Length - 1; i >= 0 && need > 0; i--)
                need -= pack.Remove(WaterQualities.AllItemIds[i], need);
            if (need > 0)
                pack.Remove(Cooking.PurifiedWaterId, need);
            s.jobItem = HideFrameRules.SofteningMarker;
            s.jobHours = 0f;
        }
        s.jobHours = HideFrameRules.AfterSoftenStroke(s.jobHours, kind, out bool done);
        if (done)
        {
            s.contents.RemoveAll(stack => stack.itemId == outputId);
            s.Add(softId, outputCount, 0);
            s.jobItem = null;
            s.jobHours = 0f;
            ToolStatus.Banner(HideFrameRules.Softened(kind), 5f);
            ToolEvents.JobFinished();
        }
        WoodManager.Instance.NotifyChanged(s);
    }

    // While the Knife is aimed at a Hide Frame with a hide to scrape: the HUD line and the progress bar (MeleeAttack.UpdatePrompt). Null otherwise.
    public static string HideFrameAimText(PlayerController player, out float progress)
    {
        progress = -1f;
        if (player == null || !player.AimRaycast(HideFrameRules.ReachMetres, out RaycastHit hit))
            return null;
        PlacedStructure frame = hit.collider.GetComponentInParent<PlacedStructure>();
        if (frame == null || frame.state == null || frame.state.kind != PileKind.HideFrame)
            return null;
        HideFrameRules.Phase phase = HideFramePhaseOf(frame.state);
        HideFrameRules.Kind kind = HideFrameKindOf(frame.state, out _, out string outputId, out _);
        if (phase == HideFrameRules.Phase.Softening)
        {
            progress = HideFrameRules.SoftenPercent(frame.state.jobHours, kind) / 100f;
            return $"Work the hide soft (hold click): {HideFrameRules.SoftenPercent(frame.state.jobHours, kind)}%";
        }
        if (phase == HideFrameRules.Phase.Done && outputId != null && HideFrameRules.Softens(outputId))
            return "Work it soft (hold click): needs a Crock Pot and 1 litre of water";
        if (phase != HideFrameRules.Phase.Scraping)
            return null;
        progress = HideFrameRules.Percent(frame.state.jobHours, kind) / 100f;
        return $"Scrape the hide (hold click): {HideFrameRules.Percent(frame.state.jobHours, kind)}%";
    }

    // --- The Tanning Vat (TanningVatRules, Tanning_Hides_and_Furs.md 5) ---

    TanningVatRules.Phase VatPhaseNow => TanningVatRules.PhaseOf(state.jobItem == TanningVatRules.SoakMarker, StructureVisuals.VatHides(state),
        state.Count(TanningVatRules.TanbarkId), state.Count(TanningVatRules.WaterId), StructureVisuals.VatLeather(state));

    string VatPromptText() => TanningVatRules.Prompt(VatPhaseNow, StructureVisuals.VatHides(state), state.Count(TanningVatRules.TanbarkId),
        state.Count(TanningVatRules.WaterId), StructureVisuals.VatLeather(state), state.jobHours);

    TanningVatRules.LoadPlan VatPlan() => TanningVatRules.PlanLoad(StructureVisuals.VatHides(state), state.Count(TanningVatRules.TanbarkId), state.Count(TanningVatRules.WaterId),
        Inventory.Player.Count(TanningVatRules.RawhideId) + Inventory.Player.Count(TanningVatRules.GoatRawhideId), Inventory.Player.Count(TanningVatRules.TanbarkId), WaterQualities.LitresCarried(Inventory.Player));

    // Why R loads nothing: a raw Deer Hide or furs carried get their own pointer to the Hide Frame.
    string VatNothingToLoad()
    {
        InventoryContainer pack = Inventory.Player;
        bool raw = pack.Count(HideRules.DeerHideId) + pack.Count(HideRules.SaltedDeerHideId) + pack.Count(HideRules.GoatHideId) + pack.Count(HideRules.SaltedGoatHideId) > 0;
        bool furs = pack.Count(HideRules.SmallFursId) + pack.Count(HideRules.SaltedFursId) + pack.Count(HideFrameRules.DriedFursId) > 0;
        return TanningVatRules.WrongHideHint(raw, furs) ?? TanningVatRules.NothingToLoad;
    }

    string VatSecondaryPrompt()
    {
        if (WoodManager.HammerEquipped)
            return state.jobItem == TanningVatRules.SoakMarker ? TanningVatRules.CantDismantle : TanningVatRules.DismantlePrompt;
        TanningVatRules.Phase phase = VatPhaseNow;
        if (phase == TanningVatRules.Phase.Soaking || phase == TanningVatRules.Phase.Done)
            return null;
        TanningVatRules.LoadPlan plan = VatPlan();
        if (plan.Any)
            return TanningVatRules.LoadPrompt(plan);
        return phase == TanningVatRules.Phase.Ready ? null : VatNothingToLoad();
    }

    // R: with the Hammer it takes the vat down; otherwise it loads Rawhide, then the Tanbark and water those hides need (the worst water first).
    void VatSecondary()
    {
        if (WoodManager.HammerEquipped)
        {
            Dismantle();
            return;
        }
        TanningVatRules.Phase phase = VatPhaseNow;
        if (phase == TanningVatRules.Phase.Soaking || phase == TanningVatRules.Phase.Done)
        {
            ToolStatus.Flash(phase == TanningVatRules.Phase.Soaking ? TanningVatRules.FullWhileSoaking : VatPromptText(), 3f);
            return;
        }
        TanningVatRules.LoadPlan plan = VatPlan();
        if (!plan.Any)
        {
            ToolStatus.Flash(VatNothingToLoad(), 4f);
            return;
        }
        if (AudioManager.Instance != null)
            AudioManager.Instance.SilenceNextRemoval();
        InventoryContainer pack = Inventory.Player;
        var done = new TanningVatRules.LoadPlan();
        foreach (string hideId in TanningVatRules.HideIds) // a deer's Rawhide first, then a goat's (L2e)
        {
            int want = plan.hides - done.hides;
            if (want <= 0)
                break;
            done.hides += pack.RemoveBatches(hideId, Mathf.Min(want, pack.Count(hideId)), (day, n) => state.Add(hideId, n, 0));
        }
        if (plan.tanbark > 0)
            done.tanbark = pack.RemoveBatches(TanningVatRules.TanbarkId, plan.tanbark, (day, n) => state.Add(TanningVatRules.TanbarkId, n, 0));
        int need = plan.water;
        for (int i = WaterQualities.AllItemIds.Length - 1; i >= 0 && need > 0; i--)
            need -= pack.Remove(WaterQualities.AllItemIds[i], need);
        if (need > 0)
            need -= pack.Remove(Cooking.PurifiedWaterId, need);
        done.water = plan.water - need;
        if (done.water > 0)
            state.Add(TanningVatRules.WaterId, done.water, 0);
        WoodManager.Instance.NotifyChanged(state);
        ToolStatus.Flash(TanningVatRules.Loaded(done), 4f);
    }

    // E: takes the Leather when it is done; starts the soak when there is bark and water for every hide; otherwise says what is missing.
    void VatInteract()
    {
        TanningVatRules.Phase phase = VatPhaseNow;
        if (phase == TanningVatRules.Phase.Done)
        {
            int leather = StructureVisuals.VatLeather(state), took = 0;
            foreach (string leatherId in TanningVatRules.LeatherIds) // Leather and Goat Leather (L2e)
            {
                int here = state.Count(leatherId);
                ItemDefinition item = ItemDatabase.Get(leatherId);
                int fits = item != null ? Mathf.Min(here, Inventory.Player.SpaceFor(item)) : 0;
                int got = fits > 0 ? Inventory.AddToPlayer(leatherId, fits) : 0;
                if (got > 0)
                    state.Take(leatherId, got);
                took += got;
            }
            if (took > 0)
                WoodManager.Instance.NotifyChanged(state);
            ToolStatus.Flash(TanningVatRules.Took(took, leather - took), 4f);
            return;
        }
        if (phase != TanningVatRules.Phase.Ready)
        {
            ToolStatus.Flash(VatPromptText(), 4f);
            return;
        }
        int hides = StructureVisuals.VatHides(state);
        // The bark and water the hides need go into the soak; any extra stays in the vat for the next one.
        state.Take(TanningVatRules.TanbarkId, hides * TanningVatRules.TanbarkPerHide);
        state.Take(TanningVatRules.WaterId, hides * TanningVatRules.WaterPerHide);
        state.jobItem = TanningVatRules.SoakMarker;
        state.jobHours = TanningVatRules.SoakHours;
        WoodManager.Instance.NotifyChanged(state);
        ToolStatus.Flash(TanningVatRules.Started(hides), 4f);
    }

    // --- The Smokehouse (Food_Spoilage_and_Preservation.md 5) ---

    SmokeRules.Phase SmokePhaseNow => WellsAndOuthouses.SmokePhaseOf(state);

    int SmokeYieldNow()
    {
        int n = 0;
        foreach (WoodStack stack in state.contents)
            n += stack.count * SmokeRules.YieldOf(stack.itemId);
        return n;
    }

    string SmokehousePromptText()
    {
        if (SmokePhaseNow == SmokeRules.Phase.Done && state.SmokedHides > 0)
            return $"Collect  ({SmokeRules.SmokedGoodsText(state.SmokedMeat, state.SmokedFish, state.Count(SmokeRules.BuckskinId), state.Count(SmokeRules.TannedFursId))})";
        return SmokeRules.Prompt(SmokePhaseNow, state.SmokeRaw, state.SmokeFirewood, SmokeYieldNow(), state.SmokedMeat, state.SmokedFish, state.jobHours, state.jobCount);
    }

    // The room the raw meat, fish and soft hides carried would take, in pieces of meat.
    int RawCarried()
    {
        int n = 0;
        foreach (string rawId in SmokeRules.RawIds)
            n += Inventory.Player.Count(rawId);
        foreach (string hideId in SmokeRules.HideIds)
            n += Inventory.Player.Count(hideId) * SmokeRules.RoomOf(hideId);
        return n;
    }

    SmokeRules.LoadPlan SmokePlan(out int rawCarried, out int firewoodCarried)
    {
        rawCarried = RawCarried();
        firewoodCarried = Inventory.Player.Count(SmokeRules.FirewoodId);
        return SmokeRules.PlanLoad(state.SmokeRaw, state.SmokeFirewood, state.SmokeRunning, rawCarried, firewoodCarried);
    }

    string SmokehouseSecondaryPrompt()
    {
        if (WoodManager.HammerEquipped)
            return SmokeRules.DismantlePrompt(SmokePhaseNow, state.jobHours);
        SmokeRules.LoadPlan plan = SmokePlan(out int rawCarried, out int firewoodCarried);
        return SmokeRules.LoadPrompt(plan, state.SmokeRunning, rawCarried, firewoodCarried);
    }

    // E: collect any smoked food first; otherwise light the fire when it holds meat and Firewood, show the hours while it smokes, and say what is missing.
    void SmokehouseInteract()
    {
        switch (SmokePhaseNow)
        {
            case SmokeRules.Phase.Done:
                SmokehouseCollect();
                return;
            case SmokeRules.Phase.Smoking:
            case SmokeRules.Phase.Paused:
                ToolStatus.Flash(SmokehousePromptText(), 3f);
                return;
            case SmokeRules.Phase.Ready:
                SmokehouseLight(out string lit);
                ToolStatus.Flash(lit, 5f);
                return;
            default:
                ToolStatus.Flash(SmokeRules.NotReady(state.SmokeRaw, state.SmokeFirewood), 4f);
                return;
        }
    }

    // Lights the fire: the first Firewood goes on (jobCount is the hours it burns) and the day's smoking starts (jobHours). The meat stays in contents with its stamps.
    public bool SmokehouseLight(out string message)
    {
        message = "";
        if (state == null || state.kind != PileKind.Smokehouse || WoodManager.Instance == null || !SmokeRules.CanStart(SmokePhaseNow))
            return false;
        int raw = state.SmokeRaw, made = SmokeYieldNow();
        state.Take(SmokeRules.FirewoodId, 1);
        state.jobItem = SmokeRules.SmokeMarker;
        state.jobCount = SmokeRules.HoursPerFirewood;
        state.jobHours = SmokeRules.SmokeHours;
        WoodManager.Instance.NotifyChanged(state);
        message = SmokeRules.Lit(raw, made, state.SmokeFirewood + 1);
        return true;
    }

    // The smoked food goes to the pack with its freshness, as much as it holds; the rest stays in the smokehouse.
    void SmokehouseCollect()
    {
        int waiting = state.SmokedMeat + state.SmokedFish + state.SmokedHides, took = 0;
        for (int i = state.contents.Count - 1; i >= 0; i--)
        {
            WoodStack stack = state.contents[i];
            if (!SmokeRules.IsSmoked(stack.itemId) || stack.count <= 0)
                continue;
            ItemDefinition item = ItemDatabase.Get(stack.itemId);
            int fits = item != null ? Mathf.Min(stack.count, Inventory.Player.SpaceFor(item)) : 0;
            int added = fits > 0 ? Inventory.AddToPlayer(stack.itemId, fits, stack.day) : 0;
            if (added <= 0)
                continue;
            took += added;
            stack.count -= added;
            if (stack.count <= 0)
                state.contents.RemoveAt(i);
        }
        if (took > 0)
            WoodManager.Instance.NotifyChanged(state);
        ToolStatus.Flash(SmokeRules.Took(took, waiting - took), 4f);
    }

    // R: with the Hammer it takes the smokehouse down; without, it loads raw meat and fish (between loads) and Firewood (at any time) from the pack.
    void SmokehouseSecondary()
    {
        if (WoodManager.HammerEquipped)
        {
            Dismantle();
            return;
        }
        SmokeRules.LoadPlan plan = SmokePlan(out int rawCarried, out int firewoodCarried);
        if (!plan.Any)
        {
            ToolStatus.Flash(SmokeRules.LoadRefusal(state.SmokeRunning, rawCarried, firewoodCarried), 4f);
            return;
        }
        SmokehouseLoadFromPack(out string message);
        ToolStatus.Flash(message, 4f);
    }

    // Puts the raw meat and fish carried (oldest first, keeping their freshness) and the Firewood carried into the smokehouse, each up to its room. Returns whether anything moved.
    public bool SmokehouseLoadFromPack(out string message)
    {
        message = SmokeRules.LoadRefusal(false, 0, 0);
        if (state == null || state.kind != PileKind.Smokehouse || Inventory == null || WoodManager.Instance == null)
            return false;
        SmokeRules.LoadPlan plan = SmokePlan(out int rawCarried, out int firewoodCarried);
        if (!plan.Any)
            return false;
        if (AudioManager.Instance != null)
            AudioManager.Instance.SilenceNextRemoval();
        int raw = 0;
        foreach (string rawId in SmokeRules.RawIds)
        {
            if (raw >= plan.raw)
                break;
            string id = rawId;
            raw += Inventory.Player.RemoveBatches(id, plan.raw - raw, (day, count) => state.Add(id, count, day));
        }
        // Soft hides from the Hide Frame go in after the meat, each taking its room (a Soft Hide 2 pieces' worth).
        foreach (string hideId in SmokeRules.HideIds)
        {
            int each = SmokeRules.RoomOf(hideId), fits = (plan.raw - raw) / each;
            if (fits <= 0)
                continue;
            string id = hideId;
            raw += each * Inventory.Player.RemoveBatches(id, fits, (day, count) => state.Add(id, count, day));
        }
        int firewood = plan.firewood > 0 ? Inventory.Player.RemoveBatches(SmokeRules.FirewoodId, plan.firewood, (day, count) => state.Add(SmokeRules.FirewoodId, count, 0)) : 0;
        if (raw + firewood <= 0)
            return false;
        WoodManager.Instance.NotifyChanged(state);
        message = SmokeRules.Loaded(new SmokeRules.LoadPlan { raw = raw, firewood = firewood }, state.SmokeRaw, state.SmokeFirewood);
        return true;
    }

    // --- The Bloomery (Metalworking M2) ---

    BloomeryRules.Phase SmeltPhaseNow => WellsAndOuthouses.BloomeryPhaseOf(state);

    string BloomeryPromptText() =>
        BloomeryRules.Prompt(SmeltPhaseNow, state.BloomeryOre, state.BloomeryCharcoal, state.BloomeryBars, state.jobCount, state.jobHours);

    BloomeryRules.LoadPlan BloomeryPlan(out int oreCarried, out int charcoalCarried)
    {
        oreCarried = Inventory.Player.Count(BloomeryRules.OreId);
        charcoalCarried = Inventory.Player.Count(BloomeryRules.CharcoalId);
        return BloomeryRules.PlanLoad(state.BloomeryOre, state.BloomeryCharcoal, oreCarried, charcoalCarried);
    }

    string BloomerySecondaryPrompt()
    {
        if (WoodManager.HammerEquipped)
            return BloomeryRules.DismantlePrompt(SmeltPhaseNow, state.jobHours);
        BloomeryRules.LoadPlan plan = BloomeryPlan(out int oreCarried, out int charcoalCarried);
        return BloomeryRules.LoadPrompt(plan, state.BloomeryOre, state.BloomeryCharcoal, oreCarried, charcoalCarried);
    }

    // E: collect any finished Bars first; otherwise start a smelt when it holds at least 2 Ore and 2 Charcoal, show the hours while it smelts, and say what is missing when it is not ready.
    void BloomeryInteract()
    {
        switch (SmeltPhaseNow)
        {
            case BloomeryRules.Phase.Done:
                BloomeryCollect();
                return;
            case BloomeryRules.Phase.Smelting:
                ToolStatus.Flash(BloomeryPromptText(), 3f);
                return;
            case BloomeryRules.Phase.Ready:
                BloomeryStart(out string started);
                ToolStatus.Flash(started, 4f);
                return;
            default:
                ToolStatus.Flash(BloomeryRules.NotReady(state.BloomeryOre, state.BloomeryCharcoal), 4f);
                return;
        }
    }

    // Starts a smelt: the Ore and Charcoal it uses are taken out of the stock, the Bars it will make are fixed (jobCount) and the 10 hours start. The marker is jobItem; jobHours is the
    // hours left. What is left in contents is stock for the next smelt.
    public bool BloomeryStart(out string message)
    {
        message = "";
        if (state == null || state.kind != PileKind.Bloomery || WoodManager.Instance == null || !BloomeryRules.CanStart(SmeltPhaseNow))
            return false;
        int bars = BloomeryRules.BarsFor(state.BloomeryOre, state.BloomeryCharcoal);
        state.Take(BloomeryRules.OreId, BloomeryRules.OreUsed(bars));
        state.Take(BloomeryRules.CharcoalId, BloomeryRules.CharcoalUsed(bars));
        state.jobItem = BloomeryRules.SmeltMarker;
        state.jobCount = bars;
        state.jobHours = BloomeryRules.SmeltHours;
        WoodManager.Instance.NotifyChanged(state);
        message = BloomeryRules.Started(bars, state.BloomeryOre, state.BloomeryCharcoal);
        return true;
    }

    // The Iron Bars go to the pack, as many as it holds; the rest stay in the furnace.
    void BloomeryCollect()
    {
        int waiting = state.BloomeryBars;
        ItemDefinition item = ItemDatabase.Get(BloomeryRules.BarId);
        int fits = item != null ? Mathf.Min(waiting, Inventory.Player.SpaceFor(item)) : 0;
        int added = fits > 0 ? Inventory.AddToPlayer(BloomeryRules.BarId, fits) : 0;
        if (added > 0)
        {
            state.Take(BloomeryRules.BarId, added);
            WoodManager.Instance.NotifyChanged(state);
        }
        ToolStatus.Flash(BloomeryRules.Took(added, waiting - added), 4f);
    }

    // R: with the Hammer it takes the bloomery down; without, it loads Ore and Charcoal from the pack, at any time.
    void BloomerySecondary()
    {
        if (WoodManager.HammerEquipped)
        {
            Dismantle();
            return;
        }
        BloomeryRules.LoadPlan plan = BloomeryPlan(out int oreCarried, out int charcoalCarried);
        if (!plan.Any)
        {
            ToolStatus.Flash(BloomeryRules.LoadRefusal(state.BloomeryOre, state.BloomeryCharcoal, oreCarried, charcoalCarried), 4f);
            return;
        }
        BloomeryLoadFromPack(out string message);
        ToolStatus.Flash(message, 4f);
    }

    // Puts the Ore and the Charcoal carried into the furnace, each up to 4. Returns whether anything moved.
    public bool BloomeryLoadFromPack(out string message)
    {
        message = BloomeryRules.LoadRefusal(0, 0, 0, 0);
        if (state == null || state.kind != PileKind.Bloomery || Inventory == null || WoodManager.Instance == null)
            return false;
        BloomeryRules.LoadPlan plan = BloomeryPlan(out int oreCarried, out int charcoalCarried);
        if (!plan.Any)
            return false;
        if (AudioManager.Instance != null)
            AudioManager.Instance.SilenceNextRemoval();
        int ore = plan.ore > 0 ? Inventory.Player.RemoveBatches(BloomeryRules.OreId, plan.ore, (day, count) => state.Add(BloomeryRules.OreId, count, 0)) : 0;
        int charcoal = plan.charcoal > 0 ? Inventory.Player.RemoveBatches(BloomeryRules.CharcoalId, plan.charcoal, (day, count) => state.Add(BloomeryRules.CharcoalId, count, 0)) : 0;
        if (ore + charcoal <= 0)
            return false;
        WoodManager.Instance.NotifyChanged(state);
        var moved = new BloomeryRules.LoadPlan { ore = ore, charcoal = charcoal };
        message = BloomeryRules.Loaded(moved, state.BloomeryOre, state.BloomeryCharcoal, oreCarried, charcoalCarried);
        return true;
    }

    // --- The Charcoal Pit (Metalworking M1) ---

    CharcoalRules.Phase PitPhaseNow => WellsAndOuthouses.PitPhaseOf(state);

    // The Charcoal a lit pit would make now, the burn will make, or is waiting: whichever the phase is about.
    int PitCharcoalShown(CharcoalRules.Phase phase) =>
        phase == CharcoalRules.Phase.Ready ? CharcoalRules.Yield(state.PitLogs) : phase == CharcoalRules.Phase.Burning ? state.jobCount : state.PitCharcoal;

    string PitPromptText()
    {
        CharcoalRules.Phase phase = PitPhaseNow;
        return CharcoalRules.Prompt(phase, state.PitLogs, PitCharcoalShown(phase), state.jobHours);
    }

    string PitSecondaryPrompt()
    {
        CharcoalRules.Phase phase = PitPhaseNow;
        if (WoodManager.HammerEquipped)
            return CharcoalRules.DismantlePrompt(phase, state.jobHours);
        int carried = Inventory.Player.Count(CharcoalRules.LogsId);
        CharcoalRules.Gate gate = CharcoalRules.LoadGate(phase, state.PitLogs, carried);
        return CharcoalRules.LoadPrompt(gate, CharcoalRules.LoadAmount(state.PitLogs, carried));
    }

    // E: light it when it is ready, say what is missing when it is not, show the hours while it burns, and collect the Charcoal.
    void PitInteract()
    {
        CharcoalRules.Phase phase = PitPhaseNow;
        switch (phase)
        {
            case CharcoalRules.Phase.Burning:
                ToolStatus.Flash(PitPromptText(), 3f);
                return;
            case CharcoalRules.Phase.Done:
                PitCollect();
                return;
            case CharcoalRules.Phase.Ready:
                PitLight(out string started);
                ToolStatus.Flash(started, 4f);
                return;
            default:
                ToolStatus.Flash(CharcoalRules.NotReady(state.PitLogs), 4f);
                return;
        }
    }

    // Lights the pit: the Logs loaded are used up, the Charcoal they will make is fixed (jobCount) and the 24 hours start. The burn marker is jobItem; jobHours is the hours left.
    public bool PitLight(out string message)
    {
        message = "";
        if (state == null || state.kind != PileKind.CharcoalPit || WoodManager.Instance == null || !CharcoalRules.CanLight(PitPhaseNow))
            return false;
        int logs = state.PitLogs;
        int charcoal = CharcoalRules.Yield(logs);
        state.Take(CharcoalRules.LogsId, logs);
        state.jobItem = CharcoalRules.BurnMarker;
        state.jobCount = charcoal;
        state.jobHours = CharcoalRules.BurnHours;
        WoodManager.Instance.NotifyChanged(state);
        message = CharcoalRules.Started(logs, charcoal);
        return true;
    }

    // The Charcoal goes to the pack, as much as it holds; the rest stays in the pit.
    void PitCollect()
    {
        int waiting = state.PitCharcoal;
        ItemDefinition item = ItemDatabase.Get(CharcoalRules.CharcoalId);
        int fits = item != null ? Mathf.Min(waiting, Inventory.Player.SpaceFor(item)) : 0;
        int added = fits > 0 ? Inventory.AddToPlayer(CharcoalRules.CharcoalId, fits) : 0;
        if (added > 0)
        {
            state.Take(CharcoalRules.CharcoalId, added);
            WoodManager.Instance.NotifyChanged(state);
        }
        ToolStatus.Flash(CharcoalRules.Took(added, waiting - added), 4f);
    }

    // R: with the Hammer it takes the pit down; without, it loads the Logs from the pack.
    void PitSecondary()
    {
        if (WoodManager.HammerEquipped)
        {
            Dismantle();
            return;
        }
        int carried = Inventory.Player.Count(CharcoalRules.LogsId);
        CharcoalRules.Gate gate = CharcoalRules.LoadGate(PitPhaseNow, state.PitLogs, carried);
        if (gate != CharcoalRules.Gate.Ok)
        {
            ToolStatus.Flash(CharcoalRules.LoadRefusal(gate), 4f);
            return;
        }
        PitLoadFromPack(out string message);
        ToolStatus.Flash(message, 4f);
    }

    // Puts the Logs carried into the pit, up to its six. Returns whether anything moved.
    public bool PitLoadFromPack(out string message)
    {
        message = CharcoalRules.LoadRefusal(CharcoalRules.Gate.NothingCarried);
        if (state == null || state.kind != PileKind.CharcoalPit || Inventory == null || WoodManager.Instance == null || !state.PitOpen)
            return false;
        int amount = CharcoalRules.LoadAmount(state.PitLogs, Inventory.Player.Count(CharcoalRules.LogsId));
        if (amount <= 0)
            return false;
        if (AudioManager.Instance != null)
            AudioManager.Instance.SilenceNextRemoval();
        int removed = Inventory.Player.RemoveBatches(CharcoalRules.LogsId, amount, (day, count) => state.Add(CharcoalRules.LogsId, count, 0));
        if (removed <= 0)
            return false;
        WoodManager.Instance.NotifyChanged(state);
        message = CharcoalRules.Loaded(removed, state.PitLogs);
        return true;
    }

    string WellPrompt()
    {
        WellsAndOuthouses w = Rules;
        WaterQuality quality = w.WellQuality(state, out string note);
        string detail = note.Length > 0 ? $", {note}" : "";
        if (state.litres <= 0)
            return $"Well  (dry for now - it recovers {w.RecoveryPerHour(state):0.#} L per hour){(state.contaminatedHours > 0f ? ", flood water got in" : "")}";
        return $"{(state.kind == PileKind.DrilledWell ? "Pump water" : "Draw water")}  ({quality} water{detail}, {state.litres} of {w.NumbersOf(state).bufferLitres} L)";
    }

    // A Drilled Well Site (slice P2): what to do, the quote, or how far the driller has got.
    string DrilledSitePrompt()
    {
        CrewJob job = TradingPost.Instance != null ? TradingPost.Instance.CrewFor(state.id) : null;
        if (job == null)
            return $"{DrillRules.SitePrompt}\nQuote: {DrillRules.Quote(state.depthToWater)}";
        int today = TimeManager.Instance != null ? TimeManager.Instance.TotalDays : 0;
        return state.buildProgress > 0f ? $"{DrillRules.SiteName}  (drilling - {state.buildProgress * 100f:0}% done)"
                                        : $"{DrillRules.SiteName}  ({DrillRules.Waiting(job.bookedDay + DrillRules.LeadDays - today)})";
    }

    string OuthousePrompt()
    {
        WellsAndOuthouses w = Rules;
        float fill = w.PitFill(state);
        if (fill >= 1f)
            {
            string dug = state.digProgress > 0f ? $" ({state.digProgress * 100f:0}%)" : "";
            return EquippedShovel ? $"Outhouse  (the pit is full)\nHold click with the Shovel to dig a new pit{dug}"
                                              : $"Outhouse  (the pit is full)\nEquip the Shovel and hold click to dig a new pit{dug}";
        }
        return $"Outhouse  (pit {fill * 100f:0}% full{(w.IsSanitary() ? ", the homestead is sanitary" : "")})";
    }

    // The status above the key lines (IPromptHeader), for the structures whose E and R do different things at each step.
    public string PromptHeader
    {
        get
        {
            if (state == null || Rules == null)
                return null;
            switch (state.kind)
            {
                case PileKind.HideFrame: return HideFramePromptText();
                case PileKind.TanningVat: return VatPromptText();
                case PileKind.GardenBed: return GardenBeds.Header(state);
                case PileKind.SawPit: return SawPitHeader();
                case PileKind.WattleFence:
                case PileKind.DeerFence:
                case PileKind.FenceGate:
                case PileKind.SplitRailFence:
                    return FenceRules.Header(WoodManager.FenceTypeOf(state.kind), FenceRules.LengthOf(WoodManager.FenceTypeOf(state.kind), state.jobHours));
                case PileKind.FenceSite:
                    return WoodManager.Instance != null ? WoodManager.Instance.FenceSiteHeader(state) : WoodManager.FenceSiteName(state);
                case PileKind.ColdFrameSmall:
                case PileKind.ColdFrameMedium:
                case PileKind.ColdFrameLarge:
                    return ColdFrameRules.Header(WoodManager.ColdFrameSizeOf(state.kind), WoodManager.FrameLidIsOpen(state), GardenBeds.FrameInsideShown(state),
                                                 WeatherManager.Instance != null ? WeatherManager.Instance.TemperatureC : 15f);
                case PileKind.HoopHouseSmall:
                case PileKind.HoopHouseMedium:
                case PileKind.HoopHouseLarge:
                {
                    TimeManager time = TimeManager.Instance;
                    int left = time != null ? HoopHouseRules.YearsLeft(state.builtDay, time.TotalDays, time.DaysPerSeason * 4) : HoopHouseRules.WearYears;
                    return HoopHouseRules.Header(WoodManager.HoopSizeOf(state.kind), WoodManager.HoopSidesAreUp(state), WoodManager.HoopIsTorn(state), GardenBeds.FrameInsideShown(state),
                                                 WeatherManager.Instance != null ? WeatherManager.Instance.TemperatureC : 15f, state.soilMoisture, left);
                }
                case PileKind.GlassHouseSmall:
                case PileKind.GlassHouseMedium:
                case PileKind.GlassHouseLarge:
                    return GlassHouseRules.Header(WoodManager.GlassSizeOf(state.kind), WoodManager.GlassVentsAreOpen(state), GardenBeds.FrameInsideShown(state),
                                                  WeatherManager.Instance != null ? WeatherManager.Instance.TemperatureC : 15f);
                case PileKind.SeedlingBench:
                    return GreenhouseBenches.Header(state);
                case PileKind.GreenhouseStove:
                case PileKind.PropaneHeater:
                case PileKind.ElectricHeater:
                case PileKind.WaterBarrels:
                    return GreenhouseHeat.Header(state);
                case PileKind.ThermostatController:
                case PileKind.SinkFaucet:
                    return PoweredUpgrades.Header(state);
                case PileKind.BatteryCharger:
                    return CordlessTools.Header(state);
                case PileKind.CabinPropaneHeater:
                case PileKind.CabinElectricHeater:
                    return CabinHeat.Header(state);
                case PileKind.PowerShedSite:
                    return ElectricianSite.Header(state);
                case PileKind.ChickenCoop:
                    return ChickenCoop.Header(state);
                case PileKind.ProcessingStation:
                    return ProcessingStation.Header(state);
                case PileKind.GoatShed:
                    return GoatShed.Header(state);
                case PileKind.MilkStand:
                    return MilkStand.Header(state);
                case PileKind.Rabbitry:
                    return Rabbitry.Header(state);
                case PileKind.HoseBib:
                case PileKind.HoseReel:
                case PileKind.HandPump:
                case PileKind.FuelPump:
                    return WateringFittings.Header(state);
                case PileKind.VentOpener:
                    return VentOpeners.Header(state);
                default: return null;
            }
        }
    }

    public string SecondaryPrompt
    {
        get
        {
            if (state == null || Rules == null)
                return "";
            if (WellsAndOuthouses.IsStagedSite(state.kind))
            {
                bool barn = BarnLoadable(out string fromBarn) > 0; // a Pole Barn within 50 m tops the site up (B1b)
                if (CarriedStorable(out string what) > 0)
                    return barn ? BarnRules.StorePrompt(what) : $"Store {what}"; // delivering is free; the Hammer finishes the Well
                if (barn)
                    return BarnRules.LoadPrompt(fromBarn);
                return state.kind == PileKind.KitchenRoofSite && state.IsEmpty
                    ? (WoodManager.HammerEquipped ? "Dismantle the hearth  (half the Stone and Clay back, rounded down; the fire must be out)" : "Dismantle the hearth  (needs the Hammer)")
                    : "";
            }
            if (Dairy.IsCounter(state.kind) && Dairy.SecondaryPrompt(state) is string dairy)
                return dairy; // fit the Butter Churn, or take it back before the Hammer takes the counter down (L2c)
            if (state.kind == PileKind.GardenBed)
                return GardenBeds.SecondaryPrompt(state);
            if (state.kind == PileKind.SeedlingBench)
                return GreenhouseBenches.SecondaryPrompt(state);
            if (WoodManager.IsHeatKind(state.kind))
                return GreenhouseHeat.SecondaryPrompt(state);
            if (WateringFittings.IsWaterKind(state.kind))
                return WateringFittings.SecondaryPrompt(state);
            if (PowerStructures.IsPowerKind(state.kind))
                return PowerStructures.SecondaryPrompt(state);
            if (PoweredUpgrades.IsKind(state.kind))
                return PoweredUpgrades.SecondaryPrompt(state);
            if (state.kind == PileKind.BatteryCharger)
                return CordlessTools.SecondaryPrompt(state);
            if (CabinHeat.IsKind(state.kind))
                return CabinHeat.SecondaryPrompt(state);
            if (state.kind == PileKind.PowerShedSite)
                return ElectricianSite.SecondaryPrompt(state);
            if (ChickenCoop.IsKind(state.kind))
                return ChickenCoop.SecondaryPrompt(state); // fill the feeder or waterer (L1a)
            if (ProcessingStation.IsKind(state.kind))
                return ProcessingStation.SecondaryPrompt(state); // load water and Firewood, fit the plucker (L1d)
            if (GoatShed.IsKind(state.kind))
                return GoatShed.SecondaryPrompt(state); // fill the hay rack or the trough (L2a)
            if (MilkStand.IsKind(state.kind))
                return MilkStand.SecondaryPrompt(state); // the Hammer takes it down (L2b)
            if (Rabbitry.IsKind(state.kind))
                return Rabbitry.SecondaryPrompt(state); // feed, water, the door, the Shovel (L3)
            if (state.kind == PileKind.DrilledWell)
                return PoweredUpgrades.WellSecondaryPrompt(state); // fit the pump, or lay pipe (E2)
            if (state.kind == PileKind.VentOpener)
                return VentOpeners.SecondaryPrompt(state);
            if (WoodManager.IsFenceKind(state.kind))
                return WoodManager.HammerEquipped ? FenceRules.DismantlePrompt(WoodManager.FenceTypeOf(state.kind)) : "";
            if (WoodManager.IsFenceSite(state.kind))
                return "Clear the site (free)";
            if (WoodManager.IsColdFrame(state.kind))
                return WoodManager.HammerEquipped ? ColdFrameRules.DismantlePrompt(WoodManager.ColdFrameSizeOf(state.kind)) : "";
            if (WoodManager.IsHoopHouse(state.kind))
                return WoodManager.HammerEquipped ? HoopHouseRules.DismantlePrompt(WoodManager.HoopSizeOf(state.kind)) : "";
            if (WoodManager.IsGlassHouse(state.kind))
                return WoodManager.HammerEquipped ? GlassHouseRules.DismantlePrompt(WoodManager.GlassSizeOf(state.kind)) : "";
            if (state.kind == PileKind.SlopSink)
                return SinkSecondaryPrompt();
            if (state.kind == PileKind.LeachHopper)
                return HopperSecondaryPrompt();
            if (state.kind == PileKind.PotterShed)
                return PotterySecondaryPrompt();
            if (state.kind == PileKind.Kiln)
                return KilnSecondaryPrompt();
            if (state.kind == PileKind.CharcoalPit)
                return PitSecondaryPrompt();
            if (state.kind == PileKind.Bloomery)
                return BloomerySecondaryPrompt();
            if (state.kind == PileKind.Smithy)
                return SmithySecondaryPrompt();
            if (state.kind == PileKind.Smokehouse)
                return SmokehouseSecondaryPrompt();
            if (state.kind == PileKind.SawPit)
                return SawPitSecondaryPrompt();
            if (state.kind == PileKind.Sawmill)
                return SawmillSecondaryPrompt();
            if (state.kind == PileKind.HideFrame)
                return HideFrameSecondaryPrompt();
            if (state.kind == PileKind.TanningVat)
                return VatSecondaryPrompt();
            if (state.kind == PileKind.Workshop)
                return WorkshopSecondaryPrompt();
            if (state.kind == PileKind.Grill)
            {
                CampfireState fire = WoodManager.Instance.GrillFireOf(state);
                if (fire != null && fire.lit)
                    return $"Dismantle the {Name}  (put its fire out first)";
            }
            return WoodManager.HammerEquipped ? $"Dismantle the {Name}  ({RefundText()})"
                                              : $"Dismantle the {Name}  (needs the Hammer; half the materials back, rounded down)";
        }
    }

    // e.g. "half the materials back, rounded down: 5 Stone, 1 Log, 2 Branches - a single item refunds nothing".
    string RefundText()
    {
        var parts = new List<string>();
        foreach (WoodStack cost in WoodManager.Instance.CostOf(state))
            if (cost.count / 2 > 0)
                parts.Add($"{cost.count / 2} {ItemDatabase.Get(cost.itemId)?.DisplayName ?? cost.itemId}");
        return "half back, rounded down, so a single item refunds nothing: " + (parts.Count > 0 ? string.Join(", ", parts) : "nothing");
    }

    // --- E ---

    public void Interact(PlayerController player)
    {
        if (state == null || Inventory == null || Rules == null)
            return;
        if (WellsAndOuthouses.IsStagedSite(state.kind))
        {
            InteractSite();
            return;
        }
        if (WoodManager.IsFenceSite(state.kind))
        {
            if (WoodManager.Instance != null && WoodManager.Instance.ToggleSiteGate(state))
                ToolStatus.Flash($"Now a {WoodManager.FenceSiteName(state)}", 2.5f);
            return;
        }
        switch (state.kind)
        {
            case PileKind.Well: DrawWater(player); break;
            case PileKind.DrilledWell: DrawWater(player); break;
            case PileKind.ThermostatController:
            case PileKind.SinkFaucet: PoweredUpgrades.Interact(state); break; // the panel, or the tap (E2)
            case PileKind.BatteryCharger: CordlessTools.Interact(state); break; // take the charged packs (E3)
            case PileKind.CabinPropaneHeater:
            case PileKind.CabinElectricHeater: CabinHeat.Interact(state); break; // on or off (H1)
            case PileKind.PowerShedSite: ElectricianSite.Interact(state); break; // what it is for (E4)
            case PileKind.ChickenCoop: ChickenCoop.Interact(this); break; // the coop screen (L1a)
            case PileKind.GoatShed: GoatShed.Interact(this); break; // the shed screen (L2a)
            case PileKind.MilkStand: MilkStand.Interact(state); break; // send her back to the herd (L2b)
            case PileKind.Rabbitry: Rabbitry.Interact(this); break; // the rabbitry screen (L3)
            case PileKind.ProcessingStation: // scald the bird; with no bird, take what was left on it (L1d)
                if (!ProcessingStation.Busy(state) && ProcessingStation.TakeLeftovers(state))
                    break;
                ProcessingStation.Interact(state);
                break;
            case PileKind.DrilledWellSite: ToolStatus.Flash(DrilledSitePrompt(), 3.5f); break;
            case PileKind.PowerShed:
            case PileKind.SolarRack:
            case PileKind.Generator: PowerStructures.Interact(state); break;
            case PileKind.Kitchen: ToolStatus.Flash($"{Name}: {KitchenFire()}. Light it, feed it and cook at the fire itself.", 3.5f); break;
            case PileKind.Countertop: Dairy.Interact(state); break; // start, check or take a dairy batch (L2c)
            case PileKind.Grill: ToolStatus.Flash($"{Name}: {GrillFire()}. Light it, feed it and cook at the fire on top.", 3.5f); break;
            case PileKind.SlopSink: DrawFromSink(); break;
            case PileKind.LeachHopper: HopperInteract(); break;
            case PileKind.Workshop: WorkshopInteract(); break;
            case PileKind.PotterShed: PotteryInteract(); break;
            case PileKind.Kiln: KilnInteract(); break;
            case PileKind.CharcoalPit: PitInteract(); break;
            case PileKind.Bloomery: BloomeryInteract(); break;
            case PileKind.Smithy: SmithyInteract(); break;
            case PileKind.Smokehouse: SmokehouseInteract(); break;
            case PileKind.SawPit: SawPitInteract(); break;
            case PileKind.Sawmill: SawmillInteract(); break;
            case PileKind.HideFrame: HideFrameInteract(); break;
            case PileKind.TanningVat: VatInteract(); break;
            case PileKind.GardenBed: GardenBeds.Interact(state, transform); break;
            case PileKind.WattleFence:
            case PileKind.DeerFence:
            case PileKind.FenceGate: break; // nothing for E at a fence (GB4a)
            case PileKind.ColdFrameSmall:
            case PileKind.ColdFrameMedium:
            case PileKind.ColdFrameLarge: ToggleFrameLid(); break; // the lid (G1)
            case PileKind.HoopHouseSmall:
            case PileKind.HoopHouseMedium:
            case PileKind.HoopHouseLarge: HoopInteract(); break; // the sides, the snow or new plastic (G2)
            case PileKind.GlassHouseSmall:
            case PileKind.GlassHouseMedium:
            case PileKind.GlassHouseLarge: GlassInteract(); break; // the vents (G3)
            case PileKind.SeedlingBench: GreenhouseBenches.Interact(state); break; // a tray (G3)
            case PileKind.GreenhouseStove:
            case PileKind.PropaneHeater:
            case PileKind.ElectricHeater:
            case PileKind.WaterBarrels: GreenhouseHeat.Interact(state); break; // light it, or turn it on (G4)
            case PileKind.HoseBib:
            case PileKind.HoseReel:
            case PileKind.HandPump:
            case PileKind.FuelPump: WateringFittings.Interact(state); break; // water, fit the drip kit, or pump (G5)
            case PileKind.VentOpener: VentOpeners.Interact(state); break; // says what it is doing (G6)
            default: DigNewPit(player); break;
        }
    }

    void InteractSite()
    {
        WoodManager wood = WoodManager.Instance;
        if (state.IsEmpty && state.kind == PileKind.KitchenRoofSite)
        {
            // The hearth stands on the site now: it is not a bare plot to take down, it is dismantled (R).
            ToolStatus.Flash("The hearth is built. Deliver the roof materials (R), or dismantle the hearth (R with the Hammer, fire out).", 4f);
            return;
        }
        if (state.IsEmpty)
        {
            if (!WoodManager.HammerEquipped)
            {
                ToolStatus.Flash("Equip the Hammer to take the site down.", 3f);
                return;
            }
            wood.RemovePile(state);
            ToolStatus.Flash(state.kind == PileKind.WellSite ? "Filled in the well site" : $"Took down the {Name.ToLower()}");
            return;
        }

        if (WellsAndOuthouses.MaterialsLocked(state))
        {
            ToolStatus.Flash("The materials are built in now - keep hammering to finish it.", 3f);
            return;
        }

        int taken = 0;
        foreach (string id in WellsAndOuthouses.DeliveryIds(state.kind))
        {
            ItemDefinition item = ItemDatabase.Get(id);
            int fits = item != null ? Mathf.Min(state.Count(id), Inventory.Player.SpaceFor(item)) : 0;
            foreach (WoodStack batch in state.Take(id, fits))
                taken += WoodManager.IsWood(id) ? Inventory.AddToPlayer(id, batch.count, batch.day) : Inventory.AddToPlayer(id, batch.count); // wood keeps its wet or dry day
        }
        if (taken == 0)
            ToolStatus.Flash("Too heavy - no room to carry any of it");
        else if (!state.IsEmpty)
            ToolStatus.Flash($"Left behind: {Describe()}");
        wood.NotifyChanged(state);
    }

    void DrawWater(PlayerController player)
    {
        WellsAndOuthouses w = Rules;
        if (state.litres <= 0)
        {
            ToolStatus.Flash($"The well is dry for now - it recovers {w.RecoveryPerHour(state):0.#} L per hour", 3.5f);
            return;
        }

        WaterQuality quality = w.WellQuality(state, out _);
        string itemId = WaterQualities.ItemId(quality);
        string equipped = Inventory.EquippedTool != null ? Inventory.EquippedTool.Id : null;
        if (WaterQualities.IsVessel(equipped))
        {
            ItemDefinition water = ItemDatabase.Get(itemId);
            int room = WaterQualities.Capacity(Inventory.Player) - WaterQualities.LitresCarried(Inventory.Player);
            int fill = water != null ? Mathf.Min(Mathf.Min(room, state.litres), Inventory.Player.SpaceFor(water)) : 0;
            if (fill <= 0)
            {
                ToolStatus.Flash("Your water containers are full", 2.5f);
                return;
            }
            fill = Inventory.AddToPlayer(itemId, fill);
            state.litres -= fill;
            WoodManager.Instance.NotifyChanged(state);
            ToolStatus.Flash($"Filled {fill} L of {quality.ToString().ToLower()} water  ({state.litres} L left in the well)", 3f);
            return;
        }

        SurvivalManager survival = SurvivalManager.Instance;
        if (survival == null || survival.Hydration >= SurvivalManager.MaxValue)
        {
            ToolStatus.Flash("You are not thirsty - equip the Bucket or a Canteen to carry water", 3f);
            return;
        }
        if (state.litres < w.wellLitresPerDrink)
        {
            ToolStatus.Flash("The well is dry for now", 2.5f);
            return;
        }

        state.litres -= w.wellLitresPerDrink;
        survival.Drink(w.wellHydrationPerDrink);
        if (AudioManager.Instance != null)
            AudioManager.Instance.Play(SoundCue.Drink);
        WoodManager.Instance.NotifyChanged(state);

        // The same chance a drink from any other source carries: the item's per-litre figure scaled to the Hydration given.
        float perLitre = WaterQualities.IllnessChance(quality);
        float chance = 1f - Mathf.Pow(1f - perLitre, w.wellHydrationPerDrink / WaterQualities.HydrationPerLitre);
        SurvivalManager.Sickness before = survival.SicknessLevel;
        if (survival.RollIllness(chance))
            ToolStatus.Flash($"The {quality.ToString().ToLower()} water - {Food.SickMessage(before, survival.SicknessLevel)}", 5f);
    }

    // A full pit: E only says what to do (the digging is the Shovel's, hold click: AxeTool.DigPit). A new pit is dug a couple of
    // metres to the side and the shack moves onto it, only where the Outhouse rules still allow it.
    void DigNewPit(PlayerController player)
    {
        WellsAndOuthouses w = Rules;
        if (!w.PitFull(state))
        {
            ToolStatus.Flash($"The pit still has room ({w.PitFill(state) * 100f:0}% full)", 2.5f);
            return;
        }
        ToolStatus.Flash(EquippedShovel ? "Hold click with the Shovel on the outhouse to dig a new pit" : "Equip the Shovel, then hold click on the outhouse to dig a new pit", 3.5f);
    }

    // Where a new pit could go: a couple of metres to either side, if the Outhouse rules and the ground allow it.
    public bool FindNewPitSpot(out Vector3 chosen)
    {
        WellsAndOuthouses w = Rules;
        chosen = Vector3.zero;
        foreach (float side in new[] { 1f, -1f })
        {
            Vector3 flat = state.position + transform.right * (side * w.outhouseMoveMetres);
            Terrain terrain = Terrain.activeTerrain;
            var candidate = new Vector3(flat.x, terrain != null ? terrain.SampleHeight(flat) + terrain.transform.position.y : flat.y, flat.z);
            if (!Animal.IsOverWater(candidate, out _) && w.CanPlace(PileKind.Outhouse, candidate, state, out _))
            {
                chosen = candidate;
                return true;
            }
        }
        return false;
    }

    // The last Shovel blow: the shack moves onto the fresh pit and the pit is empty again.
    public void MoveToNewPit(Vector3 chosen)
    {
        state.position = chosen;
        state.builtDay = WellsAndOuthouses.Today;
        state.digProgress = 0f;
        transform.position = chosen;
        WoodManager.Instance.NotifyChanged(state);
    }

    // --- R ---

    public void SecondaryInteract(PlayerController player)
    {
        if (state == null || Inventory == null || Rules == null)
            return;
        if (WoodManager.IsFenceSite(state.kind))
        {
            if (WoodManager.Instance != null)
                WoodManager.Instance.ClearFenceSite(state); // a laid-out section costs nothing to clear (Fence_Layout_and_Supply.md)
            return;
        }
        if (WellsAndOuthouses.IsStagedSite(state.kind))
        {
            if (state.kind == PileKind.KitchenRoofSite && CarriedStorable(out _) <= 0 && BarnLoadable(out _) <= 0)
                Dismantle(); // a hearth-built site with nothing to deliver: R takes the hearth down
            else
                StoreMaterials();
        }
        else if (Dairy.IsCounter(state.kind) && (WoodManager.HammerEquipped ? Dairy.TakeBack(state) : Dairy.Secondary(state)) is string dairySaid)
        {
            ToolStatus.Flash(dairySaid, 4f); // the Butter Churn on, or the churn and batch off before the counter comes down (L2c)
        }
        else if (state.kind == PileKind.GardenBed)
        {
            GardenBeds.Secondary(state);
        }
        else if (state.kind == PileKind.SeedlingBench)
        {
            GreenhouseBenches.Secondary(state); // R picks the next seed for an empty tray (G3)
        }
        else if (PowerStructures.IsPowerKind(state.kind))
        {
            if (WoodManager.HammerEquipped)
                Dismantle(); // R with the Hammer takes it down; what is in it comes back (E1)
            else
                PowerStructures.Secondary(state); // batteries, panels or Gasoline in; at the shed, lay cable
        }
        else if (PoweredUpgrades.IsKind(state.kind))
        {
            if (WoodManager.HammerEquipped)
                Dismantle(); // R with the Hammer takes it out; it comes back whole (E2)
            else
                PoweredUpgrades.Secondary(state); // R fits a Circulation Fan to the controller
        }
        else if (state.kind == PileKind.DrilledWell)
        {
            PoweredUpgrades.WellSecondary(state); // fit the Well Pump, or lay pipe (E2)
        }
        else if (state.kind == PileKind.PowerShedSite)
        {
            if (state.jobItem == ElectricRules.CrewMarker)
                ToolStatus.Flash(ElectricRules.CrewHasIt, 2.5f);
            else if (WoodManager.HammerEquipped)
                Dismantle(); // the parts stored there come back (E4)
            else
                ElectricianSite.Secondary(state); // leave power parts for a labour-only job
        }
        else if (state.kind == PileKind.BatteryCharger)
        {
            if (WoodManager.HammerEquipped)
                Dismantle(); // it comes back whole, with the packs on it (E3)
            else
                CordlessTools.Secondary(state); // R puts the empty packs carried on charge
        }
        else if (CabinHeat.IsKind(state.kind))
        {
            if (WoodManager.HammerEquipped)
                Dismantle(); // it comes back whole, with its tanks (H1)
            else
                CabinHeat.Secondary(state); // R loads a Propane Tank, or sets the warmth
        }
        else if (ProcessingStation.IsKind(state.kind))
        {
            if (WoodManager.HammerEquipped && ProcessingStation.Busy(state))
                ToolStatus.Flash(ProcessingRules.StationBusy, 3f);
            else if (WoodManager.HammerEquipped)
                Dismantle(); // half its materials back (L1d)
            else
                ToolStatus.Flash(ProcessingStation.Secondary(state), 3f);
        }
        else if (MilkStand.IsKind(state.kind))
        {
            if (WoodManager.HammerEquipped && MilkStand.Busy(state))
                ToolStatus.Flash(GoatRules.StandBusy, 3f);
            else if (WoodManager.HammerEquipped)
                Dismantle(); // half its materials back (L2b)
        }
        else if (Rabbitry.IsKind(state.kind))
        {
            if (WoodManager.HammerEquipped && Rabbitry.HasRabbits(state))
                ToolStatus.Flash(RabbitRules.RabbitsFirst, 3f);
            else if (WoodManager.HammerEquipped)
                Dismantle(); // half its materials back (L3)
            else
                ToolStatus.Flash(Rabbitry.Secondary(state), 3f); // R feeds, waters, mucks out or shuts the door
        }
        else if (GoatShed.IsKind(state.kind))
        {
            if (WoodManager.HammerEquipped && GoatShed.HasGoats(state))
                ToolStatus.Flash(GoatRules.GoatsFirst, 3f);
            else if (WoodManager.HammerEquipped)
                Dismantle(); // half its materials back (L2a)
            else
                ToolStatus.Flash(GoatShed.Secondary(state), 3f); // R fills the hay rack, or the trough
        }
        else if (ChickenCoop.IsKind(state.kind))
        {
            if (WoodManager.HammerEquipped && ChickenCoop.HasBirds(state))
                ToolStatus.Flash(ChickenRules.BirdsFirst, 3f);
            else if (WoodManager.HammerEquipped)
                Dismantle(); // half its materials back (L1a)
            else
                ToolStatus.Flash(ChickenCoop.Secondary(state), 3f); // R fills the feeder, or the waterer
        }
        else if (WateringFittings.IsWaterKind(state.kind))
        {
            if (WoodManager.HammerEquipped)
                Dismantle(); // R with the Hammer takes it down (G5)
            else
                WateringFittings.Secondary(state); // R loads Gasoline into a Fuel Pump
        }
        else if (state.kind == PileKind.VentOpener)
        {
            if (WoodManager.HammerEquipped)
                Dismantle(); // R with the Hammer takes it off (G6)
        }
        else if (WoodManager.IsHeatKind(state.kind))
        {
            if (WoodManager.HammerEquipped)
                Dismantle(); // R with the Hammer takes it out (G4)
            else
                GreenhouseHeat.Secondary(state); // R loads the Firewood or Propane Tanks carried
        }
        else if (WoodManager.IsFenceKind(state.kind) || WoodManager.IsColdFrame(state.kind) || WoodManager.IsWalkIn(state.kind))
        {
            Dismantle(); // R with the Hammer takes a fence panel, a gate or a Cold Frame down (Dismantle says so without it)
        }
        else if (state.kind == PileKind.SlopSink)
        {
            SinkSecondary();
        }
        else if (state.kind == PileKind.LeachHopper)
        {
            HopperSecondary();
        }
        else if (state.kind == PileKind.Kiln)
        {
            KilnSecondary();
        }
        else if (state.kind == PileKind.CharcoalPit)
        {
            PitSecondary();
        }
        else if (state.kind == PileKind.Bloomery)
        {
            BloomerySecondary();
        }
        else if (state.kind == PileKind.Smithy)
        {
            SmithySecondary();
        }
        else if (state.kind == PileKind.Smokehouse)
        {
            SmokehouseSecondary();
        }
        else if (state.kind == PileKind.SawPit)
        {
            SawPitSecondary();
        }
        else if (state.kind == PileKind.Sawmill)
        {
            SawmillSecondary();
        }
        else if (state.kind == PileKind.HideFrame)
        {
            HideFrameSecondary();
        }
        else if (state.kind == PileKind.TanningVat)
        {
            VatSecondary();
        }
        else if (state.kind == PileKind.PotterShed)
        {
            PotterySecondary();
        }
        else if (state.kind == PileKind.Workshop)
        {
            WorkshopSecondary();
        }
        else
        {
            Dismantle();
        }
    }

    // Everything carried that the site's current stage still takes, up to what the Well needs of each.
    int CarriedStorable(out string what)
    {
        what = "";
        int total = 0;
        var names = new List<string>();
        foreach (string id in WellsAndOuthouses.DeliveryIds(state.kind))
        {
            if (!state.Accepts(id))
                continue;
            int n = Inventory.Player.Count(id);
            if (n <= 0)
                continue;
            total += n;
            names.Add(ItemDatabase.Get(id)?.DisplayName ?? id);
        }
        what = string.Join(", ", names);
        return total;
    }

    // Slice B1b: what the Pole Barns within 50 m of the site could add to its current stage, after what the player carries.
    int BarnLoadable(out string what)
    {
        what = "";
        WoodManager wood = WoodManager.Instance;
        if (wood == null || Inventory == null)
            return 0;
        int total = 0;
        var names = new List<string>();
        foreach (string id in WellsAndOuthouses.DeliveryIds(state.kind))
        {
            if (!state.Accepts(id))
                continue;
            int missing = WellsAndOuthouses.NeedOf(state, id) - state.Count(id) - Inventory.Player.Count(id);
            int n = Mathf.Min(missing, wood.BarnStock(state.position, id));
            if (n <= 0)
                continue;
            total += n;
            names.Add($"{n} {ItemDatabase.Get(id)?.DisplayName ?? id}");
        }
        what = string.Join(", ", names);
        return total;
    }

    void StoreMaterials()
    {
        WoodManager wood = WoodManager.Instance;
        bool wasStocked = WellsAndOuthouses.SiteNeeds(state) == null;
        int stored = 0;
        foreach (string id in WellsAndOuthouses.DeliveryIds(state.kind))
        {
            // Asked material by material in delivery order: the Well's lining fills first, which is what lets the cap timber in.
            if (!state.Accepts(id))
                continue;
            int need = WellsAndOuthouses.NeedOf(state, id);
            int n = Mathf.Min(need - state.Count(id), Inventory.Player.Count(id));
            if (n <= 0)
                continue;
            if (AudioManager.Instance != null)
                AudioManager.Instance.SilenceNextRemoval();
            // Wood keeps the day it was last wet through the site (WoodMoisture), so taking it back does not make dry wood wet.
            var days = new List<(int day, int count)>();
            int removed = Inventory.Player.RemoveBatches(id, n, (day, count) => days.Add((day, count)));
            foreach ((int day, int count) in days)
                state.Add(id, count, WoodManager.IsWood(id) ? day : 0);
            stored += removed;
        }
        // Then the rest from the Pole Barns within 50 m of the site, nearest first (B1b). Asked again after the pack, since what came
        // from the pack may have opened the next part of the stage (the Well cap timber after its lining).
        foreach (string id in WellsAndOuthouses.DeliveryIds(state.kind))
        {
            if (!state.Accepts(id))
                continue;
            int n = WellsAndOuthouses.NeedOf(state, id) - state.Count(id);
            if (n <= 0)
                continue;
            foreach (WoodStack batch in wood.TakeFromBarns(state.position, id, n))
            {
                state.Add(id, batch.count, WoodManager.IsWood(id) ? batch.day : 0);
                stored += batch.count;
            }
        }

        if (stored <= 0)
        {
            ToolStatus.Flash($"Nothing you carry fits yet - {StageNeeds(true)}", 4f);
            return;
        }

        wood.NotifyChanged(state);
        // The delivery that supplies the last missing material: a big notice, so the next step isn't missed. The Well is finished
        // from the Build tab with the Hammer (WellsAndOuthouses.FinishSite), as the Small Cabin is.
        if (!wasStocked && WellsAndOuthouses.SiteNeeds(state) == null)
            ToolStatus.Banner($"{Name} fully stocked - equip the Hammer and hold click on it to build it", 10f);
        else
            ToolStatus.Flash($"Stored - {StageNeeds(true)}", 4f);
    }

    // Hammer Dismantle for the Well and the Outhouse: half of each cost line back, rounded down (so a single item refunds nothing).
    // E at a Cold Frame's front (G1): props the lid open or shuts it, and the inside temperature is worked out again for the new lid.
    void ToggleFrameLid()
    {
        state.cropFlags ^= WoodManager.FrameLidOpen;
        state.jobHours = 0f;
        WoodManager.Instance.NotifyChanged(state);
        if (AudioManager.Instance != null)
            AudioManager.Instance.Play(SoundCue.UiClick);
        ToolStatus.Flash(WoodManager.FrameLidIsOpen(state) ? "Propped the lid open - the heat can get out" : "Shut the lid - the warmth stays in", 2.5f);
    }

    // What E does at a Hoop House's door (G2): fit new plastic if it is torn, sweep the snow off if there is any, otherwise roll the sides up or down.
    string HoopPrompt()
    {
        HoopHouseRules.Size size = WoodManager.HoopSizeOf(state.kind);
        if (WoodManager.HoopIsTorn(state))
            return HoopHouseRules.FitPrompt(size, Inventory != null ? Inventory.Player.Count(HoopHouseRules.PlasticId) : 0);
        if (state.soilMoisture >= HoopHouseRules.SweepMinCm)
            return HoopHouseRules.SweepPrompt(state.soilMoisture);
        return HoopHouseRules.SidesPrompt(WoodManager.HoopSidesAreUp(state));
    }

    void HoopInteract()
    {
        HoopHouseRules.Size size = WoodManager.HoopSizeOf(state.kind);
        if (WoodManager.HoopIsTorn(state))
        {
            int need = HoopHouseRules.Sheets(size);
            if (Inventory == null || Inventory.Player.Count(HoopHouseRules.PlasticId) < need)
            {
                ToolStatus.Flash(HoopHouseRules.FitPrompt(size, Inventory != null ? Inventory.Player.Count(HoopHouseRules.PlasticId) : 0), 3f);
                return;
            }
            Inventory.Player.Remove(HoopHouseRules.PlasticId, need);
            state.cropFlags &= ~WoodManager.HoopTorn;
            state.builtDay = WellsAndOuthouses.Today;
            state.soilMoisture = 0f;
            state.jobHours = 0f;
            WoodManager.Instance.NotifyChanged(state);
            if (AudioManager.Instance != null)
                AudioManager.Instance.Play(SoundCue.UiClick);
            ToolStatus.Flash(HoopHouseRules.Refitted, 3f);
            return;
        }
        if (state.soilMoisture >= HoopHouseRules.SweepMinCm)
        {
            // An hour's work: the clock moves on, then the plastic is clear.
            if (TimeManager.Instance != null)
                TimeManager.Instance.AdvanceMinutes(HoopHouseRules.SweepMinutes);
            state.soilMoisture = 0f;
            WoodManager.Instance.NotifyChanged(state);
            ToolStatus.Flash(HoopHouseRules.Swept, 3f);
            return;
        }
        state.cropFlags ^= WoodManager.HoopSidesUp;
        state.jobHours = 0f;
        WoodManager.Instance.NotifyChanged(state);
        if (AudioManager.Instance != null)
            AudioManager.Instance.Play(SoundCue.UiClick);
        ToolStatus.Flash(WoodManager.HoopSidesAreUp(state) ? "Rolled the sides up - the heat can get out" : "Rolled the sides down - the warmth stays in", 2.5f);
    }

    // E at a Glass Greenhouse's door (G3): opens the roof vents and the door, or shuts them, and the inside temperature is worked out again.
    void GlassInteract()
    {
        state.cropFlags ^= WoodManager.GlassVentsOpen;
        state.jobHours = 0f;
        WoodManager.Instance.NotifyChanged(state);
        if (AudioManager.Instance != null)
            AudioManager.Instance.Play(SoundCue.UiClick);
        ToolStatus.Flash(WoodManager.GlassVentsAreOpen(state) ? "Opened the vents and the door - the heat can get out" : "Shut the vents and the door - the warmth stays in", 2.5f);
    }

    void Dismantle()
    {
        if (state.IsKitchenAddon)
        {
            // Hammer in hand; a grill must be out and a sink empty. WoodManager says why not, or what came back.
            ToolStatus.Flash(WoodManager.Instance.DismantleAddon(state, transform), 5f);
            return;
        }
        if (state.IsKitchen)
        {
            // Hammer in hand, hearth out (and a hearth site's roof timber taken back): WoodManager says why not, or what came back.
            ToolStatus.Flash(WoodManager.Instance.DismantleKitchen(state, transform), 5f);
            return;
        }
        if (!WoodManager.HammerEquipped)
        {
            ToolStatus.Flash($"Can't take the {Name} down - equip the Hammer.", 3f);
            return;
        }
        // A Workshop is not taken down while its bench is making a piece (the materials are already in the work).
        if (state.kind == PileKind.Workshop && WorkshopWorking)
        {
            ToolStatus.Flash(WorkshopRules.DismantlePrompt(true, state.jobHours), 4f);
            return;
        }
        // A Potter's Shed is not taken down while it is shaping or any piece is still wet on the shelf (the materials are in the work).
        if (state.kind == PileKind.PotterShed && (PotteryWorking || PotteryRules.WetPieces(PotteryShelf(), WellsAndOuthouses.PotteryNow()) > 0))
        {
            ToolStatus.Flash(PotteryRules.DismantlePrompt(PotteryWorking, state.jobHours, PotteryRules.WetPieces(PotteryShelf(), WellsAndOuthouses.PotteryNow())), 4f);
            return;
        }
        // A Kiln is taken down only when it is empty and not firing (what is in it would be lost).
        if (state.kind == PileKind.Kiln && !PotteryRules.CanDismantleKiln(KilnPhaseNow))
        {
            ToolStatus.Flash(PotteryRules.KilnDismantlePrompt(KilnPhaseNow, state.jobHours), 4f);
            return;
        }
        // A Charcoal Pit is not taken down while it burns (the Logs are already in the fire).
        if (state.kind == PileKind.CharcoalPit && !CharcoalRules.CanDismantle(PitPhaseNow))
        {
            ToolStatus.Flash(CharcoalRules.DismantlePrompt(PitPhaseNow, state.jobHours), 4f);
            return;
        }
        // A Smithy is not taken down while a good is being forged (the Bar and Charcoal are already in the work), as the Workshop is not while a piece is being made.
        if (state.kind == PileKind.Smithy && SmithyWorking)
        {
            ToolStatus.Flash(SmithyRules.DismantlePrompt(true, state.jobHours), 4f);
            return;
        }
        // A Bloomery is not taken down while it smelts (the Ore and Charcoal are already in the fire).
        if (state.kind == PileKind.Bloomery && !BloomeryRules.CanDismantle(SmeltPhaseNow))
        {
            ToolStatus.Flash(BloomeryRules.DismantlePrompt(SmeltPhaseNow, state.jobHours), 4f);
            return;
        }
        // A Tanning Vat is not taken down while hides soak.
        if (state.kind == PileKind.TanningVat && state.jobItem == TanningVatRules.SoakMarker)
        {
            ToolStatus.Flash(TanningVatRules.CantDismantle, 4f);
            return;
        }
        // A Smokehouse is not taken down while a load is in (lit, or stopped half smoked).
        if (state.kind == PileKind.Smokehouse && !SmokeRules.CanDismantle(SmokePhaseNow))
        {
            ToolStatus.Flash(SmokeRules.DismantlePrompt(SmokePhaseNow, state.jobHours), 4f);
            return;
        }
        // A Cold Frame (G1), a Hoop House (G2) or a Glass Greenhouse (G3) comes down only with its beds (and benches) empty, and takes them with it.
        // A greenhouse's stove, heater and barrels (G4) are taken out first, each with its own R.
        if (WoodManager.IsWalkIn(state.kind) && WoodManager.Instance.HeatersIn(state).Count > 0)
        {
            ToolStatus.Flash(GreenhouseHeatRules.HeatersFirst, 3f);
            return;
        }
        // A Cold Frame's Vent Opener (G6) comes off first too.
        if (WoodManager.IsColdFrame(state.kind) && WoodManager.Instance.HeatInSlot(state, PileKind.VentOpener) != null)
        {
            ToolStatus.Flash(VentRules.OpenerFirst, 3f);
            return;
        }
        if (WoodManager.IsColdFrame(state.kind) || WoodManager.IsWalkIn(state.kind))
        {
            var held = new List<WoodPileState>(WoodManager.Instance.BedsInFrame(state));
            held.AddRange(WoodManager.Instance.BenchesIn(state));
            foreach (WoodPileState bed in held)
            {
                if (!string.IsNullOrEmpty(bed.jobItem))
                {
                    ToolStatus.Flash(WoodManager.IsHoopHouse(state.kind) ? HoopHouseRules.NotEmpty : WoodManager.IsGlassHouse(state.kind) ? GlassHouseRules.NotEmpty : ColdFrameRules.NotEmpty, 3f);
                    return;
                }
            }
            WoodManager.Instance.RemoveFrameBeds(state);
        }
        var refund = new StructureRefund(state.position, transform);
        foreach (WoodStack cost in WoodManager.Instance.CostOf(state)) // a Well gives back half of the lining its own depth took
            refund.Return(cost.itemId, cost.count / 2);
        // A greenhouse stove or heater (G4) gives back the fuel in it, whole.
        if (WoodManager.IsHeatKind(state.kind) || WateringFittings.IsWaterKind(state.kind) || PowerStructures.IsPowerKind(state.kind))
            foreach (WoodStack fuel in state.contents)
                refund.Return(fuel.itemId, fuel.count);
        // The power system's bought pieces (the inverter, the generator) come back whole, not halved like lumber (E1).
        if (state.kind == PileKind.BatteryCharger || state.kind == PileKind.PowerShedSite || CabinHeat.IsKind(state.kind)) // and a cabin heater's tanks (H1)
            foreach (WoodStack pack in state.contents)
                refund.Return(pack.itemId, pack.count); // the packs on the charger (E3)
        if (PowerStructures.IsPowerKind(state.kind) || PoweredUpgrades.IsKind(state.kind) || state.kind == PileKind.ElectricHeater || state.kind == PileKind.BatteryCharger || CabinHeat.IsKind(state.kind)) // and slices E2, E3 and H1
            foreach (WoodStack cost in WoodManager.Instance.CostOf(state))
                if (cost.itemId != WateringRules.LumberId)
                    refund.Return(cost.itemId, cost.count - cost.count / 2);
        if (state.kind == PileKind.ThermostatController && (state.cropFlags & PoweredUpgrades.Fan) != 0)
            refund.Return(PoweredRules.FanId, 1); // its fan (E2)
        string name = Name;
        // A Leach Hopper gives back the Ash still leaching and the Lye waiting in it, whole; the water is lost.
        if (state.kind == PileKind.LeachHopper)
        {
            refund.Return(AshRules.ItemId, state.Count(AshRules.ItemId));
            refund.Return(PotashRules.LyeId, state.Count(PotashRules.LyeId));
        }
        // A Workshop gives back the stock in its bench and any finished piece whole, on top of half the materials.
        if (state.kind == PileKind.Workshop)
        {
            foreach (string stockId in WorkshopRules.AllStockIds)
                refund.Return(stockId, state.Count(stockId));
            foreach (WorkshopRules.Recipe piece in WorkshopRules.AllPieces)
                refund.Return(piece.itemId, state.Count(piece.itemId));
        }
        // A Potter's Shed gives back the Clay and Sand in it and the dry pieces on its shelf whole, on top of half the materials.
        if (state.kind == PileKind.PotterShed)
        {
            foreach (string stockId in PotteryRules.StockIds)
                refund.Return(stockId, state.Count(stockId));
            foreach (PotteryRules.Recipe piece in PotteryRules.Recipes)
                refund.Return(piece.itemId, state.Count(piece.itemId));
        }
        // A Charcoal Pit gives back the Logs loaded and the Charcoal waiting whole, on top of half the Clay and Tall Grass.
        if (state.kind == PileKind.CharcoalPit)
        {
            refund.Return(CharcoalRules.LogsId, state.Count(CharcoalRules.LogsId));
            refund.Return(CharcoalRules.CharcoalId, state.Count(CharcoalRules.CharcoalId));
        }
        // A Smithy gives back the Iron Bars and Charcoal in its forge and any finished good whole, on top of half the materials.
        if (state.kind == PileKind.Smithy)
        {
            foreach (string stockId in SmithyRules.StockIds)
                refund.Return(stockId, state.Count(stockId));
            foreach (SmithyRules.Recipe good in SmithyRules.Recipes)
                refund.Return(good.itemId, state.Count(good.itemId));
        }
        // A Bloomery gives back the Ore and Charcoal stocked and any Iron Bars waiting whole, on top of half the Stone and Clay.
        if (state.kind == PileKind.Bloomery)
        {
            refund.Return(BloomeryRules.OreId, state.Count(BloomeryRules.OreId));
            refund.Return(BloomeryRules.CharcoalId, state.Count(BloomeryRules.CharcoalId));
            refund.Return(BloomeryRules.BarId, state.Count(BloomeryRules.BarId));
        }
        // A Tanning Vat gives back its Rawhide, Tanbark and Leather whole (the water is poured out), on top of half the materials.
        if (state.kind == PileKind.TanningVat)
            foreach (WoodStack stack in state.contents)
                if (TanningVatRules.IsHide(stack.itemId) || stack.itemId == TanningVatRules.TanbarkId || TanningVatRules.IsLeather(stack.itemId))
                    refund.Return(stack.itemId, stack.count, 0);
        // A Processing Station gives back its Drum Plucker and Gambrel whole (L2e).
        if (state.kind == PileKind.ProcessingStation)
        {
            if (ProcessingStation.HasPlucker(state))
                refund.Return(ProcessingRules.PluckerId, 1, 0);
            if (ProcessingStation.HasGambrel(state))
                refund.Return(GoatButcherRules.GambrelId, 1, 0);
        }
        // A Hide Frame gives back the hide laced in it (keeping its freshness), or the Rawhide or Dried Furs it has become, on top of half the materials.
        if (state.kind == PileKind.HideFrame)
            foreach (WoodStack stack in state.contents)
                if (HideFrameRules.Laces(stack.itemId) || HideFrameRules.IsOutput(stack.itemId))
                    refund.Return(stack.itemId, stack.count, stack.day);
        // A Saw Pit gives back the Logs on it and the Lumber beside it whole, on top of half the materials.
        if (state.kind == PileKind.SawPit)
            foreach (WoodStack stack in state.contents)
                if (stack.itemId == SawPitRules.LogsId || stack.itemId == SawPitRules.LumberId || stack.itemId == SawPitRules.PeeledLogId || stack.itemId == SawPitRules.TanbarkId)
                    refund.Return(stack.itemId, stack.count, 0);
        // A Sawmill gives back its Logs and Lumber whole too.
        if (state.kind == PileKind.Sawmill)
            foreach (WoodStack stack in state.contents)
                if (stack.itemId == SawmillRules.LogsId || stack.itemId == SawmillRules.LumberId)
                    refund.Return(stack.itemId, stack.count, 0);
        // A Smokehouse gives back its Firewood and the meat and smoked food in it whole (keeping their freshness), on top of half the materials.
        if (state.kind == PileKind.Smokehouse)
            foreach (WoodStack stack in state.contents)
                if (stack.itemId == SmokeRules.FirewoodId || SmokeRules.Smokes(stack.itemId) || SmokeRules.IsSmoked(stack.itemId))
                    refund.Return(stack.itemId, stack.count, stack.day);
        WoodManager.Instance.RemovePile(state);
        WoodManager.Instance.RefreshGatesBeside(state); // a gate beside a section taken down takes the height of what is left
        ToolStatus.Flash(refund.Describe(name), 5f);
    }
}
