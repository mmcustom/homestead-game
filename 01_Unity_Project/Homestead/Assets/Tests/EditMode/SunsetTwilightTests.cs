using System;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;

// Mike, 2026-12-24: the screen flashed dark at sunset. The sun faded in a straight line over 2 degrees either side of the horizon, so in the
// last second it fell from ~10,000 lux to nothing: auto exposure could not follow, the frame went near-black (stars as white specks) and then
// swung back. Twilight now dims by an even number of stops per degree down to -8 degrees, which exposure follows smoothly.
// DayNightCycle is in the main assembly, which the test assembly cannot see, so it is reached by reflection.
public class SunsetTwilightTests
{
    static Func<float, float> Daylight()
    {
        Type t = AppDomain.CurrentDomain.GetAssemblies().SelectMany(a => { try { return a.GetTypes(); } catch { return new Type[0]; } })
            .First(x => x.Name == "DayNightCycle");
        MethodInfo m = t.GetMethod("Daylight", BindingFlags.Public | BindingFlags.Static);
        Assert.That(m, Is.Not.Null, "DayNightCycle.Daylight(elevation)");
        return e => (float)m.Invoke(null, new object[] { e });
    }

    [Test]
    public void FullDaylightWithTheSunUp()
    {
        var d = Daylight();
        Assert.That(d(4f), Is.EqualTo(1f));
        Assert.That(d(40f), Is.EqualTo(1f));
    }

    [Test]
    public void DarkWellAfterSunset()
    {
        var d = Daylight();
        Assert.That(d(-9f), Is.EqualTo(0f));
        Assert.That(d(-30f), Is.EqualTo(0f));
    }

    [Test]
    public void StillTwilightJustAfterTheSunGoesDown()
    {
        var d = Daylight();
        Assert.That(d(-2f), Is.GreaterThan(0.001f), "the old fade was already dark here");
        Assert.That(d(-6f), Is.GreaterThan(0f));
    }

    [Test]
    public void TheLightNeverDropsFasterThanTwoStopsPerDegree()
    {
        var d = Daylight();
        const float step = 0.05f;
        for (float e = 4f; e > -8f + step; e -= step)
        {
            float hi = d(e), lo = d(e - step);
            Assert.That(lo, Is.GreaterThan(0f), $"still lit at {e - step:F2} degrees");
            float stops = Mathf.Log(hi / lo, 2f);
            Assert.That(stops, Is.LessThanOrEqualTo(2f * step + 1e-4f), $"{stops / step:F1} stops per degree at {e:F2} degrees");
            Assert.That(stops, Is.GreaterThanOrEqualTo(0f), "it only ever darkens as the sun sinks");
        }
    }

    [Test]
    public void TheLastFadeIsBelowMoonlight()
    {
        // Under -8 degrees what is left (well under 1 lux of the 100,000) fades out next to the 0.5 lux moon, so its end is not seen.
        var d = Daylight();
        Assert.That(d(-8f) * 100000f, Is.LessThan(1.5f));
    }

    [Test]
    public void TheSunUsesTheTwilightCurve()
    {
        string src = System.IO.File.ReadAllText("Assets/Scripts/World/DayNightCycle.cs");
        Assert.That(src, Does.Contain("float daylight = Daylight(elevation);"));
        Assert.That(src, Does.Not.Contain("horizonFadeDegrees"));
    }
}
