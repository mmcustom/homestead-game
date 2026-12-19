using System.IO;
using NUnit.Framework;
using UnityEngine;

// Step ladders: climbing one (docs/superpowers/specs/2026-12-12-step-ladders-design.md). E on a ladder stands you on its stand tread, two
// feet below the top, facing it; Space (or E on nothing) climbs down. Engine code is checked by its source text.
public class LadderClimbTests
{
    static string SourceText(string relative) => File.ReadAllText(Path.Combine(Application.dataPath, relative)).Replace("\r\n", "\n");

    static string Player => SourceText("Scripts/Player/PlayerController.cs");

    static string Body(string source, string signature)
    {
        int at = source.IndexOf(signature);
        Assert.That(at, Is.GreaterThanOrEqualTo(0), signature + ": found");
        int end = source.IndexOf("\n    }\n", at);
        return source.Substring(at, (end < 0 ? source.Length : end) - at);
    }

    [Test]
    public void ClimbingStandsYouOnTheStep()
    {
        string climb = Body(Player, "public void ClimbOnto(LadderView ladder)");
        int ground = climb.IndexOf("groundSpot = transform.position;");
        int teleport = climb.IndexOf("Teleport(ladder.StandPoint, ladder.FacingYaw);");
        int occupied = climb.IndexOf("ladder.Occupied = true;");
        Assert.That(ground, Is.GreaterThanOrEqualTo(0), "records where you stood");
        Assert.That(teleport, Is.GreaterThan(ground), "then stands you on the step");
        Assert.That(occupied, Is.GreaterThan(teleport), "and only then marks the ladder taken (Teleport clears it)");
        StringAssert.Contains("ToolStatus.Flash(\"On the ladder. Space climbs down.\", 4f);", climb);
    }

    [Test]
    public void NoWalkingOnALadder()
    {
        string update = Body(Player, "    void Update()");
        StringAssert.Contains("if (!Perched)\n            Move(dt);", update);   // a ladder or a seat (2026-12-18, SeatTests)
        StringAssert.Contains("if (Perched && jumpAction != null && jumpAction.WasPressedThisFrame())\n            GetDown();", update);
        StringAssert.Contains("ClimbDown();", Body(Player, "public void GetDown()"), "off a ladder, GetDown climbs down");
    }

    [Test]
    public void ATeleportTakesYouOffTheLadder()
    {
        string teleport = Body(Player, "public void Teleport(Vector3 position, float newYaw, float newPitch)");
        int clear = teleport.IndexOf("LeaveLadder();");
        int move = teleport.IndexOf("transform.position = position;");
        Assert.That(clear, Is.GreaterThanOrEqualTo(0), "clears the ladder");
        Assert.That(clear, Is.LessThan(move), "before moving");
        string leave = Body(Player, "void LeaveLadder()");
        StringAssert.Contains("CurrentLadder.Occupied = false;", leave);
        StringAssert.Contains("CurrentLadder = null;", leave);
        string climb = Body(Player, "public void ClimbOnto(LadderView ladder)");
        Assert.That(climb.IndexOf("CurrentLadder = ladder;"), Is.GreaterThan(climb.IndexOf("Teleport(ladder.StandPoint")), "set after its own teleport");
    }

    [Test]
    public void TheAimSkipsTheLadderYouStandOn()
    {
        StringAssert.Contains("if (sightHits[i].collider.transform.IsChildOf(transform) || OnOwnLadder(sightHits[i].collider))", Body(Player, "void UpdateFocus()"));
        StringAssert.Contains("if (sightHits[i].collider.transform.IsChildOf(transform) || OnOwnLadder(sightHits[i].collider))", Body(Player, "public bool AimRaycast("));
        StringAssert.Contains("CurrentLadder != null && c.transform.IsChildOf(CurrentLadder.transform)", Player);
    }

    [Test]
    public void SavingOnALadderSavesTheGroundSpot()
    {
        StringAssert.Contains("position = Perched ? groundSpot : transform.position,", Body(Player, "public PlayerSaveData CaptureState()"));
    }

    [Test]
    public void EOnNothingClimbsDown()
    {
        StringAssert.Contains("if (Perched && !placing && focus == null && interactAction.WasPressedThisFrame())\n            GetDown();", Body(Player, "    void Update()"));
    }

    [Test]
    public void ClimbingDownLandsWhereThereIsRoom()
    {
        string down = Body(Player, "public void ClimbDown()");
        StringAssert.Contains("Physics.OverlapCapsule(", down);   // not CheckCapsule: the player and the ladder must be left out
        StringAssert.Contains("!c.transform.IsChildOf(ladder.transform)", down);
        StringAssert.Contains("ladder.FrontSpot", down);
    }

    [Test]
    public void SleepingAndWaitingClimbDownFirst()
    {
        StringAssert.Contains("if (sleeper != null && sleeper.Perched)\n            sleeper.GetDown();", SourceText("Scripts/Managers/SleepManager.cs"));
        string choose = Body(SourceText("Scripts/UI/WaitPanel.cs"), "void Choose(WaitKind kind)");
        StringAssert.Contains("ClimbDown();", choose);
    }
}
