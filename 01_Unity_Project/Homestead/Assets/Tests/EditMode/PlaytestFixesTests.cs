using System.IO;
using NUnit.Framework;
using UnityEngine;

// Mike's playtest of the cabin-addons branch (2026-12-26): the Trading Post's request board button, the Stored view's text under the frame,
// and the Chair that sat him facing its back.
public class PlaytestFixesTests
{
    static string SourceText(string relative) => File.ReadAllText(Path.Combine(Application.dataPath, relative)).Replace("\r\n", "\n");

    [Test]
    public void TheRequestBoardButtonSaysJobBoard()
    {
        string screen = SourceText("Scripts/UI/TradingPostScreen.cs");
        StringAssert.Contains("\"Job Board\"", screen);
        StringAssert.DoesNotContain(": \"Board\";", screen);
    }

    [Test]
    public void TheStoredViewKeepsItsTextInsideTheFrame()
    {
        string view = SourceText("Scripts/UI/StoredView.cs");
        StringAssert.Contains("inner.Fill(StoredView.Padding", view);
        StringAssert.Contains("UiKit.Heading(inner,", view);
        StringAssert.Contains("UiKit.ScrollList(inner,", view);
    }

    [Test]
    public void TheChairsArtIsTurnedSoItsFrontFacesTheSitter()
    {
        // The Chair's art has its back at -Z; seats sit you facing -Z, so its art is turned round. The stool has no back.
        GameObject chair = Resources.Load<GameObject>("Art/item_chair");
        Assert.That(chair, Is.Not.Null);
        float top = 0f, sum = 0f;
        int n = 0;
        foreach (MeshFilter mf in chair.GetComponentsInChildren<MeshFilter>(true))
            foreach (Vector3 v in mf.sharedMesh.vertices)
                top = Mathf.Max(top, (chair.transform.worldToLocalMatrix * mf.transform.localToWorldMatrix).MultiplyPoint3x4(v).y);
        foreach (MeshFilter mf in chair.GetComponentsInChildren<MeshFilter>(true))
            foreach (Vector3 v in mf.sharedMesh.vertices)
            {
                Vector3 p = (chair.transform.worldToLocalMatrix * mf.transform.localToWorldMatrix).MultiplyPoint3x4(v);
                if (p.y > top * 0.75f) { sum += p.z; n++; }
            }
        Assert.That(sum / n, Is.LessThan(0f), "the chair's back is at -Z in its art");
        Assert.That(FurnitureRules.ArtTurned(WorkshopRules.ChairId), Is.True);
        Assert.That(FurnitureRules.ArtTurned(WorkshopRules.StoolId), Is.False);
        StringAssert.Contains("FurnitureRules.ArtTurned(", SourceText("Scripts/World/FurnitureView.cs"));
    }
}
