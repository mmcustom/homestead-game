using System.IO;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

// Mike, 2026-12-07: squirrels slid along without running. The pack's clips were imported as play-once, so after one 1 s run cycle the squirrel froze on the
// last frame while Animal moved it. Its idle, walk, run and eat states must loop (SquirrelArtBuilder.LoopClips); Dying stays one-shot.
public class SquirrelLoopTests
{
    [Test]
    public void TheSquirrelsMovingAndRestingStatesLoop()
    {
        var c = AssetDatabase.LoadAssetAtPath<UnityEditor.Animations.AnimatorController>("Assets/Resources/Art/animal_squirrel_controller.controller");
        if (c == null)
            Assert.Ignore("The squirrel art needs the Furry Squirrel pack.");
        foreach (var st in c.layers[0].stateMachine.states)
        {
            var clip = st.state.motion as AnimationClip;
            Assert.That(clip, Is.Not.Null, st.state.name);
            Assert.That(AnimationUtility.GetAnimationClipSettings(clip).loopTime, Is.True, st.state.name + " loops");
        }
    }

    [Test]
    public void TheBuilderSetsTheLoops()
    {
        string builder = File.ReadAllText(Path.Combine(Application.dataPath, "Scripts/Editor/SquirrelArtBuilder.cs"));
        Assert.That(builder, Does.Contain("LoopClips();"));
        Assert.That(builder, Does.Contain("clip.loopTime = Looped(clip.name);"));
    }
}
