using System.IO;
using NUnit.Framework;
using UnityEngine;

// Seats (docs/superpowers/specs/2026-12-18-furniture-design.md): E on a set-up Rough Stool or Chair sits you on it facing its front; no walking
// while seated, stamina comes back twice as fast, Space (or E on nothing) stands you up, and a save made seated loads you standing where you
// were. The ladder and the seat are both a perch (PlayerController.Perched). Engine code is checked by its source text.
public class SeatTests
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
    public void SittingSeatsYouFacingItsFront()
    {
        string sit = Body(Player, "public void SitOn(FurnitureView seat)");
        int ground = sit.IndexOf("groundSpot = transform.position;");
        int teleport = sit.IndexOf("Teleport(seat.SitPoint, seat.FacingYaw);");
        int occupied = sit.IndexOf("seat.Occupied = true;");
        Assert.That(ground, Is.GreaterThanOrEqualTo(0), "records where you stood");
        Assert.That(teleport, Is.GreaterThan(ground), "then sits you down");
        Assert.That(occupied, Is.GreaterThan(teleport), "and only then marks the seat taken (Teleport clears it)");
        StringAssert.Contains("CurrentSeat = seat;", sit);
        string view = SourceText("Scripts/World/FurnitureView.cs");
        StringAssert.Contains("public float FacingYaw => transform.eulerAngles.y + 180f;", view, "the front of a seat is its -Z");
        StringAssert.Contains("player.SitOn(this);", view);
        StringAssert.Contains("\"Sit down\"", view);
        Assert.That(FurnitureRules.IsSeat(WorkshopRules.StoolId) && FurnitureRules.IsSeat(WorkshopRules.ChairId), Is.True);
        Assert.That(SetUpRules.RowFor(WorkshopRules.ChairId).seatHeight, Is.GreaterThan(0.3f));
    }

    [Test]
    public void NoWalkingWhileSeated()
    {
        StringAssert.Contains("public bool Perched => OnLadder || Seated;", Player);
        StringAssert.Contains("if (!Perched)\n            Move(dt);", Body(Player, "    void Update()"));
        string height = Body(Player, "void UpdateHeight(float dt)");
        StringAssert.Contains("Seated ? CurrentSeat.EyeHeight", height, "eyes at the seat's height");
    }

    [Test]
    public void StaminaComesBackTwiceAsFast()
    {
        Assert.That(FurnitureRules.SeatedStaminaFactor, Is.EqualTo(2f));
        string update = Body(Player, "    void Update()");
        StringAssert.Contains("if (Seated)\n            RecoverSeated(dt);", update);
        StringAssert.Contains("staminaRecoveryPerSecond * SurvivalStamina * FurnitureRules.SeatedStaminaFactor * dt", Body(Player, "void RecoverSeated(float dt)"));
    }

    [Test]
    public void SpaceStandsYouUp()
    {
        string update = Body(Player, "    void Update()");
        StringAssert.Contains("if (Perched && jumpAction != null && jumpAction.WasPressedThisFrame())\n            GetDown();", update);
        StringAssert.Contains("if (Perched && !placing && focus == null && interactAction.WasPressedThisFrame())\n            GetDown();", update);
        string down = Body(Player, "public void GetDown()");
        StringAssert.Contains("ClimbDown();", down);
        StringAssert.Contains("StandUp();", down);
        string stand = Body(Player, "public void StandUp()");
        StringAssert.Contains("seat.FrontSpot", stand);
        StringAssert.Contains("!c.transform.IsChildOf(seat.transform)", stand);
        string teleport = Body(Player, "public void Teleport(Vector3 position, float newYaw, float newPitch)");
        Assert.That(teleport.IndexOf("LeaveSeat();"), Is.GreaterThanOrEqualTo(0).And.LessThan(teleport.IndexOf("transform.position = position;")), "a teleport stands you up first");
        StringAssert.Contains("if (sleeper != null && sleeper.Perched)\n            sleeper.GetDown();", SourceText("Scripts/Managers/SleepManager.cs"), "nobody sleeps sitting on a stool");
    }

    [Test]
    public void SavingSeatedSavesStanding()
    {
        StringAssert.Contains("position = Perched ? groundSpot : transform.position,", Body(Player, "public PlayerSaveData CaptureState()"));
    }
}
