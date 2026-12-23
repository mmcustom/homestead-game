using System;
using System.Collections.Generic;
using UnityEngine;

// Slice L1a (Mike, 2026-11-28; Farming_and_Livestock.md; ChickenRules has the numbers and the words): the animals' hour. Created at start-up like the Power
// Manager; saved in its own file, "livestock" (Unity_Architecture.md). It keeps every bird (its coop, hen or rooster, look, age and health) and the orders
// on their way. The coop's own numbers (feed, water, eggs, neglect) are saved on the coop's pile (ChickenCoop: soilMoisture feed kg, jobHours water L, jobCount eggs,
// chillDays the part-laid egg, cropDamage the hours without feed or water), so they go with it.
// Every game hour: each coop's birds eat and drink, the hens lay by the season, and a coop gone without feed or water stops laying, then sickens, then loses birds.
// Catching up after sleep or a long absence runs the hours one by one (at most 60 days).
public partial class LivestockManager : MonoBehaviour, ISaveable
{
    public static LivestockManager Instance { get; private set; }

    LivestockState state = new LivestockState();
    long lastHour = -1;
    public LivestockState State => state;
    public event Action Changed;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void CreateIfMissing()
    {
        if (Instance == null)
            new GameObject("Livestock Manager").AddComponent<LivestockManager>();
    }

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(this);
            return;
        }
        Instance = this;
        DontDestroyOnLoad(gameObject);
    }

    void Start()
    {
        if (Instance == this && SaveManager.Instance != null)
            SaveManager.Instance.Register(this);
    }

    void OnDestroy()
    {
        if (Instance != this)
            return;
        if (SaveManager.Instance != null)
            SaveManager.Instance.Unregister(this);
        Instance = null;
    }

    // --- The flock ---

    public List<BirdState> BirdsIn(int coopId)
    {
        var found = new List<BirdState>();
        foreach (BirdState bird in state.birds)
            if (bird.coopId == coopId)
                found.Add(bird);
        return found;
    }

    public int CountIn(int coopId)
    {
        int n = 0;
        foreach (BirdState bird in state.birds)
            if (bird.coopId == coopId)
                n++;
        return n;
    }

    // The chicks the sitting hens will bring (L1b): the coop keeps room for them, so an order can't take it.
    public int Reserved(int coopId)
    {
        int n = 0;
        foreach (BirdState bird in state.birds)
            if (bird.coopId == coopId && bird.clutch > 0)
                n += ChickenRules.Hatched(bird.clutch);
        return n;
    }

    public BirdState SittingHen(int coopId) => state.birds.Find(b => b.coopId == coopId && b.clutch > 0);

    // The coop screen's "Take her eggs" (L1b): the clutch goes back to the nest and she is off it.
    public bool BreakBrood(BirdState hen, out string message)
    {
        if (hen == null || hen.clutch <= 0)
        {
            message = "She isn't sitting.";
            return false;
        }
        int eggs = hen.clutch;
        hen.clutch = 0;
        hen.sitDays = 0f;
        WoodPileState coop = FindCoop(hen.coopId);
        if (coop != null)
            ChickenCoop.AddEggs(coop, eggs);
        message = ChickenRules.BrokeBrood(eggs);
        RedrawCoop(hen.coopId);
        Changed?.Invoke();
        return true;
    }

    public int OnTheWay(int coopId)
    {
        int n = 0;
        foreach (BirdOrder order in state.orders)
            if (order.coopId == coopId)
                n += order.hens + order.roosters;
        return n;
    }

    static int Today => TimeManager.Instance != null ? TimeManager.Instance.TotalDays : 0;

    // Orders birds for a coop: paid now (the Ledger first, as the Trading Post does), delivered next morning.
    public bool Order(WoodPileState coop, int hens, int roosters, long cents, out string message)
    {
        TradingPost post = TradingPost.Instance;
        if (coop == null || coop.kind != PileKind.ChickenCoop)
        {
            message = ChickenRules.NoCoop;
            return false;
        }
        if (!ChickenRules.Fits(CountIn(coop.id), OnTheWay(coop.id) + Reserved(coop.id), hens + roosters))
        {
            message = $"No room - the coop holds {ChickenRules.Capacity} birds.";
            return false;
        }
        if (post == null || cents > post.Cents)
        {
            message = $"Not enough money - that is {Money.Format(cents)}.";
            return false;
        }
        if (LedgerManager.Instance != null)
            LedgerManager.Instance.Record(LedgerCategory.BuyOtherGoods, cents); // before the cash changes
        post.TrySpend(cents);
        state.orders.Add(new BirdOrder { coopId = coop.id, hens = hens, roosters = roosters, arriveDay = Today + 1 });
        message = ChickenRules.Ordered(hens, roosters);
        if (JournalManager.Instance != null)
            JournalManager.Instance.NoteHappening(KnowHowRules.Happening.ChickensKept);
        Changed?.Invoke();
        return true;
    }

    // Sells a bird back to the Trading Post (half what one costs), from the coop screen.
    public bool SellBird(BirdState bird, out string message)
    {
        if (bird == null || !state.birds.Contains(bird))
        {
            message = "That bird is gone.";
            return false;
        }
        long cents = ChickenRules.SellBackCents(bird.rooster);
        if (bird.clutch > 0 && FindCoop(bird.coopId) != null)
            ChickenCoop.AddEggs(FindCoop(bird.coopId), bird.clutch); // her eggs go back to the nest (L1b)
        state.birds.Remove(bird);
        if (TradingPost.Instance != null)
        {
            if (LedgerManager.Instance != null)
                LedgerManager.Instance.Record(LedgerCategory.SalesFarm, cents); // before the cash changes
            TradingPost.Instance.ResetMoney(Money.Add(TradingPost.Instance.Cents, cents));
        }
        message = $"Sold a {ChickenRules.BirdName(bird.rooster, bird.ageDays).ToLowerInvariant()} for {Money.Format(cents)}.";
        RedrawCoop(bird.coopId);
        Changed?.Invoke();
        return true;
    }

    // The coop screen's "Take for processing" (L1d): the bird goes to a free Processing Station's cone. A sitting hen's eggs go back to the nest.
    public bool TakeForProcessing(BirdState bird, out string message)
    {
        if (bird == null || !state.birds.Contains(bird))
        {
            message = "That bird is gone.";
            return false;
        }
        WoodPileState coop = FindCoop(bird.coopId);
        WoodPileState station = ProcessingStation.FreeStation(coop != null ? coop.position : Vector3.zero);
        if (station == null)
        {
            message = ProcessingStation.AnyStation() ? ProcessingRules.StationBusy : ProcessingRules.NoStation;
            return false;
        }
        if (bird.clutch > 0 && coop != null)
            ChickenCoop.AddEggs(coop, bird.clutch);
        state.birds.Remove(bird);
        ProcessingStation.Receive(station, bird.rooster);
        message = $"The {ChickenRules.BirdName(bird.rooster, bird.ageDays).ToLowerInvariant()} is in the cone at the Processing Station.";
        RedrawCoop(bird.coopId);
        Changed?.Invoke();
        return true;
    }

    // --- The herd (slice L2a) ---

    public List<GoatState> GoatsIn(int shedId)
    {
        var found = new List<GoatState>();
        foreach (GoatState goat in state.goats)
            if (goat.shedId == shedId)
                found.Add(goat);
        return found;
    }

    public int GoatCount(int shedId) => GoatsIn(shedId).Count;

    public int GoatsOnTheWay(int shedId)
    {
        int n = 0;
        foreach (GoatOrder order in state.goatOrders)
            if (order.shedId == shedId)
                n += order.does + order.bucks;
        return n;
    }

    // Orders goats for a shed: paid now (the Ledger first), delivered next morning.
    public bool OrderGoats(WoodPileState shed, int does, int bucks, long cents, out string message)
    {
        TradingPost post = TradingPost.Instance;
        if (shed == null || shed.kind != PileKind.GoatShed)
        {
            message = GoatRules.NoShed;
            return false;
        }
        if (!GoatRules.Fits(GoatCount(shed.id), GoatsOnTheWay(shed.id), does + bucks))
        {
            message = $"No room - the shed holds {GoatRules.Capacity} goats.";
            return false;
        }
        if (post == null || cents > post.Cents)
        {
            message = $"Not enough money - that is {Money.Format(cents)}.";
            return false;
        }
        if (LedgerManager.Instance != null)
            LedgerManager.Instance.Record(LedgerCategory.BuyOtherGoods, cents); // before the cash changes
        post.TrySpend(cents);
        state.goatOrders.Add(new GoatOrder { shedId = shed.id, does = does, bucks = bucks, arriveDay = Today + 1 });
        message = GoatRules.Ordered(does, bucks);
        if (JournalManager.Instance != null)
            JournalManager.Instance.NoteHappening(KnowHowRules.Happening.GoatsKept);
        Changed?.Invoke();
        return true;
    }

    // Sells a goat back (half what one costs), from the shed screen.
    public bool SellGoat(GoatState goat, out string message)
    {
        if (goat == null || !state.goats.Contains(goat))
        {
            message = "That goat is gone.";
            return false;
        }
        long cents = GoatRules.SellBackCents(goat.buck);
        MilkStand.Release(goat); // off the stand first (L2b)
        ProcessingStation.ReleaseGoat(goat); // and untied from the gambrel (L2e)
        state.goats.Remove(goat);
        if (TradingPost.Instance != null)
        {
            if (LedgerManager.Instance != null)
                LedgerManager.Instance.Record(LedgerCategory.SalesFarm, cents); // before the cash changes
            TradingPost.Instance.ResetMoney(Money.Add(TradingPost.Instance.Cents, cents));
        }
        message = $"Sold a {GoatRules.GoatName(goat.buck, goat.ageDays).ToLowerInvariant()} for {Money.Format(cents)}.";
        RedrawShed(goat.shedId);
        Changed?.Invoke();
        return true;
    }

    // The goats' hour: orders arrive; each shed's pen grows grass; the goats graze it, then eat Hay, and drink; neglect sickens them.
    void GoatHour(WoodManager wood, int day, int hourOfDay, int season)
    {
        for (int i = state.goatOrders.Count - 1; i >= 0; i--)
        {
            GoatOrder order = state.goatOrders[i];
            if (day < order.arriveDay || (day == order.arriveDay && hourOfDay < GoatRules.ArriveHour))
                continue;
            state.goatOrders.RemoveAt(i);
            WoodPileState shed = FindShed(order.shedId);
            if (shed == null)
            {
                long cents = order.does * GoatRules.DoeCents + order.bucks * GoatRules.BuckCents;
                if (TradingPost.Instance != null)
                    TradingPost.Instance.ResetMoney(Money.Add(TradingPost.Instance.Cents, cents));
                ToolStatus.Banner(GoatRules.Refunded, 8f, "goats");
                continue;
            }
            for (int d = 0; d < order.does; d++)
                AddGoat(shed.id, false);
            for (int b = 0; b < order.bucks; b++)
                AddGoat(shed.id, true);
            ToolStatus.Banner(GoatRules.Arrived(order.does, order.bucks), 8f, "goats");
            RedrawShed(shed.id);
        }

        var dead = new List<GoatState>();
        foreach (WoodPileState shed in wood.Piles)
        {
            if (shed.kind != PileKind.GoatShed)
                continue;
            if (hourOfDay % 6 == 0)
                GoatShed.RefreshPen(shed);
            float area = GoatShed.PenArea(shed);
            float grass = GoatRules.GrassAfter(GoatShed.GrassKg(shed), area, season, 1f);
            List<GoatState> goats = GoatsIn(shed.id);
            UpdateGoatsOutside(shed, goats, hourOfDay); // FR2
            int eaters = goats.FindAll(g => GoatRules.Eats(g.ageDays)).Count;
            int outEaters = goats.FindAll(g => GoatRules.Eats(g.ageDays) && g.outside).Count;
            float hay = GoatShed.HayKg(shed);
            // Free range (FR2): the goats out browse first, then eat Hay; the ones in the pen eat its grass, then Hay. Pen grass keeps growing for them.
            bool fed = GoatRules.EatFreeRange(GoatRules.FeedKgPerGoatDay / 24f * outEaters, FreeRangeRules.GoatBrowseKg(season) / 24f * outEaters, ref hay);
            fed &= GoatRules.Eat(GoatRules.FeedKgPerGoatDay / 24f * (eaters - outEaters), ref grass, ref hay);
            float waterNeed = GoatRules.WaterLPerGoatDay / 24f * eaters;
            bool watered = GoatShed.WaterL(shed) >= waterNeed;
            GoatShed.Set(shed, hay, Mathf.Max(0f, GoatShed.WaterL(shed) - waterNeed), grass);
            float neglect = eaters > 0 ? GoatRules.NeglectAfter(shed.cropDamage, fed, watered, 1f) : 0f;
            shed.cropDamage = neglect;
            bool buck = goats.Exists(g => g.buck && GoatRules.IsGrown(g.ageDays) && g.health >= GoatRules.SickBelow);
            int month = TimeManager.Instance != null ? TimeManager.Instance.MonthOfYear : 0;
            var kidding = new List<GoatState>();
            foreach (GoatState goat in goats)
            {
                goat.ageDays += 1f / 24f;
                goat.hoofDays += 1f / 24f; // L2d
                goat.vaxDays += 1f / 24f;  // L2f
                goat.wormDays += 1f / 24f;
                goat.checkDays += 1f / 24f;
                goat.health = VetRules.HealthAfter(goat.health, goat.ailment, false, GoatRules.HealthAfter(goat.health, neglect, 1f));
                if (hourOfDay == VetRules.SickRollHour && goat.ailment == VetRules.None && goat.health > 0f
                    && UnityEngine.Random.value < VetRules.GoatSickChance(goat.vaxDays, goat.wormDays, goat.checkDays))
                    Ail(goat, VetRules.Sick, VetRules.FellIll(GoatRules.GoatName(goat.buck, goat.ageDays)));
                if (goat.health <= 0f)
                {
                    dead.Add(goat);
                    continue;
                }
                if (goat.buck)
                    continue;
                // Breeding and kidding (L2b).
                if (goat.pregnantDays > 0f)
                {
                    goat.pregnantDays += 1f / 24f;
                    if (goat.pregnantDays >= GoatRules.GestationDays)
                        kidding.Add(goat);
                }
                else if (hourOfDay == GoatRules.BreedHour && GoatRules.MayBreed(month, buck, goat.ageDays, goat.health, neglect, goat.pregnantDays, goat.daysInMilk, goat.lactating)
                         && UnityEngine.Random.value < GoatRules.BreedChancePerDay)
                {
                    goat.pregnantDays = 1f / 24f;
                    ToolStatus.Banner(GoatRules.Bred(GoatRules.GoatName(false, goat.ageDays)), 8f, "goats");
                    if (JournalManager.Instance != null)
                        JournalManager.Instance.NoteHappening(KnowHowRules.Happening.GoatsMilked);
                }
                // Her milk (L2b).
                if (goat.lactating)
                {
                    goat.daysInMilk += 1f / 24f;
                    int nursing = goats.FindAll(k => k.motherId == goat.id && k.ageDays < GoatRules.NursingDays).Count;
                    bool well = neglect < GoatRules.HungryHours && goat.health >= GoatRules.SickBelow;
                    GoatRules.MilkHour(goat.daysInMilk, nursing, well, (GoatRules.Lame(goat.hoofDays) ? GoatRules.LameMilk : 1f) * VetRules.MilkScale(goat.wormDays), ref goat.udderL, ref goat.milkFactor, ref goat.fullHours);
                    if (GoatRules.DriesOff(goat.daysInMilk, goat.milkFactor))
                    {
                        goat.lactating = false;
                        goat.udderL = 0f;
                        ToolStatus.Banner(GoatRules.DriedOff(GoatRules.GoatName(false, goat.ageDays)), 8f, "goats");
                        MilkStand.DoeChanged(goat);
                    }
                }
            }
            foreach (GoatState doe in kidding)
                Kid(shed, doe);
            Loose(shed, goats, hourOfDay); // L2d
            BrowseSaplings(shed, goats, hourOfDay); // FR2
            Coyote(shed, goats, hourOfDay);
        }
        foreach (GoatState goat in dead)
        {
            MilkStand.Release(goat);
            ProcessingStation.ReleaseGoat(goat);
            state.goats.Remove(goat);
            state.goatsLost++;
            string died = goat.ailment != VetRules.None ? VetRules.Died(GoatRules.GoatName(goat.buck, goat.ageDays), goat.ailment) : GoatRules.Died(goat.buck);
            ToolStatus.Banner(died, 8f, "goats");
            if (JournalManager.Instance != null)
                JournalManager.Instance.AddNote(goat.buck ? "A buck died" : "A doe died", died);
            RedrawShed(goat.shedId);
        }
    }

    // Escapes (L2d): at 10 a.m. a goat may hop a pen that isn't deer fence; a loose goat nibbles the nearest garden crop each daylight hour and comes home at dusk.
    void Loose(WoodPileState shed, List<GoatState> goats, int hourOfDay)
    {
        bool pen = GoatRules.IsPen(GoatShed.PenArea(shed));
        if (hourOfDay == GoatRules.EscapeHour)
        {
            List<Vector2> cells = null;
            foreach (GoatState goat in goats)
            {
                if (goat.outside || !GoatRules.MayEscape(pen, GoatShed.GoatProof(shed), GoatShed.DoorShut(shed), goat.Away, goat.escaped) || goat.health <= 0f)
                    continue;
                if (UnityEngine.Random.value >= GoatRules.EscapeChancePerDay)
                    continue;
                if (cells == null)
                    cells = GoatShed.PenCells(shed);
                if (!GoatShed.OutsideSpot(cells, out Vector2 spot))
                    continue;
                goat.escaped = true;
                goat.escX = spot.x;
                goat.escZ = spot.y;
                ToolStatus.Banner(GoatRules.Escaped(GoatRules.GoatName(goat.buck, goat.ageDays)), 10f, "goats");
                if (JournalManager.Instance != null)
                    JournalManager.Instance.NoteHappening(KnowHowRules.Happening.GoatsGuarded);
                RedrawShed(shed.id);
            }
        }
        // Free range (FR2): each goat out nibbles unfenced crops in its range each daylight hour, as a loose goat does (deer fence keeps it out).
        bool nibbled = false;
        foreach (GoatState goat in goats)
        {
            if (!goat.outside || goat.escaped || !FreeRangeRules.IsOutHour(hourOfDay))
                continue;
            string crop = GardenBeds.GoatNibble(shed.position, FreeRangeRules.RangeMetres(FreeRangeKind.Goat), GoatRules.EscapeBitePerHour);
            if (crop != null && !nibbled && hourOfDay % 3 == 0)
            {
                nibbled = true;
                ToolStatus.Banner(GoatRules.FreeRangeNibbling(crop), 6f, "goats");
            }
        }
        foreach (GoatState goat in goats)
        {
            if (!goat.escaped)
                continue;
            if (hourOfDay == GoatRules.ComeHomeHour)
            {
                goat.escaped = false;
                ToolStatus.Banner(GoatRules.CameHome, 6f, "goats");
                MaybeHurtComingHome(goat);
                RedrawShed(shed.id);
            }
            else if (hourOfDay > GoatRules.EscapeHour && hourOfDay < GoatRules.ComeHomeHour)
            {
                string crop = GardenBeds.GoatNibble(new Vector3(goat.escX, 0f, goat.escZ), GoatRules.EscapeReachMetres, GoatRules.EscapeBitePerHour);
                if (crop != null && hourOfDay % 3 == 0)
                    ToolStatus.Banner(GoatRules.NibblingBanner(crop), 6f, "goats");
            }
        }
    }

    // Free range (FR2): who is out in the range this hour. Out from morning to 7 p.m. with the switch on and the door open; the sick, the hurt, a goat on
    // the Milk Stand or at the Gambrel, and a loose one stay as they are; kids under 60 days go where their mother goes. A door shut on goats that are out
    // leaves them outside until it opens.
    void UpdateGoatsOutside(WoodPileState shed, List<GoatState> goats, int hourOfDay)
    {
        bool freeRange = GoatShed.FreeRange(shed) && GoatShed.CanFreeRange(shed); // a deer-fence pen with no gate keeps them in
        bool shut = GoatShed.DoorShut(shed);
        bool changed = false;
        foreach (GoatState goat in goats)
        {
            if (goat.motherId != 0 && goat.ageDays < FreeRangeRules.KidFollowsDays)
                continue;
            bool home = FreeRangeRules.StaysHome(goat.ailment != VetRules.None, false, goat.Away || goat.escaped);
            bool was = goat.outside;
            goat.outside = FreeRangeRules.GoesOut(freeRange, shut, hourOfDay, home) || !home && FreeRangeRules.ShutOut(goat.outside, shut, hourOfDay);
            changed |= was != goat.outside;
        }
        foreach (GoatState kid in goats)
        {
            if (kid.motherId == 0 || kid.ageDays >= FreeRangeRules.KidFollowsDays)
                continue;
            GoatState mother = goats.Find(g => g.id == kid.motherId);
            bool was = kid.outside;
            kid.outside = mother != null && mother.outside && !kid.Away && kid.ailment == VetRules.None;
            changed |= was != kid.outside;
        }
        if (changed)
            RedrawShed(shed.id);
    }

    // Free range (FR2): once a day at noon each goat out has an even chance to browse a young tree in its range; one banner a day at most.
    void BrowseSaplings(WoodPileState shed, List<GoatState> goats, int hourOfDay)
    {
        if (hourOfDay == FreeRangeRules.BrowseHour && WoodManager.Instance != null)
        {
            bool browsed = false;
            foreach (GoatState goat in goats)
                if (goat.outside && !goat.escaped && GoatRules.Eats(goat.ageDays) && UnityEngine.Random.value < FreeRangeRules.SaplingBrowseChance)
                    browsed |= WoodManager.Instance.BrowseSapling(shed.position, FreeRangeRules.RangeMetres(FreeRangeKind.Goat));
            if (browsed)
                ToolStatus.Banner(GoatRules.BrowsingBanner, 8f, "goats");
        }
    }

    // A loose goat is led home with E (L2d).
    public void LeadHome(GoatState goat)
    {
        if (goat == null || !goat.escaped)
            return;
        goat.escaped = false;
        ToolStatus.Flash(GoatRules.LedHome, 3f);
        MaybeHurtComingHome(goat);
        RedrawShed(goat.shedId);
        Changed?.Invoke();
    }

    // Coyotes (L2d): rolled at 9 p.m., coming at their hour; a shut door or a deer-fence pen keeps them out. Worked out here, with no animal seen (yet).
    void Coyote(WoodPileState shed, List<GoatState> goats, int hourOfDay)
    {
        int hour = shed.picksTaken - 1;
        if (hourOfDay == GoatRules.CoyoteRollHour)
        {
            shed.picksTaken = goats.Count > 0 && UnityEngine.Random.value < GoatRules.CoyoteChancePerNight
                ? UnityEngine.Random.Range(GoatRules.CoyoteEarliest, GoatRules.CoyoteLatest + 1) + 1 : 0;
            return;
        }
        if (hour < 0 || hourOfDay != hour % 24)
            return;
        shed.picksTaken = 0;
        // Free range (FR2): a shut door or a goat-proof pen keeps the coyote off the goats inside, but not off any left out (shut out).
        bool getsIn = GoatRules.CoyoteGetsIn(GoatShed.DoorShut(shed), GoatShed.GoatProof(shed));
        bool anyOutside = goats.Exists(g => g.outside && !g.Away && g.health > 0f);
        if (!FreeRangeRules.FoxCanReach(!getsIn, anyOutside))
            return;
        List<GoatState> here = goats.FindAll(g => !g.Away && g.health > 0f && state.goats.Contains(g) && (getsIn || g.outside));
        List<GoatState> kids = here.FindAll(g => GoatRules.IsKid(g.ageDays));
        GoatState taken = null;
        if (kids.Count > 0)
            taken = kids[UnityEngine.Random.Range(0, kids.Count)];
        else if (UnityEngine.Random.value < GoatRules.CoyoteTakesGrown)
        {
            List<GoatState> prey = here.FindAll(g => !GoatRules.IsGrown(g.ageDays));
            if (prey.Count == 0)
                prey = here.FindAll(g => !g.buck);
            if (prey.Count > 0)
                taken = prey[UnityEngine.Random.Range(0, prey.Count)];
        }
        if (taken == null)
            return;
        string name = GoatRules.GoatName(taken.buck, taken.ageDays);
        if (taken.ailment != VetRules.Injured && UnityEngine.Random.value < VetRules.InjureInsteadChance) // driven off, but it hurt one (L2f)
        {
            Ail(taken, VetRules.Injured, VetRules.Hurt(name, "coyote"));
            RedrawShed(shed.id);
            return;
        }
        state.goats.Remove(taken);
        state.goatsLost++;
        ToolStatus.Banner(GoatRules.CoyoteTook(name), 10f, "coyote");
        if (JournalManager.Instance != null)
        {
            JournalManager.Instance.AddNote("A coyote at the goat shed", GoatRules.CoyoteTook(name));
            JournalManager.Instance.NoteHappening(KnowHowRules.Happening.GoatsGuarded);
        }
        RedrawShed(shed.id);
    }

    // She kids (L2b): 1 to 3, and she comes into milk. Every kid is kept (L2e, Mike 2026-11-29: "Keep all kids"), even past the shed's 8; it is crowded then
    // until goats are sold or butchered.
    void Kid(WoodPileState shed, GoatState doe)
    {
        int kids = GoatRules.LitterSize(UnityEngine.Random.value);
        const int sold = 0;
        for (int i = 0; i < kids; i++)
        {
            AddGoat(shed.id, UnityEngine.Random.value < 0.5f, true);
            state.goats[state.goats.Count - 1].motherId = doe.id;
        }
        state.goatsBorn += kids;
        doe.pregnantDays = 0f;
        doe.lactating = true;
        doe.daysInMilk = 0f;
        doe.udderL = 0f;
        doe.milkFactor = 1f;
        doe.fullHours = 0f;
        ToolStatus.Banner(GoatRules.Kidded(kids, sold), 10f, "goats");
        if (JournalManager.Instance != null)
        {
            JournalManager.Instance.AddNote("Kids born", GoatRules.Kidded(kids, sold));
            JournalManager.Instance.NoteHappening(KnowHowRules.Happening.GoatsMilked);
        }
        RedrawShed(shed.id);
    }

    // The shed screen's "Take her to the Milk Stand" (L2b): a doe in milk goes to the nearest free stand.
    public bool TakeToStand(GoatState doe, out string message)
    {
        if (doe == null || !state.goats.Contains(doe))
        {
            message = "That goat is gone.";
            return false;
        }
        if ((doe.buck || !doe.lactating) && !VetRules.GoatNeedsCare(doe.ailment, doe.vaxDays, doe.wormDays, doe.hoofDays))
        {
            message = GoatRules.NotInMilk;
            return false;
        }
        if (doe.escaped)
        {
            message = "That goat is loose: lead it home first.";
            return false;
        }
        if (doe.onStand != 0)
        {
            message = "She's on the Milk Stand already.";
            return false;
        }
        if (doe.atGambrel != 0)
        {
            message = "That goat is at the gambrel: E there leads her back.";
            return false;
        }
        WoodPileState shed = FindShed(doe.shedId);
        WoodPileState stand = MilkStand.FreeStand(shed != null ? shed.position : Vector3.zero);
        if (stand == null)
        {
            message = MilkStand.AnyStand() ? GoatRules.StandBusy : GoatRules.NoStand;
            return false;
        }
        MilkStand.Receive(stand, doe);
        message = doe.lactating && !doe.buck ? $"She's on the Milk Stand with {doe.udderL:0.0} L to milk. Hold click on her with the Bucket." : "On the Milk Stand. With the supplies in your pack, hold click on the goat with bare hands to care for it.";
        RedrawShed(doe.shedId);
        Changed?.Invoke();
        return true;
    }

    public GoatState GoatById(int id) => state.goats.Find(g => g.id == id);

    // --- The Vet and animal health (slice L2f) ---

    void Ail(GoatState goat, int ailment, string said)
    {
        goat.ailment = ailment;
        ToolStatus.Banner(said, 10f, "vet");
        if (JournalManager.Instance != null)
        {
            JournalManager.Instance.AddNote(ailment == VetRules.Sick ? "A goat is sick" : "A goat is hurt", said);
            JournalManager.Instance.NoteHappening(KnowHowRules.Happening.AnimalAiling);
        }
    }

    void AilBird(BirdState bird, int ailment, string said)
    {
        bird.ailment = ailment;
        ToolStatus.Banner(said, 10f, "vet");
        if (JournalManager.Instance != null)
        {
            JournalManager.Instance.AddNote(ailment == VetRules.Sick ? "A bird is sick" : "A bird is hurt", said);
            JournalManager.Instance.NoteHappening(KnowHowRules.Happening.AnimalAiling);
        }
    }

    void MaybeHurtComingHome(GoatState goat)
    {
        if (goat.ailment == VetRules.None && UnityEngine.Random.value < VetRules.LooseInjuryChance)
            Ail(goat, VetRules.Injured, VetRules.CameHomeHurt);
    }

    public List<VetCall> VetCalls => state.vetCalls;
    public bool VetBooked(int kind, int buildingId) => state.vetCalls.Exists(c => c.kind == kind && c.buildingId == buildingId);

    // The goats in a shed a routine visit would see (anything due within 30 days), and the sick or hurt animals an emergency call-out would treat.
    public List<GoatState> GoatsForVisit(int shedId) =>
        GoatsIn(shedId).FindAll(g => !g.escaped && g.atGambrel == 0 && VetRules.GoatNeedsVisit(g.vaxDays, g.wormDays, g.checkDays, g.hoofDays));

    public int AilingCount() => state.goats.FindAll(g => g.ailment != VetRules.None && g.atGambrel == 0).Count + state.birds.FindAll(b => b.ailment != VetRules.None).Count
                              + state.rabbits.FindAll(r => r.ailment != VetRules.None).Count; // and the rabbits (L3)

    // Books the Vet from the phone: paid now (the Ledger's Contractors line, before the cash changes).
    public bool BookVet(int kind, int buildingId, out string message)
    {
        TradingPost post = TradingPost.Instance;
        TimeManager time = TimeManager.Instance;
        if (post == null || time == null)
        {
            message = "The Vet can't be reached.";
            return false;
        }
        if (VetBooked(kind, kind == VetRules.EmergencyVisit ? 0 : buildingId))
        {
            message = VetRules.AlreadyBooked;
            return false;
        }
        long cents = kind == VetRules.RoutineVisit ? VetRules.RoutineCents(GoatsForVisit(buildingId).Count)
                   : kind == VetRules.FlockVisit ? VetRules.FlockCents(BirdsIn(buildingId).Count)
                   : kind == VetRules.RabbitVisit ? VetRules.FlockCents(RabbitsIn(buildingId).Count) // L3
                   : VetRules.EmergencyCents(AilingCount());
        if (cents <= 0)
        {
            message = kind == VetRules.EmergencyVisit ? VetRules.NoneAiling : VetRules.NothingDue;
            return false;
        }
        if (cents > post.Cents)
        {
            message = VetRules.NoMoney;
            return false;
        }
        if (LedgerManager.Instance != null)
            LedgerManager.Instance.Record(LedgerCategory.Contractors, cents);
        post.TrySpend(cents);
        double now = time.TotalHours;
        double arrive = kind == VetRules.EmergencyVisit ? Math.Floor(now) + VetRules.EmergencyArriveHours
            : Math.Floor(now / 24.0) * 24.0 + 24.0 + VetRules.RoutineArriveHour;
        state.vetCalls.Add(new VetCall { kind = kind, buildingId = kind == VetRules.EmergencyVisit ? 0 : buildingId, arriveHour = arrive });
        message = VetRules.Booked(kind, cents);
        if (JournalManager.Instance != null)
            JournalManager.Instance.NoteHappening(KnowHowRules.Happening.AnimalAiling);
        Changed?.Invoke();
        return true;
    }

    // The Vet arrives (RunHour): does the work booked.
    void VetHour(long hour)
    {
        for (int i = state.vetCalls.Count - 1; i >= 0; i--)
        {
            VetCall call = state.vetCalls[i];
            if (call.arriveHour > hour)
                continue;
            state.vetCalls.RemoveAt(i);
            if (call.kind == VetRules.EmergencyVisit)
            {
                int treated = 0;
                foreach (GoatState g in state.goats)
                    if (g.ailment != VetRules.None && g.atGambrel == 0) { g.ailment = VetRules.None; treated++; RedrawShed(g.shedId); }
                foreach (BirdState b in state.birds)
                    if (b.ailment != VetRules.None) { b.ailment = VetRules.None; treated++; RedrawCoop(b.coopId); }
                foreach (RabbitState r in state.rabbits)
                    if (r.ailment != VetRules.None) { r.ailment = VetRules.None; treated++; } // L3
                ToolStatus.Banner(VetRules.EmergencyDone(treated), 8f, "vet");
            }
            else if (call.kind == VetRules.RoutineVisit)
            {
                List<GoatState> seen = GoatsForVisit(call.buildingId);
                foreach (GoatState g in seen)
                {
                    if (VetRules.DueSoon(g.vaxDays, VetRules.VaccineDays)) g.vaxDays = 0f;
                    if (VetRules.DueSoon(g.wormDays, VetRules.WormDays)) g.wormDays = 0f;
                    if (GoatRules.MayTrim(g.hoofDays)) g.hoofDays = 0f;
                    g.checkDays = 0f;
                    g.ailment = VetRules.None; // the checkup catches anything wrong
                }
                ToolStatus.Banner(VetRules.RoutineDone(seen.Count), 8f, "vet");
                RedrawShed(call.buildingId);
            }
            else if (call.kind == VetRules.RabbitVisit)
                RabbitVetVisit(call.buildingId); // L3
            else
            {
                List<BirdState> flock = BirdsIn(call.buildingId);
                int treated = 0;
                foreach (BirdState b in flock)
                {
                    b.checkDays = 0f;
                    if (b.ailment != VetRules.None) { b.ailment = VetRules.None; treated++; }
                }
                ToolStatus.Banner(VetRules.FlockDone(flock.Count, treated), 8f, "vet");
                RedrawCoop(call.buildingId);
            }
            if (JournalManager.Instance != null)
                JournalManager.Instance.AddNote("The Vet", call.kind == VetRules.EmergencyVisit ? "The Vet came out for an emergency." : "The Vet made a routine visit.");
            Changed?.Invoke();
        }
    }

    // The coop screen's Treat button: a Wound Kit or Livestock Medicine from the pack treats a bird.
    public bool TreatBird(BirdState bird, out string message)
    {
        string kit = bird != null ? VetRules.BirdKit(bird.ailment) : null;
        InventoryManager inv = InventoryManager.Instance;
        if (kit == null)
        {
            message = "That bird is well.";
            return false;
        }
        if (inv == null || inv.Player.Count(kit) <= 0)
        {
            message = kit == VetRules.WoundKitId ? "You need a Wound Kit (Trading Post), or call the Vet." : "You need Livestock Medicine (Trading Post), or call the Vet.";
            return false;
        }
        inv.RemoveFromPlayer(kit, 1);
        bird.ailment = VetRules.None;
        message = kit == VetRules.WoundKitId ? "Wound cleaned and dressed: it will mend now." : "Medicine given: it will mend now.";
        if (JournalManager.Instance != null)
            JournalManager.Instance.NoteHappening(KnowHowRules.Happening.AnimalAiling);
        RedrawCoop(bird.coopId);
        Changed?.Invoke();
        return true;
    }

    // The shed screen's "To the Gambrel" (L2e): the chosen goat goes to the nearest free Processing Station with a Gambrel, and waits there.
    public bool TakeToGambrel(GoatState goat, out string message)
    {
        if (goat == null || !state.goats.Contains(goat))
        {
            message = "That goat is gone.";
            return false;
        }
        if (goat.escaped)
        {
            message = GoatButcherRules.NotWhileLoose;
            return false;
        }
        if (goat.onStand != 0)
        {
            message = GoatButcherRules.NotWhileOnStand;
            return false;
        }
        if (goat.atGambrel != 0)
        {
            message = "She's at the gambrel already.";
            return false;
        }
        WoodPileState shed = FindShed(goat.shedId);
        WoodPileState station = ProcessingStation.FreeGambrel(shed != null ? shed.position : Vector3.zero, out string refusal);
        if (station == null)
        {
            message = refusal;
            return false;
        }
        ProcessingStation.ReceiveGoat(station, goat);
        message = GoatButcherRules.Sent(goat.buck, goat.ageDays);
        RedrawShed(goat.shedId);
        Changed?.Invoke();
        return true;
    }

    // She is dispatched at the gambrel (ProcessingStation): she leaves the herd.
    public void Butchered(GoatState goat)
    {
        if (goat == null)
            return;
        goat.atGambrel = 0;
        state.goats.Remove(goat);
        state.goatsButchered++;
        RedrawShed(goat.shedId);
        Changed?.Invoke();
    }

    public void RedrawShedOf(GoatState goat)
    {
        if (goat != null)
            RedrawShed(goat.shedId);
    }

    public void NotifyChanged() => Changed?.Invoke();

    void AddGoat(int shedId, bool buck, bool born = false)
    {
        state.goats.Add(new GoatState
        {
            id = state.nextId++,
            shedId = shedId,
            buck = buck,
            variant = UnityEngine.Random.Range(0, 3),
            ageDays = born ? 0f : GoatRules.StartAgeDays,
            health = 1f,
            born = born,
            vaxDays = born ? VetRules.KidVaccineDays : 0f, // a bought goat comes with its records up to date (L2f)
        });
        state.goatsRaised++;
    }

    public static WoodPileState FindShed(int id)
    {
        if (WoodManager.Instance == null)
            return null;
        foreach (WoodPileState pile in WoodManager.Instance.Piles)
            if (pile.id == id && pile.kind == PileKind.GoatShed)
                return pile;
        return null;
    }

    static void RedrawShed(int shedId)
    {
        WoodPileState shed = FindShed(shedId);
        if (shed != null && WoodManager.Instance != null)
            WoodManager.Instance.NotifyChanged(shed);
    }

    // --- The hour ---

    void Update()
    {
        if (Instance != this || GameManager.Instance == null || !GameManager.Instance.InGame || TimeManager.Instance == null || WoodManager.Instance == null)
            return;
        long hour = (long)Math.Floor(TimeManager.Instance.TotalHours);
        if (lastHour < 0 || hour < lastHour)
            lastHour = hour;
        int steps = 0;
        while (lastHour < hour && steps < 24 * 60)
        {
            lastHour++;
            steps++;
            if (lastHour <= keepFedThrough)
                DebugTopUp();
            RunHour(lastHour);
        }
        if (steps > 0)
            Changed?.Invoke();
    }

    // --- Debug time skips (TimeDebugControls F5, Shift+F5, F6, F8; Mike, 2026-12-07) ---
    // A skip jumps the clock and the hours are caught up one by one; through those hours every coop, goat shed and rabbitry is kept full, so a test jump of a
    // season doesn't starve the animals. Normal play never sets it.
    long keepFedThrough = -1;

    public void KeepFedThrough(double totalHours) => keepFedThrough = (long)Math.Floor(totalHours);

    void DebugTopUp()
    {
        foreach (WoodPileState pile in WoodManager.Instance.Piles)
        {
            if (pile.kind == PileKind.ChickenCoop)
            {
                WoodPileState coop = pile;
                coop.soilMoisture = ChickenRules.FeederCapKg;
                coop.jobHours = ChickenRules.WatererCapL;
                coop.cropDamage = 0f;
            }
            else if (pile.kind == PileKind.GoatShed)
            {
                pile.soilMoisture = GoatRules.RackCapKg;
                pile.jobHours = GoatRules.TroughCapL;
                pile.cropDamage = 0f;
            }
            else if (pile.kind == PileKind.Rabbitry)
            {
                pile.soilMoisture = RabbitRules.RackCapKg;
                pile.leachHours = RabbitRules.FeederCapKg;
                pile.contaminatedHours = RabbitRules.GreensCapKg;
                pile.jobHours = RabbitRules.WaterCapL;
                pile.cropDamage = 0f;
            }
        }
    }

    void RunHour(long hour)
    {
        WoodManager wood = WoodManager.Instance;
        int day = (int)(hour / 24);
        int hourOfDay = (int)(hour % 24);
        int season = TimeManager.Instance != null ? (int)TimeManager.Instance.CurrentSeason : 0;

        VetHour(hour); // the Vet arrives (L2f)

        // Orders arrive the morning after they were placed.
        for (int i = state.orders.Count - 1; i >= 0; i--)
        {
            BirdOrder order = state.orders[i];
            if (day < order.arriveDay || (day == order.arriveDay && hourOfDay < ChickenRules.ArriveHour))
                continue;
            state.orders.RemoveAt(i);
            WoodPileState coop = FindCoop(order.coopId);
            if (coop == null)
            {
                Refund(order); // the coop came down before they came
                continue;
            }
            for (int h = 0; h < order.hens; h++)
                AddBird(coop.id, false);
            for (int r = 0; r < order.roosters; r++)
                AddBird(coop.id, true);
            ToolStatus.Banner(ChickenRules.Arrived(order.hens, order.roosters), 8f, "chickens");
            RedrawCoop(coop.id);
        }

        // Hidden nests whose coop has come down go with it (FR1).
        foreach (HiddenNest nest in state.hiddenNests.ToArray())
            if (FindCoop(nest.coopId) == null)
                RemoveNestsOf(nest.coopId);

        // Each coop's hour.
        var dead = new List<BirdState>();
        foreach (WoodPileState coop in wood.Piles)
        {
            if (coop.kind != PileKind.ChickenCoop)
                continue;
            if (ChickenCoop.HasAutoDoor(coop))
                ChickenCoop.SetDoor(coop, ChickenRules.AutoShut(hourOfDay)); // the automatic door at dusk and dawn (L1c)
            List<BirdState> birds = BirdsIn(coop.id);
            if (birds.Count == 0)
                continue;
            UpdateOutside(coop, birds, hourOfDay); // free range (FR1)
            int eaters = birds.FindAll(b => ChickenRules.Eats(b.ageDays)).Count; // a chick is kept by its mother (L1b)
            float feedNeed = 0f;
            foreach (BirdState b in birds)
                if (ChickenRules.Eats(b.ageDays))
                    feedNeed += FreeRangeRules.FeedNeedKg(ChickenRules.FeedKgPerBirdDay / 24f, b.outside, season); // out in the yard, they find some of their own
            float waterNeed = ChickenRules.WaterLPerBirdDay / 24f * eaters;
            bool hasFeed = ChickenCoop.FeedKg(coop) >= feedNeed;
            bool hasWater = ChickenCoop.WaterL(coop) >= waterNeed;
            ChickenCoop.Use(coop, hasFeed ? feedNeed : ChickenCoop.FeedKg(coop), hasWater ? waterNeed : ChickenCoop.WaterL(coop));
            float neglect = ChickenRules.NeglectAfter(coop.cropDamage, hasFeed, hasWater, 1f);
            coop.cropDamage = neglect;
            float eggs = 0f;
            foreach (BirdState bird in birds)
            {
                bird.ageDays = ChickenRules.AgeAfter(bird.ageDays, bird.hatched, 1f);
                bird.checkDays += 1f / 24f; // L2f
                bird.health = VetRules.HealthAfter(bird.health, bird.ailment, true, ChickenRules.HealthAfter(bird.health, neglect, 1f));
                if (hourOfDay == VetRules.SickRollHour && bird.ailment == VetRules.None && bird.health > 0f && UnityEngine.Random.value < VetRules.BirdSickChance(bird.checkDays))
                    AilBird(bird, VetRules.Sick, VetRules.BirdFellIll(ChickenRules.BirdName(bird.rooster, bird.ageDays)));
                if (bird.health <= 0f)
                {
                    dead.Add(bird);
                    continue;
                }
                if (bird.clutch > 0)
                {
                    bird.sitDays += 1f / 24f; // a sitting hen lays nothing (L1b)
                    continue;
                }
                if (ChickenRules.Lays(neglect, bird.rooster, bird.ageDays, bird.health))
                {
                    HiddenNest nest = bird.outside && bird.nestId != 0 ? NestById(bird.nestId) : null;
                    if (nest != null) // laying out in the yard (FR1): what doesn't fit is lost
                        nest.eggs = Mathf.Min(FreeRangeRules.HiddenNestCap, nest.eggs + ChickenRules.EggsPerHenDay(season) / 24f);
                    else
                        eggs += ChickenRules.EggsPerHenDay(season) / 24f;
                }
            }
            ChickenCoop.AddEggs(coop, eggs);
            HiddenNests(coop, birds, day, season, hourOfDay); // free range (FR1)
            Brood(coop, birds, season, hourOfDay);
            Predators(coop, birds, hourOfDay);
            Scratch(coop, birds, hour); // free range (FR1)
        }
        GoatHour(wood, day, hourOfDay, season); // slice L2a
        RabbitHour(wood, day, hourOfDay, season); // slice L3 (LivestockManager.Rabbits.cs)
        foreach (BirdState bird in dead)
        {
            state.birds.Remove(bird);
            state.lost++;
            string died = bird.ailment != VetRules.None ? VetRules.Died(ChickenRules.BirdName(bird.rooster, bird.ageDays), bird.ailment) : ChickenRules.Died(bird.rooster);
            ToolStatus.Banner(died, 8f, "chickens");
            if (JournalManager.Instance != null)
                JournalManager.Instance.AddNote(bird.rooster ? "A rooster died" : "A hen died", died);
            RedrawCoop(bird.coopId);
        }
    }

    // Broody hens and hatching (L1b): at dawn a hen may go broody; a hen that has sat 21 days hatches her clutch.
    void Brood(WoodPileState coop, List<BirdState> birds, int season, int hourOfDay)
    {
        foreach (BirdState hen in birds)
        {
            if (hen.clutch <= 0 || hen.health <= 0f || hen.sitDays < ChickenRules.SitDays)
                continue;
            int room = ChickenRules.Capacity - CountIn(coop.id);
            int chicks = Mathf.Min(ChickenRules.Hatched(hen.clutch), room);
            hen.clutch = 0;
            hen.sitDays = 0f;
            RemoveNestSatBy(hen.id); // she hatched them out in the yard (FR1): she brings them home
            for (int i = 0; i < chicks; i++)
                AddBird(coop.id, UnityEngine.Random.value < 0.5f, true);
            state.hatched += chicks;
            ToolStatus.Banner(ChickenRules.Hatch(chicks), 8f, "chickens");
            if (JournalManager.Instance != null)
                JournalManager.Instance.NoteHappening(KnowHowRules.Happening.ChicksHatched);
            RedrawCoop(coop.id);
        }
        if (hourOfDay != ChickenRules.BroodyHour)
            return;
        bool rooster = birds.Exists(b => b.rooster && ChickenRules.IsGrown(b.ageDays) && b.health > 0f);
        bool sitting = birds.Exists(b => b.clutch > 0);
        int count = CountIn(coop.id);
        if (!ChickenRules.MayGoBroody(season, rooster, sitting, ChickenCoop.Eggs(coop), count + OnTheWay(coop.id)))
            return;
        foreach (BirdState hen in birds)
        {
            if (hen.rooster || hen.clutch > 0 || !ChickenRules.Lays(coop.cropDamage, false, hen.ageDays, hen.health))
                continue;
            if (UnityEngine.Random.value >= ChickenRules.BroodyChancePerDay)
                continue;
            int clutch = ChickenRules.ClutchSize(ChickenCoop.Eggs(coop), count + OnTheWay(coop.id));
            if (clutch <= 0)
                return;
            coop.jobCount = ChickenCoop.Eggs(coop) - clutch;
            hen.clutch = clutch;
            hen.sitDays = 0f;
            ToolStatus.Banner(ChickenRules.WentBroody(clutch), 10f, "chickens");
            if (JournalManager.Instance != null)
                JournalManager.Instance.NoteHappening(KnowHowRules.Happening.ChicksHatched);
            RedrawCoop(coop.id);
            return; // one at a time
        }
    }

    // Foxes and hawks (L1c). Tonight's fox is rolled at 9 p.m. and comes at its hour if the door is open: a real fox when the player is near and awake
    // (WildlifeManager.SendRaider; Animal's raid calls ChickenCoop.FoxArrived and FoxAte), otherwise it is worked out here. Today's hawk is rolled at
    // 7 a.m. and strikes at its hour over an open, un-netted run.
    void Predators(WoodPileState coop, List<BirdState> birds, int hourOfDay)
    {
        int foxHour = coop.picksTaken - 1; // the hour tonight's fox comes, 22 to 28 (28 is 4 a.m.), or -1
        if (hourOfDay == ChickenRules.FoxRollHour)
        {
            coop.picksTaken = UnityEngine.Random.value < ChickenRules.FoxChancePerNight
                ? UnityEngine.Random.Range(ChickenRules.FoxEarliest, ChickenRules.FoxLatest + 1) + 1 : 0;
        }
        else if (foxHour >= 0 && hourOfDay == foxHour % 24)
        {
            coop.picksTaken = 0;
            bool shut = ChickenCoop.DoorShut(coop);
            bool anyOutside = birds.Exists(b => b.outside);
            if (birds.Count > 0 && FreeRangeRules.FoxCanReach(shut, anyOutside))
            {
                if (shut)
                    TakeBird(coop, true, true); // the door is shut on birds left outside (FR1): the fox finds them
                else
                {
                    bool sent = FoxSeen(coop) && WildlifeManager.Instance != null && WildlifeManager.Instance.SendRaider("fox", coop);
                    if (!sent)
                        TakeBird(coop, true);
                }
            }
        }

        bool freeRange = ChickenCoop.FreeRange(coop);
        if (hourOfDay == ChickenRules.HawkRollHour)
        {
            bool rooster = birds.Exists(b => b.rooster && ChickenRules.IsGrown(b.ageDays));
            float chance = ChickenRules.HawkChance(ChickenCoop.HasNetting(coop), false, rooster, freeRange); // free range (FR1): 1 in 4, netting no help
            coop.digProgress = UnityEngine.Random.value < chance ? UnityEngine.Random.Range(ChickenRules.HawkEarliest, ChickenRules.HawkLatest + 1) : 0f;
        }
        else if (coop.digProgress > 0f && hourOfDay == (int)coop.digProgress)
        {
            coop.digProgress = 0f;
            if (birds.Exists(b => b.outside))
                TakeBird(coop, false, true); // out in the yard (FR1)
            else if (!ChickenCoop.DoorShut(coop) && !ChickenCoop.HasNetting(coop))
                TakeBird(coop, false);
        }
    }

    // Free range (FR1): who is out in the yard this hour. Out from morning to 7 p.m. with the switch on and the door open; the sick, the hurt and a hen sitting
    // in the nest box stay home; chicks go where the hens go. A door shut on birds that are out leaves them outside until it opens.
    void UpdateOutside(WoodPileState coop, List<BirdState> birds, int hourOfDay)
    {
        bool freeRange = ChickenCoop.FreeRange(coop);
        bool shut = ChickenCoop.DoorShut(coop);
        bool hensOut = false;
        foreach (BirdState bird in birds)
        {
            if (ChickenRules.IsChick(bird.ageDays))
                continue;
            if (SittingOutside(bird))
            {
                bird.outside = true; // on a hidden nest (FR1, Task 4)
                continue;
            }
            bool home = FreeRangeRules.StaysHome(bird.ailment != VetRules.None, bird.clutch > 0, false);
            bird.outside = FreeRangeRules.GoesOut(freeRange, shut, hourOfDay, home) || FreeRangeRules.ShutOut(bird.outside, shut, hourOfDay);
            hensOut |= bird.outside && !bird.rooster;
        }
        foreach (BirdState bird in birds)
            if (ChickenRules.IsChick(bird.ageDays))
                bird.outside = hensOut;
    }

    // Whether a hen sits on a hidden nest out in the yard (FR1): she stays out at night, where the fox can find her.
    public bool SittingOutside(BirdState bird) => bird.clutch > 0 && state.hiddenNests.Exists(n => n.sitterId == bird.id);

    // --- Hidden nests (FR1) ---

    public List<HiddenNest> Nests => state.hiddenNests;
    HiddenNest NestById(int id) => state.hiddenNests.Find(n => n.id == id);

    // Each day at 8 a.m. stale nests are swept and a free-range hen may start laying out; at the broody hour a big enough nest may get a sitting hen.
    void HiddenNests(WoodPileState coop, List<BirdState> birds, int day, int season, int hourOfDay)
    {
        bool changed = false;
        if (hourOfDay == FreeRangeRules.HiddenNestHour)
        {
            foreach (HiddenNest nest in state.hiddenNests.FindAll(n => n.coopId == coop.id))
            {
                bool sitterGone = nest.sitterId != 0 && !birds.Exists(b => b.id == nest.sitterId && b.clutch > 0);
                if ((nest.sitterId == 0 && FreeRangeRules.NestSpoiled(nest.firstEggDay, day)) || sitterGone)
                {
                    RemoveNest(nest);
                    changed = true;
                }
            }
            foreach (BirdState hen in birds)
            {
                if (hen.rooster || !hen.outside || hen.nestId != 0 || hen.clutch > 0 || !ChickenRules.Lays(coop.cropDamage, false, hen.ageDays, hen.health))
                    continue;
                if (UnityEngine.Random.value >= FreeRangeRules.HiddenNestChance)
                    continue;
                HiddenNest nest = state.hiddenNests.Find(n => n.coopId == coop.id && n.sitterId == 0);
                if (nest == null)
                {
                    FreeRangeRules.SpotAround(coop.position.x, coop.position.z, FreeRangeRules.RangeMetres(FreeRangeKind.Chicken),
                        UnityEngine.Random.value, UnityEngine.Random.value, out float x, out float z);
                    nest = new HiddenNest { id = state.nextId++, coopId = coop.id, x = x, z = z, firstEggDay = day };
                    state.hiddenNests.Add(nest);
                }
                hen.nestId = nest.id;
                changed = true;
            }
        }
        if (hourOfDay == ChickenRules.BroodyHour && ChickenRules.BroodySeason(season))
        {
            bool rooster = birds.Exists(b => b.rooster && ChickenRules.IsGrown(b.ageDays) && b.health > 0f);
            int count = CountIn(coop.id) + OnTheWay(coop.id);
            foreach (HiddenNest nest in state.hiddenNests.FindAll(n => n.coopId == coop.id && n.sitterId == 0 && n.eggs >= FreeRangeRules.BroodyOutMinEggs))
            {
                BirdState hen = birds.Find(b => b.nestId == nest.id && b.clutch <= 0 && b.health > 0f);
                if (!rooster || hen == null || UnityEngine.Random.value >= ChickenRules.BroodyChancePerDay)
                    continue;
                int clutch = ChickenRules.ClutchSize(Mathf.FloorToInt(nest.eggs), count); // capped by the coop's room, as the nest box is
                if (clutch <= 0)
                    continue;
                hen.clutch = clutch;
                hen.sitDays = 0f;
                nest.sitterId = hen.id;
                nest.eggs = 0f;
                ToolStatus.Banner("A hen has gone broody on a hidden nest out in the yard. She'll sit there day and night.", 10f, "chickens");
                changed = true;
            }
        }
        if (changed)
            NestsChanged();
    }

    // E at a hidden nest: its eggs into the pack. A nest a hen sits on can't be picked.
    public int PickNest(int nestId)
    {
        HiddenNest nest = NestById(nestId);
        if (nest == null || nest.sitterId != 0 || InventoryManager.Instance == null)
            return 0;
        int whole = Mathf.FloorToInt(nest.eggs);
        int added = whole > 0 ? InventoryManager.Instance.AddToPlayer(ChickenRules.EggsId, whole) : 0;
        if (added < whole)
        {
            nest.eggs -= added; // what doesn't fit stays
            NestsChanged();
            return added;
        }
        RemoveNest(nest);
        NestsChanged();
        return added;
    }

    public void RemoveNestsOf(int coopId)
    {
        foreach (HiddenNest nest in state.hiddenNests.FindAll(n => n.coopId == coopId))
            RemoveNest(nest);
        NestsChanged();
    }

    void RemoveNestSatBy(int henId)
    {
        HiddenNest nest = state.hiddenNests.Find(n => n.sitterId == henId);
        if (nest == null)
            return;
        RemoveNest(nest);
        NestsChanged();
    }

    void RemoveNest(HiddenNest nest)
    {
        state.hiddenNests.Remove(nest);
        foreach (BirdState bird in state.birds)
            if (bird.nestId == nest.id)
                bird.nestId = 0;
    }

    void NestsChanged()
    {
        HiddenNestView.Sync(state.hiddenNests);
        Changed?.Invoke();
    }

    // Free range (FR1): birds out by an unfenced, planted bed scratch it now and then, with a banner every few hours.
    readonly Dictionary<int, long> lastScratchBanner = new Dictionary<int, long>();

    void Scratch(WoodPileState coop, List<BirdState> birds, long hour)
    {
        if (!birds.Exists(b => b.outside && !ChickenRules.IsChick(b.ageDays)) || UnityEngine.Random.value >= FreeRangeRules.ScratchChancePerHour)
            return;
        string crop = GardenBeds.ChickenScratch(coop.position, FreeRangeRules.RangeMetres(FreeRangeKind.Chicken), FreeRangeRules.ChickenScratchBite);
        if (crop == null)
            return;
        if (lastScratchBanner.TryGetValue(coop.id, out long last) && hour - last < FreeRangeRules.ScratchBannerEveryHours)
            return;
        lastScratchBanner[coop.id] = hour;
        ToolStatus.Banner($"The hens are scratching in your {crop.ToLowerInvariant()}. A fence keeps them out.", 8f, "chickens");
    }

    static bool FoxSeen(WoodPileState coop)
    {
        PlayerController player = WildlifeManager.Player != null ? WildlifeManager.Player : FindAnyObjectByType<PlayerController>();
        if (player == null)
            return false;
        bool asleep = SleepManager.Instance != null && SleepManager.Instance.IsSleeping;
        return FenceRules.Visible(Vector3.Distance(player.transform.position, coop.position), asleep);
    }

    // A fox or hawk takes a bird (the fox any bird it reaches; the hawk a chick or young bird, else a hen half the time). A sitting hen's eggs go with her.
    // onlyOutside (FR1): the predator can reach only the birds out in the yard.
    public void TakeBird(WoodPileState coop, bool fox, bool onlyOutside = false)
    {
        List<BirdState> birds = BirdsIn(coop.id);
        if (onlyOutside)
            birds = birds.FindAll(b => b.outside);
        BirdState taken = null;
        if (fox)
        {
            List<BirdState> outside = birds.FindAll(b => b.clutch <= 0);
            List<BirdState> pick = outside.Count > 0 ? outside : birds;
            if (pick.Count > 0)
                taken = pick[UnityEngine.Random.Range(0, pick.Count)];
        }
        else
        {
            List<BirdState> small = birds.FindAll(b => !ChickenRules.IsGrown(b.ageDays));
            List<BirdState> hens = birds.FindAll(b => !b.rooster && b.clutch <= 0 && ChickenRules.IsGrown(b.ageDays));
            if (small.Count > 0)
                taken = small[UnityEngine.Random.Range(0, small.Count)];
            else if (hens.Count > 0 && UnityEngine.Random.value < ChickenRules.HenTakenByHawk)
                taken = hens[UnityEngine.Random.Range(0, hens.Count)];
        }
        if (taken == null)
            return;
        if (taken.ailment != VetRules.Injured && UnityEngine.Random.value < VetRules.InjureInsteadChance) // driven off, but it hurt one (L2f)
        {
            AilBird(taken, VetRules.Injured, VetRules.Hurt(ChickenRules.BirdName(taken.rooster, taken.ageDays), fox ? "fox" : "hawk"));
            RedrawCoop(coop.id);
            Changed?.Invoke();
            return;
        }
        state.birds.Remove(taken);
        state.lost++;
        string name = ChickenRules.BirdName(taken.rooster, taken.ageDays).ToLowerInvariant();
        string said = fox ? (onlyOutside ? $"A fox took a {name} that was shut outside the coop." : ChickenRules.FoxTook(name)) : ChickenRules.HawkTook(name, onlyOutside);
        ToolStatus.Banner(said, 10f, fox ? "fox" : "hawk");
        if (JournalManager.Instance != null)
        {
            JournalManager.Instance.AddNote(fox ? "A fox at the coop" : onlyOutside ? "A hawk over the yard" : "A hawk over the run", said);
            JournalManager.Instance.NoteHappening(KnowHowRules.Happening.FlockGuarded);
        }
        RedrawCoop(coop.id);
        Changed?.Invoke();
    }

    void AddBird(int coopId, bool rooster, bool hatched = false)
    {
        state.birds.Add(new BirdState
        {
            id = state.nextId++,
            coopId = coopId,
            rooster = rooster,
            variant = rooster && !hatched ? ChickenRules.Variants - 1 : UnityEngine.Random.Range(0, ChickenRules.Variants),
            ageDays = hatched ? 0f : ChickenRules.StartAgeDays,
            health = 1f,
            hatched = hatched,
        });
        state.raised++;
    }

    void Refund(BirdOrder order)
    {
        long cents = order.hens * ChickenRules.HenCents + order.roosters * ChickenRules.RoosterCents;
        if (TradingPost.Instance != null)
            TradingPost.Instance.ResetMoney(Money.Add(TradingPost.Instance.Cents, cents));
        ToolStatus.Banner("The chickens you ordered had no coop to go to; the store refunded you.", 8f, "chickens");
    }

    public static WoodPileState FindCoop(int id)
    {
        if (WoodManager.Instance == null)
            return null;
        foreach (WoodPileState pile in WoodManager.Instance.Piles)
            if (pile.id == id && pile.kind == PileKind.ChickenCoop)
                return pile;
        return null;
    }

    static void RedrawCoop(int coopId)
    {
        WoodPileState coop = FindCoop(coopId);
        if (coop != null)
            ChickenCoop.FlockChanged(coop);
    }

    // --- Saving ---

    public void ResetLivestock()
    {
        state = new LivestockState();
        lastHour = -1;
        HiddenNestView.Sync(state.hiddenNests);
        Changed?.Invoke();
    }

    public void RestoreState(LivestockState data)
    {
        state = data ?? new LivestockState();
        if (state.birds == null)
            state.birds = new List<BirdState>();
        if (state.orders == null)
            state.orders = new List<BirdOrder>();
        if (state.goats == null)
            state.goats = new List<GoatState>();         // a save from before L2a
        if (state.goatOrders == null)
            state.goatOrders = new List<GoatOrder>();
        if (state.vetCalls == null)
            state.vetCalls = new List<VetCall>();         // a save from before L2f
        if (state.rabbits == null)
            state.rabbits = new List<RabbitState>();     // a save from before L3
        if (state.rabbitOrders == null)
            state.rabbitOrders = new List<RabbitOrder>();
        if (state.hiddenNests == null)
            state.hiddenNests = new List<HiddenNest>();  // a save from before free range (FR1)
        if (state.nextId < 1)
            state.nextId = 1;
        lastHour = -1;
        HiddenNestView.Sync(state.hiddenNests);
        Changed?.Invoke();
    }

    string ISaveable.SaveFile => "livestock";
    string ISaveable.SaveKey => "flock";
    object ISaveable.CaptureState() => state;
    void ISaveable.RestoreState(string json) => RestoreState(JsonUtility.FromJson<LivestockState>(json));
}

