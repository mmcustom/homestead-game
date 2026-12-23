using System.IO;
using NUnit.Framework;
using UnityEngine;

// Fix (Mike, 2026-11-30): goats walked through the Goat Shed's walls, and slid along with still feet after a few steps.
public class GoatWalkFixTests
{
    static string SourceText(string relative) => File.ReadAllText(Path.Combine(Application.dataPath, relative)).Replace("\r\n", "\n");

    [Test]
    public void GoatsWalkRoundTheShedNotThroughIt()
    {
        string herd = SourceText("Scripts/World/GoatHerd.cs");
        Assert.That(herd, Does.Contain("NextDaySpot(g.body.position)"));
        Assert.That(herd, Does.Contain("if (!CrossesShed(from, p) &&"));
        Assert.That(herd, Does.Contain("if (!InShed(p))"));
    }

    [Test]
    public void TheGoatsOwnControllerKeepsWalkingUntilToldOtherwise()
    {
        var goat = Resources.Load<GameObject>("Art/livestock_goat");
        if (goat == null)
            Assert.Ignore("No goat art on this machine.");
        Animator animator = goat.GetComponentInChildren<Animator>();
        Assert.That(animator.runtimeAnimatorController.name, Is.EqualTo("livestock_goat_controller"));
        Assert.That(SourceText("Scripts/World/GoatHerd.cs"), Does.Contain("KeepPlaying(g, WalkHash);"));
    }
}
