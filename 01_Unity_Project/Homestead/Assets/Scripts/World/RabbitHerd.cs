using System.Collections.Generic;
using UnityEngine;

// Slice L3: the rabbits of one Rabbitry (Rabbitry builds this under its view). At night, with the door shut, or with no run, every rabbit sits in its cage
// (weaned rabbits one to a cage, in the order they came; past eight they share). By day with the door open and a run fenced at the door, the weaned rabbits
// hop about the run, nibbling and sitting up; kits stay in their mother's cage. The look is the Forest Animals Pack rabbit (Resources/Art/livestock_rabbit,
// its Animator with idle, walk, eat, sit and lie); a small grey block stands in without it. Positions are world positions.
public class RabbitHerd : MonoBehaviour
{
    const float HopSpeed = 0.7f, TurnSpeed = 240f, RunLookSeconds = 30f;

    class Bunny
    {
        public int id;
        public Transform body;
        public Animator animator;
        public Vector3 target;
        public float wait;
        public bool walking;
        public bool wasKit;
        public int mode = -1;   // 0 in the cage, 1 in the run
    }

    int shedId;
    readonly List<Bunny> bunnies = new List<Bunny>();
    List<Vector2> run = new List<Vector2>();
    float runLook;
    bool subscribed;

    public void Bind(int id) => shedId = id;

    void Start()
    {
        LookAtRun();
        Spawn();
        if (LivestockManager.Instance != null)
        {
            LivestockManager.Instance.Changed += OnChanged;
            subscribed = true;
        }
    }

    void OnDestroy()
    {
        if (subscribed && LivestockManager.Instance != null)
            LivestockManager.Instance.Changed -= OnChanged;
    }

    void OnChanged()
    {
        if (LivestockManager.Instance == null)
            return;
        List<RabbitState> states = LivestockManager.Instance.RabbitsIn(shedId);
        if (states.Count != bunnies.Count || states.Exists(s => { Bunny b = bunnies.Find(x => x.id == s.id); return b == null || b.wasKit != RabbitRules.IsKit(s.ageDays); }))
            Spawn();
        else
            foreach (Bunny b in bunnies)
                b.mode = -1; // the door may have changed: place them again
    }

    void LookAtRun()
    {
        WoodPileState s = LivestockManager.FindRabbitry(shedId);
        run = s != null && RabbitRules.IsRun(Rabbitry.RunArea(s)) ? Rabbitry.RunCells(s) : new List<Vector2>();
        runLook = RunLookSeconds;
    }

    void Spawn()
    {
        foreach (Bunny b in bunnies)
            if (b.body != null)
                Destroy(b.body.gameObject);
        bunnies.Clear();
        if (LivestockManager.Instance == null)
            return;
        foreach (RabbitState st in LivestockManager.Instance.RabbitsIn(shedId))
        {
            Transform body = MakeBody(st);
            body.SetParent(transform, false);
            var b = new Bunny { id = st.id, body = body, animator = body.GetComponentInChildren<Animator>(), wasKit = RabbitRules.IsKit(st.ageDays), wait = Random.Range(0f, 4f) };
            bunnies.Add(b);
        }
    }

    static float BodyScale(RabbitState st)
    {
        if (RabbitRules.IsKit(st.ageDays))
            return Mathf.Lerp(0.25f, 0.45f, st.ageDays / RabbitRules.WeanDays);
        if (RabbitRules.IsGrown(st.ageDays))
            return st.buck ? 1.05f : 1f;
        return Mathf.Lerp(0.5f, 1f, (st.ageDays - RabbitRules.WeanDays) / (RabbitRules.GrownAgeDays - RabbitRules.WeanDays));
    }

    static Transform MakeBody(RabbitState st)
    {
        GameObject prefab = Resources.Load<GameObject>("Art/livestock_rabbit");
        GameObject go;
        if (prefab != null)
        {
            go = Instantiate(prefab);
            foreach (Collider c in go.GetComponentsInChildren<Collider>())
                Destroy(c);
        }
        else
        {
            var cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Destroy(cube.GetComponent<Collider>());
            cube.transform.localScale = new Vector3(0.22f, 0.22f, 0.4f);
            var block = new MaterialPropertyBlock();
            block.SetColor("_BaseColor", st.buck ? new Color(0.45f, 0.38f, 0.3f) : new Color(0.62f, 0.56f, 0.48f));
            cube.GetComponent<MeshRenderer>().SetPropertyBlock(block);
            go = new GameObject();
            cube.transform.SetParent(go.transform, false);
            cube.transform.localPosition = new Vector3(0f, 0.11f, 0f);
        }
        go.name = RabbitRules.RabbitName(st.buck, st.ageDays);
        go.transform.localScale *= BodyScale(st);
        return go.transform;
    }

    static float Ground(Vector3 at)
    {
        Terrain terrain = Terrain.activeTerrain;
        return terrain != null ? terrain.SampleHeight(at) + terrain.transform.position.y : at.y;
    }

    // The shed's footprint (its own space), with a margin, kept out of the hop between two spots in the run.
    static readonly Vector2 ShedHalf = new Vector2(RabbitRules.ShedWidth / 2f + 0.25f, RabbitRules.ShedDepth / 2f + 0.25f);

    bool InShed(Vector3 world)
    {
        Vector3 local = transform.InverseTransformPoint(world);
        return Mathf.Abs(local.x) < ShedHalf.x && Mathf.Abs(local.z) < ShedHalf.y;
    }

