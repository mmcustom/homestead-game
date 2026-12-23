using System.Collections.Generic;
using UnityEngine;

// Slice L1a: the birds of one Chicken Coop, drawn in its run (ChickenCoop builds this under the coop's view). By day each bird wanders the run: it walks to a spot,
// then stands or pecks a while, and walks on. At night (after dusk, before dawn) they are shut in the house and not drawn. The look is the Animal pack deluxe's hens
// (Resources/Art/livestock_hen_0 white, _1 barred, _2 red, each with its Animator: idle, walk, eat); the rooster is Resources/Art/livestock_rooster (Mike's, on the hen's skeleton; RoosterArtBuilder), or the red hen drawn larger without it.
// With no prefab a small pale block stands in.
public class CoopFlock : MonoBehaviour
{
    const float WalkSpeed = 0.28f, TurnSpeed = 240f, RoosterScale = 1.25f, RoosterArtScale = 1.15f; // the rooster art is already the hen's length, comb and tail taller
    public const string RoosterArt = "Art/livestock_rooster", ChickArt = "Art/livestock_chick_mike";
    const float DawnHour = 6.5f, DuskHour = FreeRangeRules.HomeByHour;
    const float HomeSpeed = 0.7f; // free range (FR1): hurrying home at dusk

    class Bird
    {
        public int id;
        public BirdState state;    // its saved bird (FR1: whether it is out in the yard)
        public Transform body;
        public Animator animator;
        public Vector3 target;     // in the coop's frame
        public float wait;         // seconds to stand before walking on
        public bool walking;
        public bool wasChick;
        public bool rooster;
        public Vector3 baseScale;  // the prefab's own scale, before the bird's age and sex
        public readonly List<Vector3> trail = new List<Vector3>(); // out in the yard: the spots she walked from (coop frame), her way home
    }

    int coopId;
    readonly List<Bird> birds = new List<Bird>();
    bool subscribed, shutIn;

    public void Bind(int id) => coopId = id;

    void Start()
    {
        Spawn();
        if (LivestockManager.Instance != null)
        {
            LivestockManager.Instance.Changed += OnFlockChanged;
            subscribed = true;
        }
    }

    void OnDestroy()
    {
        if (subscribed && LivestockManager.Instance != null)
            LivestockManager.Instance.Changed -= OnFlockChanged;
    }

    void OnFlockChanged()
    {
        if (LivestockManager.Instance != null && (Shown() != birds.Count || Stale()))
            Spawn();
        else
            RescaleGrowing();
    }

    // The birds drawn: all but a hen sitting on her nest in the house (a hen sitting a hidden nest out in the yard is drawn there, FR1).
    int Shown()
    {
        int n = 0;
        foreach (BirdState b in LivestockManager.Instance.BirdsIn(coopId))
            if (Drawn(b))
                n++;
        return n;
    }

    static bool Drawn(BirdState b) => b.clutch <= 0 || LivestockManager.Instance.SittingOutside(b);

    // A load swaps every saved bird for a new one: redraw from the new ones.
    bool Stale()
    {
        List<BirdState> now = LivestockManager.Instance.BirdsIn(coopId);
        foreach (Bird b in birds)
            if (!now.Contains(b.state))
                return true;
        return false;
    }

    // A growing bird is redrawn when it stops being a chick, and grows a little each hour until grown (L1b).
    void RescaleGrowing()
    {
        foreach (BirdState state in LivestockManager.Instance.BirdsIn(coopId))
        {
            Bird b = birds.Find(x => x.id == state.id);
            if (b == null || b.body == null || !state.hatched || ChickenRules.IsGrown(state.ageDays))
                continue;
            if (b.wasChick != ChickenRules.IsChick(state.ageDays))
            {
                Spawn();
                return;
            }
            b.body.localScale = b.baseScale * BodyScale(state);
        }
    }