[Serializable]
public class BirdState
{
    public int id;
    public int coopId;
    public bool rooster;
    public int variant;      // which hen look (0 white, 1 barred, 2 red)
    public float ageDays;
    public float health = 1f; // 1 healthy, 0 dead
    public bool hatched;      // hatched on the homestead: grows fast until grown (L1b)
    public int clutch;        // eggs she is sitting on; more than 0 means broody (L1b)
    public float sitDays;     // days she has sat
    public int ailment;       // VetRules.None, Sick or Injured (L2f)
    public float checkDays;   // days since the Vet's flock checkup (L2f)
    public bool outside;      // out in the yard on free range (FR1); appended, so older saves load false
    public int nestId;        // the hidden nest she lays in out in the yard (FR1), 0 for the nest box
}

// A hidden nest out in the yard (FR1): where a free-range hen lays instead of the nest box, until it is found, spoils or is sat on.
[Serializable]
public class HiddenNest
{
    public int id;
    public int coopId;
    public float x, z;
    public float eggs;        // laid so far (whole eggs are what count)
    public int firstEggDay;   // spoils 14 days after the first egg
    public int sitterId;      // a hen sitting on it, 0 for none
}

// A visit booked with the Vet (L2f): a routine visit to a goat shed, a flock checkup at a coop, or an emergency call-out for every sick or hurt animal.
[Serializable]
public class VetCall
{
    public int kind;           // VetRules.RoutineVisit, FlockVisit or EmergencyVisit
    public int buildingId;     // the shed or coop; 0 for an emergency
    public double arriveHour;  // TimeManager.TotalHours it comes
}

