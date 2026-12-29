using System;
using UnityEngine;

// Open water the player can use by looking at it within reach (First_Person_Controller.md's "Draw Water"
// interaction). With the Bucket or a Canteen equipped it fills them (Water_System.md's Hand Carrying), otherwise it
// drinks on the spot. Needs a collider the interaction raycast can hit; on the property's water surface that collider
// sits on the Water layer, which doesn't collide with the player, so the player still wades through the creek rather
// than standing on it.
//
// One water surface covers the whole spring → creek → pond system, so quality is by zone: the nearest zone containing
// the player wins, otherwise the default. Drinking here carries the quality's illness risk, scaled to the amount drunk
// (Water Purification); collected water keeps its quality until it's boiled.
public class WaterSource : MonoBehaviour, IInteractable
{
    public const string BucketItemId = "bucket";
    // Litres one Bucket holds (Water_System.md's Hand Carrying; 1 L of water = 1 kg), for anything that fills Buckets.
    public const int LitresPerBucket = 10;

    [Serializable]
    public struct QualityZone
    {
        public string name;
        public Vector3 center;
        [Min(0f)] public float radius;
        public WaterQuality quality;
    }

    [Tooltip("Hydration restored per drink.")]
    [SerializeField, Min(0f)] float hydrationPerDrink = 20f;
    [Tooltip("Quality anywhere not covered by a zone (Water_System.md: fast-moving creeks are Good).")]
    [SerializeField] WaterQuality defaultQuality = WaterQuality.Good;
    [SerializeField] QualityZone[] zones = Array.Empty<QualityZone>();

    PlayerController lastPlayer;

    public string InteractionPrompt
    {
        get
        {
            Vector3 at = lastPlayer != null ? lastPlayer.transform.position : transform.position;
            WaterQuality quality = QualityAt(at);
            string zone = ZoneAt(at);
            string pond = PondManager.PromptNote(zone) + StreamManager.PromptNote(zone); // at most one is ever non-empty
            pond = pond.Length > 0 ? "  —  " + pond : "";
            int fill = FillableLitres();
            if (fill > 0)
                return $"Fill {InventoryManager.Instance.EquippedTool.DisplayName}  ({quality} water, {fill} L){pond}";
            return $"Drink  ({quality} water{RiskNote(quality)}){pond}";
        }
    }

    static string RiskNote(WaterQuality quality)
    {
        switch (quality)
        {
            case WaterQuality.Excellent: return "";
            case WaterQuality.Good: return ", slight risk of sickness";
            case WaterQuality.Questionable: return ", risk of sickness";
            default: return ", high risk of sickness";
        }
    }

    public void Configure(WaterQuality fallback, QualityZone[] qualityZones)
    {
        defaultQuality = fallback;
        zones = qualityZones ?? Array.Empty<QualityZone>();
    }

    // --- Dug ponds (2026-12-29, docs/superpowers/specs/2026-12-29-dug-ponds-design.md) ---
    // A dug pond carries its own WaterSource: still water (Questionable, then its pond's Low / Very Low shift), one zone named for the pond. It is not
    // the property's water: everything that means "the creek, the spring and the Bass Hole" asks for Property, never FindAnyObjectByType.

    public bool IsDug { get; private set; }

    public void ConfigureDug(string pondName, Vector3 centre, float radius)
    {
        IsDug = true;
        defaultQuality = WaterQuality.Questionable;
        zones = new[] { new QualityZone { name = pondName, center = centre, radius = radius, quality = WaterQuality.Questionable } };
    }

    static WaterSource property;

    // The property's one water surface (spring, creek, Bass Hole): the first enabled WaterSource that isn't a dug pond, found again once gone.
    public static WaterSource Property
    {
        get
        {
            if (property != null && property.isActiveAndEnabled && !property.IsDug)
                return property;
            property = null;
            foreach (WaterSource w in FindObjectsByType<WaterSource>(FindObjectsSortMode.None))
            {
                if (w.isActiveAndEnabled && !w.IsDug)
                {
                    property = w;
                    break;
                }
            }
            return property;
        }
    }

