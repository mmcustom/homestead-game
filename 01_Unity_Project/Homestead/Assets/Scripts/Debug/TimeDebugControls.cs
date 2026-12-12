#if UNITY_EDITOR || DEVELOPMENT_BUILD
using UnityEngine;
using UnityEngine.InputSystem;

// Testing only: hotkeys to move the calendar forward, for reaching a season's content without hours of play
// (Season_System.md: 30-minute days; the season length is the calendar's, GameCalendar). The whole file is compiled out of release builds, and it creates
// itself at startup, so nothing is added to any scene. Works only while playing (not paused, not in menus).
//
//   F3  toggle a live body readout (core temperature and its change per game hour, air, humidity, sun and sweat watts)
//   F4  start a Heat Wave (+6 C at its peak, 96 h; Shift+F4 a strong one, +12 C); pressed during a wave, ends it. Works in any
//       season: set the season to Summer first for the real temperatures, or the wave is added to Winter's cold
//   F2  jump a Heat Wave to its natural end now (not the F4 end): the forced Thunderstorm (70%) or Cold Front (30%) follows
//   F5  skip 1 day (Shift+F5: skip 10 days; each midnight crossed fires DayChanged, so land payments fall due and go late on the way)
//   Ctrl+F5 regrow every felled tree that can grow back to full size now, with no days passing (Tree Regrowth; a stump dug out with the Shovel stays cleared)
//   F6  skip to the start of the next season
//   (F5, F6 and F8 keep every coop, goat shed and rabbitry fed and watered through the hours they skip: LivestockManager.KeepFedThrough)
//   F7  cycle fast-forward: x1, x10, x60 (a day in 30s), x360 (a day in 5s) — calendar only, not movement
//   F8  skip to the start of Winter
//   F9  refill Hydration, Hunger, Health and Warmth, dry off and cure sickness (SurvivalManager)
//   F10 drop Hydration, Hunger and Warmth to 20, into the Severe tier, to check the warnings and Health loss
//   Shift+F10 set Health to 0, to test Player Collapse (SleepManager.CollapseRoutine)
//   F11 give the starting kit to older saves: Flint and Steel, a Bucket, the Axe, a Cooking Pot, a Tripod, a Sleeping Bag, a Tent,
//       a Knife, a Canteen, a Weather Station and 6 Firewood
//   End    export the ledger to a CSV file, one row per season (Money_System.md Phase D1), under Exports/ in the persistent data path;
//          the full path is printed in the Console and the file name shows on screen
//   PageUp add $1,000 cash per press (Shift+PageUp: set cash to $0, to test being broke, missed payments and the loss). Cash only, no
//          ledger entry: it is never income and shows only as the statement's "Other" line. F11 was already taken by the starting kit
//   Insert lose the game now, as if the third missed land payment had just landed (shows the loss screen; nothing is saved from it)
//   Ctrl+Home  set the ground snow amount (SeasonalGround): 0, then 0.5, then 1, then back to 0; the ground repaints in about half a second, and the weather leaves the amount
//          alone for 24 game hours (then it melts if the air is above freezing). The message shows the amount and the air temperature
//   Home   toggle "sap always runs": every hour is a sap flow hour at every tap, whatever the season or the weather (TapManager). Shift+Home
//          fills every Sap Bucket to the top with fresh sap
//   PageDown teleport to the nearest Sugar Maple, standing about 2 m from the trunk and facing it. Press again for the next nearest, Shift+PageDown
//          for the one before (the order is fixed by where you stood at the first press); the message gives the distance and the new position
//   Delete give 20 L of Maple Sap (to try a boil at a fire without tapping a tree; End already exports the ledger, even with Shift held)
//   Ctrl+Delete finish every running Leach Hopper batch now (the Ash in the batch becomes Lye; Ash stocked for the next batch stays); Ctrl+Insert stand an empty Leach Hopper about
//          3 m ahead and give the PACK 12 Ash and 12 L of water (6 Unsafe, 6 Good): R stocks them, E starts the batch (Insert alone still loses the game)
//   Shift+Delete give 12 Lye and 4 Potash (to try the Lye and Potash prices at the Trading Post without leaching or boiling; every Numpad key is already a rain control)
//   [  give the Hand Cart kit: 2 Wooden Wheels, 3 Logs, 6 Branches, 3 Cordage and a Hammer (the F11 kit has no Hammer);  ]  stand a finished Hand Cart about 3 m ahead
//      holding 4 Logs, 6 Stone and 10 Firewood (77 kg) to try the transfer screen and the 100 kg cap;  Shift+]  stand a Wood Pile with 12 Logs (96 kg) 3 m ahead,
//      the logs "at the stand" for timing a haul by hand against the cart
//   \  give the Workshop site's materials (a Hammer, an Axe, 10 Branches, 10 Tall Grass, 3 Cordage) and stand a Wood Pile with its 5 Logs 3 m ahead;  Shift+\  stand a finished Workshop 4 m
//      ahead with the bench stocked for a Table and a Chair (5 Logs, 8 Branches, 3 Cordage);  Ctrl+\  finish every running Workshop job now
//   ;  give the Potter's Shed site's materials (a Hammer, a Shovel, 8 Branches, 8 Tall Grass, 2 Cordage, 12 Clay, 6 Sand) and stand a Wood Pile with its 3 Logs 3 m ahead;  Shift+;  stand a
//      finished Potter's Shed 4 m ahead, stocked, with 2 wet Bowls and 3 dry Cups on the shelf;  Ctrl+;  finish every shaping job and dry every piece now, and every firing
//   '  stand a finished Kiln 4 m ahead, loaded with 8 dry pieces and 10 Firewood, ready to light;  Shift+'  give a Kiln site kit (a Hammer, 6 Stone, 6 Clay, 10 Firewood, 3 dry Cups, 2 dry Bowls)
//   ,  give the Charcoal Pit site's materials (a Hammer, 4 Clay, 6 Tall Grass) and stand a Wood Pile with 6 Logs (48 kg, more than the pack holds) 3 m ahead;  Shift+,  stand a finished Charcoal
//      Pit 4 m ahead loaded with 6 Logs, ready to light;  Ctrl+,  finish every running charcoal burn now (the Charcoal is in the pit)
//   =  give 10 Iron Ore and 10 Charcoal (40 kg; what does not fit is left out and the message says so);  Shift+=  give 4 Iron Bars (8 kg)
//   -  give the Smithy site's small materials (a Hammer, 3 Clay, 4 Branches, 6 Tall Grass) and stand a Rock Pile with its 6 Stone and a Wood Pile with its 2 Logs 3 m ahead: the whole kit is
//      about 61 kg and the pack holds 45;  Shift+-  stand a finished Smithy 4 m ahead stocked with 4 Iron Bars, 6 Charcoal, 6 Sticks and 2 Cordage (enough for both iron tools);  Ctrl+-  finish every running Smithy job now
//   .  give the Bloomery site's small materials (a Hammer, 6 Clay) and stand a Rock Pile with its 8 Stone (40 kg) 3 m ahead: the whole kit is about 61 kg and the pack holds 45;
//      Shift+.  stand a finished Bloomery 4 m ahead loaded with 4 Ore and 4 Charcoal, ready to start;  Ctrl+.  finish every running smelt now (the Bars are in the furnace)
//   /  send a rabbit to raid the nearest planted, unfenced garden bed it would eat (Shift+/ a deer), to see Gardening GB4b without waiting for a dawn or dusk raid
//   F12 give a food-gathering kit: Fishing Rod, Cane Pole, Recurve Bow + 20 arrows, Rifle + 10 rounds, 2 Rabbit Snares,
//       a Box Trap, a Fish Trap, 3 Cordage and 3 Wild Apples for bait — and $50 for the Trading Post
public class TimeDebugControls : MonoBehaviour
{
    static readonly float[] Speeds = { 1f, 10f, 60f, 360f };
    const float MessageSeconds = 2.5f;

