using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// Songbirds and crows around the player by day (Mike, 2026-12-05), from the Living Birds pack (lb_BirdController and lb_Bird; prefabs Resources/lb_*HQ,
// materials converted to HDRP/Lit). Scenery only: they are not hunted. They are out from sunrise to sunset in fair weather and fly off at sunset, in rain or
// snow and in a storm. In winter only the birds that stay in Ohio come (cardinal, chickadee, blue jay, sparrow, crow). They land on open ground near the
// player and on the tops of placed structures, flush when the player walks up, and scatter from a gunshot (WildlifeManager.Alert). Their songs play on the
// Ambient channel. WildlifeManager adds this component.
public class WildBirds : MonoBehaviour
{
    public static WildBirds Instance { get; private set; }

    public const float TargetMinM = 6f, TargetMaxM = 26f, ReachM = 32f, FlushM = 3.5f, RefreshMoveM = 15f, BirdScale = 0.85f, LeaveSeconds = 8f;
    public const int GroundTargets = 8, MaxPerches = 10;
    // A ground target's box (playtest, 2026-12-29: birds landed inside the ground). The pack lands a bird where a ray from the box's top, as long as the
    // box is tall, first meets the ground; a box 8 m tall, centred on the ground, finds it over the steepest patch allowed and over any digging or
    // heaping since. Before, a 1 m box 0.3 m up missed ground rising more than 0.8 m, and the bird landed on the box's top, inside the hill.
    public static readonly Vector3 GroundTargetSize = new Vector3(3f, 8f, 3f);
    public const float GroundTargetCentreAbove = 0f;
    public const string GroundTag = "lb_groundTarget", PerchTag = "lb_perchTarget";

    public static bool OutNow(bool daylight, bool precipitating, bool severe) => daylight && !precipitating && !severe;

    public static string[] SpeciesFor(Season season) => season == Season.Winter
        ? new[] { "cardinal", "chickadee", "blueJay", "sparrow", "crow" }
        : new[] { "robin", "blueJay", "cardinal", "chickadee", "sparrow", "goldFinch", "crow" };

    public static int IdealCount(Season season) => season == Season.Winter ? 3 : 6;
    public static int MaxCount(Season season) => season == Season.Winter ? 6 : 10;

    lb_BirdController flock;
    Season flockSeason;
    bool paused;
    Transform targetRoot;
    readonly List<GameObject> groundTargets = new List<GameObject>();
    readonly List<GameObject> perchTargets = new List<GameObject>();
    Vector3 targetsAt = new Vector3(float.MaxValue, 0f, 0f);
    float nextCheck, nextFlush;

    public bool IsOut => flock != null;

    void Awake()
    {
        Instance = this;
    }

