using System.Collections.Generic;
using UnityEngine;

// Animal voices (Mike, 2026-12-07): clips in Resources/Audio/Animals named <voice>_<n> (rooster_crow_1, turkey_call_3, ...), played as 3D sounds
// on the Ambient mixer group from the animal itself. Mike's first ones are cut from "Turkey and rooster duet 10/30/2020" by PianoFarm
// (freesound.org/s/583020, CC BY 4.0; credited in Asset_Credits.md).
//   * A wild animal with a <species>_call voice (the turkey) calls now and then by day while it is calm (WildCall, added by Animal).
//   * The coop's rooster crows: a few times in the first hours after dawn, now and then through the day, never at night (CoopFlock).
//   * The coop's hens: a looping cluck near the coop while they are out, if Resources/Audio/Animals/coop_hens_loop is there.
// Without the clips nothing plays. The timing rules are pure, for the tests.
public static class AnimalVoices
{
    public const string Folder = "Audio/Animals/";
    public const float DayStart = 6f, DayEnd = 19.5f;      // when wild animals call
    public const float CrowFrom = 5.5f, CrowDawnEnd = 9f;  // the rooster's morning chorus, from just before the birds come out

    static readonly Dictionary<string, AudioClip[]> cache = new Dictionary<string, AudioClip[]>();

    // Every clip of a voice, in number order (empty when there are none).
    public static AudioClip[] Clips(string voice)
    {
        if (cache.TryGetValue(voice, out AudioClip[] found))
            return found;
        var list = new List<AudioClip>();
        for (int n = 1; n < 50; n++)
        {
            var clip = Resources.Load<AudioClip>(Folder + voice + "_" + n);
            if (clip == null)
                break;
            list.Add(clip);
        }
        AudioClip[] clips = list.ToArray();
        cache[voice] = clips;
        return clips;
    }

    public static AudioClip Loop(string name) => Resources.Load<AudioClip>(Folder + name);

    // Wild animals call by day only.
    public static bool CallsAt(float hour) => hour >= DayStart && hour < DayEnd;

    // Seconds until a calm wild animal calls again.
    public static float NextCall(float random01) => Mathf.Lerp(25f, 90f, random01);

    // Seconds until the rooster crows again at this hour: often in the morning chorus, now and then by day, never at night (-1).
    public static float NextCrow(float hour, float random01)
    {
        if (hour >= CrowFrom && hour < CrowDawnEnd)
            return Mathf.Lerp(35f, 110f, random01);
        if (hour >= CrowDawnEnd && hour < DayEnd)
            return Mathf.Lerp(240f, 720f, random01);
        return -1f;
    }

    public static float Hour => TimeManager.Instance != null ? TimeManager.Instance.HourOfDay : 12f;

    // A 3D source on the Ambient group, heard out to maxDistance (a crow or a gobble carries a long way).
    public static AudioSource Source(GameObject host, float maxDistance, bool loop = false)
    {
        var source = host.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.loop = loop;
        source.spatialBlend = 1f;
        source.rolloffMode = AudioRolloffMode.Logarithmic;
        source.minDistance = 4f;
        source.maxDistance = maxDistance;
        source.dopplerLevel = 0f;
        if (AudioManager.Instance != null)
            source.outputAudioMixerGroup = AudioManager.Instance.GetGroup(AudioChannel.Ambient);
        return source;
    }

    public static void PlayOne(AudioSource source, AudioClip[] clips, float volume = 0.9f)
    {
        if (source == null || clips == null || clips.Length == 0 || source.isPlaying)
            return;
        source.pitch = Random.Range(0.95f, 1.05f);
        source.PlayOneShot(clips[Random.Range(0, clips.Length)], volume);
    }
}

// A calm wild animal's calls (Animal adds it when its species has a <species>_call voice).
public class WildCall : MonoBehaviour
{
    Animal animal;
    AudioSource source;
    AudioClip[] clips;
    float next;

    public void Begin(Animal owner, AudioClip[] voice)
    {
        animal = owner;
        clips = voice;
        source = AnimalVoices.Source(gameObject, 140f);
        next = Time.time + AnimalVoices.NextCall(Random.value) * Random.value; // not all at once on load
    }

    void Update()
    {
        if (animal == null || animal.IsDead || Time.time < next)
            return;
        next = Time.time + AnimalVoices.NextCall(Random.value);
        if (AnimalVoices.CallsAt(AnimalVoices.Hour) && !animal.IsFleeing)
            AnimalVoices.PlayOne(source, clips);
    }
}
