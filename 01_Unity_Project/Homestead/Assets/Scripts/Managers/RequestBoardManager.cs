using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public class RequestBoardSaveData
{
    public List<BoardRequest> open = new List<BoardRequest>();
    public List<string> seen = new List<string>();
    public int nextId = 1;
    public int seed;
    public int lastDay = -1;
}

// The Trading Post board (docs/superpowers/specs/2026-12-23-request-board-design.md; Mike, 2026-12-23): the open neighbours' requests, what has been
// through the pack (so requests are for things the player can make), and the morning tick that takes expired requests down and posts new ones.
// Fill takes the items from the pack first, then from the stores on the property, nearest first, and pays at once. Saved in the player file;
// self-installing like HomesteaderManager. A new game, and a save from before the board, start with three starter requests.
public class RequestBoardManager : MonoBehaviour, ISaveable
{
    public static RequestBoardManager Instance { get; private set; }

    List<BoardRequest> open = new List<BoardRequest>();
    readonly HashSet<string> seen = new HashSet<string>();
    int nextId = 1, seed, lastDay = -1;
    bool needsFirstPosts;
    InventoryContainer pack;     // the pack whose ItemsAdded is watched (re-hooked if the inventory swaps it)
    bool hookedTime;

    public IReadOnlyList<BoardRequest> Open => open;
    public event Action Changed;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Create()
    {
        if (Instance == null)
            new GameObject("Request Board Manager").AddComponent<RequestBoardManager>();
    }

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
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
        if (TimeManager.Instance != null && hookedTime)
            TimeManager.Instance.DayChanged -= OnDayChanged;
        if (pack != null)
            pack.ItemsAdded -= OnItemsAdded;
        Instance = null;
    }

    void Update()
    {
        if (!hookedTime && TimeManager.Instance != null)
        {
            TimeManager.Instance.DayChanged += OnDayChanged;
            hookedTime = true;
        }
        InventoryContainer current = InventoryManager.Instance != null ? InventoryManager.Instance.Player : null;
        if (current != pack)
        {
            if (pack != null)
                pack.ItemsAdded -= OnItemsAdded;
            pack = current;
            if (pack != null)
            {
                pack.ItemsAdded += OnItemsAdded;
                foreach (ItemStack stack in pack.Stacks)
                    if (stack != null && stack.quantity > 0)
                        seen.Add(stack.itemId);
            }
        }

        // The first three requests go up once the game is running (not mid-load: a loaded board replaces them).
        GameManager game = GameManager.Instance;
        if (needsFirstPosts && game != null && game.InGame && !game.IsLoading && TimeManager.Instance != null)
        {
            needsFirstPosts = false;
            PostFor(TimeManager.Instance.TotalDays);
        }
    }

    void OnItemsAdded(string itemId, int count)
    {
        if (!string.IsNullOrEmpty(itemId) && count > 0)
            seen.Add(itemId);
    }

    void OnDayChanged()
    {
        if (TimeManager.Instance == null || needsFirstPosts)
            return;
        PostFor(TimeManager.Instance.TotalDays);
    }

    // The morning: expired requests come down, then the board tops up. Same day, same draws (seeded by the game and the day).
    void PostFor(int today)
    {
        if (today == lastDay)
            return;
        lastDay = today;
        open = RequestRules.Expire(open, today);
        var rng = new System.Random(unchecked(seed * 31 + today * 7919));
        int posts = RequestRules.NewPostsToday(rng, open.Count);
        for (int i = 0; i < posts; i++)
        {
            BoardRequest r = RequestRules.Post(rng, open, seen, RequestRules.BaseSellCents, today, ref nextId);
            if (r == null)
                break;
            open.Add(r);
        }
        Changed?.Invoke();
    }

    // How many the player has to fill with: the pack and every store on the property.
    public int Have(string itemId)
    {
        int pack = InventoryManager.Instance != null ? InventoryManager.Instance.Player.Count(itemId) : 0;
        int stored = WoodManager.Instance != null ? WoodManager.Instance.CountInStores(itemId) : 0;
        return pack + stored;
    }

    public bool Fill(int id, out string message)
    {
        message = "";
        BoardRequest r = open.Find(x => x.id == id);
        if (r == null || InventoryManager.Instance == null || TradingPost.Instance == null)
            return false;
        int have = Have(r.itemId);
        if (have < r.count)
        {
            message = $"You have {have} of {r.count}.";
            return false;
        }

        int taken = InventoryManager.Instance.RemoveFromPlayer(r.itemId, r.count);
        if (taken < r.count && WoodManager.Instance != null)
            foreach (WoodStack batch in WoodManager.Instance.TakeFromStores(r.itemId, r.count - taken))
                taken += batch.count;
        TradingPost.Instance.EarnFromRequest(r.itemId, r.count, r.payCents);
        open.Remove(r);
        string who = r.neighbour >= 0 && r.neighbour < RequestRules.Neighbours.Length ? RequestRules.Neighbours[r.neighbour] : "a neighbour";
        message = $"Filled for {who}: {Money.Format(r.payCents)}.";
        Changed?.Invoke();
        return true;
    }

    // A new game (and a load, before its own board is restored): an empty board that gets three starter requests once play starts.
    public void ResetForNewGame()
    {
        open = new List<BoardRequest>();
        seen.Clear();
        nextId = 1;
        lastDay = -1;
        seed = Environment.TickCount;
        needsFirstPosts = true;
        Changed?.Invoke();
    }

    string ISaveable.SaveFile => "player";
    string ISaveable.SaveKey => "requests";

    object ISaveable.CaptureState() => new RequestBoardSaveData
    {
        open = new List<BoardRequest>(open),
        seen = new List<string>(seen),
        nextId = nextId,
        seed = seed,
        lastDay = lastDay,
    };

    void ISaveable.RestoreState(string json)
    {
        RequestBoardSaveData data = JsonUtility.FromJson<RequestBoardSaveData>(json);
        if (data == null)
            return;
        open = data.open ?? new List<BoardRequest>();
        seen.Clear();
        if (data.seen != null)
            foreach (string s in data.seen)
                seen.Add(s);
        nextId = Math.Max(1, data.nextId);
        seed = data.seed;
        lastDay = data.lastDay;
        needsFirstPosts = false;
        Changed?.Invoke();
    }
}
