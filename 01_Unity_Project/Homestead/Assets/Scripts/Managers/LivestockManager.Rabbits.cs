using System.Collections.Generic;
using UnityEngine;

// Slice L3 (Mike, 2026-12-01; RabbitRules has the numbers and the words): the rabbits' side of the animals' hour, kept in its own file. Every rabbit lives in a
// Rabbitry (its own numbers are on the rabbitry's pile, see Rabbitry). Saved with the birds and goats in "livestock" (rabbits, rabbitOrders and the tallies).
public partial class LivestockManager
{
    // --- The rabbits ---

    public List<RabbitState> RabbitsIn(int shedId) => state.rabbits.FindAll(r => r.shedId == shedId);
    public int RabbitsWeaned(int shedId) => state.rabbits.FindAll(r => r.shedId == shedId && !RabbitRules.IsKit(r.ageDays)).Count;
    public RabbitState RabbitById(int id) => state.rabbits.Find(r => r.id == id);

    public int RabbitsOnTheWay(int shedId)
    {
        int n = 0;
        foreach (RabbitOrder order in state.rabbitOrders)
            if (order.shedId == shedId)
                n += order.does + order.bucks;
        return n;
    }

    // Her kits still on her (unweaned).
    public List<RabbitState> KitsOf(RabbitState doe) => doe == null ? new List<RabbitState>() : state.rabbits.FindAll(r => r.motherId == doe.id && RabbitRules.IsKit(r.ageDays));

    // The age of her youngest unweaned kit, or -1 with none.
    public float YoungestKitDays(RabbitState doe)
    {
        float youngest = -1f;
        foreach (RabbitState k in KitsOf(doe))
            if (youngest < 0f || k.ageDays < youngest)
                youngest = k.ageDays;
        return youngest;
    }