    int speedIndex;
    bool showBody;
    double lastHours = -1.0;
    float lastCore, coreRate;
    string message;
    float messageUntil;
    GUIStyle style;
    System.Collections.Generic.List<int> mapleOrder; // standing Maples, nearest first from where PageDown was first pressed
    int mapleAt;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Create()
    {
        var go = new GameObject("Time Debug Controls");
        go.hideFlags = HideFlags.DontSave;
        DontDestroyOnLoad(go);
        go.AddComponent<TimeDebugControls>();
    }

    void Update()
    {
        TimeManager time = TimeManager.Instance;
        GameManager game = GameManager.Instance;
        Keyboard keyboard = Keyboard.current;
        bool playing = game != null && game.State == GameState.Playing;

        // Leaving the game (menu, loading) drops back to normal speed; pausing keeps it.
        if (time != null && speedIndex != 0 && (game == null || !game.InGame))
            SetSpeed(time, 0);
        if (game == null || !game.InGame)
            mapleOrder = null; // a new world has different trees

        if (time == null || keyboard == null || !playing)
            return;

        UpdateBodyReadout(time, keyboard);

        if (keyboard.homeKey.wasPressedThisFrame && (keyboard.leftCtrlKey.isPressed || keyboard.rightCtrlKey.isPressed))
        {
            SeasonalGround ground = FindAnyObjectByType<SeasonalGround>();
            if (ground == null)
            {
                Show("No ground snow here (SeasonalGround is not running)", time);
                return;
            }
            ground.DebugSetSnow(GroundCoverRules.NextDebugSnow(ground.Amount), GroundCoverRules.DebugSnowHoldGameHours);
            WeatherManager air = WeatherManager.Instance;
            Show($"Ground snow set to {ground.Amount:0.0} (held {GroundCoverRules.DebugSnowHoldGameHours:0} game hours)" +
                 (air != null ? $", air {air.TemperatureF:0} F" : ""), time);
            return;
        }

        if (keyboard.homeKey.wasPressedThisFrame && TapManager.Instance != null)
        {
            if (keyboard.shiftKey.isPressed)
                Show($"Filled {TapManager.Instance.DebugFillBuckets()} sap buckets", time);
            else
            {
                TapManager.DebugForceFlow = !TapManager.DebugForceFlow;
                Show(TapManager.DebugForceFlow ? "Sap always runs: ON" : "Sap always runs: OFF", time);
            }
        }

        // Hand Cart (Vehicles_and_Hauling.md, Phase 1). [ gives the cart's materials; ] stands a finished cart with a load about 3 m ahead.
        if (keyboard.leftBracketKey.wasPressedThisFrame && InventoryManager.Instance != null)
        {
            InventoryManager inventory = InventoryManager.Instance;
            (string id, int count)[] kit =
            {
                (CartRules.WheelId, CartRules.CartWheels), (WoodManager.LogsId, CartRules.CartLogs),
                (WoodManager.BranchesId, CartRules.CartBranches), (CartRules.CordageId, CartRules.CartCordage), ("hammer", 1),
            };
            int missed = 0;
            foreach ((string id, int count) in kit)
                missed += count - inventory.AddToPlayer(id, count);
            Show(missed == 0 ? "Hand Cart kit given: 2 Wooden Wheels, 3 Logs, 6 Branches, 3 Cordage and a Hammer" : $"Hand Cart kit given ({missed} items didn't fit)", time);
            return;
        }

        if (keyboard.rightBracketKey.wasPressedThisFrame && WoodManager.Instance != null)
        {
            Transform body = Camera.main != null ? Camera.main.transform : transform;
            Vector3 flat = Vector3.ProjectOnPlane(body.forward, Vector3.up).normalized;
            Vector3 at = body.position + flat * 3f;
            Terrain terrain = Terrain.activeTerrain;
            if (terrain != null)
                at.y = terrain.SampleHeight(at) + terrain.transform.position.y;

            // Shift+]: the logs at "the stand" for the cart's before-and-after timing: a Wood Pile with 12 Logs (96 kg), taken from with E like any pile.
            if (keyboard.shiftKey.isPressed)
            {
                WoodPileState logs = WoodManager.Instance.DebugPlace(PileKind.WoodStorage, at, body.eulerAngles.y);
                logs.Add(WoodManager.LogsId, 12);
                WoodManager.Instance.NotifyChanged(logs);
                Show("Wood Pile with 12 Logs (96 kg) placed ahead", time);
                return;
            }

            WoodPileState cart = WoodManager.Instance.DebugPlace(PileKind.HandCart, at, body.eulerAngles.y);
            cart.Add(WoodManager.LogsId, 4);
            cart.Add(WoodManager.StoneId, 6);
            cart.Add(FireManager.FirewoodId, 10);
            WoodManager.Instance.NotifyChanged(cart);
            Show($"Hand Cart placed ahead with 4 Logs, 6 Stone and 10 Firewood ({WoodPile.CartLoadKg(cart):0.#} kg)", time);
            return;
        }

        // Gardening GB4b: a garden raider on demand.
        if (keyboard.slashKey.wasPressedThisFrame)
        {
            PlayerController player = FindAnyObjectByType<PlayerController>();
            if (player != null)
                Show(GardenBeds.DebugSendRaider(keyboard.shiftKey.isPressed ? "deer" : "rabbit", player.transform.position), time);
        }

        if (keyboard.pageDownKey.wasPressedThisFrame)
        {
            Show(TeleportToMaple(keyboard.shiftKey.isPressed ? -1 : 1), time);
            return;
        }

        bool ctrl = keyboard.leftCtrlKey.isPressed || keyboard.rightCtrlKey.isPressed;
        if (ctrl && keyboard.deleteKey.wasPressedThisFrame && WellsAndOuthouses.Instance != null)
        {
            int done = WellsAndOuthouses.Instance.DebugFinishLeaches();
            Show(done > 0 ? $"Leach finished in {done} hopper(s): the batch's Ash is Lye" : "No Leach Hopper is leaching", time);
            return;
        }

        if (ctrl && keyboard.insertKey.wasPressedThisFrame && WoodManager.Instance != null && InventoryManager.Instance != null)
        {
            Transform body = Camera.main != null ? Camera.main.transform : transform;
            Vector3 flat = Vector3.ProjectOnPlane(body.forward, Vector3.up).normalized;
            Vector3 at = body.position + flat * 3f;
            Terrain terrain = Terrain.activeTerrain;
            if (terrain != null)
                at.y = terrain.SampleHeight(at) + terrain.transform.position.y;
            WoodManager.Instance.DebugPlace(PileKind.LeachHopper, at, body.eulerAngles.y);
            int ash = InventoryManager.Instance.AddToPlayer(AshRules.ItemId, 12);
            int bad = InventoryManager.Instance.AddToPlayer("water_unsafe", 6), good = InventoryManager.Instance.AddToPlayer("water_good", 6);
            Show($"Leach Hopper placed ahead, empty. Your pack has {ash} Ash and {bad + good} L of water: R stocks them, E starts the batch", time);
            return;
        }

        // Workshop W1(a1). \ gives what the Workshop site needs apart from its Logs (a Hammer, an Axe, 10 Branches, 10 Tall Grass, 3 Cordage) and stands a Wood Pile with its 5 Logs 3 m
        // ahead (52 kg would not fit the pack); Shift+\ stands a finished Workshop 4 m ahead with the bench stocked for a Table and a Chair; Ctrl+\ finishes every running job now.
        if (keyboard.backslashKey.wasPressedThisFrame && WoodManager.Instance != null && InventoryManager.Instance != null)
        {
            if (ctrl)
            {
                int done = WellsAndOuthouses.Instance != null ? WellsAndOuthouses.Instance.DebugFinishJobs() : 0;
                Show(done > 0 ? $"Workshop job finished in {done} bench(es): the piece is ready" : "No Workshop job is running", time);
                return;
            }

            Transform body = Camera.main != null ? Camera.main.transform : transform;
            Vector3 flat = Vector3.ProjectOnPlane(body.forward, Vector3.up).normalized;
            Terrain terrain = Terrain.activeTerrain;
            Vector3 Ahead(float metres)
            {
                Vector3 at = body.position + flat * metres;
                if (terrain != null)
                    at.y = terrain.SampleHeight(at) + terrain.transform.position.y;
                return at;
            }

            if (keyboard.shiftKey.isPressed)
            {
                WoodPileState bench = WoodManager.Instance.DebugPlace(PileKind.Workshop, Ahead(4f), body.eulerAngles.y + 180f);
                bench.Add(WorkshopRules.LogsId, 5);
                bench.Add(WorkshopRules.BranchesId, 8);
                bench.Add(WorkshopRules.CordageId, 3);
                WoodManager.Instance.NotifyChanged(bench);
                Show("Workshop placed ahead, its bench stocked for a Table and a Chair (5 Logs, 8 Branches, 3 Cordage)", time);
                return;
            }

            InventoryManager inventory = InventoryManager.Instance;
            int missed = 0;
            foreach ((string id, int count) in new (string, int)[] { ("hammer", 1), (AxeRules.AxeId, 1), (WoodManager.BranchesId, WorkshopRules.SiteBranches),
                                                                      (WoodManager.TallGrassId, WorkshopRules.SiteTallGrass), (WorkshopRules.CordageId, WorkshopRules.SiteCordage) })
                missed += count - inventory.AddToPlayer(id, count);
            WoodPileState logs = WoodManager.Instance.DebugPlace(PileKind.WoodStorage, Ahead(3f), body.eulerAngles.y);
            logs.Add(WoodManager.LogsId, WorkshopRules.SiteLogs);
            WoodManager.Instance.NotifyChanged(logs);
            Show(missed == 0 ? $"Workshop kit given: a Hammer, an Axe, {WorkshopRules.SiteBranches} Branches, {WorkshopRules.SiteTallGrass} Tall Grass, {WorkshopRules.SiteCordage} Cordage; a Wood Pile with {WorkshopRules.SiteLogs} Logs is ahead"
                                : $"Workshop kit given ({missed} items didn't fit); a Wood Pile with {WorkshopRules.SiteLogs} Logs is ahead", time);
            return;
        }

        // Pottery P1. ; gives what the Potter's Shed site needs apart from its Logs (a Hammer, a Shovel, 8 Branches, 8 Tall Grass, 2 Cordage) and 12 Clay and 6 Sand, and stands a Wood Pile
        // with its 3 Logs 3 m ahead (35 kg would not fit the pack); Shift+; stands a finished Potter's Shed 4 m ahead, stocked, with 2 wet Bowls and 3 dry Cups on the shelf; Ctrl+;
        // finishes every shaping job and dries every piece now.
        if (keyboard.semicolonKey.wasPressedThisFrame && WoodManager.Instance != null && InventoryManager.Instance != null)
        {
            if (ctrl)
            {
                int sheds = WellsAndOuthouses.Instance != null ? WellsAndOuthouses.Instance.DebugFinishPottery() : 0;
                int kilns = WellsAndOuthouses.Instance != null ? WellsAndOuthouses.Instance.DebugFinishKilns() : 0;
                Show(sheds + kilns > 0 ? $"Pottery finished: {sheds} shed(s) done shaping with every piece dry, {kilns} kiln(s) done firing" : "No Potter's Shed or Kiln has anything running or drying", time);
                return;
            }

            Transform potBody = Camera.main != null ? Camera.main.transform : transform;
            Vector3 potFlat = Vector3.ProjectOnPlane(potBody.forward, Vector3.up).normalized;
            Terrain potTerrain = Terrain.activeTerrain;
            Vector3 PotAhead(float metres)
            {
                Vector3 at = potBody.position + potFlat * metres;
                if (potTerrain != null)
                    at.y = potTerrain.SampleHeight(at) + potTerrain.transform.position.y;
                return at;
            }

            if (keyboard.shiftKey.isPressed)
            {
                WoodPileState shed = WoodManager.Instance.DebugPlace(PileKind.PotterShed, PotAhead(4f), potBody.eulerAngles.y + 180f);
                int now = WellsAndOuthouses.PotteryNow();
                shed.Add(PotteryRules.ClayId, PotteryRules.ClayCap - 4);
                shed.Add(PotteryRules.SandId, PotteryRules.SandCap - 2);
                shed.Add(PotteryRules.DryBowlId, 2, PotteryRules.ReadyStamp(now, 2));   // wet: two days to go
                shed.Add(PotteryRules.DryCupId, 3, now);                                // dry now
                WoodManager.Instance.NotifyChanged(shed);
                Show("Potter's Shed placed ahead: 12 Clay and 6 Sand in it, 2 wet Bowls and 3 dry Cups on the shelf", time);
                return;
            }

            InventoryManager potInventory = InventoryManager.Instance;
            int potMissed = 0;
            foreach ((string id, int count) in new (string, int)[] { ("hammer", 1), (AxeTool.ShovelId, 1), (WoodManager.BranchesId, PotteryRules.SiteBranches),
                                                                      (WoodManager.TallGrassId, PotteryRules.SiteTallGrass), (PotteryRules.CordageId, PotteryRules.SiteCordage),
                                                                      (PotteryRules.ClayId, 12), (PotteryRules.SandId, 6) })
                potMissed += count - potInventory.AddToPlayer(id, count);
            WoodPileState potLogs = WoodManager.Instance.DebugPlace(PileKind.WoodStorage, PotAhead(3f), potBody.eulerAngles.y);
            potLogs.Add(WoodManager.LogsId, PotteryRules.SiteLogs);
            WoodManager.Instance.NotifyChanged(potLogs);
            Show(potMissed == 0 ? $"Pottery kit given: a Hammer, a Shovel, {PotteryRules.SiteBranches} Branches, {PotteryRules.SiteTallGrass} Tall Grass, {PotteryRules.SiteCordage} Cordage, 12 Clay, 6 Sand; a Wood Pile with {PotteryRules.SiteLogs} Logs is ahead"
                                  : $"Pottery kit given ({potMissed} items didn't fit); a Wood Pile with {PotteryRules.SiteLogs} Logs is ahead", time);
            return;
        }

        // Metalworking M1. , gives the Charcoal Pit site's small materials and stands a Wood Pile with its 6 Logs 3 m ahead (6 Logs are 48 kg; the pack holds 45); Shift+, stands a
        // finished Pit 4 m ahead loaded with 6 Logs; Ctrl+, finishes every running burn now. = gives 10 Iron Ore and 10 Charcoal.
        if (keyboard.commaKey.wasPressedThisFrame && WoodManager.Instance != null && InventoryManager.Instance != null)
        {
            if (ctrl)
            {
                int pitsDone = WellsAndOuthouses.Instance != null ? WellsAndOuthouses.Instance.DebugFinishBurns() : 0;
                Show(pitsDone > 0 ? $"Charcoal burn finished in {pitsDone} pit(s): the Charcoal is ready" : "No Charcoal Pit is burning", time);
                return;
            }

            Transform pitBody = Camera.main != null ? Camera.main.transform : transform;
            Vector3 pitFlat = Vector3.ProjectOnPlane(pitBody.forward, Vector3.up).normalized;
            Terrain pitTerrain = Terrain.activeTerrain;
            Vector3 PitAhead(float metres)
            {
                Vector3 at = pitBody.position + pitFlat * metres;
                if (pitTerrain != null)
                    at.y = pitTerrain.SampleHeight(at) + pitTerrain.transform.position.y;
                return at;
            }

            if (keyboard.shiftKey.isPressed)
            {
                WoodPileState pit = WoodManager.Instance.DebugPlace(PileKind.CharcoalPit, PitAhead(4f), pitBody.eulerAngles.y + 180f);
                pit.Add(CharcoalRules.LogsId, CharcoalRules.LogsCap);
                WoodManager.Instance.NotifyChanged(pit);
                Show($"Charcoal Pit placed ahead with {CharcoalRules.LogsCap} Logs in it, ready to light (E)", time);
                return;
            }

            InventoryManager pitInventory = InventoryManager.Instance;
            int pitMissed = 0;
            foreach ((string id, int count) in new (string, int)[] { ("hammer", 1), (CharcoalRules.ClayId, CharcoalRules.SiteClay), (CharcoalRules.TallGrassId, CharcoalRules.SiteTallGrass) })
                pitMissed += count - pitInventory.AddToPlayer(id, count);
            WoodPileState logsPile = WoodManager.Instance.DebugPlace(PileKind.WoodStorage, PitAhead(3f), pitBody.eulerAngles.y);
            logsPile.Add(CharcoalRules.LogsId, CharcoalRules.LogsCap);
            WoodManager.Instance.NotifyChanged(logsPile);
            Show(pitMissed == 0 ? $"Charcoal Pit kit given: a Hammer, {CharcoalRules.SiteClay} Clay and {CharcoalRules.SiteTallGrass} Tall Grass, and a Wood Pile with {CharcoalRules.LogsCap} Logs 3 m ahead"
                                : $"Charcoal Pit kit given ({pitMissed} items didn't fit), and a Wood Pile with {CharcoalRules.LogsCap} Logs 3 m ahead", time);
            return;
        }

        // Metalworking M3. - gives the Smithy site's small materials (a Hammer, 3 Clay, 4 Branches, 6 Tall Grass) and stands a Rock Pile with its 6 Stone and a Wood Pile with its 2 Logs 3 m ahead
        // (61 kg would not fit the 45 kg pack); Shift+- stands a finished Smithy 4 m ahead stocked with 4 Iron Bars, 6 Charcoal, 6 Sticks and 2 Cordage; Ctrl+- finishes every running job now.
        if (keyboard.minusKey.wasPressedThisFrame && WoodManager.Instance != null && InventoryManager.Instance != null)
        {
            if (ctrl)
            {
                int forgesDone = WellsAndOuthouses.Instance != null ? WellsAndOuthouses.Instance.DebugFinishForges() : 0;
                Show(forgesDone > 0 ? $"Smithy job finished in {forgesDone} smithy(ies): the good is ready" : "No Smithy job is running", time);
                return;
            }

            Transform forgeBody = Camera.main != null ? Camera.main.transform : transform;
            Vector3 forgeFlat = Vector3.ProjectOnPlane(forgeBody.forward, Vector3.up).normalized;
            Vector3 forgeRight = Vector3.Cross(Vector3.up, forgeFlat).normalized;
            Terrain forgeTerrain = Terrain.activeTerrain;
            Vector3 ForgeAhead(float metres, float sideways = 0f)
            {
                Vector3 at = forgeBody.position + forgeFlat * metres + forgeRight * sideways;
                if (forgeTerrain != null)
                    at.y = forgeTerrain.SampleHeight(at) + forgeTerrain.transform.position.y;
                return at;
            }

            if (keyboard.shiftKey.isPressed)
            {
                WoodPileState smithy = WoodManager.Instance.DebugPlace(PileKind.Smithy, ForgeAhead(4f), forgeBody.eulerAngles.y + 180f);
                smithy.Add(SmithyRules.BarId, 4);
                smithy.Add(SmithyRules.CharcoalId, 6);
                smithy.Add(SmithyRules.SticksId, 6);
                smithy.Add(SmithyRules.CordageId, 2);
                WoodManager.Instance.NotifyChanged(smithy);
                Show("Smithy placed ahead, its forge stocked with 4 Iron Bars, 6 Charcoal, 6 Sticks and 2 Cordage (E opens the screen)", time);
                return;
            }

            InventoryManager forgeInventory = InventoryManager.Instance;
            int forgeMissed = 0;
            foreach ((string id, int count) in new (string, int)[] { ("hammer", 1), (SmithyRules.ClayId, SmithyRules.SiteClay), (SmithyRules.BranchesId, SmithyRules.SiteBranches),
                                                                      (SmithyRules.TallGrassId, SmithyRules.SiteTallGrass) })
                forgeMissed += count - forgeInventory.AddToPlayer(id, count);
            WoodPileState forgeRocks = WoodManager.Instance.DebugPlace(PileKind.RockStorage, ForgeAhead(3f, -1.2f), forgeBody.eulerAngles.y);
            forgeRocks.Add(SmithyRules.StoneId, SmithyRules.SiteStone);
            WoodManager.Instance.NotifyChanged(forgeRocks);
            WoodPileState forgeLogs = WoodManager.Instance.DebugPlace(PileKind.WoodStorage, ForgeAhead(3f, 1.2f), forgeBody.eulerAngles.y);
            forgeLogs.Add(SmithyRules.LogsId, SmithyRules.SiteLogs);
            WoodManager.Instance.NotifyChanged(forgeLogs);
            Show(forgeMissed == 0 ? $"Smithy kit given: a Hammer, {SmithyRules.SiteClay} Clay, {SmithyRules.SiteBranches} Branches and {SmithyRules.SiteTallGrass} Tall Grass, and piles of {SmithyRules.SiteStone} Stone and {SmithyRules.SiteLogs} Logs 3 m ahead"
                                  : $"Smithy kit given ({forgeMissed} items didn't fit), and piles of {SmithyRules.SiteStone} Stone and {SmithyRules.SiteLogs} Logs 3 m ahead", time);
            return;
        }

        // Metalworking M2. . gives the Bloomery site's Clay and a Hammer and stands a Rock Pile with its 8 Stone 3 m ahead (61 kg would not fit the 45 kg pack); Shift+. stands a finished
        // Bloomery 4 m ahead with 4 Ore and 4 Charcoal in it; Ctrl+. finishes every running smelt now.
        if (keyboard.periodKey.wasPressedThisFrame && WoodManager.Instance != null && InventoryManager.Instance != null)
        {
            if (ctrl)
            {
                int smeltsDone = WellsAndOuthouses.Instance != null ? WellsAndOuthouses.Instance.DebugFinishSmelts() : 0;
                Show(smeltsDone > 0 ? $"Smelt finished in {smeltsDone} bloomery(ies): the Iron Bars are ready" : "No Bloomery is smelting", time);
                return;
            }

            Transform smeltBody = Camera.main != null ? Camera.main.transform : transform;
            Vector3 smeltFlat = Vector3.ProjectOnPlane(smeltBody.forward, Vector3.up).normalized;
            Terrain smeltTerrain = Terrain.activeTerrain;
            Vector3 SmeltAhead(float metres)
            {
                Vector3 at = smeltBody.position + smeltFlat * metres;
                if (smeltTerrain != null)
                    at.y = smeltTerrain.SampleHeight(at) + smeltTerrain.transform.position.y;
                return at;
            }

            if (keyboard.shiftKey.isPressed)
            {
                WoodPileState furnace = WoodManager.Instance.DebugPlace(PileKind.Bloomery, SmeltAhead(4f), smeltBody.eulerAngles.y + 180f);
                furnace.Add(BloomeryRules.OreId, BloomeryRules.OreCap);
                furnace.Add(BloomeryRules.CharcoalId, BloomeryRules.CharcoalCap);
                WoodManager.Instance.NotifyChanged(furnace);
                Show($"Bloomery placed ahead with {BloomeryRules.OreCap} Ore and {BloomeryRules.CharcoalCap} Charcoal in it, ready to start (E)", time);
                return;
            }

            InventoryManager smeltInventory = InventoryManager.Instance;
            int smeltMissed = 0;
            foreach ((string id, int count) in new (string, int)[] { ("hammer", 1), (BloomeryRules.ClayId, BloomeryRules.SiteClay) })
                smeltMissed += count - smeltInventory.AddToPlayer(id, count);
            WoodPileState rocks = WoodManager.Instance.DebugPlace(PileKind.RockStorage, SmeltAhead(3f), smeltBody.eulerAngles.y);
            rocks.Add(BloomeryRules.StoneId, BloomeryRules.SiteStone);
            WoodManager.Instance.NotifyChanged(rocks);
            Show(smeltMissed == 0 ? $"Bloomery kit given: a Hammer and {BloomeryRules.SiteClay} Clay, and a Rock Pile with {BloomeryRules.SiteStone} Stone 3 m ahead"
                                  : $"Bloomery kit given ({smeltMissed} items didn't fit), and a Rock Pile with {BloomeryRules.SiteStone} Stone 3 m ahead", time);
            return;
        }

        if (keyboard.equalsKey.wasPressedThisFrame && keyboard.shiftKey.isPressed && InventoryManager.Instance != null)
        {
            int barsMissed = 4 - InventoryManager.Instance.AddToPlayer(MetalRules.IronBarId, 4);
            Show(barsMissed == 0 ? "Given 4 Iron Bars" : $"Given what fits of 4 Iron Bars ({barsMissed} didn't fit)", time);
            return;
        }

        if (keyboard.equalsKey.wasPressedThisFrame && InventoryManager.Instance != null)
        {
            InventoryManager oreInventory = InventoryManager.Instance;
            int oreMissed = 10 - oreInventory.AddToPlayer(MetalRules.IronOreId, 10);
            int charcoalMissed = 10 - oreInventory.AddToPlayer(MetalRules.CharcoalId, 10);
            Show(oreMissed + charcoalMissed == 0 ? "Given 10 Iron Ore and 10 Charcoal"
                                                 : $"Given what fits of 10 Iron Ore and 10 Charcoal ({oreMissed} Ore and {charcoalMissed} Charcoal didn't fit)", time);
            return;
        }

        // Pottery P2. ' stands a finished Kiln 4 m ahead, loaded (4 dry Cups, 2 Bowls, a Cooking Pot, a Crock) with 10 Firewood and ready to light; Shift+' gives a Kiln site kit
        // (a Hammer, 6 Stone, 6 Clay, 10 Firewood, 3 dry Cups and 2 dry Bowls; no cart needed to test it). Ctrl+; (above) also finishes every firing.
        if (keyboard.quoteKey.wasPressedThisFrame && WoodManager.Instance != null && InventoryManager.Instance != null)
        {
            Transform kilnBody = Camera.main != null ? Camera.main.transform : transform;
            Vector3 kilnFlat = Vector3.ProjectOnPlane(kilnBody.forward, Vector3.up).normalized;
            if (keyboard.shiftKey.isPressed)
            {
                InventoryManager kilnInventory = InventoryManager.Instance;
                int kilnMissed = 0;
                foreach ((string id, int count) in new (string, int)[] { ("hammer", 1), (WoodManager.StoneId, PotteryRules.KilnStone), (WoodManager.ClayId, PotteryRules.KilnClay),
                                                                          (PotteryRules.FirewoodId, PotteryRules.KilnFirewood), (PotteryRules.DryCupId, 3), (PotteryRules.DryBowlId, 2) })
                    kilnMissed += count - kilnInventory.AddToPlayer(id, count);
                Show(kilnMissed == 0 ? "Kiln kit given: a Hammer, 6 Stone, 6 Clay, 10 Firewood, 3 dry Cups and 2 dry Bowls"
                                     : $"Kiln kit given ({kilnMissed} items didn't fit): a Hammer, 6 Stone, 6 Clay, 10 Firewood, 3 dry Cups and 2 dry Bowls", time);
                return;
            }

            Vector3 kilnAt = kilnBody.position + kilnFlat * 4f;
            Terrain kilnTerrain = Terrain.activeTerrain;
            if (kilnTerrain != null)
                kilnAt.y = kilnTerrain.SampleHeight(kilnAt) + kilnTerrain.transform.position.y;
            WoodPileState kiln = WoodManager.Instance.DebugPlace(PileKind.Kiln, kilnAt, kilnBody.eulerAngles.y + 180f);
            kiln.Add(PotteryRules.DryCupId, 4);
            kiln.Add(PotteryRules.DryBowlId, 2);
            kiln.Add(PotteryRules.DryPotId, 1);
            kiln.Add(PotteryRules.DryCrockId, 1);
            kiln.Add(PotteryRules.FirewoodId, PotteryRules.KilnFirewood);
            WoodManager.Instance.NotifyChanged(kiln);
            Show("Kiln placed ahead: 8 dry pieces and 10 Firewood in it, ready to light (E)", time);
            return;
        }

        if (keyboard.deleteKey.wasPressedThisFrame && InventoryManager.Instance != null &&
            (keyboard.leftShiftKey.isPressed || keyboard.rightShiftKey.isPressed))
        {
            int lye = InventoryManager.Instance.AddToPlayer(PotashRules.LyeId, 12);
            int potash = InventoryManager.Instance.AddToPlayer(PotashRules.PotashId, 4);
            Show($"Lye given: {lye} of 12, Potash: {potash} of 4", time);
            return;
        }

        if (keyboard.deleteKey.wasPressedThisFrame && InventoryManager.Instance != null)
        {
            int litres = InventoryManager.Instance.AddToPlayer(MapleRules.SapId, 20);
            Show($"Maple Sap given: {litres} of 20 L fit", time);
            return;
        }

        if (keyboard.insertKey.wasPressedThisFrame && MoneyManager.Instance != null)
        {
            MoneyManager.Instance.DebugForceLoss();
            Show("Loss forced", time);
            return;
        }

        if (keyboard.pageUpKey.wasPressedThisFrame && TradingPost.Instance != null)
        {
            TradingPost post = TradingPost.Instance;
            if (keyboard.shiftKey.isPressed)
            {
                post.ResetMoney(DebugCash.ZeroCents);
                Show(DebugCash.ZeroedMessage, time);
            }
            else
            {
                post.ResetMoney(DebugCash.After(post.Cents));
                Show(DebugCash.AddedMessage(post.Cents), time);
            }
            return;
        }

        if (keyboard.endKey.wasPressedThisFrame && LedgerManager.Instance != null)
        {
            string path = LedgerManager.Instance.DebugExportCsv();
            Show(path != null ? "Ledger exported: " + System.IO.Path.GetFileName(path) : "No ledger to export yet", time);
            return;
        }

        if (keyboard.f4Key.wasPressedThisFrame && WeatherManager.Instance != null)
        {
            WeatherManager weather = WeatherManager.Instance;
            if (weather.IsHeatWave)
            {
                weather.DebugEndHeatWave();
                Show("Heat Wave ended", time);
            }
            else
            {
                bool strong = keyboard.shiftKey.isPressed;
                weather.DebugStartHeatWave(strong ? 12f : 6f, 96);
                Show(strong ? "Strong Heat Wave started (+12 C peak, 96 h)" : "Heat Wave started (+6 C peak, 96 h)", time);
            }
        }
        else if (keyboard.f2Key.wasPressedThisFrame && WeatherManager.Instance != null)
        {
            bool ended = WeatherManager.Instance.DebugExpireHeatWave();
            Show(ended ? $"Heat Wave ran its course: {WeatherManager.Instance.Current}" : "No Heat Wave to end", time);
        }
        else if (keyboard.f5Key.wasPressedThisFrame && ctrl)
        {
            // Ctrl+F5: every felled tree that can grow back is a full year old now (dug-out stumps stay cleared); no days pass
            WoodManager wood = WoodManager.Instance;
            int spots = wood != null ? wood.DebugRegrowAll() : 0;
            Show(spots > 0 ? $"Regrew {spots} felled spot(s) to full size" : "No felled tree to regrow", time);
        }
        else if (keyboard.f5Key.wasPressedThisFrame)
        {
            int days = keyboard.shiftKey.isPressed ? 10 : 1; // Shift+F5: 10 days at once, to reach a loan due date or late date
            time.DebugSkipDays(days);
            if (LivestockManager.Instance != null)
                LivestockManager.Instance.KeepFedThrough(time.TotalHours); // the animals are fed through the skipped days (Mike, 2026-12-07)
            Show(days == 1 ? "Skipped 1 day" : $"Skipped {days} days", time);
        }
        else if (keyboard.f6Key.wasPressedThisFrame)
        {
            time.DebugSkipToSeason((Season)(((int)time.CurrentSeason + 1) % 4));
            if (LivestockManager.Instance != null)
                LivestockManager.Instance.KeepFedThrough(time.TotalHours);
            Show("Skipped to next season", time);
        }
        else if (keyboard.f7Key.wasPressedThisFrame)
        {
            SetSpeed(time, (speedIndex + 1) % Speeds.Length);
            Show($"Time speed x{Speeds[speedIndex]:0}", time);
        }
        else if (keyboard.f8Key.wasPressedThisFrame)
        {
            time.DebugSkipToSeason(Season.Winter);
            if (LivestockManager.Instance != null)
                LivestockManager.Instance.KeepFedThrough(time.TotalHours);
            Show("Skipped to Winter", time);
        }
        else if (keyboard.f9Key.wasPressedThisFrame && SurvivalManager.Instance != null)
        {
            SurvivalManager.Instance.DebugSet(100f, 100f, 100f);
            SurvivalManager.Instance.Cure();
            SurvivalManager.Instance.DebugSetWarmth(100f, 0f);
            Show("Survival stats refilled, warmed and dried, sickness cured", time);
        }
        else if (keyboard.f10Key.wasPressedThisFrame && keyboard.shiftKey.isPressed && SurvivalManager.Instance != null)
        {
            SurvivalManager.Instance.DebugSet(SurvivalManager.Instance.Hydration, SurvivalManager.Instance.Hunger, 0f);
            Show("Health set to 0 — collapse", time);
        }
        else if (keyboard.f10Key.wasPressedThisFrame && SurvivalManager.Instance != null)
        {
            SurvivalManager.Instance.DebugSet(20f, 20f, SurvivalManager.Instance.Health);
            SurvivalManager.Instance.DebugSetWarmth(20f, SurvivalManager.Instance.Wetness);
            Show("Hydration, Hunger and Warmth set to 20", time);
        }
        else if (keyboard.f11Key.wasPressedThisFrame && InventoryManager.Instance != null)
        {
            InventoryManager inventory = InventoryManager.Instance;
            if (!inventory.Player.Has(FireManager.IgnitionId))
                inventory.AddToPlayer(FireManager.IgnitionId, 1);
            if (!inventory.Player.Has(WaterSource.BucketItemId))
                inventory.AddToPlayer(WaterSource.BucketItemId, 1);
            if (!inventory.Player.Has(AxeTool.AxeId))
                inventory.AddToPlayer(AxeTool.AxeId, 1);
            if (!inventory.Player.Has(Cooking.PotId))
                inventory.AddToPlayer(Cooking.PotId, 1);
            if (!inventory.Player.Has(TripodRules.TripodId))
                inventory.AddToPlayer(TripodRules.TripodId, 1);
            if (!inventory.Player.Has(SleepManager.SleepingBagId))
                inventory.AddToPlayer(SleepManager.SleepingBagId, 1);
            if (!inventory.Player.Has(WoodManager.TentId))
                inventory.AddToPlayer(WoodManager.TentId, 1);
            if (!inventory.Player.Has(Knife.Id))
                inventory.AddToPlayer(Knife.Id, 1);
            if (!inventory.Player.Has(WaterQualities.CanteenId))
                inventory.AddToPlayer(WaterQualities.CanteenId, 1);
            if (!inventory.Player.Has(WeatherScreen.WeatherStationId))
                inventory.AddToPlayer(WeatherScreen.WeatherStationId, 1);
            int firewood = inventory.AddToPlayer(FireManager.FirewoodId, 6);
            Show($"Fire, water, wood and weather kit given ({firewood} Firewood fit)", time);
        }
        else if (keyboard.f12Key.wasPressedThisFrame && InventoryManager.Instance != null)
        {
            InventoryManager inventory = InventoryManager.Instance;
            (string id, int count)[] kit =
            {
                ("fishing_rod", 1), ("cane_pole", 1), ("recurve_bow", 1), ("arrows", 20), ("bolt_action_rifle", 1),
                ("rifle_rounds", 10), ("rabbit_snare", 2), ("box_trap", 1), ("fish_trap", 1), ("cordage", 3), ("wild_apples", 3),
            };
            int missed = 0;
            foreach ((string id, int count) in kit)
                missed += count - inventory.AddToPlayer(id, count);
            if (TradingPost.Instance != null)
                TradingPost.Instance.DebugAddMoney(50);
            Show(missed == 0 ? "Food-gathering kit and $50 given" : $"Food-gathering kit and $50 given ({missed} items didn't fit)", time);
        }
    }

