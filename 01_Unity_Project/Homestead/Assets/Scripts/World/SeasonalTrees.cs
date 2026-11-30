using System.Collections.Generic;
using UnityEngine;

// The hardwood forest through the year (Season_System.md: Visual Feedback) and snow on the trees
// (Weather_System.md: Visual Feedback). Leaves turn from green to their Fall colour across Fall, drop over its second
// half, leave the trees bare through Winter, and come back fresh and pale over early Spring. Snow settles on the
// crowns and branches on the same terms as SeasonalGround's ground snow. Presentation only.
//
// How: the tree meshes (PropertyTerrainBuilder) give every leaf face and snow cap its own random value in the
// material's alpha. Raising the alpha cutoff hides faces one at a time, so crowns thin out and snow patches appear
// gradually rather than all at once. The terrain's tree prototypes are swapped for play-time copies with their own
// material instances (on RuntimeTerrain's copy of the terrain data), so no prefab or material asset is modified.
// Material slots on the tree prefabs: 0 bark, 1 leaves, 2 snow on the crown, 3 snow on the branches. Art trees keep their
// renderers on LOD children; every renderer in the tree is given the same copies.
public class SeasonalTrees : MonoBehaviour
{
    // 0-1: how much of their leaves deciduous trees have right now (0 in Winter), for the sun's canopy shade
    // (OverheadCover.SunBlocked). 1 when no SeasonalTrees is running.
    public static float LeafAmount { get; private set; } = 1f;

    [Tooltip("Season progress through Fall over which leaves change colour.")]
    [SerializeField] Vector2 colourChangeInFall = new Vector2(0f, 0.55f);
    [Tooltip("Season progress through Fall over which leaves drop (matches SeasonalGround's leaf litter).")]
    [SerializeField] Vector2 leafDropInFall = new Vector2(0.45f, 1f);
    [Tooltip("Season progress through Spring over which leaves grow back.")]
    [SerializeField] Vector2 leafOutInSpring = new Vector2(0f, 0.45f);
    [Tooltip("Late-Fall leaves still on the tree fade toward brown by this much.")]
    [SerializeField, Range(0f, 1f)] float lateFallBrowning = 0.4f;
    [SerializeField] Color brownLeaf = new Color(0.3f, 0.18f, 0.08f);

    const float UpdateInterval = 0.5f;

    sealed class Prototype
    {
        public SeasonalFoliage foliage;
        // One copy per material per slot, shared by all of the tree's detail levels (art trees have three).
        public readonly List<Material> leaves = new List<Material>(), crownSnow = new List<Material>(), branchSnow = new List<Material>();
    }

    readonly List<Prototype> prototypes = new List<Prototype>();
    readonly List<Object> created = new List<Object>();
    SeasonalGround ground;
    float nextUpdate;

    void Start()
    {
        Terrain terrain = Terrain.activeTerrain;
        if (terrain == null || terrain.terrainData == null)
        {
            enabled = false;
            return;
        }

        TerrainData data = RuntimeTerrain.Data(terrain);
        TreePrototype[] treePrototypes = data.treePrototypes;
        for (int i = 0; i < treePrototypes.Length; i++)
        {
            GameObject prefab = treePrototypes[i].prefab;
            if (prefab == null || !prefab.TryGetComponent(out SeasonalFoliage foliage))
                continue;
            MeshRenderer prefabRenderer = prefab.GetComponentInChildren<MeshRenderer>();
            if (prefabRenderer == null || prefabRenderer.sharedMaterials.Length < 4)
                continue;

            // A hidden copy far below the world (the terrain only reads its mesh, materials and collider).
            GameObject copy = Instantiate(prefab, new Vector3(0f, -10000f, 0f), Quaternion.identity);
            copy.name = prefab.name + " (runtime)";
            copy.hideFlags = HideFlags.HideAndDontSave;
            created.Add(copy);

            var prototype = new Prototype { foliage = copy.GetComponent<SeasonalFoliage>() };
            // Copies are made per slot, so a material used in two slots (crown and branch snow) gets one copy for each.
            var copies = new Dictionary<Material, Material>[4];
            for (int m = 0; m < copies.Length; m++)
                copies[m] = new Dictionary<Material, Material>();
            foreach (MeshRenderer renderer in copy.GetComponentsInChildren<MeshRenderer>(true))
            {
                Material[] materials = renderer.sharedMaterials;
                for (int m = 0; m < materials.Length; m++)
                {
                    if (materials[m] == null)
                        continue;
                    if (m >= copies.Length)
                    {
                        materials[m] = new Material(materials[m]);
                        created.Add(materials[m]);
                        continue;
                    }
                    if (!copies[m].TryGetValue(materials[m], out Material instance))
                    {
                        instance = new Material(materials[m]);
                        created.Add(instance);
                        copies[m][materials[m]] = instance;
                        if (m == 1) prototype.leaves.Add(instance);
                        else if (m == 2) prototype.crownSnow.Add(instance);
                        else if (m == 3) prototype.branchSnow.Add(instance);
                    }
                    materials[m] = instance;
                }
                renderer.sharedMaterials = materials;
            }
            prototypes.Add(prototype);
            treePrototypes[i] = new TreePrototype
            {
                prefab = copy,
                bendFactor = treePrototypes[i].bendFactor,
                navMeshLod = treePrototypes[i].navMeshLod,
            };
        }
        data.treePrototypes = treePrototypes;

        ground = FindAnyObjectByType<SeasonalGround>();
        Apply();
    }

