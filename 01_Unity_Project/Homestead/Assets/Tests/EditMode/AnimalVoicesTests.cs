using System;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;

// Animal voices (2026-12-07): the rooster crows in the morning and now and then by day, never at night; wild turkeys call by day.
public class AnimalVoicesTests
{
    static Type Voices()
    {
        foreach (Assembly a in AppDomain.CurrentDomain.GetAssemblies())
        {
            Type t = a.GetType("AnimalVoices");
            if (t != null)
                return t;
        }
        throw new Exception("AnimalVoices not found");
    }

    static object Call(string method, params object[] args) => Voices().GetMethod(method).Invoke(null, args);

    [Test]
    public void TheRoosterCrowsOftenAtDawnSometimesByDayAndNeverAtNight()
    {
        float dawn = (float)Call("NextCrow", 6.5f, 1f), day = (float)Call("NextCrow", 13f, 0f);
        Assert.That(dawn, Is.GreaterThan(0f).And.LessThan(day), "the morning chorus comes thicker than the daytime crows");
        Assert.That((float)Call("NextCrow", 5.6f, 0.5f), Is.GreaterThan(0f), "just before the birds come out");
        foreach (float night in new[] { 22f, 1f, 4.5f })
            Assert.That((float)Call("NextCrow", night, 0.5f), Is.LessThan(0f), "hour " + night);
    }

    [Test]
    public void WildAnimalsCallByDayOnly()
    {
        Assert.That((bool)Call("CallsAt", 8f), Is.True);
        Assert.That((bool)Call("CallsAt", 18f), Is.True);
        Assert.That((bool)Call("CallsAt", 21f), Is.False);
        Assert.That((bool)Call("CallsAt", 3f), Is.False);
        float soon = (float)Call("NextCall", 0f), late = (float)Call("NextCall", 1f);
        Assert.That(soon, Is.GreaterThan(10f), "not a constant racket");
        Assert.That(late, Is.LessThan(120f));
    }

    [Test]
    public void TheRoosterAndTurkeyClipsLoadInOrder()
    {
        var crows = (AudioClip[])Call("Clips", "rooster_crow");
        var turkey = (AudioClip[])Call("Clips", "turkey_call");
        if (crows.Length == 0 && turkey.Length == 0)
            Assert.Ignore("the sounds aren't in this checkout");
        Assert.That(crows.Length, Is.EqualTo(2));
        Assert.That(turkey.Length, Is.EqualTo(9)); // PianoFarm's seven, then the gobble and the hen's yelps (2026-12-23)
        Assert.That(crows[0].name, Is.EqualTo("rooster_crow_1"));
        Assert.That((AudioClip[])Call("Clips", "deer_call"), Is.Empty, "a deer has no voice yet");
    }
}
