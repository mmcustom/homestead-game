using System.IO;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;

// Playtest 2026-12-23 (Mike): the prompts read "[Hold E]" and "[Hold R]", but E and R act on a press (PlayerController uses WasPressedThisFrame;
// the actions' Hold interaction only leaked into the binding's display string). They read "[Press E]" / "[Press R]", and the journal and tips say press.
public class PressKeyPromptTests
{
    static string SourceText(string relative) => File.ReadAllText(Path.Combine(Application.dataPath, relative)).Replace("\r\n", "\n");

    [Test]
    public void ThePromptSaysPressAndLeavesTheHoldOutOfTheKeyName()
    {
        string hud = SourceText("Scripts/UI/InteractionPromptHud.cs");
        StringAssert.Contains("InputBinding.DisplayStringOptions.DontIncludeInteractions", hud);
        StringAssert.Contains("$\"[Press {key}]  {text}\"", hud);
    }

    [Test]
    public void NoPlayerTextSaysToHoldEOrR()
    {
        foreach (string file in new[] { "Scripts/Economy/KnowHowRules.cs", "Scripts/Economy/ProcessingRules.cs" })
        {
            // Only quoted text the player reads; code comments may still describe history.
            foreach (Match m in Regex.Matches(SourceText(file), "\"(?:[^\"\\\\]|\\\\.)*\""))
                Assert.That(Regex.IsMatch(m.Value, @"\b[Hh]old(ing)? [ER]\b"), Is.False, file + ": " + m.Value.Substring(0, Mathf.Min(80, m.Value.Length)));
        }
    }
}
