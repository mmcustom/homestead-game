using UnityEngine;

// Smoke from the stone fireplace's chimney (docs/superpowers/specs/2026-12-19-stone-fireplace-design.md): a KilnSmoke at the chimney top,
// on while the fireplace's fire is lit. Added to every modular cabin's view; it does nothing until the cabin has a fireplace.
public class FireplaceSmoke : MonoBehaviour
{
    WoodPileState cabin;
    KilnSmoke smoke;
    float nextCheck;

    public void Bind(WoodPileState state) => cabin = state;

    void Update()
    {
        if (Time.unscaledTime < nextCheck || cabin == null || WoodManager.Instance == null)
            return;
        nextCheck = Time.unscaledTime + 1f;
        CampfireState fire = WoodManager.Instance.FireplaceFire(cabin);
        bool lit = fire != null && fire.lit;
        if (smoke == null)
        {
            if (!lit)
                return;
            var top = new GameObject("Fireplace Smoke");
            top.transform.SetParent(transform, false);
            // The chimney top: over the stack outside the right gable, ChimneyAboveRidge above the ridge (WoodManager.FireplaceChimneyTopLocal).
            top.transform.localPosition = WoodManager.FireplaceChimneyTopLocal;
            smoke = KilnSmoke.Create(top.transform);
        }
        smoke.SetFiring(lit);
    }
}
