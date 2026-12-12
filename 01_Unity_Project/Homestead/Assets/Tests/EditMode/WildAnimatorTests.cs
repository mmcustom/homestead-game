using NUnit.Framework;
using UnityEditor.Animations;
using UnityEngine;

// Wild animal animators (Mike, 2026-12-07: "the deer ... randomly fall down and get back up"): Animal.Animate picks the state (idle, walk, run,
// eat) itself, so an animal's controller must never move on by its own. The Animal pack's demo controller did: every state ran on its
// exit time, idle straight into die, so a deer collapsed every few seconds and slid along dead-posed until the game crossfaded it back.
public class WildAnimatorTests
{
    static readonly string[] Animals = { "animal_deer", "animal_fox" };

    [Test]
    public void WildAnimatorsNeverChangeStateOnTheirOwn()
    {
        foreach (string id in Animals)
        {
            var prefab = Resources.Load<GameObject>("Art/" + id);
            if (prefab == null)
                continue; // the art isn't in this checkout
            Animator animator = prefab.transform.Find("Pose_Alive").GetComponentInChildren<Animator>(true);
            Assert.That(animator, Is.Not.Null, id);
            var controller = animator.runtimeAnimatorController as AnimatorController;
            Assert.That(controller, Is.Not.Null, id);
            foreach (AnimatorControllerLayer layer in controller.layers)
            {
                Assert.That(layer.stateMachine.anyStateTransitions, Is.Empty, id + ": Any State transitions");
                foreach (ChildAnimatorState child in layer.stateMachine.states)
                    Assert.That(child.state.transitions, Is.Empty, id + ": " + child.state.name + " moves on by itself");
            }
        }
    }

    [Test]
    public void WildAnimatorsHaveTheStatesTheGamePlaysAndNoDeathState()
    {
        foreach (string id in Animals)
        {
            var prefab = Resources.Load<GameObject>("Art/" + id);
            if (prefab == null)
                continue;
            var controller = prefab.transform.Find("Pose_Alive").GetComponentInChildren<Animator>(true).runtimeAnimatorController as AnimatorController;
            var names = new System.Collections.Generic.List<string>();
            foreach (ChildAnimatorState child in controller.layers[0].stateMachine.states)
                names.Add(child.state.name);
            Assert.That(names, Is.SupersetOf(new[] { "idle", "walk", "run" }), id);
            Assert.That(names, Has.No.Member("die"), id + ": the carcass is Pose_Dead, never a state");
            Assert.That(controller.layers[0].stateMachine.defaultState.name, Is.EqualTo("idle"), id);
        }
    }
}
