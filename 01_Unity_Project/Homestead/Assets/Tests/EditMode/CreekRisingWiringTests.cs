using System;
using System.Reflection;
using NUnit.Framework;

// The creek rises and falls (2026-12-29): the wake-up flood summary says how high the creek got. Game types by reflection.
public class CreekRisingWiringTests
{
    static Type Game(string name) => Type.GetType(name + ", Assembly-CSharp");

    static string Summary(string peak, bool slept, float rise)
    {
        MethodInfo m = Game("StreamManager").GetMethod("AwaySummaryText", BindingFlags.Public | BindingFlags.Static, null,
            new[] { Game("StreamState"), typeof(bool), typeof(float) }, null);
        return (string)m.Invoke(null, new object[] { Enum.Parse(Game("StreamState"), peak), slept, rise });
    }

    [Test]
    public void WakeSummarySaysHowHighTheCreekRose()
    {
        Assert.That(Summary("FlashFlood", true, 0.82f), Is.EqualTo("While you slept the creek flooded. It rose about 0.8 m."));
        Assert.That(Summary("HighWater", false, 0.2f), Is.EqualTo("The creek is rising. It rose about 0.2 m."));
        Assert.That(Summary("Normal", true, 0f), Is.EqualTo(""));
    }
}
