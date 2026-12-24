using System;
using System.Collections.Generic;

// One neighbour's request on the Trading Post board: what, how many, what it pays and its last day. Saved with the game (RequestBoardManager).
[Serializable]
public class BoardRequest
{
    public int id;
    public string itemId;
    public int count;
    public long payCents;
    public int postedDay;
    public int dueDay;      // the last day it can be filled
    public int neighbour;   // RequestRules.Neighbours index
    public int template;    // RequestRules.Pool index (its reason line)
}

public struct RequestTemplate
{
    public string itemId;
    public int min, max;
    public string reason;

    public RequestTemplate(string itemId, int min, int max, string reason)
    {
        this.itemId = itemId;
        this.min = min;
        this.max = max;
        this.reason = reason;
    }
}

// The Trading Post board's requests (docs/superpowers/specs/2026-12-23-request-board-design.md; Mike, 2026-12-23): 3 to 5 open at a time, each
// a neighbour wanting something the player can make, paying 1.3 to 1.6 times its market price, open for 3 to 7 days, no penalty if missed.
// Engine-free so tests cover it; RequestBoardManager keeps the board and fills requests.
public static class RequestRules
{
    public const int MinOpen = 3, MaxOpen = 5, MinDays = 3, MaxDays = 7;
    public const double MinMul = 1.3, MaxMul = 1.6;
    public const long MinPayCents = 500;
    public const double PostChance = 0.5;   // a new request on a morning when 3 or 4 are open

    // Invented neighbours (no real people).
    public static readonly string[] Neighbours =
    {
        "Ruth Ann Pickering", "Earl Vance", "Dolores Kincaid", "Walt Ashby",
        "June Hollister", "Amos Tate", "Bea Whitcomb", "Lyle Danforth",
    };

    // Goods any homestead has from the first days: always fair game. (Cordage was in the plan, but the market doesn't buy it back, so sticks
    // stand in for it.)
    public static readonly string[] StarterItems = { "firewood", "logs", "stone", SupplyRules.BranchesId, SupplyRules.SticksId };

    public static readonly RequestTemplate[] Pool =
    {
        new RequestTemplate("firewood", 8, 20, "The cold snuck up on us and the woodbox is empty."),
        new RequestTemplate("logs", 4, 10, "Putting up a lean-to for the mule before the weather turns."),
        new RequestTemplate("stone", 10, 25, "My well curb is crumbling and needs rebuilding."),
        new RequestTemplate(SupplyRules.BranchesId, 10, 25, "Weaving a fence around the kitchen garden."),
        new RequestTemplate(SupplyRules.SticksId, 15, 30, "Kindling for the smokehouse, and plenty of it."),
        new RequestTemplate("chicken_eggs", 12, 24, "My hens quit laying and there's a cake to bake for Sunday."),
        new RequestTemplate("goat_milk", 4, 10, "The baby won't take cow's milk."),
        new RequestTemplate(DairyRules.CheeseId, 2, 5, "Hosting the church supper this week."),
        new RequestTemplate(DairyRules.ButterId, 2, 6, "Pie season, and I'm clean out of butter."),
        new RequestTemplate(MetalRules.CharcoalId, 10, 25, "The forge eats charcoal faster than I can burn it."),
        new RequestTemplate(PotashRules.PotashId, 3, 8, "Making a batch of soap for the winter."),
        new RequestTemplate(MapleRules.SyrupId, 2, 5, "Pancakes for the whole family reunion."),
        new RequestTemplate("deer_hide", 1, 3, "Need hides for a new pair of work gloves."),
        new RequestTemplate(TanningVatRules.LeatherId, 1, 3, "The harness broke and needs mending."),
        new RequestTemplate(PotteryRules.FiredPotId, 1, 3, "Canning time, and my crocks are all full."),
        new RequestTemplate(WorkshopRules.StoolId, 1, 2, "Company coming and not enough seats."),
        new RequestTemplate(SmokeRules.SmokedMeatId, 3, 8, "Stocking up for a long hunting trip."),
        new RequestTemplate(DryingRules.DriedApplesId, 3, 8, "Fried apple pies for the fall festival."),
        new RequestTemplate("tomato", 6, 15, "Putting up sauce before the frost."),
        new RequestTemplate("carrot", 6, 15, "A big pot of stew for the threshing crew."),
        new RequestTemplate("squash", 3, 8, "My garden got the borers this year."),
        new RequestTemplate("blackberries", 6, 15, "Jam for the county fair."),
        new RequestTemplate("walnuts", 10, 25, "Black walnut cake is the only one Grandpa eats."),
        new RequestTemplate("catfish", 3, 6, "Friday fish fry at the grange hall."),
    };

