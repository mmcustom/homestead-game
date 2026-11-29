using System;
using System.Collections.Generic;
using UnityEngine;

// Slice L1a (Mike, 2026-11-28; Farming_and_Livestock.md; ChickenRules has the numbers and the words): the animals' hour. Created at start-up like the Power
// Manager; saved in its own file, "livestock" (Unity_Architecture.md). It keeps every bird (its coop, hen or rooster, look, age and health) and the orders
// on their way. The coop's own numbers (feed, water, eggs, neglect) are saved on the coop's pile (ChickenCoop: soilMoisture feed kg, jobHours water L, jobCount eggs,
// chillDays the part-laid egg, cropDamage the hours without feed or water), so they go with it.
// Every game hour: each coop's birds eat and drink, the hens lay by the season, and a coop gone without feed or water stops laying, then sickens, then loses birds.
// Catching up after sleep or a long absence runs the hours one by one (at most 60 days).
public class LivestockManager : MonoBehaviour, ISaveable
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
            RunHour(lastHour);
        }
        if (steps > 0)
            Changed?.Invoke();
    }

    void RunHour(long hour)
    {
        WoodManager wood = WoodManager.Instance;
        int day = (int)(hour / 24);
        int hourOfDay = (int)(hour % 24);
        int season = TimeManager.Instance != null ? (int)TimeManager.Instance.CurrentSeason : 0;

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
            int eaters = birds.FindAll(b => ChickenRules.Eats(b.ageDays)).Count; // a chick is kept by its mother (L1b)
            float feedNeed = ChickenRules.FeedKgPerBirdDay / 24f * eaters;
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
                bird.health = ChickenRules.HealthAfter(bird.health, neglect, 1f);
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
                    eggs += ChickenRules.EggsPerHenDay(season) / 24f;
            }
            ChickenCoop.AddEggs(coop, eggs);
            Brood(coop, birds, season, hourOfDay);
            Predators(coop, birds, hourOfDay);
        }
        foreach (BirdState bird in dead)
        {
            state.birds.Remove(bird);
            state.lost++;
            ToolStatus.Banner(ChickenRules.Died(bird.rooster), 8f, "chickens");
            if (JournalManager.Instance != null)
                JournalManager.Instance.AddNote(bird.rooster ? "A rooster died" : "A hen died", ChickenRules.Died(bird.rooster));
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
            if (!ChickenCoop.DoorShut(coop) && birds.Count > 0)
            {
                bool sent = FoxSeen(coop) && WildlifeManager.Instance != null && WildlifeManager.Instance.SendRaider("fox", coop);
                if (!sent)
                    TakeBird(coop, true);
            }
        }

        if (hourOfDay == ChickenRules.HawkRollHour)
        {
            bool rooster = birds.Exists(b => b.rooster && ChickenRules.IsGrown(b.ageDays));
            float chance = ChickenRules.HawkChance(ChickenCoop.HasNetting(coop), false, rooster);
            coop.digProgress = UnityEngine.Random.value < chance ? UnityEngine.Random.Range(ChickenRules.HawkEarliest, ChickenRules.HawkLatest + 1) : 0f;
        }
        else if (coop.digProgress > 0f && hourOfDay == (int)coop.digProgress)
        {
            coop.digProgress = 0f;
            if (!ChickenCoop.DoorShut(coop) && !ChickenCoop.HasNetting(coop))
                TakeBird(coop, false);
        }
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
    public void TakeBird(WoodPileState coop, bool fox)
    {
        List<BirdState> birds = BirdsIn(coop.id);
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
        state.birds.Remove(taken);
        state.lost++;
        string name = ChickenRules.BirdName(taken.rooster, taken.ageDays).ToLowerInvariant();
        string said = fox ? ChickenRules.FoxTook(name) : ChickenRules.HawkTook(name);
        ToolStatus.Banner(said, 10f, fox ? "fox" : "hawk");
        if (JournalManager.Instance != null)
        {
            JournalManager.Instance.AddNote(fox ? "A fox at the coop" : "A hawk over the run", said);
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
        Changed?.Invoke();
    }

    public void RestoreState(LivestockState data)
    {
        state = data ?? new LivestockState();
        if (state.birds == null)
            state.birds = new List<BirdState>();
        if (state.orders == null)
            state.orders = new List<BirdOrder>();
        if (state.nextId < 1)
            state.nextId = 1;
        lastHour = -1;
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
}