    // The quality zone a point is in (e.g. "Spring Hollow" or "Bass Hole pond"), or null for the default water.
    public string ZoneAt(Vector3 position)
    {
        if (IsDug && zones.Length > 0)
            return zones[0].name; // a dug pond's water is its pond's from anywhere on the bank (final review, 2026-12-29)
        string found = null;
        float best = float.MaxValue;
        foreach (QualityZone zone in zones)
        {
            float d = Vector2.Distance(new Vector2(position.x, position.z), new Vector2(zone.center.x, zone.center.z));
            if (d <= zone.radius && d < best)
            {
                best = d;
                found = zone.name;
            }
        }
        return found;
    }

    public WaterQuality QualityAt(Vector3 position)
    {
        if (IsDug && zones.Length > 0)
        {
            // Its pond's shift only: a dug pond is never the creek, so the creek's high water and floods don't reach it (final review, 2026-12-29).
            WaterQuality still = zones[0].quality;
            return (WaterQuality)Mathf.Min((int)still + PondManager.TiersWorse(zones[0].name), (int)WaterQuality.Unsafe);
        }
        WaterQuality quality = defaultQuality;
        string found = null;
        float best = float.MaxValue;
        foreach (QualityZone zone in zones)
        {
            float d = Vector2.Distance(new Vector2(position.x, position.z), new Vector2(zone.center.x, zone.center.z));
            if (d <= zone.radius && d < best)
            {
                best = d;
                quality = zone.quality;
                found = zone.name;
            }
        }
        // A drying or overflowing pond's water is worse (Pond Drying, floods), and so is a high or flooded creek's (zone null):
        // the one place every drink and fill reads its quality from. The tiers add, capped at Unsafe.
        int tiersWorse = PondManager.TiersWorse(found) + StreamManager.TiersWorse(found);
        return (WaterQuality)Mathf.Min((int)quality + tiersWorse, (int)WaterQuality.Unsafe);
    }

    public QualityZone[] Zones => zones;

    public bool CanInteract(PlayerController player)
    {
        lastPlayer = player;
        return FillableLitres() > 0 ||
               (SurvivalManager.Instance != null && SurvivalManager.Instance.Hydration < SurvivalManager.MaxValue);
    }

    public void Interact(PlayerController player)
    {
        lastPlayer = player;
        int fill = FillableLitres();
        if (fill > 0)
        {
            string itemId = WaterQualities.ItemId(QualityAt(player.transform.position));
            InventoryManager.Instance.AddToPlayer(itemId, fill);
            ToolEvents.RaiseFilled(); // the hands dip the vessel (Hands M0c-2)
            return;
        }

        if (SurvivalManager.Instance != null && SurvivalManager.Instance.Hydration < SurvivalManager.MaxValue)
        {
            SurvivalManager survival = SurvivalManager.Instance;
            survival.Drink(hydrationPerDrink);
            ToolEvents.RaiseDrank(); // the hands lift it (Hands M0c-2)
            if (AudioManager.Instance != null)
                AudioManager.Instance.Play(SoundCue.Drink);

            // The item's chance is per litre (HydrationPerLitre); a drink of a different size scales it.
            WaterQuality quality = QualityAt(player.transform.position);
            float perLitre = WaterQualities.IllnessChance(quality);
            float chance = 1f - Mathf.Pow(1f - perLitre, hydrationPerDrink / WaterQualities.HydrationPerLitre);
            SurvivalManager.Sickness before = survival.SicknessLevel;
            if (survival.RollIllness(chance))
                ToolStatus.Flash($"The {quality.ToString().ToLower()} water — {Food.SickMessage(before, survival.SicknessLevel)}", 5f);
        }
    }

    // With the Bucket or a Canteen equipped: how many litres would go in — every carried bucket and canteen fills
    // between them, limited by what the player can still carry. 0 when neither is equipped or they're all full.
    int FillableLitres()
    {
        InventoryManager inventory = InventoryManager.Instance;
        string equipped = inventory != null && inventory.EquippedTool != null ? inventory.EquippedTool.Id : null;
        if (!WaterQualities.IsVessel(equipped))
            return 0;

        int room = WaterQualities.Capacity(inventory.Player) - WaterQualities.LitresCarried(inventory.Player);
        if (room <= 0)
            return 0;

        ItemDefinition water = ItemDatabase.Get(WaterQualities.ItemId(defaultQuality));
        return water != null ? Mathf.Min(room, inventory.Player.SpaceFor(water)) : 0;
    }
}