    // Core temperature's change per game hour, smoothed, so the rate of heat gain can be read off while testing.
    void UpdateBodyReadout(TimeManager time, Keyboard keyboard)
    {
        if (keyboard.f3Key.wasPressedThisFrame)
            showBody = !showBody;

        SurvivalManager survival = SurvivalManager.Instance;
        if (survival == null)
            return;

        double hours = time.TotalHours;
        float core = survival.CoreTemperatureC;
        if (lastHours < 0.0 || hours < lastHours)
        {
            lastHours = hours;
            lastCore = core;
            coreRate = 0f;
        }
        else if (hours - lastHours > 0.02)
        {
            coreRate = Mathf.Lerp(coreRate, (core - lastCore) / (float)(hours - lastHours), 0.3f);
            lastHours = hours;
            lastCore = core;
        }
    }

    string BodyText()
    {
        SurvivalManager survival = SurvivalManager.Instance;
        WeatherManager weather = WeatherManager.Instance;
        if (survival == null)
            return "";
        string text = $"Core {survival.CoreTemperatureC:0.00} C ({coreRate:+0.00;-0.00;0.00} C/h)  {survival.HeatLevel}  Warmth {survival.Warmth:0}";
        if (weather != null)
            text += $"\nAir {weather.TemperatureC:0.0} C ({weather.TemperatureF:0} F)  RH {weather.RelativeHumidity:0}%  dew {weather.DewPointC:0.0} C  wind {weather.WindStrength:0.00}  difficulty shift {weather.DifficultyShiftC:+0.0;-0.0;0.0} C ({DifficultyManager.Tier})";
        text += $"\nSun {survival.SolarWatts:0} W  sweat {survival.SweatWatts:0} W (evap {survival.SweatEvaporation:0.00})  wet {survival.Wetness:0.00}";
        if (survival.WadeShare > 0f || survival.WaterCoolingWatts > 0f)
            text += $"\nWading {survival.WadeShare:0.00}  water {survival.WaterTakenWatts:0} W taken = {survival.WaterCoolingWatts:0} W raw x taper {survival.WaterTaper:0.00}";
        return text;
    }

