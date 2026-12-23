using System.Collections.Generic;
using UnityEngine;

// Slice L2a: the goats of one Goat Shed, drawn grazing their pen (GoatShed builds this under the shed's view). By day each goat walks to a spot in the pen, grazes
// or stands a while, and walks on; with no pen they keep to the ground just in front of the shed. At night (after dusk, before dawn) they stand in the shed.
// The look is the Animal pack deluxe's goat (Resources/Art/livestock_goat, with its Animator: idle, walk, eat): a buck drawn a little larger, a kid smaller,
// and a kid as Mike's goat kid (Resources/Art/livestock_goat_kid, same states) when that art exists.
// With no prefab a small brown block stands in. Positions are world positions; the pen's squares come from GoatShed.PenCells, looked at again every 30 s.
public class GoatHerd : MonoBehaviour
{
    const float WalkSpeed = 0.55f, TurnSpeed = 180f, BuckScale = 1.12f, KidScale = 0.5f;
    const float DawnHour = 6.5f, DuskHour = 19.5f, PenLookSeconds = 30f;
    public const string KidArtPath = "Art/livestock_goat_kid", BuckArtPath = "Art/livestock_goat_buck";

    class Goat
    {
        public int id;
        public Transform body;
        public Animator animator;
        public Vector3 target;     // world
        public float wait;
        public bool walking;
        public bool wasKid;
        public Mode mode = Mode.None;
        // Free range (FR2): out in the range. The trail is the spots it walked from (its way home); the route, steps it takes first without
        // looking (through the pen's gate); returning, walking home after 7 p.m.; entered, through the gate on the way in.
        public readonly List<Vector3> trail = new List<Vector3>();
        public readonly List<Vector3> route = new List<Vector3>();
        public bool returning, entered;
    }

    enum Mode { None, Graze, Shed, Loose, Range }

    // The pen's gate (FR2), looked at with the pen: a step inside it and a step outside.
    bool hasGate;
    Vector3 gateIn, gateOut;

    int shedId;
    readonly List<Goat> goats = new List<Goat>();
    List<Vector2> pen = new List<Vector2>();
    float penLook;
    bool subscribed;

    public void Bind(int id) => shedId = id;

    // Mike's goat bleats (2026-12-23, AnimalSoundRules): now and then by day, from one of the goats out in the pen (or loose); quiet when they are shut in.
    AudioSource bleatSource;
    float nextBleat = -1f;

    void Bleat(bool shutIn)
    {
        if (bleatSource == null)
        {
            var voice = new GameObject("Goat Voice");
            voice.transform.SetParent(transform, false);
            bleatSource = AnimalVoices.Source(voice, 70f);
            nextBleat = Time.time + AnimalSoundRules.NextBleat(Random.value) * Random.value; // not all at once on load
        }
        if (shutIn || Time.time < nextBleat)
            return;
        nextBleat = Time.time + AnimalSoundRules.NextBleat(Random.value);
        Goat pick = null;
        foreach (Goat g in goats)
            if (g.body != null && g.body.gameObject.activeInHierarchy && g.mode != Mode.Shed && (pick == null || Random.value < 0.5f))
                pick = g;
        if (pick == null)
            return;
        bleatSource.transform.position = pick.body.position;
        AnimalVoices.PlayOne(bleatSource, AnimalVoices.Clips("goat_bleat"), 0.85f);
        if (pick.wasKid)
            bleatSource.pitch *= 1.3f; // a kid's bleat is higher
    }

    void Start()
    {
        LookAtPen();
        Spawn();
        if (LivestockManager.Instance != null)
        {
            LivestockManager.Instance.Changed += OnHerdChanged;
            subscribed = true;
        }
    }

    void OnDestroy()
    {
        if (subscribed && LivestockManager.Instance != null)
            LivestockManager.Instance.Changed -= OnHerdChanged;
    }

    void OnHerdChanged()
    {
        if (LivestockManager.Instance == null)
            return;
        List<GoatState> states = LivestockManager.Instance.GoatsIn(shedId);
        if (states.Count != goats.Count || states.Exists(s => { Goat g = goats.Find(x => x.id == s.id); return g == null || g.wasKid != GoatRules.IsKid(s.ageDays); }))
            Spawn();
    }

