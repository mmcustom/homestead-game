using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

// The Trading Post board's requests (docs/superpowers/specs/2026-12-23-request-board-design.md; Mike, 2026-12-23): neighbours ask for things you
// can make, pay over the market for them, and take the request down when its days run out.
public class RequestBoardTests
{
    static string SourceText(string relative) => File.ReadAllText(Path.Combine(Application.dataPath, relative)).Replace("\r\n", "\n");

    static readonly System.Func<string, long> Dollar = id => 100;

    // --- Task 1: the rules ---

    [Test]
    public void TheNumbersMatchTheSpec()
    {
        Assert.That(RequestRules.MinOpen, Is.EqualTo(3));
        Assert.That(RequestRules.MaxOpen, Is.EqualTo(5));
        Assert.That(RequestRules.MinDays, Is.EqualTo(3));
        Assert.That(RequestRules.MaxDays, Is.EqualTo(7));
        Assert.That(RequestRules.Neighbours.Length, Is.EqualTo(8));
        Assert.That(RequestRules.Neighbours.Distinct().Count(), Is.EqualTo(8));
    }

    [Test]
    public void PayIsWholeDollarsAndAtLeastFive()
    {
        Assert.That(RequestRules.Pay(100, 3, 1.5), Is.EqualTo(500), "$4.50 rounds, then the $5 floor");
        Assert.That(RequestRules.Pay(1000, 4, 1.3), Is.EqualTo(5200));
        Assert.That(RequestRules.Pay(250, 10, 1.6) % 100, Is.EqualTo(0));
    }

    [Test]
    public void StarterGoodsAreAlwaysEligibleOtherGoodsOnceSeen()
    {
        RequestTemplate firewood = RequestRules.Pool.First(t => t.itemId == "firewood");
        RequestTemplate eggs = RequestRules.Pool.First(t => t.itemId == "chicken_eggs");
        var seen = new HashSet<string>();
        Assert.That(RequestRules.Eligible(firewood, seen), Is.True);
        Assert.That(RequestRules.Eligible(eggs, seen), Is.False);
        seen.Add("chicken_eggs");
        Assert.That(RequestRules.Eligible(eggs, seen), Is.True);
    }

    [Test]
    public void ARequestComesDownAfterItsLastDay()
    {
        var open = new List<BoardRequest> { new BoardRequest { id = 1, dueDay = 10 }, new BoardRequest { id = 2, dueDay = 12 } };
        Assert.That(RequestRules.Expire(open, 10).Select(r => r.id), Is.EquivalentTo(new[] { 1, 2 }), "the due day itself is still open");
        Assert.That(RequestRules.Expire(open, 11).Select(r => r.id), Is.EquivalentTo(new[] { 2 }));
        Assert.That(RequestRules.Expire(open, 30), Is.Empty, "several days skipped by sleep");
    }

    [Test]
    public void APostIsNewWithinTheRangesAndNeverRepeatsAnOpenItem()
    {
        var rng = new System.Random(7);
        var open = new List<BoardRequest>();
        var seen = new HashSet<string>();
        int nextId = 1;
        for (int i = 0; i < RequestRules.StarterItems.Length; i++)
        {
            BoardRequest r = RequestRules.Post(rng, open, seen, Dollar, 20, ref nextId);
            Assert.That(r, Is.Not.Null);
            Assert.That(open.Any(o => o.itemId == r.itemId), Is.False, "no two open requests share an item");
            Assert.That(r.dueDay - 20, Is.InRange(3, 7));
            Assert.That(r.neighbour, Is.InRange(0, 7));
            RequestTemplate t = RequestRules.Pool[r.template];
            Assert.That(r.itemId, Is.EqualTo(t.itemId));
            Assert.That(r.count, Is.InRange(t.min, t.max));
            Assert.That(r.payCents, Is.InRange(RequestRules.Pay(100, r.count, 1.3), RequestRules.Pay(100, r.count, 1.6)));
            open.Add(r);
        }
        Assert.That(RequestRules.Post(rng, open, seen, Dollar, 20, ref nextId), Is.Null, "nothing eligible left: no post, no throw");
        Assert.That(nextId, Is.EqualTo(RequestRules.StarterItems.Length + 1));
    }

    [Test]
    public void AnItemTheMarketWontPayForIsNeverRequested()
    {
        int nextId = 1;
        Assert.That(RequestRules.Post(new System.Random(1), new List<BoardRequest>(), new HashSet<string>(), id => 0, 0, ref nextId), Is.Null);
    }

    [Test]
    public void TheBoardTopsUpToThreeAndStopsAtFive()
    {
        var rng = new System.Random(3);
        Assert.That(RequestRules.NewPostsToday(rng, 0), Is.EqualTo(3));
        Assert.That(RequestRules.NewPostsToday(rng, 2), Is.EqualTo(1));
        Assert.That(RequestRules.NewPostsToday(rng, 5), Is.EqualTo(0));
        for (int i = 0; i < 50; i++)
            Assert.That(RequestRules.NewPostsToday(rng, 4), Is.InRange(0, 1));
    }

