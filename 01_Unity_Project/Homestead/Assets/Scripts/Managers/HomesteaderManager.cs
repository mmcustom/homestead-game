using System;
using UnityEngine;

[Serializable]
public struct HomesteaderSaveData
{
    public string name;
}

// A simpler New Game (docs/superpowers/specs/2026-12-23-new-game-setup-design.md; Mike, 2026-12-23): the homesteader's name, typed on the first
// New Game screen (PendingNewGame) and saved with the game in the player file. The slot list and the journal heading show it (HomesteaderRules).
// Self-installing like HandsLookManager; GameManager.ResetManagers resets it, so a load starts from the default and a save from before
// this change (no entry) stays "Homesteader".
public class HomesteaderManager : MonoBehaviour, ISaveable
{
    public static HomesteaderManager Instance { get; private set; }

    // Typed on the New Game screen, taken when the new game starts.
    public static string PendingNewGame;

    string name = HomesteaderRules.DefaultName;

    public string Name => name;

    public static string CurrentName => Instance != null ? Instance.Name : HomesteaderRules.DefaultName;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Create()
    {
        if (Instance == null)
            new GameObject("Homesteader Manager").AddComponent<HomesteaderManager>();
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
        Instance = null;
    }

    // A new game: the name typed on the New Game screen, or the default (a load restores its own afterwards).
    public void ResetForNewGame()
    {
        name = HomesteaderRules.Clean(PendingNewGame);
        PendingNewGame = null;
    }

    string ISaveable.SaveFile => "player";
    string ISaveable.SaveKey => "homesteader";
    object ISaveable.CaptureState() => new HomesteaderSaveData { name = name };
    void ISaveable.RestoreState(string json) => name = HomesteaderRules.Clean(JsonUtility.FromJson<HomesteaderSaveData>(json).name);
}
