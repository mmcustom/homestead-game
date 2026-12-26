using UnityEngine;

// A built flower box under one of the cabin's windows (docs/superpowers/specs/2026-12-26-cabin-addons-design.md): its art holds three
// children, Flowers, Faded and Soil, and the box shows the one for the season (FlowerBoxRules.LookFor). The soil is always there under the
// other two. Looks only; checked every few seconds, since seasons change slowly.
public class FlowerBoxView : MonoBehaviour
{
    Transform flowers, faded, soil;
    int shown = -1;
    float nextCheck;

    public void Bind()
    {
        flowers = Find(transform, "Flowers");
        faded = Find(transform, "Faded");
        soil = Find(transform, "Soil");
        Show(true);
    }

    void Update()
    {
        if (Time.unscaledTime < nextCheck)
            return;
        nextCheck = Time.unscaledTime + 5f;
        Show(false);
    }

    void Show(bool force)
    {
        Season season = TimeManager.Instance != null ? TimeManager.Instance.CurrentSeason : Season.Summer;   // summer in the editor
        FlowerBoxLook look = FlowerBoxRules.LookFor((int)season);
        if (!force && (int)look == shown)
            return;
        shown = (int)look;
        if (flowers != null) flowers.gameObject.SetActive(look == FlowerBoxLook.Flowers);
        if (faded != null) faded.gameObject.SetActive(look == FlowerBoxLook.Faded);
        if (soil != null) soil.gameObject.SetActive(true);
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
