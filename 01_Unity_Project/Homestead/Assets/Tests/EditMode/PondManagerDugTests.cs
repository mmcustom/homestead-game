using System;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

// Dug ponds (2026-12-29): PondManager keeps a dug pond's level like any pond's (evaporation, Low / Very Low, saving), but its rain comes from DugPonds
// (by volume, with its catchment) and it never overflows. Game types by reflection.
public class PondManagerDugTests
{
    const BindingFlags Any = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.Instance;
    static Type Game(string name) => Type.GetType(name + ", Assembly-CSharp");
    static object Enum(string type, string value) => System.Enum.Parse(Game(type), value);

    GameObject go;
    Component pm;

    object Call(string method, params object[] args) => pm.GetType().GetMethod(method, Any).Invoke(pm, args);
    float Level(string pond) => (float)Call("LevelOf", pond);

    [SetUp]
    public void SetUp()
    {
        go = new GameObject("Pond Manager (test)");
        pm = go.AddComponent(Game("PondManager"));
    }

    [TearDown]
    public void TearDown() => Object.DestroyImmediate(go);

    [Test]
    public void DugPondGetsNoFlatRainGain()
    {
        Call("MarkDug", "Dug pond 1");
        Call("SetLevel", "Dug pond 1", 0.2f);
        Call("SetLevel", "Bass Hole pond", 0.2f);
        Call("ApplyHour", Enum("WeatherType", "HeavyRain"));
        Assert.That(Level("Dug pond 1"), Is.EqualTo(0.2f).Within(0.0001f));
        Assert.That(Level("Bass Hole pond"), Is.GreaterThan(0.2f));
    }

    [Test]
    public void DugPondNeverOverflows()
    {
        Call("MarkDug", "Dug pond 1");
        Call("SetLevel", "Dug pond 1", 1f);
        Call("ApplyOverflow", Enum("StreamState", "FlashFlood"));
        Assert.That((bool)Call("IsOverflowing", "Dug pond 1"), Is.False);
    }

    [Test]
    public void DugPondEvaporates()
    {
        Call("MarkDug", "Dug pond 1");
        Call("SetLevel", "Dug pond 1", 0.2f);
        Call("ApplyDay", Enum("Season", "Summer"), false);
        Assert.That(Level("Dug pond 1"), Is.EqualTo(0.17f).Within(0.0001f));
    }

    [Test]
    public void HourAppliedIsRaised()
    {
        object heard = null;
        EventInfo e = pm.GetType().GetEvent("HourApplied");
        Type handlerType = e.EventHandlerType;
        Action<object> note = w => heard = w;
        var target = new Recorder { note = note };
        Delegate d = Delegate.CreateDelegate(handlerType, target, typeof(Recorder).GetMethod(nameof(Recorder.Heard)).MakeGenericMethod(Game("WeatherType")));
        e.AddEventHandler(pm, d);
        Call("ApplyHour", Enum("WeatherType", "Clear"));
        Assert.That(heard?.ToString(), Is.EqualTo("Clear"));
    }

    [Test]
    public void ForgetRemovesIt()
    {
        Call("MarkDug", "Dug pond 1");
        Call("SetLevel", "Dug pond 1", 0.3f);
        Call("Forget", "Dug pond 1");
        Assert.That((bool)Call("IsDug", "Dug pond 1"), Is.False);
        Assert.That(Level("Dug pond 1"), Is.EqualTo(1f));
    }

    public class Recorder
    {
        public Action<object> note;
        public void Heard<T>(T value) => note(value);
    }
}
