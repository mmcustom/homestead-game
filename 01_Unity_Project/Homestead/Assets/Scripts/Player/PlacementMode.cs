using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

// Building_Housing_System.md's Build Placement Preview. Build on the Craft and Build screen closes the screen and starts
// this: a green or red ghost follows where the player is aiming (a ray from the camera to the ground, no further than
// reach), and nothing is spent until the player confirms.
//   Left click        build it there (materials are spent only now)
//   Esc, right click  cancel; nothing is spent
//   Mouse wheel       turn the ghost in rotationStepDegrees steps, for structures where facing matters
// The game keeps running. While placing, PlayerController.CanUseTools is false (so a click never swings the Axe or fires a
// tool), E and R interact with nothing, and Esc cancels instead of pausing. It cancels itself the moment the game leaves
// Playing (another screen, the pause menu, a load or a slot switch), the player sleeps or collapses, or the World goes away.
//
// The rules are WoodManager.CanBuildPileAt and FireManager.CanBuildAt — the same ones the build itself asks — evaluated at the
// ghost, so the red reason and the real refusal can never differ. The Rain Barrel ghost snaps to the nearest eave spot.
// A fence is laid out as a whole line (Fence_Layout_and_Supply.md, Mike 2026-12-07): the first section snaps to a free fence end (or stands on its own, turned by
// the mouse wheel), then each left click adds sections from the line's end toward the aim (FenceRules.Run); near the line's start or another free end the last
// one stretches or shrinks to close it, and that ends the layout. G makes the next section a gate, right click takes the last one back, Enter (or a click on
// the line's end) stops the line, Esc leaves keeping what was laid. Each section is a free Fence Site (WoodManager.PlanFenceSite), built later with the Hammer.
// Creates itself at startup, so nothing has to be added to a scene.
public class PlacementMode : MonoBehaviour
{
    [Header("Placement Mode")]
    [Tooltip("The furthest the ghost can be from the player (metres). Beyond it the ghost turns red: Too far.")]
    public float reach = 6f;
    [Tooltip("Degrees one notch of the mouse wheel turns a structure where facing matters.")]
    public float rotationStepDegrees = 15f;
    [Tooltip("A Rain Barrel ghost snaps to an eave spot this close (metres) to where you aim.")]
    public float eaveSnapRange = 3f;
    [Tooltip("A Kitchen add-on ghost snaps to a slot this close (metres) to where you aim.")]
    public float slotSnapRange = 3f;
    [Tooltip("How far the aim ray looks for ground, so a spot beyond reach can say Too far instead of nothing.")]
    public float aimRange = 40f;

    static PlacementMode instance;

    // True while placing, and for one frame after it ends, so the click or Esc that ended it can't also do its usual job.
    // Laying out a trench (TrenchLayout, 2026-12-27) counts too: the click, E and Esc are its own then.
    public static bool Active => (instance != null && (instance.placing || Time.frameCount <= instance.endedFrame + 1)) || TrenchLayout.Active || PanelFitting.Active || TrenchStaking.Active || LightFitting.Active || WireLinking.Active;

    bool placing;
    int beganFrame = -10, endedFrame = -10;
    bool campfire;
    bool tripod;                // the Tripod's ghost snaps to the nearest fire (FireManager.SetUpTripod)
    CampfireState tripodFire;   // the fire the ghost is on right now
    PileKind kind;
    float yaw;
    PlayerController player;
    PlacementGhost ghost;
    // The Well Site's preview for the spot under the ghost (WellsAndOuthouses.PreviewWell): extra HUD lines, and whether the ghost is amber.
    string previewInfo;
    bool previewWarn;
    // Laying out a fence line (Fence_Layout_and_Supply.md): the sites laid so far (for undo), the line's end after each, where the line began,
    // whether the next section is a gate, and one ghost per section the next click would add.
    bool fence;
    readonly List<WoodPileState> laid = new List<WoodPileState>();
    readonly List<FenceRules.Point> laidEnds = new List<FenceRules.Point>();
    FenceRules.Point? lineStart;
    bool nextIsGate;
    readonly List<PlacementGhost> runGhosts = new List<PlacementGhost>();
    readonly List<PileKind> runKinds = new List<PileKind>();
    const float StopMetres = 0.5f;   // a click this close to the line's end stops the line there
    public const string LayoutKeys = "Left click: add    G: gate    Right click: undo    Enter: stop here    Esc: done";

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics()
    {
        instance = null;
        Application.quitting -= OnQuitting; // once only, however many times the statics are reset
        Application.quitting += OnQuitting;
    }