    // The market's base price for one unit (MarketCatalog), or 0 when the market doesn't buy it.
    public static long BaseSellCents(string itemId)
    {
        foreach (MarketRow row in MarketCatalog.Rows)
            if (row.itemId == itemId)
                return row.kind == MarketKind.Bought ? row.baseCents : row.sellCents;
        return 0;
    }

    // Whole dollars, at least $5.
    public static long Pay(long unitSellCents, int count, double mul)
    {
        double dollars = Math.Round(unitSellCents * (double)count * mul / 100.0, MidpointRounding.AwayFromZero);
        return Math.Max(MinPayCents, (long)dollars * 100L);
    }

    public static bool Eligible(RequestTemplate t, ICollection<string> seen) =>
        Array.IndexOf(StarterItems, t.itemId) >= 0 || (seen != null && seen.Contains(t.itemId));

    // What stays up today: a request is open through its last day.
    public static List<BoardRequest> Expire(List<BoardRequest> open, int today)
    {
        var keep = new List<BoardRequest>();
        if (open != null)
            foreach (BoardRequest r in open)
                if (r != null && r.dueDay >= today)
                    keep.Add(r);
        return keep;
    }

    // How many new requests go up this morning: up to 3 always, a 50% chance of one more while fewer than 5 are open.
    public static int NewPostsToday(Random rng, int openCount)
    {
        if (openCount < MinOpen)
            return MinOpen - openCount;
        if (openCount >= MaxOpen)
            return 0;
        return rng.NextDouble() < PostChance ? 1 : 0;
    }

    // One new request, or null when nothing eligible is left (no item already on the board, the market must pay for it).
    public static BoardRequest Post(Random rng, IList<BoardRequest> open, ICollection<string> seen, Func<string, long> unitSell, int today, ref int nextId)
    {
        var choices = new List<int>();
        for (int i = 0; i < Pool.Length; i++)
        {
            RequestTemplate t = Pool[i];
            if (!Eligible(t, seen) || unitSell(t.itemId) <= 0)
                continue;
            bool taken = false;
            if (open != null)
                foreach (BoardRequest r in open)
                    if (r.itemId == t.itemId)
                        taken = true;
            if (!taken)
                choices.Add(i);
        }
        if (choices.Count == 0)
            return null;

        int index = choices[rng.Next(choices.Count)];
        RequestTemplate pick = Pool[index];
        int count = rng.Next(pick.min, pick.max + 1);
        double mul = MinMul + rng.NextDouble() * (MaxMul - MinMul);
        return new BoardRequest
        {
            id = nextId++,
            itemId = pick.itemId,
            count = count,
            payCents = Pay(unitSell(pick.itemId), count, mul),
            postedDay = today,
            dueDay = today + rng.Next(MinDays, MaxDays + 1),
            neighbour = rng.Next(Neighbours.Length),
            template = index,
        };
    }

    // The row's two lines: who and why, then what, the pay and the days left.
    public static string Line(BoardRequest r, int today, Func<string, string> displayName)
    {
        string who = r.neighbour >= 0 && r.neighbour < Neighbours.Length ? Neighbours[r.neighbour] : "A neighbour";
        string why = r.template >= 0 && r.template < Pool.Length ? Pool[r.template].reason : "";
        int left = r.dueDay - today + 1;
        string days = left <= 1 ? "last day" : $"{left} days left";
        return $"{who}: {why}\nWants {r.count} {displayName(r.itemId)}  ·  pays {Money.Format(r.payCents)}  ·  {days}";
    }
}
