using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;

// Buried utilities part 1 (2026-12-27): a building's run is live only once its trench is filled (an old straight run always is); every powered building
// has a panel; old saves keep working and get their panels; a taken-down building loses both.
public class PowerPanelTests
{
    const BindingFlags Any = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.Instance;
    static Type PM => Type.GetType("PowerManager, Assembly-CSharp");
    static object Call(string name, params object[] args) => PM.GetMethod(name, Any).Invoke(null, args);
    static string Source(string relative) => File.ReadAllText(Path.Combine(Application.dataPath, relative));
    const string PowerStructuresPath = "Scripts/World/PowerStructures.cs";

    object oldLive;
    FieldInfo liveField;

    [SetUp]
    public void SetUp()
    {
        liveField = PM.GetField("RunLiveOf", Any);
        oldLive = liveField.GetValue(null);
    }

    [TearDown]
    public void TearDown() => liveField.SetValue(null, oldLive);

    static PowerState WithRuns(params WireRun[] runs) => new PowerState { wires = new List<WireRun>(runs), pipes = new List<WireRun>(), panels = new List<PanelFit>() };

    [Test]
    public void OldRunsStayLiveAndGetPanels()
    {
        liveField.SetValue(null, (Func<int, bool>)(id => throw new Exception("an old run never asks its trench")));
        PowerState s = WithRuns(new WireRun { shedId = 1, targetId = 10, metres = 20f }, new WireRun { shedId = 1, targetId = 11, metres = 30f });
        Func<int, (bool exists, bool isWell, Vector3 centre, Vector3 half, float yaw)> info = id =>
            id == 1 ? (true, false, new Vector3(0f, 0f, 0f), new Vector3(1.5f, 1f, 1.5f), 0f) :
            id == 10 ? (true, false, new Vector3(0f, 0f, 20f), new Vector3(3f, 1.5f, 2f), 0f) :
            id == 11 ? (true, true, new Vector3(30f, 0f, 0f), new Vector3(0.6f, 0.5f, 0.6f), 0f) : (false, false, Vector3.zero, Vector3.zero, 0f);
        Call("Migrate", s, info);
        Assert.That(s.panels.Count, Is.EqualTo(2));
        PanelFit cabin = s.panels.Find(p => p.buildingId == 10), well = s.panels.Find(p => p.buildingId == 11);
        Assert.That(cabin.mount, Is.EqualTo((int)UtilityRules.Mount.Outdoor));
        Assert.That(cabin.z, Is.EqualTo(18f).Within(0.01f), "on the cabin's wall facing the shed");
        Assert.That(well.mount, Is.EqualTo((int)UtilityRules.Mount.Disconnect));
        Assert.That(Call("WiredIn", s, 10), Is.EqualTo(true));
        Assert.That(Call("WiredIn", s, 11), Is.EqualTo(true));
        Call("Migrate", s, info);
        Assert.That(s.panels.Count, Is.EqualTo(2), "a second load adds none");
    }

    [Test]
    public void ATrenchRunIsDeadUntilLive()
    {
        PowerState s = WithRuns(new WireRun { shedId = 1, targetId = 10, metres = 20f, trenchId = 5 });
        liveField.SetValue(null, (Func<int, bool>)(id => false));
        Assert.That(Call("WiredIn", s, 10), Is.EqualTo(false));
        Assert.That(Call("HasRunIn", s, 10), Is.EqualTo(true));
        liveField.SetValue(null, (Func<int, bool>)(id => id == 5));
        Assert.That(Call("WiredIn", s, 10), Is.EqualTo(true));
    }

    // Mike: "power shouldn't come on until you turn both breakers (or switches for now) on at each panel". A new run's breaker at the shed and a newly
    // fitted panel's main breaker start off; old saves' runs and panels count as on.
    [Test]
    public void PowerWaitsForBothBreakers()
    {
        liveField.SetValue(null, (Func<int, bool>)(id => id == 5));
        PowerState s = WithRuns(new WireRun { shedId = 1, targetId = 10, metres = 20f, trenchId = 5, feederOff = true });
        s.panels.Add(new PanelFit { buildingId = 10, breakerOff = true });
        Assert.That(Call("WiredIn", s, 10), Is.EqualTo(false), "both off");
        Assert.That(Call("SwitchFeeder", s, 5), Is.EqualTo(true), "the shed's breaker for the run, now on");
        Assert.That(Call("WiredIn", s, 10), Is.EqualTo(false), "the building's breaker still off");
        Assert.That(Call("SwitchPanel", s, 10), Is.EqualTo(true));
        Assert.That(Call("WiredIn", s, 10), Is.EqualTo(true), "both on");
        Assert.That(Call("SwitchFeeder", s, 5), Is.EqualTo(false), "off again");
        Assert.That(Call("WiredIn", s, 10), Is.EqualTo(false), "either off cuts it");
        Assert.That(Call("SwitchFeeder", s, 99), Is.EqualTo(false), "no such run");
    }

