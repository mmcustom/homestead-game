using UnityEngine;

// A built pair of the cabin's shutters (docs/superpowers/specs/2026-12-26-cabin-addons-design.md): its two leaves (LeafLeft, LeafRight in
// the art, each pivoted on its hinge) swing outward to lie back against the logs when open, and in over the window when closed. E is
// BlueprintPieceView's (it says open or close, and calls Swing); this only draws the swing. Starts at the saved state, without swinging.
public class ShutterView : MonoBehaviour
{
    sealed class Leaf
    {
        public Transform t;
        public Quaternion rest;   // closed, as the art has it
        public Vector3 axis;      // the cabin's up, in the leaf's parent's space
        public float sign;        // which way round swings it outward, away from the wall
    }

    Leaf left, right;
    float shown;    // 0 closed, 1 open, as drawn
    float target;

    public void Bind(bool closed)
    {
        left = Make(Find(transform, "LeafLeft"));
        right = Make(Find(transform, "LeafRight"));
        shown = target = closed ? 0f : 1f;
        Apply();
    }

    public void Swing(bool closed) => target = closed ? 0f : 1f;

    void Update()
    {
        if (Mathf.Approximately(shown, target))
            return;
        shown = Mathf.MoveTowards(shown, target, Time.deltaTime / Mathf.Max(0.01f, ShutterRules.SwingSeconds));
        Apply();
    }

    void Apply()
    {
        float angle = Mathf.SmoothStep(0f, ShutterRules.OpenAngle, shown);
        foreach (Leaf leaf in new[] { left, right })
            if (leaf != null)
                leaf.t.localRotation = Quaternion.AngleAxis(leaf.sign * angle, leaf.axis) * leaf.rest;
    }

    // The leaves hang on the wall's outside face (-Z in a front or back wall's frame, +Z in a side wall's): a quarter turn one way takes a
    // leaf out from the wall, the other way into it. Found by trying, so it doesn't depend on how the art was exported or which wall it is on.
    Leaf Make(Transform t)
    {
        if (t == null)
            return null;
        Renderer r = t.GetComponentInChildren<Renderer>();
        var leaf = new Leaf { t = t, rest = t.localRotation, sign = 1f };
        leaf.axis = t.parent != null ? t.parent.InverseTransformDirection(transform.up) : Vector3.up;
        if (r != null)
        {
            float closedZ = transform.InverseTransformPoint(r.bounds.center).z;
            t.localRotation = Quaternion.AngleAxis(90f, leaf.axis) * leaf.rest;
            float turnedZ = transform.InverseTransformPoint(r.bounds.center).z;
            t.localRotation = leaf.rest;
            leaf.sign = turnedZ * Mathf.Sign(closedZ) > Mathf.Abs(closedZ) ? 1f : -1f;   // out from the wall, whichever face it hangs on
        }
        return leaf;
    }

    static Transform Find(Transform t, string name)
    {
        if (t.name == name)
            return t;
        foreach (Transform c in t)
        {
            Transform f = Find(c, name);
            if (f != null)
                return f;
        }
        return null;
    }
}