    void OnDestroy()
    {
        foreach (Object item in created)
        {
            if (item != null)
                Destroy(item);
        }
    }

    void Update()
    {
        if (Time.unscaledTime < nextUpdate)
            return;
        nextUpdate = Time.unscaledTime + UpdateInterval;
        Apply();
    }

    void Apply()
    {
        TimeManager time = TimeManager.Instance;
        Season season = time != null ? time.CurrentSeason : Season.Summer;
        float progress = time != null ? time.SeasonProgress : 0.5f;
        float snow = ground != null ? ground.Amount : 0f;
        LeafAmount = LeavesFor(season, progress, 0f);

        foreach (Prototype prototype in prototypes)
        {
            SeasonalFoliage foliage = prototype.foliage;
            float leaves = foliage.deciduous ? LeavesFor(season, progress, foliage.winterKeep) : 1f;
            Color colour = ColourFor(foliage, season, progress);

            // Alpha values run 0.02–0.98, so a cutoff of 0 shows every face and 1 hides them all.
            float leafCutoff = 1f - leaves;
            // Crown snow only sits on leaves that are still there, covering `snow` of them.
            float crownCutoff = leafCutoff + (1f - leafCutoff) * (1f - snow);

            float fallMix = FallMixFor(season, progress) * foliage.fallVariety;
            Color alt = Color.Lerp(foliage.fallAltColor, brownLeaf, season == Season.Fall ? lateFallBrowning * Smooth(0.7f, 1f, progress) : 0f);
            foreach (Material material in prototype.leaves)
            {
                material.SetColor("_BaseColor", colour);
                material.SetFloat("_AlphaCutoff", leafCutoff);
                material.SetColor("_FallAltColor", alt);
                material.SetFloat("_FallMix", fallMix);
            }
            foreach (Material material in prototype.crownSnow)
                material.SetFloat("_AlphaCutoff", leaves > 0f ? crownCutoff : 1f);
            foreach (Material material in prototype.branchSnow)
                material.SetFloat("_AlphaCutoff", 1f - snow);
        }
    }

    // How far the trees picked for the second fall colour have turned to it: with the main colour change in Fall, none otherwise.
    float FallMixFor(Season season, float progress) =>
        season == Season.Fall ? Smooth(colourChangeInFall.x, colourChangeInFall.y, progress) : 0f;

    // keep: the share of dead leaves a marcescent tree holds through Winter (SeasonalFoliage.winterKeep); they drop as the new ones grow.
    float LeavesFor(Season season, float progress, float keep)
    {
        switch (season)
        {
            case Season.Fall: return Mathf.Lerp(1f, keep, Smooth(leafDropInFall.x, leafDropInFall.y, progress));
            case Season.Winter: return keep;
            case Season.Spring:
                float fresh = Smooth(leafOutInSpring.x, leafOutInSpring.y, progress);
                return Mathf.Max(fresh, keep * (1f - Smooth(leafOutInSpring.x, leafOutInSpring.y * 0.5f, progress)));
            default: return 1f;
        }
    }

    Color ColourFor(SeasonalFoliage foliage, Season season, float progress)
    {
        bool marcescent = foliage.winterKeep > 0f;
        switch (season)
        {
            case Season.Spring:
                Color spring = Color.Lerp(foliage.springColor, foliage.summerColor, Smooth(0.3f, 1f, progress));
                // A marcescent tree's dead leaves give way to the new ones over early Spring.
                return marcescent ? Color.Lerp(foliage.winterColor, spring, Smooth(leafOutInSpring.x, leafOutInSpring.y * 0.5f, progress)) : spring;
            case Season.Fall:
                Color turning = Color.Lerp(foliage.summerColor, foliage.fallColor,
                                           Smooth(colourChangeInFall.x, colourChangeInFall.y, progress));
                return Color.Lerp(turning, marcescent ? foliage.winterColor : brownLeaf, (marcescent ? 1f : lateFallBrowning) * Smooth(0.7f, 1f, progress));
            case Season.Winter:
                return marcescent ? foliage.winterColor : brownLeaf;
            default:
                return foliage.summerColor;
        }
    }

    static float Smooth(float from, float to, float value) => Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(from, to, value));
}