    void SetSpeed(TimeManager time, int index)
    {
        speedIndex = index;
        time.DebugSpeed = Speeds[index];
    }

    // PageDown: stands the player about 2 m from the trunk of the next Maple (step 1) or the one before (step -1), on the side they came from,
    // looking at it. Teleport lifts nothing and keeps no fall speed, so the player is set just above the terrain and settles under gravity.
    string TeleportToMaple(int step)
    {
        const float StandOffMetres = 2f;
        const float LookDownDegrees = 10f;

        WoodManager wood = WoodManager.Instance;
        PlayerController player = FindAnyObjectByType<PlayerController>();
        Terrain terrain = Terrain.activeTerrain;
        if (wood == null || player == null || terrain == null || !wood.TreesReady)
            return "No trees to go to yet";

        Vector3 from = player.transform.position;
        if (mapleOrder == null)
        {
            mapleOrder = new System.Collections.Generic.List<int>();
            for (int i = 0; i < wood.TreeCount; i++)
                if (wood.IsStanding(i) && MapleRules.IsMaple(i, wood.Prototype(i), wood.HeightScale(i)))
                    mapleOrder.Add(i);
            mapleOrder.Sort((a, b) => FlatDistance(wood.WorldPosition(a), from).CompareTo(FlatDistance(wood.WorldPosition(b), from)));
            mapleAt = step > 0 ? -1 : 1; // the first press always goes to the nearest
        }
        if (mapleOrder.Count == 0)
            return "No Maples on this map";

        int count = mapleOrder.Count;
        int tree = -1;
        for (int tries = 0; tries < count && tree < 0; tries++)
        {
            mapleAt = ((mapleAt + step) % count + count) % count;
            if (wood.IsStanding(mapleOrder[mapleAt]))
                tree = mapleOrder[mapleAt]; // one felled since the list was made is skipped
        }
        if (tree < 0)
            return "No standing Maples left";

        Vector3 trunk = wood.WorldPosition(tree);
        Vector3 away = new Vector3(from.x - trunk.x, 0f, from.z - trunk.z);
        away = away.sqrMagnitude > 0.01f ? away.normalized : Vector3.back;
        float reach = wood.TrunkRadius(tree) + StandOffMetres;

        // The side the player came from first; if something solid is there, the next side round.
        Vector3 stand = trunk;
        for (int k = 0; k < 8; k++)
        {
            Vector3 dir = Quaternion.Euler(0f, k * 45f, 0f) * away;
            Vector3 spot = trunk + dir * reach;
            spot.y = terrain.SampleHeight(spot) + terrain.transform.position.y + 0.05f;
            if (k == 0)
                stand = spot;
            if (!Physics.CheckSphere(spot + Vector3.up * 1f, 0.4f, ~0, QueryTriggerInteraction.Ignore))
            {
                stand = spot;
                break;
            }
        }

        Vector3 toTrunk = trunk - stand;
        float yaw = Mathf.Atan2(toTrunk.x, toTrunk.z) * Mathf.Rad2Deg;
        player.Teleport(stand, yaw, LookDownDegrees);
        return $"Maple {mapleAt + 1} of {count}: {Vector3.Distance(from, stand):0} m from where you were, now at ({stand.x:0}, {stand.y:0}, {stand.z:0})";
    }

