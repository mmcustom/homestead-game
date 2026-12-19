using System.IO;
using NUnit.Framework;
using UnityEngine;

// Using and taking out the modular cabin's Wood Stove (docs/superpowers/specs/2026-12-18-wood-stove-design.md). The stove is drawn by its fire, so
// E, R, F and G are the fire's own; with the Hammer, fire out, R takes the whole stove out: the stove and a pot on it come back through the fire's
// pieces (FireManager.RemoveFire), the unburnt Firewood and the Ash with them. Engine code is checked by its source text.
public class CabinStoveTests
{
    static string SourceText(string relative) => File.ReadAllText(Path.Combine(Application.dataPath, relative)).Replace("\r\n", "\n");

    static string Wood => SourceText("Scripts/Managers/WoodManager.cs");
    static string Fires => SourceText("Scripts/Managers/FireManager.cs");

    static string Body(string source, string signature)
    {
        int at = source.IndexOf(signature);
        Assert.That(at, Is.GreaterThanOrEqualTo(0), signature + ": found");
        int end = source.IndexOf("\n    }\n", at);
        return source.Substring(at, (end < 0 ? source.Length : end) - at);
    }

    static string TakeOut => Body(Wood, "public string TakeOutStove(WoodPileState stove, Transform view)");

    [Test]
    public void ItIsTheFire()
    {
        StringAssert.Contains("StoveOwning(fire) != null", Body(Wood, "public bool IsStructureFire(CampfireState fire)"), "never a plain Campfire to dismantle");
        StringAssert.Contains("if (wood.StoveOwning(fire) != null)\n            return HearthRules.Host.Hearth;", Body(Fires, "public HearthRules.Host HostOf(CampfireState fire)"));
        string prompt = Body(Fires, "public string PieceSecondaryPrompt(CampfireState fire)");
        StringAssert.Contains("Take out the Wood Stove  (put the fire out first)", prompt);
        StringAssert.Contains("Take out the Wood Stove  (it comes back whole)", prompt);
        StringAssert.Contains("ToolStatus.Flash(WoodManager.Instance.TakeOutStove(stove, view), 4f);", Body(Fires, "public bool PieceSecondary(CampfireState fire)"));
        StringAssert.Contains("if (StoveFire(pile) == fire)", Body(Wood, "public WoodPileState StoveOwning(CampfireState fire)"));
    }

    [Test]
    public void ALitStoveStaysPut()
    {
        string take = TakeOut;
        int lit = take.IndexOf("if (fire != null && fire.lit)\n            return StoveRules.StillLit;");
        Assert.That(lit, Is.GreaterThanOrEqualTo(0), "refused while lit");
        Assert.That(lit, Is.LessThan(take.IndexOf("RemoveFire(")), "before the fire goes");
        Assert.That(lit, Is.LessThan(take.IndexOf("RemovePile(stove);")), "before the stove goes");
    }

    [Test]
    public void TheStoveComesBackOnce()
    {
        string take = TakeOut;
        StringAssert.Contains("refund.Return(FireManager.FirewoodId, Mathf.FloorToInt(fire.fuelHours / fires.HoursPerFirewood));", take);
        StringAssert.Contains("refund.Return(AshRules.ItemId, FireManager.AshReady(fire));", take);
        StringAssert.Contains("fires.RemoveFire(fire);", take);
        StringAssert.Contains("RemovePile(stove);", take);
        // The fire's pieces bring the stove back; only a stove whose fire was lost gives it back itself.
        int own = take.IndexOf("refund.Return(HearthRules.StoveId, 1);");
        Assert.That(own, Is.GreaterThan(take.IndexOf("else")), "only in the no-fire branch");
        Assert.That(own, Is.GreaterThan(take.IndexOf("fires.RemoveFire(fire);")));
    }

    [Test]
    public void DismantlingTheCabinTakesTheStoveOut()
    {
        string dismantle = Body(Wood, "public string DismantleCabin(WoodPileState cabin, Transform view)");
        int take = dismantle.IndexOf("TakeOutStove(stove, view);");
        Assert.That(take, Is.GreaterThanOrEqualTo(0));
        Assert.That(take, Is.LessThan(dismantle.IndexOf("RemovePile(cabin);")), "the stove first");
        StringAssert.Contains("let the stove's fire burn out first", dismantle);
    }
}
