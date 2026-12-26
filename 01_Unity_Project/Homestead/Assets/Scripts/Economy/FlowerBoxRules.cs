// Flower boxes for the modular Small Cabin (docs/superpowers/specs/2026-12-26-cabin-addons-design.md): an add-on of a box under each main
// window, built from Logs and Dirt. Looks only: flowers in spring and summer, faded in fall, soil in winter. Pure.
public enum FlowerBoxLook { Flowers, Faded, Soil }

public static class FlowerBoxRules
{
    public const string AddOn = "flowerboxes";
    public const string Name = "Flower Boxes";
    public const string PieceName = "Flower Box";
    public const string PieceIdPrefix = "flowerbox_";
    public const float SpotRingX = 5.4f, SpotRingY = -0.6f;   // in front of the front-right window

    public const int Logs = 1, Dirt = 2;   // starting values

    // The season in TimeManager's order (Spring, Summer, Fall, Winter; the Season enum lives in the game assembly).
    public static FlowerBoxLook LookFor(int season) => season <= 1 ? FlowerBoxLook.Flowers : season == 2 ? FlowerBoxLook.Faded : FlowerBoxLook.Soil;
}