    static float FlatDistance(Vector3 a, Vector3 b) => new Vector2(a.x - b.x, a.z - b.z).magnitude;

    void Show(string text, TimeManager time)
    {
        message = $"{text} — {time.FormatDate(time.TotalDays)} {time.Hour:00}:{time.Minute:00}";
        messageUntil = Time.unscaledTime + MessageSeconds;
        Debug.Log("[TimeDebug] " + message);
    }

    void OnGUI()
    {
        TimeManager time = TimeManager.Instance;
        bool fast = time != null && speedIndex != 0;
        bool recent = Time.unscaledTime < messageUntil;
        style ??= new GUIStyle(GUI.skin.label) { fontSize = 18, normal = { textColor = Color.yellow } };
        if (showBody && GameManager.Instance != null && GameManager.Instance.InGame)
            GUI.Label(new Rect(12f, 84f, 1100f, 100f), BodyText(), style);
        if (!fast && !recent)
            return;

        style ??= new GUIStyle(GUI.skin.label) { fontSize = 18, normal = { textColor = Color.yellow } };
        string text = recent ? message : "";
        if (fast)
            text = $"DEBUG time x{Speeds[speedIndex]:0} — {time.FormatDate(time.TotalDays)} {time.Hour:00}:{time.Minute:00}" +
                   (recent ? "\n" + message : "");
        GUI.Label(new Rect(12f, 12f, 900f, 60f), text, style);
    }
}
#endif