    void Spawn()
    {
        foreach (Bird b in birds)
            if (b.body != null)
                Destroy(b.body.gameObject);
        birds.Clear();
        if (LivestockManager.Instance == null)
            return;
        foreach (BirdState state in LivestockManager.Instance.BirdsIn(coopId))
        {
            if (!Drawn(state))
                continue; // a broody hen stays on her nest in the house (L1b)
            Transform body = MakeBody(state);
            body.SetParent(transform, false);
            body.localPosition = RandomSpot();
            if (state.outside) // out in the yard (FR1): somewhere in her range, or on her hidden nest
                body.position = SittingNest(state, out Vector3 nest) ? nest : YardSpot();
            body.localRotation = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);
            var bird = new Bird { id = state.id, state = state, body = body, animator = body.GetComponentInChildren<Animator>(), target = body.localPosition, wait = Random.Range(0f, 4f), wasChick = ChickenRules.IsChick(state.ageDays), rooster = state.rooster && ChickenRules.IsGrown(state.ageDays), baseScale = body.localScale / BodyScale(state) };
            birds.Add(bird);
            Play(bird, "idle");
        }
        shutIn = false;
    }

    // The size a bird is drawn at: a chick its prefab's own size growing to half again; a growing pullet or cockerel from 0.6 to full; a rooster larger.
    static float BodyScale(BirdState state)
    {
        float grown = state.rooster ? (Resources.Load<GameObject>(RoosterArt) != null ? RoosterArtScale : RoosterScale) : 1f;
        if (ChickenRules.IsChick(state.ageDays))
            return 1f + 0.5f * state.ageDays / ChickenRules.ChickAgeDays;
        if (ChickenRules.IsGrown(state.ageDays))
            return grown;
        float t = (state.ageDays - ChickenRules.ChickAgeDays) / (ChickenRules.GrownAgeDays - ChickenRules.ChickAgeDays);
        return Mathf.Lerp(0.6f, grown, t);
    }

    static Transform MakeBody(BirdState state)
    {
        bool chick = ChickenRules.IsChick(state.ageDays);
        GameObject prefab = chick ? Resources.Load<GameObject>("Art/livestock_chick_" + (state.variant % 2))
                                  : Resources.Load<GameObject>("Art/livestock_hen_" + Mathf.Clamp(state.variant, 0, ChickenRules.Variants - 1));
        if (chick && Resources.Load<GameObject>(ChickArt) != null)
            prefab = Resources.Load<GameObject>(ChickArt); // Mike's chick (2026-12-05), skinned on the pack chick's skeleton
        if (!chick && state.rooster && Resources.Load<GameObject>(RoosterArt) != null)
            prefab = Resources.Load<GameObject>(RoosterArt); // Mike's rooster (2026-12-05), skinned on the hen's skeleton so her clips drive it
        GameObject go;
        if (prefab != null)
        {
            go = Instantiate(prefab);
            go.name = state.rooster ? "Rooster" : "Hen";
            foreach (Collider c in go.GetComponentsInChildren<Collider>())
                Destroy(c);
        }
        else
        {
            go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Destroy(go.GetComponent<Collider>());
            go.name = state.rooster ? "Rooster" : "Hen";
            go.transform.localScale = chick ? new Vector3(0.08f, 0.1f, 0.12f) : new Vector3(0.22f, 0.3f, 0.34f);
            var block = new MaterialPropertyBlock();
            block.SetColor("_BaseColor", state.rooster ? new Color(0.6f, 0.25f, 0.12f) : new Color(0.92f, 0.9f, 0.84f));
            go.GetComponent<MeshRenderer>().SetPropertyBlock(block);
            var holder = new GameObject(go.name);
            go.transform.SetParent(holder.transform, false);
            go.transform.localPosition = new Vector3(0f, 0.15f, 0f);
            go = holder;
        }
        go.transform.localScale *= BodyScale(state);
        return go.transform;
    }

    static Vector3 RandomSpot()
    {
        Vector3 c = ChickenCoop.RunCentre;
        Vector2 h = ChickenCoop.RunHalf;
        return new Vector3(c.x + Random.Range(-h.x, h.x), 0f, c.z + Random.Range(-h.y, h.y));
    }

    static void Play(Bird bird, string stateName)
    {
        if (bird.animator == null || bird.animator.runtimeAnimatorController == null)
            return;
        int hash = Animator.StringToHash(stateName);
        if (bird.animator.HasState(0, hash))
            bird.animator.CrossFade(hash, 0.2f);
    }

    // Called every frame she walks: a cross-fade asked for on the frame the eat clip loops back on itself can be dropped, and she slid
    // along still pecking (playtest 2026-12-23). If she isn't in (or fading to) the state, ask again.
    static void KeepPlaying(Bird bird, string stateName)
    {
        Animator a = bird.animator;
        if (a == null || a.runtimeAnimatorController == null || !a.isActiveAndEnabled)
            return;
        int hash = Animator.StringToHash(stateName);
        if (a.GetCurrentAnimatorStateInfo(0).shortNameHash == hash || a.IsInTransition(0) && a.GetNextAnimatorStateInfo(0).shortNameHash == hash)
            return;
        Play(bird, stateName);
    }

    // --- Voices (AnimalVoices, 2026-12-07) ---
    // A grown rooster crows: the morning chorus from just before the birds come out (from inside the house, then the run), now and then
    // through the day, never at night. The hens cluck on a loop near the coop while they are out, when the coop_hens_loop clip is there.
    AudioSource crowSource, henSource, chickSource, songSource;
    float nextCrow = -1f, nextPeep;
    int lastEggs = -1; // the coop's eggs last frame (-1 until first seen, so a load doesn't sing)

    void Voices(bool night)
    {
        if (crowSource == null)
        {
            crowSource = AnimalVoices.Source(gameObject, 220f);
            AudioClip loop = AnimalVoices.Loop("coop_hens_loop");
            if (loop != null)
            {
                henSource = AnimalVoices.Source(gameObject, 35f, true);
                henSource.clip = loop;
                henSource.volume = 0.55f;
            }
        }

        bool anyRooster = false, anyBird = false;
        foreach (Bird b in birds)
        {
            anyBird |= b.body != null;
            anyRooster |= b.body != null && b.rooster;
        }
        float hour = AnimalVoices.Hour;
        if (anyRooster && Time.time >= nextCrow)
        {
            float wait = AnimalVoices.NextCrow(hour, Random.value);
            if (wait >= 0f)
            {
                if (nextCrow >= 0f)
                    AnimalVoices.PlayOne(crowSource, AnimalVoices.Clips("rooster_crow"), 1f);
                nextCrow = Time.time + wait;
            }
            else
                nextCrow = Time.time + 30f; // night: look again in a while
        }

        // Mike's sounds (2026-12-23): the chicks peep from among them by day, and a hen sings her egg song as an egg is laid (AnimalSoundRules).
        if (chickSource == null)
        {
            var peep = new GameObject("Chick Voice");
            peep.transform.SetParent(transform, false);
            chickSource = AnimalVoices.Source(peep, 25f);
            songSource = AnimalVoices.Source(gameObject, 60f);
        }
        Bird chick = null;
        foreach (Bird b in birds)
            if (b.body != null && b.body.gameObject.activeInHierarchy && b.wasChick && (chick == null || Random.value < 0.5f))
                chick = b;
        if (chick != null && !night && Time.time >= nextPeep)
        {
            nextPeep = Time.time + AnimalSoundRules.NextPeep(Random.value);
            chickSource.transform.position = chick.body.position;
            AnimalVoices.PlayOne(chickSource, AnimalVoices.Clips("chick_peep"), 0.7f);
        }
        WoodPileState coop = LivestockManager.FindCoop(coopId);
        int eggs = coop != null ? ChickenCoop.Eggs(coop) : 0;
        if (lastEggs >= 0 && AnimalSoundRules.SingsEggSong(lastEggs, eggs, night))
            AnimalVoices.PlayOne(songSource, AnimalVoices.Clips("hen_egg_song"), 0.8f);
        lastEggs = eggs;

        if (henSource != null)
        {
            bool cluck = anyBird && !night;
            if (cluck && !henSource.isPlaying)
            {
                henSource.time = Random.Range(0f, henSource.clip.length * 0.9f);
                henSource.Play();
            }
            else if (!cluck && henSource.isPlaying)
                henSource.Stop();
        }
    }

    static bool Night()
    {
        TimeManager time = TimeManager.Instance;
        if (time == null)
            return false;
        float hour = time.HourOfDay;
        return hour < DawnHour || hour >= DuskHour;
    }

    // --- Free range (FR1): the yard ---

    // The run's front gate, just outside the wire, in the coop's frame: the way out to the yard and back in.
    static Vector3 Gate => ChickenCoop.RunCentre + new Vector3(0f, 0f, ChickenCoop.RunHalf.y + 0.6f);

    static bool InRun(Vector3 local)
    {
        Vector3 c = ChickenCoop.RunCentre;
        Vector2 h = ChickenCoop.RunHalf;
        return Mathf.Abs(local.x - c.x) <= h.x + 0.3f && Mathf.Abs(local.z - c.z) <= h.y + 0.3f;
    }

    // A spot in the yard, in world space (never stuck: the coop itself when nothing is open). Walking from a point, only a spot she can
    // reach in a straight line without going through a fence.
    Vector3 YardSpot(Vector3? from = null)
    {
        Vector3 home = transform.TransformPoint(Gate);
        return FreeRangeRoam.Spot(home, FreeRangeRules.RangeMetres(FreeRangeKind.Chicken),
            p => FreeRangeRoam.OpenGround(p, home, false) && (from == null || FreeRangeRoam.ClearPath(from.Value, p, false)));
    }

    bool Clear(Vector3 localA, Vector3 localB) => FreeRangeRoam.ClearPath(transform.TransformPoint(localA), transform.TransformPoint(localB), false);

    // Out in the yard and heading in: back along her trail, the gate at the end of it.
    Vector3 HomeLeg(Bird b)
    {
        if (b.trail.Count == 0)
            return Gate;
        Vector3 next = b.trail[b.trail.Count - 1];
        b.trail.RemoveAt(b.trail.Count - 1);
        return next;
    }

    static bool SittingNest(BirdState state, out Vector3 at)
    {
        at = default;
        if (LivestockManager.Instance == null || !LivestockManager.Instance.SittingOutside(state))
            return false;
        HiddenNest nest = LivestockManager.Instance.Nests.Find(n => n.sitterId == state.id);
        if (nest == null)
            return false;
        at = new Vector3(nest.x, 0f, nest.z);
        at.y = FreeRangeRoam.Ground(at);
        return true;
    }

    static bool HeadingHome()
    {
        TimeManager time = TimeManager.Instance;
        return time != null && time.HourOfDay >= FreeRangeRules.HeadHomeHour && time.HourOfDay < FreeRangeRules.HomeByHour;
    }

    // Where a bird walks next: out through the gate to the yard while she is out, back through the gate into the run when she isn't.
    Vector3 NextTarget(Bird b, bool homeTime, bool closed)
    {
        Vector3 here = b.body.localPosition;
        bool inRun = InRun(here);
        if (inRun)
            b.trail.Clear();
        if (closed && !inRun)
            return HomeLeg(b); // shut out (FR1): they wait by the run for the door to open
        bool wantOut = b.state != null && b.state.outside && !homeTime;
        if (wantOut)
        {
            if (inRun)
                return Gate;
            Vector3 fromWorld = b.body.position;
            Vector3 spot = YardSpot(fromWorld);
            if (!FreeRangeRoam.ClearPath(fromWorld, spot, false))
                return here; // nowhere in sight to go: she pecks where she is a while
            FreeRangeRules.AddToTrail(b.trail, here, Clear);
            return transform.InverseTransformPoint(spot);
        }
        if (inRun)
            return RandomSpot();
        Vector3 toGate = Gate - here;
        toGate.y = 0f;
        return toGate.magnitude < 0.3f ? RandomSpot() : HomeLeg(b);
    }

    void Update()
    {
        WoodPileState coop = LivestockManager.FindCoop(coopId);
        bool closed = Night() || coop != null && ChickenCoop.DoorShut(coop); // the pop door shut keeps them in (L1c)
        bool homeTime = HeadingHome();
        bool anyShown = false;
        foreach (Bird b in birds)
        {
            if (b.body == null)
                continue;
            // Shut in at night or behind a shut door, unless out in the yard (shut out, or sitting a hidden nest): home by 7:30, placed there if not.
            bool show = !closed || b.state != null && b.state.outside;
            if (b.body.gameObject.activeSelf != show)
            {
                b.body.gameObject.SetActive(show);
                if (show)
                {
                    b.body.localPosition = ChickenCoop.DoorLocal; // out of the pop door in the morning
                    b.trail.Clear();
                    b.walking = false;
                    b.wait = 0f;
                }
            }
            anyShown |= show;
        }
        shutIn = !anyShown;
        Voices(closed);
        if (!anyShown)
            return;
        float dt = Time.deltaTime;
        foreach (Bird b in birds)
        {
            if (b.body == null || !b.body.gameObject.activeSelf)
                continue;
            if (SittingNest(b.state, out Vector3 nestAt))
            {
                b.body.position = nestAt; // she sits tight, day and night
                continue;
            }
            bool goingHome = !InRun(b.body.localPosition) && (homeTime || b.state == null || !b.state.outside);
            if (b.walking)
            {
                Vector3 to = b.target - b.body.localPosition;
                to.y = 0f;
                if (to.magnitude < 0.05f)
                {
                    b.walking = false;
                    b.wait = goingHome || InRun(b.body.localPosition) != InRun(b.target) ? 0f : Random.Range(2f, 7f);
                    Play(b, Random.value < 0.6f ? "eat" : "idle");
                    continue;
                }
                KeepPlaying(b, "walk");
                Quaternion face = Quaternion.LookRotation(to.normalized, Vector3.up);
                b.body.localRotation = Quaternion.RotateTowards(b.body.localRotation, face, TurnSpeed * dt);
                b.body.localPosition += to.normalized * Mathf.Min((goingHome ? HomeSpeed : WalkSpeed) * dt, to.magnitude);
                if (InRun(b.body.localPosition))
                    b.body.localPosition = new Vector3(b.body.localPosition.x, 0f, b.body.localPosition.z);
                else
                    b.body.position = new Vector3(b.body.position.x, FreeRangeRoam.Ground(b.body.position), b.body.position.z); // on the ground out in the yard
            }
            else
            {
                if (goingHome)
                    b.wait = 0f;
                b.wait -= dt;
                if (b.wait > 0f)
                    continue;
                b.target = NextTarget(b, homeTime, closed);
                b.walking = true;
                Play(b, "walk");
            }
        }
    }
}
