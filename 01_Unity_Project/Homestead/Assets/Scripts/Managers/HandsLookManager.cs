using System;
using UnityEngine;

[Serializable]
public struct HandsLookSaveData
{
    public int arms;
    public int tone;
}

// New hands H2a (Mike, 2026-11-30): which arms the player has (HandsLookRules), saved with the game in the player file. New Game takes the choice made on its
// first screen (PendingNewGame); the pause menu's Arms panel changes it any time (Set). PlayerHands listens to Changed and swaps the arms at once.
// Self-installing like WildMushroomManager: no scene holds it, and GameManager.ResetManagers resets it for a new game. A save from before H2a has no entry
// and keeps the default.
public class HandsLookManager : MonoBehaviour, ISaveable
{
    public static HandsLookManager Instance { get; private set; }

    // Chosen on the New Game screen, taken when the new game starts.
    public static HandsLook? PendingNewGame;

    public HandsLook Current { get; private set; } = HandsLookRules.Default;
    public event Action<HandsLook> Changed;

    // What the hands should show: the saved look, or the default before the manager exists.
    public static HandsLook Look => Instance != null ? Instance.Current : HandsLookRules.Default;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Create()
    {
        if (Instance == null)
            new GameObject("Hands Look Manager").AddComponent<HandsLookManager>();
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

    public void Set(HandsLook look)
    {
        look = HandsLookRules.Clamp(look);
        if (look.arms == Current.arms && look.tone == Current.tone)
            return;
        Current = look;
        Changed?.Invoke(Current);
    }

    // A new game: the look chosen on the New Game screen, or the default.
    public void ResetForNewGame()
    {
        Set(PendingNewGame ?? HandsLookRules.Default);
        PendingNewGame = null;
    }

    string ISaveable.SaveFile => "player";
    string ISaveable.SaveKey => "handslook";
    object ISaveable.CaptureState() => new HandsLookSaveData { arms = (int)Current.arms, tone = Current.tone };
    void ISaveable.RestoreState(string json)
    {
        HandsLookSaveData data = JsonUtility.FromJson<HandsLookSaveData>(json);
        Set(new HandsLook { arms = (ArmsKind)data.arms, tone = data.tone });
    }
}
