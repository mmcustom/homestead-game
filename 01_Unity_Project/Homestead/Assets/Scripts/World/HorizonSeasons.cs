using UnityEngine;

// Forest F4: the horizon through the year (HorizonRules). Sits on the "Horizon" object HorizonBuilder puts in the World scene. Every few
// seconds it tints the wooded foothills for the season and the snow on the ground, and gives each mountain the texture for where the snow
// line is: the pack's own full snow, snow to the middle slopes, or snow on the peaks only. It also opens the main camera's view far enough
// to see the range. Presentation only.
public class HorizonSeasons : MonoBehaviour
{
    [System.Serializable]
    public struct Mountain
    {
        public Renderer[] renderers;
        public Texture fullSnow, midSnow, peaksOnly;
    }

    [SerializeField] Renderer[] foothills;
    [SerializeField] Mountain[] mountains;

    Material foothillMaterial;
    Material[] mountainMaterials;
    SeasonalGround ground;
    float nextUpdate;
    int look = -1;

    public void Configure(Renderer[] foothillRenderers, Mountain[] ranges)
    {
        foothills = foothillRenderers;
        mountains = ranges;
    }

    void Start()
    {
        // One instance of each material, so the assets are never changed.
        if (foothills != null && foothills.Length > 0 && foothills[0] != null)
        {
            foothillMaterial = new Material(foothills[0].sharedMaterial);
            foreach (Renderer r in foothills)
                if (r != null) r.sharedMaterial = foothillMaterial;
        }
        if (mountains != null)
        {
            mountainMaterials = new Material[mountains.Length];
            for (int i = 0; i < mountains.Length; i++)
            {
                if (mountains[i].renderers == null || mountains[i].renderers.Length == 0 || mountains[i].renderers[0] == null)
                    continue;
                mountainMaterials[i] = new Material(mountains[i].renderers[0].sharedMaterial);
                foreach (Renderer r in mountains[i].renderers)
                    if (r != null) r.sharedMaterial = mountainMaterials[i];
            }
        }
        ground = FindAnyObjectByType<SeasonalGround>();
        Apply();
    }

    void OnDestroy()
    {
        if (foothillMaterial != null) Destroy(foothillMaterial);
        if (mountainMaterials != null)
            foreach (Material m in mountainMaterials)
                if (m != null) Destroy(m);
    }

    void Update()
    {
        if (Time.unscaledTime < nextUpdate)
            return;
        nextUpdate = Time.unscaledTime + 2f;
        Apply();
    }

    void Apply()
    {
        Camera main = Camera.main;
        if (main != null && main.farClipPlane < HorizonRules.FarClip)
            main.farClipPlane = HorizonRules.FarClip;

        TimeManager time = TimeManager.Instance;
        int season = time != null ? (int)time.CurrentSeason : 1;
        float progress = time != null ? time.SeasonProgress : 0.5f;
        float snow = ground != null ? ground.Amount : 0f;

        if (foothillMaterial != null)
        {
            var (r, g, b) = HorizonRules.FoothillTint(season, progress, snow);
            foothillMaterial.SetColor("_BaseColor", new Color(r, g, b));
        }

        int now = HorizonRules.SnowLook(season, progress, snow);
        if (now == look || mountainMaterials == null)
            return;
        look = now;
        for (int i = 0; i < mountains.Length; i++)
        {
            if (mountainMaterials[i] == null)
                continue;
            Texture t = now == HorizonRules.FullSnow ? mountains[i].fullSnow : now == HorizonRules.MidSnow ? mountains[i].midSnow : mountains[i].peaksOnly;
            if (t != null)
                mountainMaterials[i].SetTexture("_BaseColorMap", t);
        }
    }
}