    public bool OrderRabbits(WoodPileState shed, int does, int bucks, long cents, out string message)
    {
        TradingPost post = TradingPost.Instance;
        if (shed == null || shed.kind != PileKind.Rabbitry)
        {
            message = RabbitRules.NoShed;
            return false;
        }
        if (!RabbitRules.Fits(RabbitsWeaned(shed.id), RabbitsOnTheWay(shed.id), does + bucks))
        {
            message = $"No room - the rabbitry has {RabbitRules.Capacity} cages.";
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
        state.rabbitOrders.Add(new RabbitOrder { shedId = shed.id, does = does, bucks = bucks, arriveDay = Today + 1 });
        message = RabbitRules.Ordered(does, bucks);
        if (JournalManager.Instance != null)
            JournalManager.Instance.NoteHappening(KnowHowRules.Happening.RabbitsKept);
        Changed?.Invoke();
        return true;
    }

    // Why this rabbit can't leave the rabbitry (sold or butchered), or null.
    string CantLeave(RabbitState r)
    {
        if (r == null || !state.rabbits.Contains(r))
            return "That rabbit is gone.";
        if (RabbitRules.IsKit(r.ageDays))
            return RabbitButcherRules.NotAKit;
        float youngest = YoungestKitDays(r);
        if (youngest >= 0f && youngest < RabbitRules.FreeDoeDays)
            return RabbitButcherRules.NursingDoe;
        return null;
    }

    // Sells a weaned rabbit to the Trading Post as breeding stock, from the rabbitry screen. Her older kits are weaned early.
    public bool SellRabbit(RabbitState r, out string message)
    {
        message = CantLeave(r);
        if (message != null)
            return false;
        long cents = RabbitRules.SellCents(r.buck, r.ageDays);
        LeaveRabbitry(r);
        if (TradingPost.Instance != null)
        {
            if (LedgerManager.Instance != null)
                LedgerManager.Instance.Record(LedgerCategory.SalesFarm, cents); // before the cash changes
            TradingPost.Instance.ResetMoney(Money.Add(TradingPost.Instance.Cents, cents));
        }
        message = $"Sold a {RabbitRules.RabbitName(r.buck, r.ageDays).ToLowerInvariant()} for {Money.Format(cents)}.";
        RedrawRabbitry(r.shedId);
        Changed?.Invoke();
        return true;
    }

    void LeaveRabbitry(RabbitState r)
    {
        state.rabbits.Remove(r);
        foreach (RabbitState k in state.rabbits)
            if (k.motherId == r.id && RabbitRules.IsKit(k.ageDays))
                k.ageDays = RabbitRules.WeanDays; // weaned early
    }

    // The rabbitry screen's "Butcher" (L3c): the rabbit goes to a free Processing Station and leaves the rabbitry.
    public bool TakeRabbitForProcessing(RabbitState r, out string message)
    {
        message = CantLeave(r);
        if (message != null)
            return false;
        WoodPileState shed = FindRabbitry(r.shedId);
        WoodPileState station = ProcessingStation.FreeStation(shed != null ? shed.position : Vector3.zero);
        if (station == null)
        {
            message = ProcessingStation.AnyStation() ? ProcessingRules.StationBusy : ProcessingRules.NoStation;
            return false;
        }
        LeaveRabbitry(r);
        state.rabbitsButchered++;
        ProcessingStation.ReceiveRabbit(station, r.buck, r.ageDays);
        message = RabbitButcherRules.Sent(r.buck, r.ageDays);
        RedrawRabbitry(r.shedId);
        Changed?.Invoke();
        return true;
    }

    // The rabbitry screen's "Breed her": put the chosen doe in with the buck.
    public bool BreedRabbit(RabbitState doe, out string message)
    {
        if (doe == null || !state.rabbits.Contains(doe))
        {
            message = "That rabbit is gone.";
            return false;
        }
        WoodPileState shed = FindRabbitry(doe.shedId);
        bool buckHere = state.rabbits.Exists(r => r.shedId == doe.shedId && r.buck && RabbitRules.IsGrown(r.ageDays) && r.health >= RabbitRules.SickBelow && r.ailment == VetRules.None);
        message = RabbitRules.BreedRefusal(doe.buck, doe.ageDays, doe.ailment != VetRules.None ? 0f : doe.health, shed != null ? shed.cropDamage : 0f, doe.pregnantDays, YoungestKitDays(doe), buckHere, doe.lastTriedDay, Today);
        if (message != null)
            return false;
        doe.lastTriedDay = Today;
        int month = TimeManager.Instance != null ? TimeManager.Instance.MonthOfYear : 0;
        bool took = Random.value < RabbitRules.TakeChanceIn(month);
        if (took)
            doe.pregnantDays = 1f / 24f;
        message = RabbitRules.Bred(took);
        if (JournalManager.Instance != null)
            JournalManager.Instance.NoteHappening(KnowHowRules.Happening.RabbitsBred);
        Changed?.Invoke();
        return took;
    }

    // The rabbitry screen's Treat button: a Wound Kit or Livestock Medicine from the pack.
    public bool TreatRabbit(RabbitState r, out string message)
    {
        string kit = r != null ? VetRules.BirdKit(r.ailment) : null;
        InventoryManager inv = InventoryManager.Instance;
        if (kit == null)
        {
            message = "That rabbit is well.";
            return false;
        }
        if (inv == null || inv.Player.Count(kit) <= 0)
        {
            message = kit == VetRules.WoundKitId ? "You need a Wound Kit (Trading Post), or call the Vet." : "You need Livestock Medicine (Trading Post), or call the Vet.";
            return false;
        }
        inv.RemoveFromPlayer(kit, 1);
        r.ailment = VetRules.None;
        message = kit == VetRules.WoundKitId ? "Wound cleaned and dressed: it will mend now." : "Medicine given: it will mend now.";
        if (JournalManager.Instance != null)
            JournalManager.Instance.NoteHappening(KnowHowRules.Happening.AnimalAiling);
        Changed?.Invoke();
        return true;
    }

    void RabbitVetVisit(int shedId)
    {
        List<RabbitState> seen = RabbitsIn(shedId);
        int treated = 0;
        foreach (RabbitState r in seen)
        {
            r.checkDays = 0f;
            if (r.ailment != VetRules.None) { r.ailment = VetRules.None; treated++; }
        }
        ToolStatus.Banner(VetRules.RabbitsDone(seen.Count, treated), 8f, "vet");
        RedrawRabbitry(shedId);
    }

    void AddRabbit(int shedId, bool buck, bool born = false, int motherId = 0)
    {
        state.rabbits.Add(new RabbitState
        {
            id = state.nextId++,
            shedId = shedId,
            buck = buck,
            variant = Random.Range(0, 3),
            ageDays = born ? 0f : RabbitRules.StartAgeDays,
            health = 1f,
            born = born,
            motherId = motherId,
        });
        state.rabbitsRaised++;
    }

    void AilRabbit(RabbitState r, int ailment, string said)
    {
        r.ailment = ailment;
        ToolStatus.Banner(said, 10f, "vet");
        if (JournalManager.Instance != null)
        {
            JournalManager.Instance.AddNote(ailment == VetRules.Sick ? "A rabbit is sick" : "A rabbit is hurt", said);
            JournalManager.Instance.NoteHappening(KnowHowRules.Happening.AnimalAiling);
        }
    }

    public static WoodPileState FindRabbitry(int id)
    {
        if (WoodManager.Instance == null)
            return null;
        foreach (WoodPileState pile in WoodManager.Instance.Piles)
            if (pile.id == id && pile.kind == PileKind.Rabbitry)
                return pile;
        return null;
    }

    static void RedrawRabbitry(int shedId)
    {
        WoodPileState shed = FindRabbitry(shedId);
        if (shed != null && WoodManager.Instance != null)
            WoodManager.Instance.NotifyChanged(shed);
    }

    // --- The hour ---

    void RabbitHour(WoodManager wood, int day, int hourOfDay, int season)
    {
        for (int i = state.rabbitOrders.Count - 1; i >= 0; i--)
        {
            RabbitOrder order = state.rabbitOrders[i];
            if (day < order.arriveDay || (day == order.arriveDay && hourOfDay < RabbitRules.ArriveHour))
                continue;
            state.rabbitOrders.RemoveAt(i);
            WoodPileState shed = FindRabbitry(order.shedId);
            if (shed == null)
            {
                long cents = order.does * RabbitRules.DoeCents + order.bucks * RabbitRules.BuckCents;
                if (TradingPost.Instance != null)
                    TradingPost.Instance.ResetMoney(Money.Add(TradingPost.Instance.Cents, cents));
                ToolStatus.Banner(RabbitRules.Refunded, 8f, "rabbits");
                continue;
            }
            for (int d = 0; d < order.does; d++)
                AddRabbit(shed.id, false);
            for (int b = 0; b < order.bucks; b++)
                AddRabbit(shed.id, true);
            ToolStatus.Banner(RabbitRules.Arrived(order.does, order.bucks), 8f, "rabbits");
            RedrawRabbitry(shed.id);
        }

        float tempC = WeatherManager.Instance != null ? WeatherManager.Instance.TemperatureC : 15f;
        int month = TimeManager.Instance != null ? TimeManager.Instance.MonthOfYear : 0;
        var dead = new List<RabbitState>();
        foreach (WoodPileState shed in wood.Piles)
        {
            if (shed.kind != PileKind.Rabbitry)
                continue;
            if (hourOfDay % 6 == 0)
                Rabbitry.RefreshRun(shed);
            float area = Rabbitry.RunArea(shed);
            float grass = RabbitRules.GrassAfter(Rabbitry.GrassKg(shed), area, season, 1f);
            List<RabbitState> rabbits = RabbitsIn(shed.id);
            bool doorShut = Rabbitry.DoorShut(shed);
            bool grazing = RabbitRules.Grazing(hourOfDay, doorShut, area);
            float feedNeed = 0f, waterNeed = 0f;
            int weaned = 0;
            foreach (RabbitState r in rabbits)
            {
                bool nursing = KitsOf(r).Count > 0;
                feedNeed += RabbitRules.FeedKgPerDay(r.ageDays, nursing) / 24f;
                waterNeed += RabbitRules.WaterLPerDay(r.ageDays, nursing) / 24f;
                if (!RabbitRules.IsKit(r.ageDays))
                    weaned++;
            }
            float hay = Rabbitry.HayKg(shed), pellets = Rabbitry.PelletsKg(shed), greens = Rabbitry.GreensKg(shed);
            bool fed = RabbitRules.Eat(feedNeed, grazing, ref grass, ref greens, ref pellets, ref hay);
            float water = Rabbitry.WaterL(shed);
            bool watered = water >= waterNeed;
            Rabbitry.Set(shed, hay, pellets, greens, Mathf.Max(0f, water - waterNeed), grass);
            float neglect = weaned > 0 ? RabbitRules.NeglectAfter(shed.cropDamage, fed, watered, 1f) : 0f;
            shed.cropDamage = neglect;
            shed.soilSpent = RabbitRules.ManureAfter(Rabbitry.TrayKg(shed), weaned, 1f);
            bool trayFull = RabbitRules.TrayFull(Rabbitry.TrayKg(shed));

            // Heat: a warning once a day, and heatstroke for rabbits out in the run or with no water.
            float heat = RabbitRules.HeatChance(tempC, grazing, Rabbitry.WaterL(shed) > 0.5f);
            if (heat > 0f && rabbits.Count > 0 && shed.jobCount != day)
            {
                shed.jobCount = day;
                ToolStatus.Banner(RabbitRules.HotWarning, 8f, "rabbits");
            }

            var kindling = new List<RabbitState>();
            foreach (RabbitState r in rabbits)
            {
                r.ageDays += 1f / 24f;
                r.checkDays += 1f / 24f;
                r.health = VetRules.HealthAfter(r.health, r.ailment, true, RabbitRules.HealthAfter(r.health, neglect, 1f));
                string name = RabbitRules.RabbitName(r.buck, r.ageDays);
                if (r.ailment == VetRules.None && r.health > 0f)
                {
                    if (hourOfDay == VetRules.SickRollHour && Random.value < RabbitRules.SickChance(r.checkDays, trayFull))
                        AilRabbit(r, VetRules.Sick, RabbitRules.FellIll(name));
                    else if (heat > 0f && !RabbitRules.IsKit(r.ageDays) && Random.value < heat)
                        AilRabbit(r, VetRules.Sick, RabbitRules.Heatstroke(name));
                }
                if (r.health <= 0f)
                {
                    dead.Add(r);
                    continue;
                }
                if (r.pregnantDays > 0f)
                {
                    r.pregnantDays += 1f / 24f;
                    if (r.pregnantDays >= RabbitRules.GestationDays)
                        kindling.Add(r);
                }
            }
            foreach (RabbitState doe in kindling)
            {
                int kits = RabbitRules.LitterSize(Random.value, RabbitRules.DeepWinter(month));
                for (int k = 0; k < kits; k++)
                    AddRabbit(shed.id, Random.value < 0.5f, true, doe.id);
                state.rabbitsBorn += kits;
                doe.pregnantDays = 0f;
                ToolStatus.Banner(RabbitRules.Kindled(kits), 10f, "rabbits");
                if (JournalManager.Instance != null)
                {
                    JournalManager.Instance.AddNote("Kits born", RabbitRules.Kindled(kits));
                    JournalManager.Instance.NoteHappening(KnowHowRules.Happening.RabbitsBred);
                }
                RedrawRabbitry(shed.id);
            }
            RabbitRaider(shed, rabbits, hourOfDay);
        }
        foreach (RabbitState r in dead)
        {
            if (!state.rabbits.Contains(r))
                continue;
            state.rabbits.Remove(r);
            state.rabbitsLost++;
            string died = r.ailment != VetRules.None ? VetRules.Died(RabbitRules.RabbitName(r.buck, r.ageDays), r.ailment) : RabbitRules.Died(r.buck);
            ToolStatus.Banner(died, 8f, "rabbits");
            if (JournalManager.Instance != null)
                JournalManager.Instance.AddNote("A rabbit died", died);
            Orphans(r);
            RedrawRabbitry(r.shedId);
        }
    }

    // Her kits when she dies: the youngest die with her, the older ones are weaned early.
    void Orphans(RabbitState mother)
    {
        int lost = 0;
        foreach (RabbitState k in state.rabbits.FindAll(x => x.motherId == mother.id && RabbitRules.IsKit(x.ageDays)))
        {
            if (k.ageDays < RabbitRules.OrphanDays)
            {
                state.rabbits.Remove(k);
                state.rabbitsLost++;
                lost++;
            }
            else
                k.ageDays = RabbitRules.WeanDays;
        }
        if (lost > 0)
            ToolStatus.Banner(RabbitRules.Orphaned(lost), 8f, "rabbits");
    }

    // A fox or raccoon (rolled at 9 p.m., coming at its hour): a shut door keeps it out.
    void RabbitRaider(WoodPileState shed, List<RabbitState> rabbits, int hourOfDay)
    {
        int hour = shed.picksTaken - 1;
        if (hourOfDay == RabbitRules.RaiderRollHour)
        {
            shed.picksTaken = rabbits.Count > 0 && Random.value < RabbitRules.RaiderChancePerNight
                ? Random.Range(RabbitRules.RaiderEarliest, RabbitRules.RaiderLatest + 1) + 1 : 0;
            return;
        }
        if (hour < 0 || hourOfDay != hour % 24)
            return;
        shed.picksTaken = 0;
        if (Rabbitry.DoorShut(shed))
            return;
        List<RabbitState> here = rabbits.FindAll(r => r.health > 0f && state.rabbits.Contains(r));
        List<RabbitState> prey = here.FindAll(r => RabbitRules.IsKit(r.ageDays));
        if (prey.Count == 0)
            prey = here.FindAll(r => !RabbitRules.IsGrown(r.ageDays));
        if (prey.Count == 0 && Random.value < RabbitRules.RaiderTakesGrown)
            prey = here;
        if (prey.Count == 0)
            return;
        RabbitState taken = prey[Random.Range(0, prey.Count)];
        string by = RabbitRules.Raider(Random.value);
        string name = RabbitRules.RabbitName(taken.buck, taken.ageDays);
        if (!RabbitRules.IsKit(taken.ageDays) && taken.ailment != VetRules.Injured && Random.value < VetRules.InjureInsteadChance)
        {
            AilRabbit(taken, VetRules.Injured, VetRules.Hurt(name, by));
            RedrawRabbitry(shed.id);
            return;
        }
        state.rabbits.Remove(taken);
        state.rabbitsLost++;
        Orphans(taken);
        string said = RabbitRules.RaiderTook(by, name);
        ToolStatus.Banner(said, 10f, by == "fox" ? "fox" : "rabbits");
        if (JournalManager.Instance != null)
        {
            JournalManager.Instance.AddNote($"A {by} at the rabbitry", said);
            JournalManager.Instance.NoteHappening(KnowHowRules.Happening.RabbitsKept);
        }
        RedrawRabbitry(shed.id);
    }
}