[Serializable]
public class BirdOrder
{
    public int coopId;
    public int hens;
    public int roosters;
    public int arriveDay;
}

[Serializable]
public class LivestockState
{
    public List<BirdState> birds = new List<BirdState>();
    public List<BirdOrder> orders = new List<BirdOrder>();
    public int nextId = 1;
    public int raised;   // birds brought onto the homestead (the Journal's tally, L1d)
    public int lost;     // birds lost to neglect
    public int hatched;  // chicks hatched on the homestead (L1b)
    public int taken;    // birds taken for the table at the Processing Station (L1d)
    public List<GoatState> goats = new List<GoatState>();       // slice L2a
    public List<GoatOrder> goatOrders = new List<GoatOrder>();
    public int goatsRaised;
    public int goatsLost;
    public int goatsBorn;   // kids born on the homestead (L2b)
    public int goatsButchered; // goats taken for the table at the gambrel (L2e)
    public List<VetCall> vetCalls = new List<VetCall>(); // the Vet's bookings (L2f)
    public List<RabbitState> rabbits = new List<RabbitState>();       // slice L3
    public List<RabbitOrder> rabbitOrders = new List<RabbitOrder>();
    public int rabbitsRaised;
    public int rabbitsLost;
    public int rabbitsBorn;
    public int rabbitsButchered;
    public List<HiddenNest> hiddenNests = new List<HiddenNest>(); // free range (FR1)
}

