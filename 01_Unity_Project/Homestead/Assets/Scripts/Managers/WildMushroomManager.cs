using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

[Serializable]
public struct WildMushroomSaveData
{
    public List<int> ids;
    public List<int> takenDays;
}

// Forest F3: which scattered wild mushrooms (WildMushroom) are up. One shows when it's in its season and hasn't been picked in the last
// MushroomRules.WildRegrowDays days. Remembers what's picked, and on what day, across saves (an older save simply has none picked).
// Self-installing like GroundWoodManager: no scene holds it, and GameManager.ResetManagers clears it for a new game.
public class WildMushroomManager : MonoBehaviour, ISaveable
{
    public static WildMushroomManager Instance { get; private set; }

    readonly Dictionary<int, int> takenDay = new Dictionary<int, int>();
    float nextCheck;

    static int Today => TimeManager.Instance != null ? TimeManager.Instance.TotalDays : 0;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Create()
    {
        if (Instance == null)
            new GameObject("Wild Mushroom Manager").AddComponent<WildMushroomManager>();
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
        SceneManager.sceneLoaded += OnSceneLoaded;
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

        SceneManager.sceneLoaded -= OnSceneLoaded;
        if (SaveManager.Instance != null)
            SaveManager.Instance.Unregister(this);
        Instance = null;
    }

    void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (scene.name == GameManager.WorldScene)
            Apply();
    }

    // Every few seconds, for the turn of the season and anything grown back.
    void Update()
    {
        if (Time.unscaledTime < nextCheck)
            return;
        nextCheck = Time.unscaledTime + 5f;
        Apply();
    }

    public void MarkTaken(WildMushroom mushroom)
    {
        takenDay[mushroom.Id] = Today;
        mushroom.gameObject.SetActive(false);
    }

    void Apply()
    {
        TimeManager time = TimeManager.Instance;
        int season = time != null ? (int)time.CurrentSeason : 1;
        float progress = time != null ? time.SeasonProgress : 0.5f;
        foreach (WildMushroom mushroom in FindObjectsByType<WildMushroom>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            bool up = MushroomRules.InSeason(mushroom.MushroomKind, season, progress);
            if (takenDay.TryGetValue(mushroom.Id, out int day))
            {
                if (Today - day >= MushroomRules.WildRegrowDays)
                    takenDay.Remove(mushroom.Id);
                else
                    up = false;
            }
            if (mushroom.gameObject.activeSelf != up)
                mushroom.gameObject.SetActive(up);
        }
    }

    public void ResetMushrooms()
    {
        takenDay.Clear();
        Apply();
    }

    public WildMushroomSaveData CaptureState()
    {
        var data = new WildMushroomSaveData { ids = new List<int>(), takenDays = new List<int>() };
        foreach (KeyValuePair<int, int> pair in takenDay)
        {
            data.ids.Add(pair.Key);
            data.takenDays.Add(pair.Value);
        }
        return data;
    }

    public void RestoreState(WildMushroomSaveData data)
    {
        takenDay.Clear();
        if (data.ids != null && data.takenDays != null)
            for (int i = 0; i < Mathf.Min(data.ids.Count, data.takenDays.Count); i++)
                takenDay[data.ids[i]] = data.takenDays[i];
        Apply();
    }

    string ISaveable.SaveFile => "world";
    string ISaveable.SaveKey => "wildmushrooms";
    object ISaveable.CaptureState() => CaptureState();
    void ISaveable.RestoreState(string json) => RestoreState(JsonUtility.FromJson<WildMushroomSaveData>(json));
}