    void LookAtPen()
    {
        WoodPileState shed = LivestockManager.FindShed(shedId);
        pen = shed != null ? GoatShed.PenCells(shed) : new List<Vector2>();
        penLook = PenLookSeconds;
        hasGate = GoatShed.PenGate(shed, out gateIn, out gateOut);
        gateIn.y = Ground(gateIn);
        gateOut.y = Ground(gateOut);
    }

    void Spawn()
    {
        foreach (Goat g in goats)
            if (g.body != null)
                Destroy(g.body.gameObject);
        goats.Clear();
        if (LivestockManager.Instance == null)
            return;
        foreach (GoatState state in LivestockManager.Instance.GoatsIn(shedId))
        {
            Transform body = MakeBody(state);
            body.SetParent(transform, false);
            body.position = DaySpot();
            body.rotation = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);
            var goat = new Goat { id = state.id, body = body, animator = body.GetComponentInChildren<Animator>(), target = body.position, wait = Random.Range(0f, 5f), wasKid = GoatRules.IsKid(state.ageDays) };
            goats.Add(goat);
            Play(goat, "idle");
        }
    }

    static float BodyScale(GoatState state)
    {
        if (GoatRules.IsKid(state.ageDays))
            return Mathf.Lerp(KidScale * 0.7f, KidScale * 1.3f, state.ageDays / GoatRules.KidAgeDays);
        if (GoatRules.IsGrown(state.ageDays))
            return state.buck ? BuckScale : 1f;
        float t = (state.ageDays - GoatRules.KidAgeDays) / (GoatRules.GrownAgeDays - GoatRules.KidAgeDays);
        return Mathf.Lerp(0.7f, state.buck ? BuckScale : 1f, t);
    }

    static Transform MakeBody(GoatState state)
    {
        // A kid has art of its own when it exists (Mike's goat kid, 2026-12-04): Resources/Art/livestock_goat_kid, made at KidScale, so it is drawn at BodyScale / KidScale.
        bool kid = GoatRules.IsKid(state.ageDays);
        GameObject kidPrefab = kid ? Resources.Load<GameObject>(KidArtPath) : null;
        GameObject buckPrefab = !kid && state.buck ? Resources.Load<GameObject>(BuckArtPath) : null; // Mike's horned buck (2026-12-05), on the goat's skeleton
        GameObject prefab = kidPrefab != null ? kidPrefab : buckPrefab != null ? buckPrefab : Resources.Load<GameObject>("Art/livestock_goat");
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
            cube.transform.localScale = new Vector3(0.35f, 0.7f, 1.0f);
            var block = new MaterialPropertyBlock();
            block.SetColor("_BaseColor", state.buck ? new Color(0.35f, 0.25f, 0.18f) : new Color(0.85f, 0.8f, 0.72f));
            cube.GetComponent<MeshRenderer>().SetPropertyBlock(block);
            go = new GameObject();
            cube.transform.SetParent(go.transform, false);
            cube.transform.localPosition = new Vector3(0f, 0.45f, 0f);
        }
        go.name = GoatRules.GoatName(state.buck, state.ageDays);
        go.transform.localScale *= BodyScale(state) / (kidPrefab != null ? KidScale : 1f);
        return go.transform;
    }

    static float Ground(Vector3 at)
    {
        Terrain terrain = Terrain.activeTerrain;
        return terrain != null ? terrain.SampleHeight(at) + terrain.transform.position.y : at.y;
    }

    // The shed's footprint, in the shed's own space, with room for a goat's body (2026-11-30: goats walked through the shed walls,
    // because the pen's squares run under the shed and the walk between two spots is a straight line).
    const float ShedMargin = 0.45f;
    static readonly Vector2 ShedHalf = new Vector2(GoatRules.ShedWidth / 2f + ShedMargin, GoatRules.ShedDepth / 2f + ShedMargin);

    bool InShed(Vector3 world)
    {
        Vector3 local = transform.InverseTransformPoint(world);
        return Mathf.Abs(local.x) < ShedHalf.x && Mathf.Abs(local.z) < ShedHalf.y;
    }

    // Whether the straight walk from a to b passes through the shed (a segment against the footprint box, in the shed's space).
    bool CrossesShed(Vector3 a, Vector3 b)
    {
        Vector3 la = transform.InverseTransformPoint(a), lb = transform.InverseTransformPoint(b);
        float t0 = 0f, t1 = 1f;
        float[] p = { la.x, la.z }, d = { lb.x - la.x, lb.z - la.z }, half = { ShedHalf.x, ShedHalf.y };
        for (int i = 0; i < 2; i++)
        {
            if (Mathf.Abs(d[i]) < 1e-5f)
            {
                if (Mathf.Abs(p[i]) >= half[i]) return false;
                continue;
            }
            float u0 = (-half[i] - p[i]) / d[i], u1 = (half[i] - p[i]) / d[i];
            if (u0 > u1) { float s = u0; u0 = u1; u1 = s; }
            t0 = Mathf.Max(t0, u0);
            t1 = Mathf.Min(t1, u1);
            if (t0 > t1) return false;
        }
        return true;
    }

    // The next spot to walk to by day: one the goat can reach without going through the shed or a fence (2026-12-23: an L-shaped
    // pen let them cut across its fence). Failing that, round the nearest corner of the shed first.
    Vector3 NextDaySpot(Vector3 from)
    {
        for (int i = 0; i < 12; i++)
        {
            Vector3 p = DaySpot();
            if (!CrossesShed(from, p) && FreeRangeRoam.ClearPath(from, p, false))
                return p;
        }
        Vector3 best = from;
        float bestDistance = float.MaxValue;
        foreach (Vector2 corner in new[] { new Vector2(1f, 1f), new Vector2(-1f, 1f), new Vector2(1f, -1f), new Vector2(-1f, -1f) })
        {
            Vector3 c = transform.TransformPoint(new Vector3(corner.x * (ShedHalf.x + 0.15f), 0f, corner.y * (ShedHalf.y + 0.15f)));
            c.y = Ground(c);
            float distance = Vector3.Distance(from, c);
            if (distance < bestDistance && !CrossesShed(from, c) && FreeRangeRoam.ClearPath(from, c, false))
            {
                best = c;
                bestDistance = distance;
            }
        }
        return best;
    }

    Vector3 DaySpot()
    {
        Vector3 p = transform.position;
        if (pen.Count > 0)
        {
            for (int i = 0; i < 12; i++)
            {
                Vector2 cell = pen[Random.Range(0, pen.Count)];
                p = new Vector3(cell.x + Random.Range(-0.4f, 0.4f), 0f, cell.y + Random.Range(-0.4f, 0.4f));
                if (!InShed(p))
                    break; // not under the shed itself
            }
        }
        else
        {
            // No pen: the ground just in front of the shed.
            p = transform.TransformPoint(new Vector3(Random.Range(-1.3f, 1.3f), 0f, GoatRules.ShedDepth / 2f + Random.Range(0.6f, 2.2f)));
        }
        p.y = Ground(p);
        return p;
    }

    Vector3 NightSpot()
    {
        Vector3 c = GoatShed.InsideCentre;
        Vector2 h = GoatShed.InsideHalf;
        Vector3 p = transform.TransformPoint(new Vector3(c.x + Random.Range(-h.x, h.x), 0f, c.z + Random.Range(-h.y, h.y)));
        p.y = transform.position.y;
        return p;
    }

    static readonly int WalkHash = Animator.StringToHash("walk");

    // While walking, put the walk back if the controller has moved on (2026-11-30: goats slid along with still feet).
    static void KeepPlaying(Goat goat, int hash)
    {
        Animator a = goat.animator;
        if (a == null || a.runtimeAnimatorController == null || a.IsInTransition(0))
            return;
        if (a.GetCurrentAnimatorStateInfo(0).shortNameHash != hash && a.HasState(0, hash))
            a.CrossFade(hash, 0.15f);
    }

    static void Play(Goat goat, string stateName)
    {
        if (goat.animator == null || goat.animator.runtimeAnimatorController == null)
            return;
        int hash = Animator.StringToHash(stateName);
        if (goat.animator.HasState(0, hash))
            goat.animator.CrossFade(hash, 0.2f);
    }

    static bool Night()
    {
        TimeManager time = TimeManager.Instance;
        if (time == null)
            return false;
        float hour = time.HourOfDay;
        return hour < DawnHour || hour >= DuskHour;
    }

    void Update()
    {
        penLook -= Time.deltaTime;
        if (penLook <= 0f)
            LookAtPen();
        LivestockManager stock = LivestockManager.Instance;
        WoodPileState shed = LivestockManager.FindShed(shedId);
        // In the shed: at night, and by day with the door shut (L2d).
        bool shutIn = Night() || shed != null && GoatShed.DoorShut(shed);
        Bleat(shutIn);
        float dt = Time.deltaTime;
        foreach (Goat g in goats)
        {
            if (g.body == null)
                continue;
            GoatState st = stock != null ? stock.GoatById(g.id) : null;
            // A goat on the Milk Stand is drawn there, not here (L2b).
            bool show = st != null && !st.Away; // not on the Milk Stand or at the gambrel (L2e)
            if (g.body.gameObject.activeSelf != show)
                g.body.gameObject.SetActive(show);
            if (!show)
                continue;
            // Free range (FR2): out in the range by day; from 7 p.m. it walks home, and at 7:30 any still out is placed home (Night).
            if (g.mode == Mode.Range && !st.outside && !g.returning)
            {
                g.returning = true;
                g.walking = false;
                g.wait = 0f;
            }
            Mode mode = st.escaped ? Mode.Loose : st.outside || g.returning && !Night() ? Mode.Range : shutIn ? Mode.Shed : Mode.Graze;
            if (mode != g.mode)
            {
                Mode was = g.mode;
                g.mode = mode;
                if (mode == Mode.Range)
                {
                    if (was != Mode.Graze)
                        g.body.position = Door(); // out of the shed door
                    g.trail.Clear();
                    g.route.Clear();
                    if (hasGate)
                    {
                        g.route.Add(gateIn);
                        g.route.Add(gateOut);
                    }
                    g.returning = g.entered = false;
                }
                else if (!(was == Mode.Range && mode == Mode.Graze)) // one that walked home stays where it came in
                    g.body.position = mode == Mode.Shed ? NightSpot() : mode == Mode.Loose ? LooseSpot(st) : DaySpot();
                if (mode != Mode.Range)
                    g.returning = g.entered = false;
                g.walking = false;
                g.wait = mode == Mode.Range ? Random.Range(0f, 3f) : Random.Range(1f, 6f);
                SetLoose(g, st, mode == Mode.Loose);
                Play(g, "idle");
            }
            if (mode == Mode.Shed)
                continue; // they stand quietly in the shed
            float speed = WalkSpeed * (GoatRules.Lame(st.hoofDays) ? 0.5f : 1f) * (g.returning ? 1.6f : 1f); // a lame goat hobbles (L2d); home at a trot (FR2)
            if (g.walking)
            {
                Vector3 to = g.target - g.body.position;
                to.y = 0f;
                if (to.magnitude < 0.08f)
                {
                    g.walking = false;
                    g.wait = Random.Range(4f, 12f);
                    Play(g, (pen.Count > 0 || mode == Mode.Loose || mode == Mode.Range) && Random.value < 0.7f ? "eat" : "idle");
                    if (g.returning)
                        g.wait = 0f; // no browsing on the way home
                    continue;
                }
                KeepPlaying(g, WalkHash); // the pack's controller would drop back to idle after a step or two
                Quaternion face = Quaternion.LookRotation(to.normalized, Vector3.up);
                g.body.rotation = Quaternion.RotateTowards(g.body.rotation, face, TurnSpeed * dt);
                Vector3 next = g.body.position + to.normalized * Mathf.Min(speed * dt, to.magnitude);
                next.y = Ground(next);
                g.body.position = next;
            }
            else
            {
                g.wait -= dt;
                if (g.wait > 0f)
                    continue;
                g.target = mode == Mode.Loose ? LooseSpot(st) : mode == Mode.Range ? RangeTarget(g, shed) : NextDaySpot(g.body.position);
                g.walking = true;
                Play(g, "walk");
            }
        }
    }

    // --- Free range (FR2) ---

    // Just outside the shed door, where the goats come out in the morning.
    Vector3 Door()
    {
        WoodPileState shed = LivestockManager.FindShed(shedId);
        Vector3 p = shed != null ? GoatShed.FrontPoint(shed) : transform.position;
        p.y = Ground(p);
        return p;
    }

    // Where the range is measured from and the walk home ends: outside the pen's gate, or the shed door with no gated pen.
    Vector3 RangeHome() => hasGate ? gateOut : Door();

    // The next spot for a goat out in the range (FreeRangeRoam, goats hop wattle): through the gate first, then a spot it can walk straight to
    // past no deer fence or gate; on the way home (or shut out) back along its trail to the gate, and in.
    Vector3 RangeTarget(Goat g, WoodPileState shed)
    {
        Vector3 here = g.body.position;
        if (g.route.Count > 0)
        {
            Vector3 step = g.route[0];
            g.route.RemoveAt(0);
            return step;
        }
        Vector3 home = RangeHome();
        bool homeward = g.returning || shed != null && GoatShed.DoorShut(shed);
        if (homeward)
        {
            if (g.trail.Count > 0)
            {
                Vector3 back = g.trail[g.trail.Count - 1];
                g.trail.RemoveAt(g.trail.Count - 1);
                return back;
            }
            if (Flat(here, home) > 0.3f)
                return home;
            if (!g.returning)
                return here; // shut out: it waits by the gate for the door to open
            if (!g.entered)
            {
                g.entered = true;
                if (hasGate)
                    return gateIn;
            }
            g.returning = g.entered = false; // in: back to the pen (or the shed after dark)
            return here;
        }
        float range = FreeRangeRules.RangeMetres(FreeRangeKind.Goat);
        Vector3 spot = FreeRangeRoam.Spot(home, range, p => FreeRangeRoam.OpenGround(p, home, true) && FreeRangeRoam.ClearPath(here, p, true));
        if (!FreeRangeRoam.ClearPath(here, spot, true))
            return here; // nowhere in sight to go: it browses where it is a while
        FreeRangeRules.AddToTrail(g.trail, here, (a, b) => FreeRangeRoam.ClearPath(a, b, true));
        return spot;
    }

    static float Flat(Vector3 a, Vector3 b) => new Vector2(a.x - b.x, a.z - b.z).magnitude;

    // A loose goat wanders within 3 m of where it got out (L2d).
    static Vector3 LooseSpot(GoatState st)
    {
        var p = new Vector3(st.escX + Random.Range(-3f, 3f), 0f, st.escZ + Random.Range(-3f, 3f));
        p.y = Ground(p);
        return p;
    }

    // A loose goat can be led home: a collider to aim at and E (LooseGoat).
    static void SetLoose(Goat g, GoatState st, bool loose)
    {
        LooseGoat handle = g.body.GetComponent<LooseGoat>();
        if (loose && handle == null)
        {
            var box = g.body.gameObject.AddComponent<BoxCollider>();
            box.center = new Vector3(0f, 0.6f, 0f);
            box.size = new Vector3(0.5f, 1.1f, 1.4f);
            g.body.gameObject.AddComponent<LooseGoat>().Bind(st.id);
        }
        else if (!loose && handle != null)
        {
            Destroy(handle);
            Destroy(g.body.GetComponent<BoxCollider>());
        }
    }
}

// A loose goat (L2d): E leads it home to its shed.
public class LooseGoat : MonoBehaviour, IInteractable
{
    int goatId;
    public void Bind(int id) => goatId = id;
    GoatState Goat => LivestockManager.Instance != null ? LivestockManager.Instance.GoatById(goatId) : null;
    public string InteractionPrompt => "Lead the goat home";
    public bool CanInteract(PlayerController player) => Goat != null && Goat.escaped;
    public void Interact(PlayerController player)
    {
        if (LivestockManager.Instance != null)
            LivestockManager.Instance.LeadHome(Goat);
    }
}