    void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }

    void Update()
    {
        if (Time.unscaledTime >= nextCheck)
        {
            nextCheck = Time.unscaledTime + 1f;
            Check();
        }
        if (flock != null && !paused && Time.time >= nextFlush)
        {
            nextFlush = Time.time + 0.25f;
            FlushNear();
        }
    }

    void Check()
    {
        bool playing = GameManager.Instance == null || GameManager.Instance.State == GameState.Playing;
        if (flock != null && playing == paused)
        {
            if (playing) flock.AllUnPause(); else flock.AllPause();
            paused = !playing;
        }
        if (!playing)
            return;

        PlayerController player = WildlifeManager.Player != null ? WildlifeManager.Player : FindAnyObjectByType<PlayerController>();
        Camera cam = Camera.main;
        TimeManager time = TimeManager.Instance;
        WeatherManager weather = WeatherManager.Instance;
        bool want = player != null && cam != null && Terrain.activeTerrain != null && time != null &&
                    OutNow(time.IsDaylight, weather != null && weather.IsPrecipitating, weather != null && weather.IsSevere);
        if (!want)
        {
            SendOff();
            ClearTargets();
            return;
        }
        if (flock != null && flockSeason != time.CurrentSeason)
            SendOff(); // the new season's birds come next second

        PlaceTargets(player.transform.position);
        if (flock == null)
            Spawn(cam, time.CurrentSeason);
        else
            flock.ChangeCamera(cam);
    }

    void Spawn(Camera cam, Season season)
    {
        if (Resources.Load<GameObject>("lb_robinHQ") == null)
            return; // the pack is not in the project
        var go = new GameObject("Birds");
        go.SetActive(false);
        go.transform.SetParent(transform, false);
        var c = go.AddComponent<lb_BirdController>();
        c.idealNumberOfBirds = IdealCount(season);
        c.maximumNumberOfBirds = MaxCount(season);
        c.currentCamera = cam;
        c.unspawnDistance = ReachM;
        c.highQuality = true;
        c.collideWithObjects = true;
        c.groundLayer = 1; // Default: the terrain
        c.birdScale = BirdScale;
        var kinds = new HashSet<string>(SpeciesFor(season));
        c.robin = kinds.Contains("robin");
        c.blueJay = kinds.Contains("blueJay");
        c.cardinal = kinds.Contains("cardinal");
        c.chickadee = kinds.Contains("chickadee");
        c.sparrow = kinds.Contains("sparrow");
        c.goldFinch = kinds.Contains("goldFinch");
        c.crow = kinds.Contains("crow");
        go.SetActive(true);
        flock = c;
        flockSeason = season;
        paused = false;
        StartCoroutine(TuneSound(c));
    }

    // After the controller's Start has made the birds: their songs go through the Ambient channel and fade within earshot of a yard.
    IEnumerator TuneSound(lb_BirdController c)
    {
        yield return null;
        yield return null;
        if (c == null)
            yield break;
        var group = AudioManager.Instance != null ? AudioManager.Instance.GetGroup(AudioChannel.Ambient) : null;
        foreach (AudioSource a in c.GetComponentsInChildren<AudioSource>(true))
        {
            if (group != null)
                a.outputAudioMixerGroup = group;
            a.minDistance = 1.5f;
            a.maxDistance = 45f;
            a.rolloffMode = AudioRolloffMode.Logarithmic;
        }
    }

    void SendOff()
    {
        if (flock == null)
            return;
        if (paused)
            flock.AllUnPause();
        flock.AllFlee();
        Destroy(flock.gameObject, LeaveSeconds);
        flock = null;
        paused = false;
    }

    // A loud noise (a gunshot): every bird within earshot leaves.
    public void Alert(Vector3 position, float radius)
    {
        if (flock == null || paused)
            return;
        foreach (lb_Bird bird in flock.GetComponentsInChildren<lb_Bird>(false))
            if (Vector3.Distance(bird.transform.position, position) <= radius)
                bird.SendMessage("Flee", SendMessageOptions.DontRequireReceiver);
    }

    // A bird on the ground or a roof flushes to somewhere else when the player walks up to it.
    void FlushNear()
    {
        PlayerController player = WildlifeManager.Player;
        if (player == null)
            return;
        Vector3 p = player.transform.position;
        foreach (lb_Bird bird in flock.GetComponentsInChildren<lb_Bird>(false))
        {
            var body = bird.GetComponent<Rigidbody>();
            if (body != null && body.isKinematic && Vector3.Distance(bird.transform.position, p) <= FlushM) // kinematic = settled
                bird.SendMessage("FlyAway", SendMessageOptions.DontRequireReceiver);
        }
    }

    // Where the birds may land: patches of open ground (terrain, not steep) around the player and the tops of nearby structures. Moved when the player has
    // walked on (a ground patch with no open spot found keeps its place); the controller itself picks up those within its reach.
    void PlaceTargets(Vector3 player)
    {
        if (targetRoot != null && (player - targetsAt).sqrMagnitude < RefreshMoveM * RefreshMoveM)
            return;
        targetsAt = player;
        if (targetRoot == null)
        {
            targetRoot = new GameObject("BirdTargets").transform;
            targetRoot.SetParent(transform, false);
        }

        while (groundTargets.Count < GroundTargets)
            groundTargets.Add(Target(GroundTag, GroundTargetSize));
        foreach (GameObject t in groundTargets)
        {
            for (int tries = 0; tries < 12; tries++)
            {
                Vector2 dir = Random.insideUnitCircle.normalized;
                Vector3 at = player + new Vector3(dir.x, 0f, dir.y) * Random.Range(TargetMinM, TargetMaxM);
                if (Physics.Raycast(at + Vector3.up * 60f, Vector3.down, out RaycastHit hit, 120f, ~0, QueryTriggerInteraction.Ignore) &&
                    hit.collider is TerrainCollider && hit.normal.y > 0.85f)
                {
                    t.transform.position = hit.point + Vector3.up * GroundTargetCentreAbove;
                    break;
                }
            }
        }

        foreach (GameObject t in perchTargets)
            t.transform.position = Parked;
        int used = 0;
        foreach (PlacedStructure s in FindObjectsByType<PlacedStructure>(FindObjectsSortMode.None))
        {
            if (used >= MaxPerches)
                break;
            if ((s.transform.position - player).sqrMagnitude > ReachM * ReachM)
                continue;
            if (!TopOf(s, out Vector3 top))
                continue;
            if (used == perchTargets.Count)
                perchTargets.Add(Target(PerchTag, new Vector3(0.6f, 0.4f, 0.6f)));
            perchTargets[used].transform.position = top;
            used++;
        }
    }

    // The highest solid point straight down through the middle of a structure, if it stands at least 1.2 m above the ground there (a roof, a post top).
    static bool TopOf(PlacedStructure s, out Vector3 top)
    {
        top = default;
        Bounds b = default;
        bool any = false;
        foreach (Renderer r in s.GetComponentsInChildren<Renderer>())
        {
            if (!any) { b = r.bounds; any = true; }
            else b.Encapsulate(r.bounds);
        }
        if (!any)
            return false;
        Vector3 from = new Vector3(b.center.x, b.max.y + 1f, b.center.z);
        if (!Physics.Raycast(from, Vector3.down, out RaycastHit hit, b.size.y + 2f, ~0, QueryTriggerInteraction.Ignore) || hit.collider is TerrainCollider)
            return false;
        if (hit.point.y - b.min.y < 1.2f || hit.normal.y < 0.5f)
            return false;
        top = hit.point;
        return true;
    }

    // A target not in use: never switched off (the pack's controller keeps the targets it found and reads their colliders) but parked far beyond its
    // reach, so it drops it on its next pass.
    static readonly Vector3 Parked = new Vector3(100000f, 0f, 100000f);

    GameObject Target(string tag, Vector3 size)
    {
        var go = new GameObject(tag);
        go.transform.position = Parked;
        go.tag = tag;
        go.transform.SetParent(targetRoot, true);
        var box = go.AddComponent<BoxCollider>();
        box.isTrigger = true;
        box.size = size;
        return go;
    }

    void ClearTargets()
    {
        foreach (GameObject t in groundTargets) t.transform.position = Parked;
        foreach (GameObject t in perchTargets) t.transform.position = Parked;
        targetsAt = new Vector3(float.MaxValue, 0f, 0f);
    }
}