    Vector3 RunSpot(Vector3 from)
    {
        Vector3 p = from;
        for (int i = 0; i < 16; i++)
        {
            Vector2 cell = run[Random.Range(0, run.Count)];
            p = new Vector3(cell.x + Random.Range(-0.4f, 0.4f), 0f, cell.y + Random.Range(-0.4f, 0.4f));
            if (!InShed(p) && !InShed(Vector3.Lerp(from, p, 0.5f)) && !GroundCuts.Blocks(p))
                break;
        }
        p.y = Ground(p);
        return p;
    }

    // Where a rabbit sits in its cage: weaned rabbits by their order; kits round their mother's cage.
    Vector3 CageSpot(RabbitState st, List<RabbitState> all, int kitIndex)
    {
        RabbitState owner = st;
        if (RabbitRules.IsKit(st.ageDays))
        {
            RabbitState mother = all.Find(r => r.id == st.motherId);
            if (mother != null)
                owner = mother;
        }
        int cage = 0;
        foreach (RabbitState r in all)
        {
            if (r == owner)
                break;
            if (!RabbitRules.IsKit(r.ageDays))
                cage++;
        }
        Vector3 floor = Rabbitry.CageFloor(cage);
        if (owner != st)
            floor += new Vector3(((kitIndex % 3) - 1) * 0.12f, 0f, (kitIndex / 3 % 2) * 0.12f + 0.05f);
        else if (cage >= RabbitRules.Capacity)
            floor += new Vector3(0.1f, 0f, 0.1f);
        return transform.TransformPoint(floor);
    }

    static readonly int WalkHash = Animator.StringToHash("walk");

    static void Play(Bunny b, string stateName)
    {
        if (b.animator == null || b.animator.runtimeAnimatorController == null)
            return;
        int hash = Animator.StringToHash(stateName);
        if (b.animator.HasState(0, hash))
            b.animator.CrossFade(hash, 0.15f);
    }

    static void KeepPlaying(Bunny b, int hash)
    {
        Animator a = b.animator;
        if (a == null || a.runtimeAnimatorController == null || a.IsInTransition(0))
            return;
        if (a.GetCurrentAnimatorStateInfo(0).shortNameHash != hash && a.HasState(0, hash))
            a.CrossFade(hash, 0.12f);
    }

    static bool Night()
    {
        TimeManager time = TimeManager.Instance;
        if (time == null)
            return false;
        float hour = time.HourOfDay;
        return hour < RabbitRules.GrazeFromHour || hour >= RabbitRules.GrazeToHour;
    }

    void Update()
    {
        runLook -= Time.deltaTime;
        if (runLook <= 0f)
            LookAtRun();
        LivestockManager stock = LivestockManager.Instance;
        WoodPileState shed = LivestockManager.FindRabbitry(shedId);
        if (stock == null || shed == null)
            return;
        bool caged = Night() || Rabbitry.DoorShut(shed) || run.Count == 0;
        List<RabbitState> all = stock.RabbitsIn(shedId);
        var kitCount = new Dictionary<int, int>();
        float dt = Time.deltaTime;
        foreach (Bunny b in bunnies)
        {
            if (b.body == null)
                continue;
            RabbitState st = all.Find(r => r.id == b.id);
            if (st == null)
                continue;
            bool kit = RabbitRules.IsKit(st.ageDays);
            int mode = caged || kit ? 0 : 1;
            if (mode != b.mode)
            {
                b.mode = mode;
                int k = 0;
                if (kit)
                {
                    kitCount.TryGetValue(st.motherId, out k);
                    kitCount[st.motherId] = k + 1;
                }
                b.body.position = mode == 0 ? CageSpot(st, all, k) : RunSpot(b.body.position);
                b.body.rotation = mode == 0 ? transform.rotation * Quaternion.Euler(0f, Random.Range(-40f, 40f) + (Random.value < 0.5f ? 0f : 180f), 0f) : Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);
                b.walking = false;
                b.wait = Random.Range(1f, 5f);
                Play(b, mode == 0 ? (Random.value < 0.4f ? "lie" : "sit") : "sit");
            }
            if (mode == 0)
                continue; // they sit quietly in the cages
            if (b.walking)
            {
                Vector3 to = b.target - b.body.position;
                to.y = 0f;
                if (to.magnitude < 0.06f)
                {
                    b.walking = false;
                    b.wait = Random.Range(3f, 10f);
                    float r = Random.value;
                    Play(b, r < 0.6f ? "eat" : r < 0.88f ? "sit" : r < 0.95f ? "look" : "idle"); // idle is the pack's upright alert stance
                    continue;
                }
                KeepPlaying(b, WalkHash);
                Quaternion face = Quaternion.LookRotation(to.normalized, Vector3.up);
                b.body.rotation = Quaternion.RotateTowards(b.body.rotation, face, TurnSpeed * dt);
                Vector3 next = b.body.position + to.normalized * Mathf.Min(HopSpeed * dt, to.magnitude);
                next.y = Ground(next);
                b.body.position = next;
            }
            else
            {
                b.wait -= dt;
                if (b.wait > 0f)
                    continue;
                Vector3 p = b.body.position;
                Vector3 t = RunSpot(p);
                if ((t - p).magnitude > 3f)
                    t = p + (t - p).normalized * 3f; // short hops about
                t.y = Ground(t);
                b.target = t;
                b.walking = true;
                Play(b, "walk");
            }
        }
    }
}
