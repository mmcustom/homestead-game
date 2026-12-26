using UnityEngine;

// The Spring Hollow cascade's moving water (Mike, 2026-12-25; placed by Homestead > Place Spring Cascade). At play time a thin stream of
// droplets falls from the Lip into the pool, on WorldFx's soft-particle look (the Kiln Smoke material with the droplet sprite). Swap point:
// a prefab at Resources/Art/fx_spring_trickle is used instead when it exists (placed at the Lip, pointing down). Looks only.
public class SpringCascade : MonoBehaviour
{
    public const string TricklePrefab = "Art/fx_spring_trickle";
    static readonly Color WaterTint = new Color(0.78f, 0.84f, 0.88f, 0.55f);

    [SerializeField] Transform lip;
    [SerializeField] float waterLevel;

    public Transform Lip => lip;

    public void Setup(Transform lipPoint, float pool)
    {
        lip = lipPoint;
        waterLevel = pool;
    }

    void Start()
    {
        if (!Application.isPlaying || lip == null)
            return;
        var art = Resources.Load<GameObject>(TricklePrefab);
        if (art != null)
        {
            Instantiate(art, lip.position, Quaternion.identity, lip);
            return;
        }
        BuildTrickle();
    }

    void BuildTrickle()
    {
        var go = new GameObject("Trickle");
        go.transform.SetParent(lip, false);
        go.transform.rotation = Quaternion.LookRotation(Vector3.down);
        var ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        float fall = Mathf.Max(0.3f, lip.position.y - waterLevel);

        ParticleSystem.MainModule main = ps.main;
        main.loop = true;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.gravityModifier = 1f;
        main.startSpeed = 0.4f;
        main.startLifetime = Mathf.Sqrt(2f * fall / 9.81f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.05f, 0.11f);
        main.maxParticles = 200;
        ParticleSystem.EmissionModule emission = ps.emission;
        emission.rateOverTime = 90f;
        ParticleSystem.ShapeModule shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Cone;
        shape.angle = 3f;
        shape.radius = 0.12f;

        var r = go.GetComponent<ParticleSystemRenderer>();
        r.renderMode = ParticleSystemRenderMode.Stretch;
        r.velocityScale = 0.05f;
        r.lengthScale = 1.6f;
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        var template = Resources.Load<Material>("KilnSmoke");
        if (template != null)
        {
            var m = new Material(template) { name = "Spring Trickle" };
            Texture2D tex = Resources.Load<Texture2D>("Art/fx_droplet");
            if (tex != null)
            {
                m.SetTexture("_UnlitColorMap", tex);
                m.SetTexture("_MainTex", tex);
            }
            m.SetColor("_UnlitColor", WaterTint);
            m.SetColor("_Color", WaterTint);
            r.sharedMaterial = m;
        }
        ps.Play();
    }
}
