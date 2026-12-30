using System;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;

// Mike's creek-rising playtest (2026-12-29): the minimap vanished on loading a save with dug ponds. The dug ponds rebuild the map image
// (MinimapTerrain.Invalidate destroys the old one), and the minimap only fetched a new image while it still held a live one, so it held a
// destroyed image, never fetched again and hid itself. A destroyed or out-of-date image must always be fetched again.
public class MinimapRefreshTests
{
    static bool OutOfDate(int held, Texture2D image)
    {
        MethodInfo m = Type.GetType("MinimapHud, Assembly-CSharp")?.GetMethod("ImageOutOfDate", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
        Assert.IsNotNull(m, "MinimapHud.ImageOutOfDate(int, Texture2D)");
        return (bool)m.Invoke(null, new object[] { held, image });
    }

    static int Version => (int)Type.GetType("MinimapTerrain, Assembly-CSharp").GetProperty("Version").GetValue(null);

    [Test]
    public void ADestroyedImageIsFetchedAgain()
    {
        var image = new Texture2D(4, 4);
        UnityEngine.Object.DestroyImmediate(image);
        Assert.IsTrue(OutOfDate(Version, image), "the image a rebuild destroyed");
        Assert.IsTrue(OutOfDate(Version, null), "no image yet");
    }

    [Test]
    public void ACurrentImageIsKeptAndAnOldOneIsNot()
    {
        var image = new Texture2D(4, 4);
        try
        {
            Assert.IsFalse(OutOfDate(Version, image));
            Assert.IsTrue(OutOfDate(Version - 1, image));
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(image);
        }
    }
}
