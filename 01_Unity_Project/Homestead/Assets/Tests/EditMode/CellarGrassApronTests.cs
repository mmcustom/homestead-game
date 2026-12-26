using System;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

// Mike, 2026-12-25: "can we get rid of the rectangle of brown dirt or ground after its build?" The finished cellar's ring (it still has to cover the
// opened terrain cells) is sodded with the terrain's own grass, laid on the terrain's own texture grid so it runs on from the field without a seam. The
// site, being dug, keeps its fresh dirt.
public class CellarGrassApronTests
{
    static string SourceText(string relative) => File.ReadAllText(Path.Combine(Application.dataPath, relative)).Replace("\r\n", "\n");

    static Type Skirt => AppDomain.CurrentDomain.GetAssemblies().Select(a => a.GetType("GroundSkirt")).First(t => t != null);

    [Test]
    public void TheFinishedCellarsRingIsGrassAndTheSitesIsDirt()
    {
        Assert.That(SourceText("Scripts/World/WoodPile.cs"), Does.Contain("GroundSkirt.Ring(transform, pieces, RootCellarRules.ApronStrips(), GroundSkirt.DugEarth, landing: true, grassed: true);"));
        Assert.That(SourceText("Scripts/World/PlacedStructure.cs"), Does.Contain("GroundSkirt.Ring(parent, pieces, RootCellarRules.ApronStrips(), GroundSkirt.DugEarth);"), "the site being dug stays dirt");
    }

    // The texture coordinate a terrain layer gives a world point: (world - terrain corner) / tile size + tile offset, the same everywhere on the field.
    // The sod's mesh carries metres from the terrain's corner, and the layer's tiling goes on as the texture's scale and offset, so whichever layer is
    // shown lines up with the field's.
    [Test]
    public void TheCoverIsLaidOnTheTerrainsOwnTextureGrid()
    {
        var world = new Vector3(12f, 3f, -7f);
        var corner = new Vector3(-240f, 0f, -240f);
        var tile = new Vector2(4f, 3f);
        var offset = new Vector2(0.5f, 0.25f);
        var uv = (Vector2)Skirt.GetMethod("TerrainUV").Invoke(null, new object[] { world, corner, tile, offset });
        Assert.That(uv.x, Is.EqualTo((12f + 240f) / 4f + 0.5f).Within(1e-4));
        Assert.That(uv.y, Is.EqualTo((-7f + 240f) / 3f + 0.25f).Within(1e-4));
        var st = (Vector4)Skirt.GetMethod("LayerST").Invoke(null, new object[] { tile, offset });
        Assert.That((world.x - corner.x) * st.x + st.z, Is.EqualTo(uv.x).Within(1e-4));
        Assert.That((world.z - corner.z) * st.y + st.w, Is.EqualTo(uv.y).Within(1e-4));
    }

    // In winter the field is snow (Mike's test game: a green rectangle in the snow): the sod wears whatever layer is heaviest on the ground round it.
    [Test]
    public void TheCoverWearsTheHeaviestLayerRoundIt()
    {
        var heaviest = Skirt.GetMethod("HeaviestLayer");
        Assert.That((int)heaviest.Invoke(null, new object[] { new[] { 0.7f, 0.1f, 0f, 0f, 0f, 0.05f, 0.15f } }), Is.EqualTo(0), "grass");
        Assert.That((int)heaviest.Invoke(null, new object[] { new[] { 0.2f, 0f, 0f, 0f, 0f, 0.1f, 0.7f } }), Is.EqualTo(6), "snow");
        Assert.That((int)heaviest.Invoke(null, new object[] { new float[0] }), Is.EqualTo(-1), "no terrain");
    }
}