    // Play Mode is ending (or the game is quitting) while a placement is on: take the ghost down at once. The ghost is a HideFlags.DontSave
    // object, so in the editor it would otherwise outlive Play Mode with its materials destroyed and draw solid magenta; a plain Destroy
    // does not run while Play Mode tears down.
    static void OnQuitting()
    {
        if (instance == null)
            return;
        instance.placing = false;
        instance.ghost?.DestroyNow();
        instance.ghost = null;
        foreach (PlacementGhost run in instance.runGhosts)
            run?.DestroyNow();
        instance.runGhosts.Clear();
        instance.runKinds.Clear();
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Create() => Ensure();

    static PlacementMode Ensure()
    {
        if (instance != null)
            return instance;
        var go = new GameObject("Placement Mode");
        go.hideFlags = HideFlags.DontSave;
        DontDestroyOnLoad(go);
        instance = go.AddComponent<PlacementMode>();
        return instance;
    }

    public static void Begin(PileKind pileKind) => Ensure().StartPlacing(pileKind, false);

    // Moving a placed piece of furniture (Mike's playtest, 2026-12-26): placing it again from where it stood, turned the way it stood.
    public static void BeginMove(PileKind pileKind, float startYaw)
    {
        PlacementMode mode = Ensure();
        mode.StartPlacing(pileKind, false);
        mode.yaw = startYaw;
    }

    public static void BeginCampfire() => Ensure().StartPlacing(PileKind.Felled, true);

    public static void BeginTripod() => Ensure().StartPlacing(PileKind.Felled, false, true);
    public static void Cancel()
    {
        if (instance != null && instance.placing)
            instance.End(null);
    }

    // Structures with a front, a door or a long side: the mouse wheel turns these. Round things and piles ignore it.
    static bool FacingMatters(PileKind pileKind)
    {
        // Furniture (the stool, chair, tables and beds): the front faces the way it is turned (Mike's playtest, 2026-12-26).
        if (pileKind >= PileKind.RoughStool && pileKind <= PileKind.BedStore)
            return true;
        switch (pileKind)
        {
            case PileKind.LeanTo:
            case PileKind.Tent:
            case PileKind.TarpShelter:
            case PileKind.ToolRack:
            case PileKind.StorageBin:
            case PileKind.PoleBarnSiteSmall:
            case PileKind.PoleBarnSiteMedium:
            case PileKind.PoleBarnSiteLarge:
            case PileKind.FoodCacheSite:
            case PileKind.WoodShedSite:
            case PileKind.KitchenSite:
            case PileKind.CabinSite:
            case PileKind.CabinBlueprintSite:   // the door side faces the way it is turned
            case PileKind.OuthouseSite:
            case PileKind.HandCartSite:
            case PileKind.WorkshopSite:
            case PileKind.PotterSite:
            case PileKind.KilnSite:
            case PileKind.CharcoalPitSite:
            case PileKind.BloomerySite:
            case PileKind.SmithySite:
            case PileKind.SmokehouseSite:
            case PileKind.ChickenCoopSite:      // the run faces the way it is turned (L1a)
            case PileKind.ChickenCoopKitSite:
            case PileKind.ProcessingStation:    // L1d
            case PileKind.GoatShedSite:         // the open side faces the way it is turned (L2a)
            case PileKind.MilkStand:            // the stanchion faces the way it is turned (L2b)
            case PileKind.RabbitrySite:         // the door faces the way it is turned (L3)
            case PileKind.RootCellarSite:
            case PileKind.SawPitSite:
            case PileKind.SawmillSite:
            case PileKind.GardenBed:
            case PileKind.TanningVatSite:
            case PileKind.RaisedBedSite:
            case PileKind.WattleFence:
            case PileKind.DeerFence:
            case PileKind.FenceGate:
            case PileKind.SplitRailFence:
            case PileKind.ColdFrameSmall:
            case PileKind.ColdFrameMedium:
            case PileKind.ColdFrameLarge:
            case PileKind.HoopHouseSiteSmall:
            case PileKind.HoopHouseSiteMedium:
            case PileKind.HoopHouseSiteLarge:
            case PileKind.GlassHouseSiteSmall:
            case PileKind.GlassHouseSiteMedium:
            case PileKind.GlassHouseSiteLarge:
                return true;
            default:
                return false;
        }
    }

    string Name => tripod ? "Tripod" : campfire ? "Campfire" : kind == PileKind.CabinBlueprintSite ? "the Small Cabin site" : WoodManager.PileName(kind);
    bool Rotatable => !campfire && FacingMatters(kind);

    void StartPlacing(PileKind pileKind, bool isCampfire, bool isTripod = false)
    {
        if (placing)
            End(null);
        player = FindAnyObjectByType<PlayerController>();
        if (player == null)
            return;

        campfire = isCampfire;
        tripod = isTripod;
        tripodFire = null;
        kind = pileKind;
        fence = !isCampfire && !isTripod && WoodManager.IsFenceKind(pileKind);
        yaw = player.transform.eulerAngles.y;
        if (!isCampfire && pileKind == PileKind.WoodShedSite)
            yaw = WellsAndOuthouses.DownwindYaw(); // the open front starts facing away from the wind; the wheel turns it
        // A fence line draws one ghost per section in runGhosts instead.
        ghost = fence ? null : tripod ? PlacementGhost.ForTripod() : campfire ? PlacementGhost.ForCampfire() : PlacementGhost.ForPile(kind);
        ghost?.SetVisible(false);
        laid.Clear();
        laidEnds.Clear();
        lineStart = null;
        nextIsGate = false;
        placing = true;
        beganFrame = Time.frameCount;
    }

    void OnDestroy()
    {
        ghost?.Destroy();
        foreach (PlacementGhost run in runGhosts)
            run?.Destroy();
        if (instance == this)
            instance = null;
    }

    // After the player's own Update (which turns the camera), so the ghost follows this frame's aim.
    void LateUpdate()
    {
        if (!placing)
            return;

        if (!StillPlacing())
        {
            End(null);
            return;
        }

        Keyboard keyboard = Keyboard.current;
        Mouse mouse = Mouse.current;
        bool settled = Time.frameCount > beganFrame + 1; // the click that pressed Build doesn't also confirm or cancel
        if (fence)
        {
            UpdateFenceLayout(keyboard, mouse, settled);
            return;
        }
        if (settled && ((keyboard != null && keyboard.escapeKey.wasPressedThisFrame) || (mouse != null && mouse.rightButton.wasPressedThisFrame)))
        {
            End("Placement cancelled — nothing was spent.");
            return;
        }

        if (Rotatable)
        {
            float scroll = mouse != null ? mouse.scroll.ReadValue().y : 0f;
            if (scroll != 0f)
                yaw = Mathf.Repeat(yaw + Mathf.Sign(scroll) * rotationStepDegrees, 360f);
        }
        else
        {
            yaw = player.transform.eulerAngles.y; // as before: it faces the way the player does
        }

        Evaluate(out BuildSpot spot, out bool haveSpot, out bool valid, out string reason, out string note);

        if (haveSpot)
        {
            ghost.SetPose(WoodManager.SitePoint(kind, spot.point, yaw), yaw);   // a modular cabin stands on its highest ground
            ghost.SetValid(valid, previewWarn);
        }
        ghost.SetVisible(haveSpot);

        string keys = tripod ? "Left click: set it up    Esc / Right click: cancel"
                    : Rotatable ? "Left click: build    Mouse wheel: turn    Esc / Right click: cancel"
                                : "Left click: build    Esc / Right click: cancel";
        string head = valid ? $"Place {Name} here" + (note != null ? $" — {note}" : "") : reason;
        if (valid && !string.IsNullOrEmpty(previewInfo))
            head += "\n" + previewInfo;
        ToolStatus.Report(head + "\n" + keys, -1f, true, !string.IsNullOrEmpty(previewInfo));

        if (settled && haveSpot && mouse != null && mouse.leftButton.wasPressedThisFrame)
            Confirm(spot, valid, reason);
    }

    // The game is still in a state where placing makes sense; anything else (a screen, the pause menu, a load, a sleep) ends it.
    bool StillPlacing()
    {
        GameManager game = GameManager.Instance;
        if (game != null && game.State != GameState.Playing)
            return false;
        if (player == null || WoodManager.Instance == null || !WoodManager.Instance.InWorld)
            return false;
        if ((campfire || tripod) && FireManager.Instance == null)
            return false;
        SurvivalManager survival = SurvivalManager.Instance;
        if (survival != null && survival.IsCollapsed)
            return false;
        SleepManager sleep = SleepManager.Instance;
        return sleep == null || !sleep.IsSleeping;
    }

    void Confirm(BuildSpot spot, bool valid, string reason)
    {
        if (!valid)
        {
            ToolStatus.Flash(reason, 2.5f); // stays in Placement Mode: aim somewhere else
            return;
        }

        string builtMessage;
        bool built;
        if (tripod)
        {
            built = FireManager.Instance.SetUpTripod(tripodFire);
            builtMessage = "Tripod set up — aim at it and press E to hang the Cooking Pot.";
        }
        else if (campfire)
        {
            built = FireManager.Instance.Build(player, spot, yaw);
            builtMessage = "Campfire built — light it with Flint and Steel, or a Bow Drill.";
        }
        else
        {
            built = WoodManager.Instance.BuildPile(kind, player, spot, yaw);
            builtMessage = $"{Name} built — {CraftingScreen.PileHelp(kind)}";
        }

        if (built)
            End(builtMessage);
        else
            ToolStatus.Flash("Can't build there.", 2.5f); // the rules said yes a moment ago and now say no (the pack changed, say)
    }

    void End(string message)
    {
        placing = false;
        endedFrame = Time.frameCount;
        ghost?.Destroy();
        ghost = null;
        foreach (PlacementGhost run in runGhosts)
            run?.Destroy();
        runGhosts.Clear();
        runKinds.Clear();
        laid.Clear();
        laidEnds.Clear();
        lineStart = null;
        nextIsGate = false;
        if (!string.IsNullOrEmpty(message))
            ToolStatus.Flash(message, 3.5f);
    }

    // --- Where the ghost goes and whether it may ---

    void Evaluate(out BuildSpot spot, out bool haveSpot, out bool valid, out string reason, out string note)
    {
        spot = default;
        haveSpot = false;
        valid = false;
        reason = "";
        note = null;
        previewInfo = null;
        previewWarn = false;

        bool hit = player.AimRaycast(aimRange, out RaycastHit ray);
        BuildSpot aim = default;
        if (hit)
        {
            aim = new BuildSpot
            {
                point = ray.point,
                normal = ray.normal,
                // A campfire takes any solid surface (its old rule), everything else only the terrain.
                onTerrain = campfire || ray.collider is TerrainCollider,
                inWaterSource = ray.collider.GetComponentInParent<WaterSource>() != null,
            };
        }

        // The Tripod's ghost jumps to the nearest fire within snap range of where the player aims (or stands, with no ground under the aim).
        if (tripod)
        {
            SnapToFire(hit ? aim.point : player.transform.position, out spot, out haveSpot, out valid, out reason);
            return;
        }

        // A Countertop, Shelving, Grill or Slop Sink goes only in a free slot of a finished Covered Outdoor Kitchen.
        if (!campfire && WoodManager.IsKitchenAddon(kind))
        {
            SnapToSlot(hit ? aim.point : player.transform.position, out spot, out haveSpot, out valid, out reason, out note);
            return;
        }

        // A greenhouse's Wood Stove, Propane Heater or Water Barrels (G4) goes only in its spot inside a finished greenhouse.
        if (!campfire && WoodManager.IsHouseFitting(kind))
        {
            SnapToHeatSlot(hit ? aim.point : player.transform.position, out spot, out haveSpot, out valid, out reason, out note);
            return;
        }

        if (!campfire && WoodManager.IsRainBarrel(kind) && TrySnapToEave(hit ? aim.point : player.transform.position, out spot, out valid, out reason, out note))
        {
            haveSpot = true;
            return;
        }

        if (!hit)
        {
            reason = "Aim at the ground nearby.";
            return;
        }

        spot = aim;
        haveSpot = true;
        if (TooFar(spot.point))
        {
            reason = TooFarText;
            return;
        }
        if (!campfire && WoodManager.IsRainBarrel(kind))
        {
            reason = WoodManager.NotAtAnEaveReason; // nothing snapped: no cabin eave within reach of the aim
            return;
        }

        valid = campfire ? FireManager.Instance.CanBuildAt(player, spot, true, out reason)
                         : WoodManager.Instance.CanBuildPileAt(kind, player, spot, yaw, true, out reason);
        if (!campfire && kind == PileKind.WoodShedSite)
            note = WellsAndOuthouses.ShedOpeningNote(yaw);

        // A Well Site also says how deep the water is, what is near, and whether floods can reach it (amber when they can).
        if (!campfire && kind == PileKind.WellSite && WellsAndOuthouses.Instance != null)
        {
            WellPreviewResult preview = WellsAndOuthouses.Instance.PreviewWell(spot.point, valid, reason);
            if (valid)
            {
                previewInfo = preview.text;
                previewWarn = preview.level == PreviewLevel.Warning;
            }
        }
    }

    string TooFarText => $"Too far — come within {reach:0} m.";

    bool TooFar(Vector3 point) => Vector3.Distance(player.transform.position, point) > reach;

    // --- Laying out a fence line (Fence_Layout_and_Supply.md) ---

    FenceRules.Type LineType => WoodManager.FenceTypeOf(kind);

    // What section i of the next click becomes: a Gate entry lays gates; otherwise G turns the first one of the click into a gate.
    FenceRules.Type SiteTypeFor(int i) => kind == PileKind.FenceGate || (i == 0 && nextIsGate) ? FenceRules.Type.Gate : LineType;

    string LaidMessage => laid.Count == 0 ? null
        : $"Fence laid out ({laid.Count} {(laid.Count == 1 ? "section" : "sections")}) - put the materials in a Fence Supply nearby, then hold click on each with the Hammer.";

    void UpdateFenceLayout(Keyboard keyboard, Mouse mouse, bool settled)
    {
        if (settled && keyboard != null && keyboard.escapeKey.wasPressedThisFrame)
        {
            End(laid.Count > 0 ? LaidMessage : "Placement cancelled — nothing was spent.");
            return;
        }
        if (settled && mouse != null && mouse.rightButton.wasPressedThisFrame)
        {
            if (laid.Count == 0)
            {
                End("Placement cancelled — nothing was spent.");
                return;
            }
            UndoLast();
        }
        if (settled && keyboard != null && keyboard.gKey.wasPressedThisFrame && kind != PileKind.FenceGate)
            nextIsGate = !nextIsGate;
        if (settled && laid.Count > 0 && keyboard != null && (keyboard.enterKey.wasPressedThisFrame || keyboard.numpadEnterKey.wasPressedThisFrame))
        {
            End(LaidMessage);
            return;
        }
        if (laid.Count == 0 && Rotatable && mouse != null)
        {
            float scroll = mouse.scroll.ReadValue().y;
            if (scroll != 0f)
                yaw = Mathf.Repeat(yaw + Mathf.Sign(scroll) * rotationStepDegrees, 360f);
        }

        var run = new List<FenceRules.Placement>();
        var spots = new List<BuildSpot>();
        var oks = new List<bool>();
        bool valid = false, stopHere = false;
        string reason = "Aim at the ground nearby.";
        if (player.AimRaycast(aimRange, out RaycastHit ray))
        {
            var aim = new FenceRules.Point(ray.point.x, ray.point.z);
            List<FenceRules.Segment> standing = WoodManager.Instance.FenceSegments(true);
            FenceRules.WallSnap? wall = WallSnapAt(ray);
            if (laid.Count == 0)
                run.Add(FenceRules.Place(standing, aim, LineType, yaw, wall));
            else
            {
                FenceRules.Point end = laidEnds[laidEnds.Count - 1];
                stopHere = FenceRules.Point.Distance(end, aim) <= StopMetres;
                if (!stopHere)
                    run = FenceRules.Run(end, aim, standing, lineStart, LineType, wall);
            }
            valid = run.Count > 0;
            reason = "";
            for (int i = 0; i < run.Count; i++)
            {
                string why = "";
                bool ok = GroundAt(new Vector3(run[i].x, ray.point.y, run[i].z), out BuildSpot ground);
                if (!ok)
                    why = "Aim at the ground nearby.";
                else if (TooFar(ground.point) && TooFar(ray.point))
                {
                    ok = false;
                    why = TooFarText;
                }
                else
                    ok = WoodManager.Instance.CanPlanFenceAt(SiteTypeFor(i), ground, run[i].yaw, run[i].length, out why);
                spots.Add(ground);
                oks.Add(ok);
                if (!ok && valid)
                {
                    valid = false;
                    reason = why;
                }
            }
        }
        ShowRun(run, spots, oks);

        bool closes = run.Count > 0 && run[run.Count - 1].closes;
        string head;
        if (stopHere)
            head = "Click to stop the line here";
        else if (!valid)
            head = reason;
        else if (laid.Count == 0)
            head = $"Lay out {Name} here" + (run[0].closes ? $" — {FenceRules.CloseNote}" : run[0].snapped ? $" — {FenceRules.SnapNote}" : "");
        else
            head = closes ? $"Close the line ({run.Count} {(run.Count == 1 ? "section" : "sections")}, the last fitted)" : $"Add {run.Count} {(run.Count == 1 ? "section" : "sections")}";
        if (nextIsGate)
            head += "  (the next one is a gate)";
        if (laid.Count > 0)
            head += $"\n{laid.Count} laid out so far";
        ToolStatus.Report(head + "\n" + LayoutKeys + (laid.Count == 0 && Rotatable ? "    Mouse wheel: turn" : ""), -1f, true, false);

        if (!settled || mouse == null || !mouse.leftButton.wasPressedThisFrame)
            return;
        if (stopHere)
        {
            End(LaidMessage);
            return;
        }
        if (!valid)
        {
            ToolStatus.Flash(reason, 2.5f);
            return;
        }
        LayRun(run, spots);
        if (laid.Count > 0 && (closes || kind == PileKind.FenceGate))
            End(LaidMessage);
    }

    // The wall of a structure near the aim (Mike, 2026-12-23): the nearest point on a structure's collider within FenceRules.SnapMetres, at waist height
    // and flat on the ground, moved onto a corner of a box collider when one is near. Aiming at the wall itself counts, from just outside it. Fences, fence
    // sites, garden beds and the cart are not walls. A collider it can't measure (a concave mesh) is passed over.
    FenceRules.WallSnap? WallSnapAt(RaycastHit ray)
    {
        Vector3 q = ray.point;
        if (WallOwner(ray.collider) != null)
        {
            var n = new Vector3(ray.normal.x, 0f, ray.normal.z);
            if (n.sqrMagnitude > 0.01f)
                q += n.normalized * 0.3f;
        }
        Terrain terrain = Terrain.activeTerrain;
        if (terrain != null)
            q.y = terrain.SampleHeight(q) + terrain.transform.position.y;
        q.y += 0.6f;

        Collider bestCollider = null;
        Vector3 bestPoint = default, bestOut = default;
        float bestDistance = FenceRules.SnapMetres;
        foreach (Collider collider in Physics.OverlapSphere(q, FenceRules.SnapMetres, ~0, QueryTriggerInteraction.Ignore))
        {
            if (WallOwner(collider) == null)
                continue;
            Vector3 c = collider.ClosestPoint(q);
            var flat = new Vector3(q.x - c.x, 0f, q.z - c.z);
            float d = flat.magnitude;
            if (d < 0.01f || d > bestDistance)
                continue; // inside it, right under a roof edge, or a shape it can't measure
            bestDistance = d;
            bestCollider = collider;
            bestPoint = c;
            bestOut = flat / d;
        }
        if (bestCollider == null)
            return null;

        var point = new FenceRules.Point(bestPoint.x, bestPoint.z);
        if (bestCollider is BoxCollider box)
        {
            Vector3 h = box.size * 0.5f;
            var corners = new List<FenceRules.Point>();
            for (int sx = -1; sx <= 1; sx += 2)
                for (int sz = -1; sz <= 1; sz += 2)
                {
                    Vector3 w = box.transform.TransformPoint(box.center + new Vector3(sx * h.x, -h.y, sz * h.z));
                    corners.Add(new FenceRules.Point(w.x, w.z));
                }
            point = FenceRules.SnapToCorner(point, corners);
        }
        return new FenceRules.WallSnap { point = point, outward = new FenceRules.Point(bestOut.x, bestOut.z) };
    }

    // The structure a collider belongs to, when it is one a fence can butt up to.
    static WoodPileState WallOwner(Collider collider)
    {
        if (collider == null)
            return null;
        WoodPileState state = null;
        PlacedStructure placed = collider.GetComponentInParent<PlacedStructure>();
        if (placed != null)
            state = placed.State;
        else
        {
            WoodPile pile = collider.GetComponentInParent<WoodPile>();
            if (pile != null)
                state = pile.State;
            else
            {
                Shelter shelter = collider.GetComponentInParent<Shelter>();
                if (shelter != null)
                    state = shelter.State;
            }
        }
        return WoodManager.CountsAsWall(state) ? state : null;
    }

    // Lays the sections of one click as Fence Sites, in order, and moves the line's end along.
    void LayRun(List<FenceRules.Placement> run, List<BuildSpot> spots)
    {
        for (int i = 0; i < run.Count; i++)
        {
            WoodPileState site = WoodManager.Instance.PlanFenceSite(SiteTypeFor(i), LineType, spots[i], run[i].yaw, run[i].length);
            if (site == null)
                break; // the ground changed under it a moment ago: stop here, the line ends at the last one laid
            FenceRules.Point d = FenceRules.Direction(run[i].yaw);
            float h = run[i].length / 2f;
            if (!lineStart.HasValue)
                lineStart = new FenceRules.Point(run[i].x - d.x * h, run[i].z - d.z * h);
            laid.Add(site);
            laidEnds.Add(new FenceRules.Point(run[i].x + d.x * h, run[i].z + d.z * h));
        }
        nextIsGate = false;
    }

    // Right click: the last section laid comes up again (it cost nothing).
    void UndoLast()
    {
        int last = laid.Count - 1;
        WoodManager.Instance.RemovePile(laid[last]);
        laid.RemoveAt(last);
        laidEnds.RemoveAt(last);
        if (laid.Count == 0)
            lineStart = null;
    }

    // One ghost per section the next click would add, each the panel it becomes, drawn as long as it is and red where it can't go.
    void ShowRun(List<FenceRules.Placement> run, List<BuildSpot> spots, List<bool> oks)
    {
        for (int i = 0; i < run.Count; i++)
        {
            FenceRules.Type type = SiteTypeFor(i);
            PileKind panel = WoodManager.PanelKindFor(type);
            if (i >= runGhosts.Count)
            {
                runGhosts.Add(PlacementGhost.ForPile(panel));
                runKinds.Add(panel);
            }
            else if (runKinds[i] != panel)
            {
                runGhosts[i].Destroy();
                runGhosts[i] = PlacementGhost.ForPile(panel);
                runKinds[i] = panel;
            }
            PlacementGhost g = runGhosts[i];
            g.SetPose(spots[i].point, run[i].yaw);
            if (g.Root != null)
                g.Root.transform.localScale = new Vector3(run[i].length / FenceRules.FullLength(type), 1f, 1f);
            g.SetValid(oks[i], false);
            g.SetVisible(true);
        }
        for (int i = run.Count; i < runGhosts.Count; i++)
            runGhosts[i].SetVisible(false);
    }

    // The Tripod's ghost sits on the nearest fire within TripodRules.SnapMetres of where the player aims, facing the way the fire does; it is
    // red for a fire that has a tripod already or for the Grill's fire (the reason says which).
    void SnapToFire(Vector3 around, out BuildSpot spot, out bool haveSpot, out bool valid, out string reason)
    {
        spot = default;
        haveSpot = false;
        valid = false;
        reason = "Aim at a fire within 3 m of you.";
        tripodFire = null;

        FireManager fires = FireManager.Instance;
        CampfireState best = null;
        float bestDistance = TripodRules.SnapMetres;
        foreach (CampfireState fire in fires.Fires)
        {
            float distance = Vector3.Distance(fire.position, around);
            if (distance <= bestDistance)
            {
                best = fire;
                bestDistance = distance;
            }
        }
        if (best == null)
            return;

        tripodFire = best;
        spot = new BuildSpot { point = best.position, normal = Vector3.up, onTerrain = true };
        haveSpot = true;
        yaw = best.yaw;
        if (TooFar(best.position))
        {
            reason = TooFarText;
            return;
        }
        valid = fires.CanSetUpTripod(best, out reason);
    }

    // The Rain Barrel (and Rain Barrel Site) ghost jumps to the nearest eave spot along a finished cabin's long walls, preferring one that is allowed.
    bool TrySnapToEave(Vector3 around, out BuildSpot spot, out bool valid, out string reason, out string note)
    {
        spot = default;
        valid = false;
        reason = "";
        note = null;

        bool found = false;
        float bestDistance = float.MaxValue;
        foreach ((Vector3 candidate, int side, WoodPileState cabin) in WoodManager.Instance.EaveSpots(around, eaveSnapRange))
        {
            if (!GroundAt(candidate, out BuildSpot ground))
                continue;

            bool ok;
            string why;
            if (TooFar(ground.point))
            {
                ok = false;
                why = TooFarText;
            }
            else
            {
                ok = WoodManager.Instance.CanBuildPileAt(kind, player, ground, yaw, true, out why);
            }

            float distance = Vector3.Distance(candidate, around);
            bool better = !found || (ok && !valid) || (ok == valid && distance < bestDistance);
            if (!better)
                continue;

            found = true;
            bestDistance = distance;
            spot = ground;
            valid = ok;
            reason = why;
            note = $"{RainCatchment.SlopeName(side)} of the cabin ({Shelter.RoofSlopePlanArea:0.#} m² of roof)";
        }
        return found;
    }

    // The add-on ghost jumps to the nearest free slot of the nearest finished kitchen within snap range (a taken one only if none is free, so the
    // refusal can say so). The slot sets the ghost's facing too: toward the middle of the kitchen.
    void SnapToSlot(Vector3 around, out BuildSpot spot, out bool haveSpot, out bool valid, out string reason, out string note)
    {
        spot = default;
        haveSpot = false;
        valid = false;
        note = null;
        reason = WoodManager.Instance.AnyFinishedKitchen ? "Aim at a slot inside the Covered Outdoor Kitchen." : WoodManager.NeedsKitchenReason;

        bool found = false, bestFree = false;
        float bestDistance = float.MaxValue, bestYaw = yaw;
        foreach ((Vector3 world, float slotYaw, WoodPileState kitchen, int index, bool taken) in WoodManager.Instance.AddonSlots(around, slotSnapRange))
        {
            if (!GroundAt(world, out BuildSpot ground))
                continue;

            bool free = !taken;
            float distance = Vector3.Distance(world, around);
            if (found && !(free && !bestFree) && !(free == bestFree && distance < bestDistance))
                continue;

            found = true;
            bestFree = free;
            bestDistance = distance;
            bestYaw = slotYaw;
            spot = ground;
            note = Setbacks.KitchenLayout.SlotLabel(index);
            if (TooFar(ground.point))
            {
                valid = false;
                reason = TooFarText;
            }
            else
            {
                valid = WoodManager.Instance.CanBuildPileAt(kind, player, ground, slotYaw, true, out reason);
            }
        }
        if (found)
            yaw = bestYaw;
        haveSpot = found;
    }

    // The stove, heater or barrels ghost jumps to the nearest free spot for it inside a greenhouse within snap range (a taken one only if none is free), and
    // faces the way the house says (G4).
    void SnapToHeatSlot(Vector3 around, out BuildSpot spot, out bool haveSpot, out bool valid, out string reason, out string note)
    {
        spot = default;
        haveSpot = false;
        valid = false;
        note = null;
        reason = GreenhouseHeatRules.NoSpot;

        bool found = false, bestFree = false;
        float bestDistance = float.MaxValue, bestYaw = yaw;
        foreach ((Vector3 world, float slotYaw, WoodPileState house, bool taken) in WoodManager.Instance.HeatSlots(kind, around, slotSnapRange + 1f))
        {
            if (!GroundAt(world, out BuildSpot ground))
                continue;
            bool free = !taken;
            float distance = Vector3.Distance(world, around);
            if (found && !(free && !bestFree) && !(free == bestFree && distance < bestDistance))
                continue;
            found = true;
            bestFree = free;
            bestDistance = distance;
            bestYaw = slotYaw;
            spot = ground;
            note = kind == PileKind.WaterBarrels ? "the barrel spot" : kind == PileKind.HoseBib ? "beside the door" : kind == PileKind.VentOpener ? (WoodManager.IsColdFrame(house.kind) ? "the frame's back wall" : "beside the door") : kind == PileKind.ThermostatController ? "the back wall" : "the heater spot";
            if (TooFar(ground.point))
            {
                valid = false;
                reason = TooFarText;
            }
            else
            {
                valid = WoodManager.Instance.CanBuildPileAt(kind, player, ground, slotYaw, true, out reason);
            }
        }
        if (found)
            yaw = bestYaw;
        haveSpot = found;
    }

    // The terrain under a point, ignoring cabins, piles and trees above it.
    static bool GroundAt(Vector3 point, out BuildSpot ground)
    {
        ground = default;
        RaycastHit[] hits = Physics.RaycastAll(point + Vector3.up * 50f, Vector3.down, 120f, ~0, QueryTriggerInteraction.Ignore);
        float best = float.MaxValue;
        bool found = false;
        foreach (RaycastHit h in hits)
        {
            if (!(h.collider is TerrainCollider) || h.distance >= best)
                continue;
            best = h.distance;
            found = true;
            ground = new BuildSpot { point = h.point, normal = h.normal, onTerrain = true };
        }
        return found;
    }
}