    [Test]
    public void EveryPoolItemIsOneTheMarketBuys()
    {
        foreach (RequestTemplate t in RequestRules.Pool)
        {
            Assert.That(RequestRules.BaseSellCents(t.itemId), Is.GreaterThan(0), t.itemId);
            Assert.That(t.min, Is.GreaterThan(0), t.itemId);
            Assert.That(t.max, Is.GreaterThanOrEqualTo(t.min), t.itemId);
            Assert.That(string.IsNullOrEmpty(t.reason), Is.False, t.itemId);
        }
        foreach (string id in RequestRules.StarterItems)
            Assert.That(RequestRules.Pool.Any(t => t.itemId == id), Is.True, id + " has a template");
        Assert.That(RequestRules.Pool.Length, Is.GreaterThanOrEqualTo(20));
    }

    [Test]
    public void TheRowNamesTheNeighbourWhatAndPay()
    {
        var r = new BoardRequest { itemId = "firewood", count = 12, payCents = 4500, dueDay = 13, neighbour = 0, template = RequestRules.Pool.ToList().FindIndex(t => t.itemId == "firewood") };
        string line = RequestRules.Line(r, 10, id => "Firewood");
        StringAssert.Contains(RequestRules.Neighbours[0], line);
        StringAssert.Contains("12 Firewood", line);
        StringAssert.Contains("$45", line);
        StringAssert.Contains("4 days left", line, "the due day counts");
        Assert.That(RequestRules.Line(new BoardRequest { itemId = "firewood", count = 1, payCents = 500, dueDay = 10, template = r.template }, 10, id => "Firewood"), Does.Contain("last day"));
    }

    // --- Task 2: the board, saved with the game ---

    [Test]
    public void TheBoardIsSavedAndResetForEachGame()
    {
        string board = SourceText("Scripts/Managers/RequestBoardManager.cs");
        Assert.That(board, Does.Contain("string ISaveable.SaveFile => \"player\";"));
        Assert.That(board, Does.Contain("string ISaveable.SaveKey => \"requests\";"));
        Assert.That(SourceText("Scripts/Managers/GameManager.cs"), Does.Contain("RequestBoardManager.Instance.ResetForNewGame();"),
                    "reset with the other managers: a new game, and a save from before the board, start with three starter requests");
        Assert.That(board, Does.Contain("RequestRules.Expire(open, today)"));
        Assert.That(board, Does.Contain("TimeManager.Instance.DayChanged += OnDayChanged;"));
    }

    [Test]
    public void FillTakesThePackFirstThenTheStoresAndPays()
    {
        string board = SourceText("Scripts/Managers/RequestBoardManager.cs");
        int pack = board.IndexOf("InventoryManager.Instance.RemoveFromPlayer(r.itemId, r.count)");
        int stores = board.IndexOf("WoodManager.Instance.TakeFromStores(r.itemId, r.count - taken)");
        Assert.That(pack, Is.GreaterThanOrEqualTo(0));
        Assert.That(stores, Is.GreaterThan(pack), "the pack first");
        Assert.That(board, Does.Contain("TradingPost.Instance.EarnFromRequest(r.itemId, r.count, r.payCents);"));
        string post = SourceText("Scripts/Managers/TradingPost.cs");
        Assert.That(post, Does.Contain("LedgerManager.Instance.RecordSale(LedgerCategories.ForSale(row.group), itemId, units, cents);"),
                    "request money is the item's sales income in the ledger (no new category: income is the first eight ids)");
    }

    [Test]
    public void WhatPassesThroughThePackCountsAsSeen()
    {
        string board = SourceText("Scripts/Managers/RequestBoardManager.cs");
        Assert.That(board, Does.Contain("pack.ItemsAdded += OnItemsAdded;"));
        Assert.That(board, Does.Contain("seen.Add(itemId);"));
    }

    // --- Task 3: the Board view on the Trading Post screen ---

    [Test]
    public void TheTradingPostHasABoardWithRequestsAndLandForSale()
    {
        Assert.That(SourceText("Scripts/UI/TradingPostScreen.cs"), Does.Contain("BoardView.Build("));
        string view = SourceText("Scripts/UI/BoardView.cs");
        Assert.That(view, Does.Contain("RequestRules.Line(r, today, Name)"));
        Assert.That(view, Does.Contain("RequestBoardManager.Instance.Fill(id, out string message)"));
        Assert.That(view, Does.Contain("\"You have {have} of {r.count}\""));
        Assert.That(view, Does.Contain("\"Land for Sale\""));
        Assert.That(view, Does.Contain("\"Nothing listed yet. Check back as you grow.\""));
    }
}