// A rabbit (slice L3): its rabbitry, doe or buck, age, health, and her litter.
[Serializable]
public class RabbitState
{
    public int id;
    public int shedId;
    public bool buck;
    public int variant;
    public float ageDays;
    public float health = 1f;
    public bool born;          // born on the homestead
    public int motherId;       // a kit's mother: it nurses in her cage until weaned
    public float pregnantDays; // days she has carried her litter; 0 when open
    public int lastTriedDay = -1; // the day she was last put with the buck
    public int ailment;        // VetRules.None, Sick or Injured
    public float checkDays;    // days since the Vet's checkup
}

[Serializable]
public class RabbitOrder
{
    public int shedId;
    public int does;
    public int bucks;
    public int arriveDay;
}

[Serializable]
public class GoatState
{
    public int id;
    public int shedId;
    public bool buck;
    public int variant;
    public float ageDays;
    public float health = 1f;
    public bool born;        // born on the homestead (L2b)
    public int motherId;     // the doe a kid was born to (L2b): it drinks her milk until weaned
    public float pregnantDays; // days she has carried her kids; 0 when open (L2b)
    public bool lactating;   // in milk (L2b)
    public float daysInMilk;
    public float udderL;     // milk waiting to be milked
    public float milkFactor = 1f; // falls while her udder is left full; below 0.25 she dries off
    public float fullHours;  // how long her udder has stayed full
    public int onStand;      // the Milk Stand pile she is on, 0 when with the herd
    public int atGambrel;    // the Processing Station she is tied at, waiting to be butchered (L2e), 0 when with the herd
    public bool Away => onStand != 0 || atGambrel != 0;
    public float hoofDays;   // days since her hooves were trimmed (L2d)
    public int ailment;      // VetRules.None, Sick or Injured (L2f)
    public float vaxDays;    // days since her CDT vaccination (L2f); a kid is born needing its first
    public float wormDays;   // days since she was dewormed
    public float checkDays;  // days since the Vet's checkup
    public bool outside;     // out in its range on a free-range day (FR2); an old save loads with every goat in
    public bool escaped;     // loose outside the pen (L2d)
    public float escX, escZ; // where she is
}

[Serializable]
public class GoatOrder
{
    public int shedId;
    public int does;
    public int bucks;
    public int arriveDay;
}
