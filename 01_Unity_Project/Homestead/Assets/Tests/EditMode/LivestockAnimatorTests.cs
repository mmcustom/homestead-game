using NUnit.Framework;
using UnityEditor.Animations;
using UnityEngine;

// The chickens' and the turkey's animators (Mike, 2026-12-07): CoopFlock and Animal pick walk, idle and peck themselves, so a bird's controller
// must never move to another state on its own. The Animal pack's demo controllers did: idle hens broke into a run on the spot and chicks
// keeled over (die) and popped back up. The one thing allowed is pecking over and over (eat back into itself).
public class LivestockAnimatorTests
{
    static readonly string[] Birds = { "livestock_hen_0", "livestock_hen_1", "livestock_hen_2", "livestock_rooster", "livestock_chick_0", "livestock_chick_1", "livestock_chick_mike" };

    static void Check(string id, Animator animator)
    {
        var controller = animator.runtimeAnimatorController as AnimatorController;
        Assert.That(controller, Is.Not.Null, id);
        StateMachine(id, controller.layers[0].stateMachine);
    }

    static void StateMachine(string id, AnimatorStateMachine sm)
    {
        Assert.That(sm.anyStateTransitions, Is.Empty, id + ": Any State transitions");
        var names = new System.Collections.Generic.List<string>();
        foreach (ChildAnimatorState child in sm.states)
        {
            names.Add(child.state.name);
            foreach (AnimatorStateTransition t in child.state.transitions)
                Assert.That(t.destinationState, Is.SameAs(child.state), id + ": " + child.state.name + " moves on to " + (t.destinationState != null ? t.destinationState.name : "exit"));
        }
        Assert.That(names, Is.SupersetOf(new[] { "idle", "walk", "eat" }), id);
        Assert.That(names, Has.No.Member("die"), id + ": a bird never plays dead by itself");
        Assert.That(sm.defaultState.name, Is.EqualTo("idle"), id);
    }

    [Test]
    public void ChickensNeverChangeStateOnTheirOwn()
    {
        foreach (string id in Birds)
        {
            var prefab = Resources.Load<GameObject>("Art/" + id);
            if (prefab == null)
                continue; // the art isn't in this checkout
            Check(id, prefab.GetComponentInChildren<Animator>(true));
        }
    }

    [Test]
    public void TheTurkeyWalksAndPecksLikeTheChickens()
    {
        var prefab = Resources.Load<GameObject>("Art/animal_turkey");
        if (prefab == null)
            return;
        foreach (string sex in new[] { "Male", "Female" })
        {
            Transform group = prefab.transform.Find("Pose_Alive/" + sex);
            Animator animator = group.GetComponentInChildren<Animator>(true);
            Assert.That(animator, Is.Not.Null, sex + " turkey has no skeleton to walk with");
            Check("turkey " + sex, animator);
            Assert.That(animator.applyRootMotion, Is.False, sex);
        }
        Assert.That(prefab.transform.Find("Pose_Dead").GetComponentsInChildren<Animator>(true), Is.Empty, "the carcass stays still");
    }
}
