using System;
using System.Collections.Generic;

// Water pipe in trenches (2026-12-29, docs/superpowers/specs/2026-12-29-water-pipe-trenches-design.md; Mike: "run with it"). A water run is PEX in a
// 1.0 m pipe trench, below Southwest Ohio's ~0.8 m frost line, from the Drilled Well (or a fitting with water, teed off its line) to a fitting: PEX by
// the foot for the trench and a stub-up at each end (down the trench's depth and StubUpMetres above the ground), and one PEX Fittings Kit. Live once
// every stretch is filled. Pure and engine-free.
public static class WaterRules
{
    public const string FittingsKitId = "pex_fittings_kit";
    public const string FittingsKitName = "PEX Fittings Kit";
    // Working price (Claude's, 2026 home-centre ranges): a handful of 1 in brass crimp fittings, rings and a quarter-turn shut-off valve, about $25.
    public const long FittingsKitCents = 2500;
    public const float FittingsKitKg = 0.5f;

    public const float StubUpMetres = 0.5f;   // the pipe comes up out of the trench this far above the ground at each end

    // The PEX a run takes for a pipe trench this long.
    public static int PexFeet(float trenchMetres) =>
        PoweredRules.PipeFeet(Math.Max(0f, trenchMetres) + 2f * (TrenchRules.Depth(TrenchRules.Kind.Pipe) + StubUpMetres));

    // What is still needed (null when nothing).
    public static string Missing(int needFeet, int haveFeet, int haveKits)
    {
        var parts = new List<string>();
        if (haveFeet < needFeet)
            parts.Add($"{needFeet - haveFeet} ft more PEX Pipe");
        if (haveKits < 1)
            parts.Add($"a {FittingsKitName}");
        return parts.Count == 0 ? null : "needs " + string.Join(" and ", parts);
    }

    // --- Words ---
    public const string PipeLaid = "pipe laid and fitted - fill the trench and the water runs";
    public const string NoPipeEnds = "a water run is laid out from the Drilled Well or a sink with water (R there)";
    public const string CableTrench = "this is a cable trench - water pipe goes in a 1.0 m pipe trench, below the frost line";
    public static string NoWater(string name) => $"the {name} has no water to pass on yet";
    public static string AlreadyPiped(string name) => $"the {name} has its water run already";
    public static string Flowing(string name) => $"water to the {name}";
    public const string FillToFlow = "pipe laid - fill the trench and the water runs";
    public const string KeysFrom = "Left click: stake it    Q: next fitting    Esc / Right click: cancel";
    public const string NoFittings = "no Hose Bib, Hose Reel or sink is waiting for water - build one first";
}
