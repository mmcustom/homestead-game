// New hands H2b (Mike, 2026-11-30): what the arms wear, from what is worn (ClothingRules). Nothing on the Upper Body shows the everyday flannel shirt rolled to
// mid-forearm; the Buckskin Coat shows its sleeve to the wrist; the Fur Mittens cover the hands. The garments are children of each arm, named here
// (HandsClothesBuilder makes them, PlayerHands shows them). Pure and engine-free.
public static class HandsClothes
{
    public const string Flannel = "Sleeve_Flannel", Buckskin = "Sleeve_Buckskin", Mittens = "Mittens";
    public static readonly string[] All = { Flannel, Buckskin, Mittens };

    public static bool IsGarment(string objectName) => objectName == Flannel || objectName == Buckskin || objectName == Mittens;

    // Whether a garment shows, from whether the coat and the mittens are worn.
    public static bool Shown(string garment, bool coatWorn, bool mittensWorn)
    {
        switch (garment)
        {
            case Flannel: return !coatWorn;
            case Buckskin: return coatWorn;
            case Mittens: return mittensWorn;
            default: return false;
        }
    }
}
