using System;
using System.IO;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;

// Mike's playtest (2026-12-26): furniture couldn't be turned or moved once set up. The mouse wheel now turns it while placing, and with the
// Hammer, R on a piece moves it: picked up and placed again from where it stood, turned the way it stood.
public class FurnitureMoveTests
{
    static string SourceText(string relative) => File.ReadAllText(Path.Combine(Application.dataPath, relative)).Replace("\r\n", "\n");
    static object Kind(string name) => Enum.Parse(Game("PileKind"), name);
    // From the game's own assembly: another loaded package has a type named PlacementMode too.
    static Type Game(string name) => Type.GetType(name + ", Assembly-CSharp");

    static bool FacingMatters(string kind) =>
        (bool)Game("PlacementMode").GetMethod("FacingMatters", BindingFlags.NonPublic | BindingFlags.Static).Invoke(null, new[] { Kind(kind) });

    [Test]
    public void TheWheelTurnsFurnitureWhilePlacing()
    {
        foreach (string k in new[] { "RoughStool", "Chair", "Table", "EndTable", "BedRough", "BedMattress", "BedStore" })
            Assert.That(FacingMatters(k), Is.True, k);
    }

    [Test]
    public void TheHammerMovesAPlacedPiece()
    {
        Type view = Game("FurnitureView");
        Assert.That(Game("ISecondaryInteractable").IsAssignableFrom(view), Is.True, "R is the second action");
        MethodInfo begin = Game("PlacementMode").GetMethod("BeginMove", BindingFlags.Public | BindingFlags.Static);
        Assert.That(begin, Is.Not.Null);
        string src = SourceText("Scripts/World/FurnitureView.cs");
        StringAssert.Contains("PickUpSetUp(state, transform)", src);
        StringAssert.Contains("PlacementMode.BeginMove(", src);
        StringAssert.Contains("Move the", src);
    }
}