    // Mike: a building with power may feed another; the fed one is live only while its source is.
    [Test]
    public void AFedBuildingIsLiveOnlyWhileItsSourceIs()
    {
        liveField.SetValue(null, (Func<int, bool>)(id => true));
        PowerState s = WithRuns(new WireRun { shedId = 1, targetId = 5, trenchId = 3 }, new WireRun { shedId = 5, targetId = 9, trenchId = 4 });
        Assert.That(Call("WiredIn", s, 9), Is.EqualTo(true));
        Call("SwitchFeeder", s, 3);   // the cabin's breaker at the shed off
        Assert.That(Call("WiredIn", s, 5), Is.EqualTo(false));
        Assert.That(Call("WiredIn", s, 9), Is.EqualTo(false), "the barn's power comes through the cabin");
        Call("SwitchFeeder", s, 3);
        Call("SwitchFeeder", s, 4);   // the barn's breaker, in the cabin's panel, off
        Assert.That(Call("WiredIn", s, 5), Is.EqualTo(true));
        Assert.That(Call("WiredIn", s, 9), Is.EqualTo(false));
    }

    [Test]
    public void NewRunsAndFittedPanelsStartOff()
    {
        StringAssert.Contains("feederOff = true", Source("Scripts/Managers/PowerManager.cs"), "AddTrenchRun");
        var s = new PowerState { wires = new List<WireRun>(), pipes = new List<WireRun>(), panels = new List<PanelFit>() };
        MethodInfo fit = Type.GetType("PanelFitting, Assembly-CSharp").GetMethod("FitInto", Any);
        var args = new object[] { s, 10, UtilityRules.Mount.Outdoor, Vector3.zero, 0f, (Func<string, int>)(id => 1), (Func<string, int, int>)((id, n) => n), null };
        Assert.That((bool)fit.Invoke(null, args), Is.True);
        Assert.That(s.panels[0].breakerOff, Is.True);
    }

    [Test]
    public void ATakenDownBuildingLosesPanelAndPower()
    {
        PowerState s = WithRuns(new WireRun { shedId = 1, targetId = 10 }, new WireRun { shedId = 1, targetId = 12 });
        s.panels.Add(new PanelFit { buildingId = 10 });
        s.panels.Add(new PanelFit { buildingId = 12 });
        Call("Prune", s, (Func<int, bool>)(id => id != 10));
        Assert.That(s.wires.Count, Is.EqualTo(1));
        Assert.That(s.panels.Count, Is.EqualTo(1));
        Assert.That(s.panels[0].buildingId, Is.EqualTo(12));
        Call("Prune", s, (Func<int, bool>)(id => id != 1));
        Assert.That(s.wires.Count, Is.EqualTo(0), "the shed gone, every run is dead");
    }

    [Test]
    public void PanelsAndTrenchIdSaveAndLoad()
    {
        PowerState s = WithRuns(new WireRun { shedId = 1, targetId = 10, trenchId = 7 });
        s.panels.Add(new PanelFit { buildingId = 10, mount = 1, x = 2f, y = 1.5f, z = 3f, yaw = 90f });
        PowerState back = JsonUtility.FromJson<PowerState>(JsonUtility.ToJson(s));
        Assert.That(back.wires[0].trenchId, Is.EqualTo(7));
        Assert.That(back.panels.Count, Is.EqualTo(1));
        Assert.That(back.panels[0].yaw, Is.EqualTo(90f));
        PowerState old = JsonUtility.FromJson<PowerState>("{\"chargeWh\":5,\"wires\":[{\"shedId\":1,\"targetId\":10,\"metres\":4}]}");
        Call("Normalize", old);
        Assert.That(old.panels, Is.Not.Null);
        Assert.That(old.pipes, Is.Not.Null);
        Assert.That(old.wires[0].trenchId, Is.EqualTo(0));
    }

    [Test]
    public void WiringIsNoLongerAClick()
    {
        string pm = Source("Scripts/Managers/PowerManager.cs");
        StringAssert.DoesNotContain("TryWire(", pm);
        StringAssert.DoesNotContain("StartWiring(", pm);
        StringAssert.Contains("PowerRules.DigToWire", Source(PowerStructuresPath));
        StringAssert.Contains("lays out a trench", PowerRules.DigToWire.ToLowerInvariant(), "the shed's help names the auto layout (2026-12-28)");
        StringAssert.Contains("panel", PowerRules.DigToWire.ToLowerInvariant());
    }

    // Mike, 2026-12-28 ("i'm trying to complete a new run and panel in the barn from the cabin"; old saves needn't be kept): a straight run with no
    // trench doesn't stop a building taking a trench run, and the trench run replaces it when laid.
    [Test]
    public void AnOldStraightRunGivesWayToATrenchRun()
    {
        PowerState s = WithRuns(new WireRun { shedId = 1, targetId = 10, metres = 20f }, new WireRun { shedId = 1, targetId = 11, metres = 30f });
        Assert.That(Call("HasTrenchRunIn", s, 10), Is.EqualTo(false), "a straight run is no trench run");
        Call("AddTrenchRunTo", s, 11, 10, 25f, 7);
        Assert.That(s.wires.FindAll(w => w.targetId == 10).Count, Is.EqualTo(1), "the straight run to it is gone");
        WireRun run = s.wires.Find(w => w.targetId == 10);
        Assert.That(run.trenchId, Is.EqualTo(7));
        Assert.That(run.shedId, Is.EqualTo(11), "fed from the other building now");
        Assert.That(run.feederOff, Is.True, "its breaker starts off");
        Assert.That(Call("HasTrenchRunIn", s, 10), Is.EqualTo(true));
        Assert.That(s.wires.Exists(w => w.targetId == 11 && w.trenchId == 0), Is.True, "the source keeps its own run");
        Call("AddTrenchRunTo", s, 11, 10, 25f, 7);
        Assert.That(s.wires.FindAll(w => w.targetId == 10).Count, Is.EqualTo(1), "the same trench twice adds nothing");
    }
}
