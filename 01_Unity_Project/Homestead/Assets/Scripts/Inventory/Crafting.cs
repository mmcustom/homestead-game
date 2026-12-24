using System;
using UnityEngine;

// Simple item recipes for the Crafting screen's Craft tab (CraftingScreen). Trapping_System.md: the Rabbit Snare needs Cordage and
// the Box Trap needs Wood; Fishing_System.md's Fish Trap loop starts with "Build Trap". Quantities are Claude Code's
// first pass (2026-09-25) — Firewood stands in for "Wood" since it's the wood the player can gather now.
// 2026-09-26: the primitive hand tools — the Stone Pick Axe (Stone_Gathering_System.md) and Primitive Shovel
// (Wood_Gathering_System.md) are a stone head lashed to a stick handle; the Pouch (Primitive_Storage_System.md) is a
// hide (or small furs) sewn with cordage. The tools each take one Cordage, which the player starts with three of.
// The Primitive Axe (Wood_Gathering_System.md) and the Knife (Hunting_System.md) are the same stone-on-a-stick make.
// Cordage itself (Trapping_System.md's sourcing, 2026-09-26) twists from whichever natural fibre the player has: 3 Tall
// Grass, 2 Cattail stalks, or 1 Sinew from a deer or turkey — one recipe with alternative ingredients.
// Slice B1b (2026-11-27): what is on the shelves of a Pole Barn within 50 m counts as well as the pack (WoodManager.Have and Spend).
public static class Crafting
{
    public struct Ingredient
    {
        public string itemId;
        public int quantity;
    }

    public struct Recipe
    {
        public string outputId;
        public int outputCount; // how many one craft makes
        public Ingredient[] ingredients;
        // Other ingredient sets that make the same thing; the first the player can afford is used.
        public Ingredient[][] alternatives;
    }

    public static readonly Recipe[] Recipes =
    {
        Make("rabbit_snare", ("cordage", 1)),
        Make("box_trap", ("firewood", 3)),
        Make("fish_trap", ("firewood", 3), ("cordage", 1)),
        Make("stone_pick_axe", ("sticks", 2), ("cordage", 1), ("stone", 1)),
        Make("shovel", ("sticks", 3), ("cordage", 1), ("stone", 1)),
        Make("primitive_axe", ("sticks", 2), ("cordage", 1), ("stone", 1)),
        Make("knife", ("sticks", 1), ("cordage", 1), ("stone", 1)),
        // Mike, 2026-10-10: a Deer Hide, or four Small Furs stitched together, sewn with two Cordage.
        Either("pouch", new[] { ("deer_hide", 1), ("cordage", 2) }, new[] { ("small_furs", 4), ("cordage", 2) }),
        Make("hammer", ("sticks", 2), ("cordage", 1), ("logs", 1)),
        // Portable Lighting (Core_Survival_System.md): a stick wrapped in cordage, and a clay oil lamp with a cord wick.
        Make("torch", ("sticks", 1), ("cordage", 1)),
        // A fire starter that needs no Flint and Steel (Core_Survival_System.md's Bow Drill): not always successful.
        Make("bow_drill", ("sticks", 2), ("cordage", 1)),
        Make("lantern", ("clay", 2), ("cordage", 1)),
        // Hunting_System.md's Primitive Bow and stone-tipped Arrows (Mike, 2026-10-09): a bent Branch strung with Cordage,
        // and a Stick with a Stone point, two arrows to a craft. The same `arrows` the Recurve Bow shoots.
        Make("primitive_bow", ("branches", 1), ("cordage", 1)),
        Make("arrows", 2, ("sticks", 1), ("stone", 1)),
        // Early_Income_Design.md 1b: spare Sticks bundled for sale (a cheap crafted good; AshRules has the numbers).
        Make(AshRules.KindlingItemId, (AshRules.SticksId, AshRules.SticksPerBundle)),
        // Early_Income_Design.md section 3, Maple B: the tap kit (MapleRules has the numbers).
        Make(MapleRules.SpileId, ("sticks", MapleRules.SpileSticks)),
        Make(MapleRules.SapBucketId, ("logs", MapleRules.BucketLogs), ("branches", MapleRules.BucketBranches), ("cordage", MapleRules.BucketCordage)),
        // Vehicles_and_Hauling.md, the Hand Cart (Mike, 2026-10-30): one Log is cut into two wheels (Mike, 2026-10-31: no Cordage); no tool, instant. Two wheels make one cart.
        Make(CartRules.WheelId, CartRules.WheelsPerCraft, (CartRules.LogsId, CartRules.WheelLogs)),
        // The Cooking Pot redesign: a tripod stands over a fire and the Pot hangs from it (TripodRules). Placed, not used up.
        Make(TripodRules.TripodId, ("branches", TripodRules.Branches), ("cordage", TripodRules.Cordage)),
        // Step ladders (docs/superpowers/specs/2026-12-12-step-ladders-design.md): wooden, from Lumber and Boxes of Nails (LadderRules has the numbers).
        Make(LadderRules.Ladder6Id, ("lumber", 3), ("nails_box", 1)),
        Make(LadderRules.Ladder8Id, ("lumber", 4), ("nails_box", 1)),
        Make(LadderRules.Ladder10Id, ("lumber", 5), ("nails_box", 2)),
        // Furniture (docs/superpowers/specs/2026-12-18-furniture-design.md): a straw tick, and a Rough Log Bed with one on it.
        Make(FurnitureRules.StrawMattressId, ("tall_grass", FurnitureRules.MattressTallGrass), ("cordage", FurnitureRules.MattressCordage)),
        Make(FurnitureRules.BedMattressId, (FurnitureRules.BedRoughId, 1), (FurnitureRules.StrawMattressId, 1)),
        // The Wall Tool Rack (2026-12-23, WallRackRules): sawn lumber, iron hooks and nails.
        Make(WallRackRules.ItemId, (WallRackRules.LumberId, WallRackRules.Lumber), (WallRackRules.IronBarId, WallRackRules.IronBars), (WallRackRules.NailsId, WallRackRules.Nails)),
        Either("cordage", new[] { ("tall_grass", 3) }, new[] { ("cattail", 2) }, new[] { ("sinew", 1) }),
        // Slice L1d (2026-11-29): nothing wasted. Twenty Feathers sewn into a Feather Pillow; Cooked Bones from the broth ground to Fertilizer.
        Make(ProcessingRules.PillowId, (ProcessingRules.FeathersId, ProcessingRules.FeathersPerPillow), ("cordage", 1)),
        Make(ProcessingRules.FertilizerId, (ProcessingRules.CookedBonesId, ProcessingRules.BonesPerFertilizer)),
    };

    static Recipe Either(string output, params (string item, int quantity)[][] sets)
    {
        Recipe recipe = Make(output, sets[0]);
        recipe.alternatives = Array.ConvertAll(sets, set =>
            Array.ConvertAll(set, i => new Ingredient { itemId = i.item, quantity = i.quantity }));
        return recipe;
    }

    static Ingredient[][] Sets(Recipe recipe) => recipe.alternatives ?? new[] { recipe.ingredients };

    // Every way the recipe can be made (one set for most; Cordage has three), for the Crafting screen's ingredient list.
    public static Ingredient[][] IngredientSets(Recipe recipe) => Sets(recipe);

    // How many times in a row the pack could pay for it (each craft uses the first set that is affordable), up to cap.
    public static int MaxCrafts(Recipe recipe, int cap = 99)
    {
        InventoryManager inventory = InventoryManager.Instance;
        if (inventory == null)
            return 0;
        var left = new System.Collections.Generic.Dictionary<string, int>();
        int Have(string id) => left.TryGetValue(id, out int n) ? n : (left[id] = WoodManager.Have(id));

        int crafts = 0;
        while (crafts < cap)
        {
            Ingredient[] paid = null;
            foreach (Ingredient[] set in Sets(recipe))
            {
                if (Array.TrueForAll(set, i => Have(i.itemId) >= i.quantity))
                {
                    paid = set;
                    break;
                }
            }
            if (paid == null)
                break;
            foreach (Ingredient i in paid)
                left[i.itemId] = Have(i.itemId) - i.quantity;
            crafts++;
        }
        return crafts;
    }

    // How many crafts in a row the pack could pay for AND carry (CraftRules), up to cap: the materials, and the weight each craft adds
    // (what it makes minus the ingredients it uses up) against the room left under the carry limit.
    public static int MaxCraftsFitting(Recipe recipe, int cap = 99)
    {
        InventoryManager inventory = InventoryManager.Instance;
        if (inventory == null)
            return 0;

        var sets = new System.Collections.Generic.List<System.Collections.Generic.IList<CraftIngredient>>();
        var have = new System.Collections.Generic.Dictionary<string, int>();
        foreach (Ingredient[] set in Sets(recipe))
        {
            var ingredients = new System.Collections.Generic.List<CraftIngredient>();
            foreach (Ingredient i in set)
            {
                ItemDefinition item = ItemDatabase.Get(i.itemId);
                ingredients.Add(new CraftIngredient(i.itemId, i.quantity, item != null ? item.WeightKg : 0f));
                have[i.itemId] = WoodManager.Have(i.itemId);
            }
            sets.Add(ingredients);
        }

        ItemDefinition output = ItemDatabase.Get(recipe.outputId);
        float outputKg = output != null ? output.WeightKg * Mathf.Max(1, recipe.outputCount) : 0f;
        return CraftRules.MaxCrafts(sets, have, outputKg, inventory.Player.FreeWeightKg, cap);
    }

    // The ingredient set the player can afford right now, or null.
    static Ingredient[] Affordable(Recipe recipe)
    {
        InventoryManager inventory = InventoryManager.Instance;
        if (inventory == null)
            return null;
        foreach (Ingredient[] set in Sets(recipe))
            if (Array.TrueForAll(set, i => WoodManager.Have(i.itemId) >= i.quantity))
                return set;
        return null;
    }

    static Recipe Make(string output, params (string item, int quantity)[] ingredients) => Make(output, 1, ingredients);

    static Recipe Make(string output, int count, params (string item, int quantity)[] ingredients) => new Recipe
    {
        outputId = output,
        outputCount = count,
        ingredients = Array.ConvertAll(ingredients, i => new Ingredient { itemId = i.item, quantity = i.quantity }),
    };

    // "Arrows x2" for a recipe that makes several, else just the item's name.
    public static string OutputName(Recipe recipe)
    {
        string name = ItemDatabase.Get(recipe.outputId)?.DisplayName ?? recipe.outputId;
        return recipe.outputCount > 1 ? $"{name} x{recipe.outputCount}" : name;
    }

    // e.g. "1 Cordage", "3 Firewood, 1 Cordage", or "3 Tall Grass / 2 Cattail / 1 Sinew" for alternatives.
    public static string Cost(Recipe recipe) =>
        string.Join(" / ", Array.ConvertAll(Sets(recipe), set =>
            string.Join(", ", Array.ConvertAll(set, i => $"{i.quantity} {ItemDatabase.Get(i.itemId)?.DisplayName ?? i.itemId}"))));

    // "Needs 4 more Logs, 2 more Stone." from (item, how many short) pairs; null if nothing is short. The one place the
    // Inventory screen's missing-materials wording comes from, for recipes, storage piles, campfires and the cabin.
    public static string NeedsText(System.Collections.Generic.IEnumerable<(string itemId, int missing)> shortfalls)
    {
        var parts = new System.Collections.Generic.List<string>();
        foreach ((string itemId, int missing) in shortfalls)
        {
            if (missing > 0)
                parts.Add($"{missing} more {ItemDatabase.Get(itemId)?.DisplayName ?? itemId}");
        }
        return parts.Count == 0 ? null : $"Needs {string.Join(", ", parts)}.";
    }

    static (string itemId, int missing)[] Shortfall(Ingredient[] set, InventoryManager inventory) =>
        Array.ConvertAll(set, i => (i.itemId, i.quantity - WoodManager.Have(i.itemId)));

    public static bool CanCraft(Recipe recipe, out string reason)
    {
        InventoryManager inventory = InventoryManager.Instance;
        if (inventory == null)
        {
            reason = "Not available here.";
            return false;
        }

        if (Affordable(recipe) != null)
        {
            reason = "";
            return true;
        }

        // Everything that's short — for alternatives, the way closest to affordable, then the other ways it can be made.
        Ingredient[][] sets = Sets(recipe);
        int best = 0, bestMissing = int.MaxValue;
        for (int s = 0; s < sets.Length; s++)
        {
            int total = 0;
            foreach ((string _, int missing) in Shortfall(sets[s], inventory))
                total += Mathf.Max(0, missing);
            if (total < bestMissing)
            {
                bestMissing = total;
                best = s;
            }
        }

        string needs = NeedsText(Shortfall(sets[best], inventory)) ?? "Not available here.";
        if (sets.Length > 1)
        {
            var others = new System.Collections.Generic.List<string>();
            for (int s = 0; s < sets.Length; s++)
            {
                if (s != best)
                    others.Add(string.Join(", ", Array.ConvertAll(sets[s], i => $"{i.quantity} {ItemDatabase.Get(i.itemId)?.DisplayName ?? i.itemId}")));
            }
            needs = needs.TrimEnd('.') + $" (or {string.Join(", or ", others)}).";
        }
        reason = needs;
        return false;
    }

    public static bool Craft(Recipe recipe)
    {
        if (!CanCraft(recipe, out _))
            return false;

        InventoryManager inventory = InventoryManager.Instance;
        foreach (Ingredient ingredient in Affordable(recipe))
            WoodManager.Spend(ingredient.itemId, ingredient.quantity); // the pack first, then a Pole Barn within 50 m (B1b)
        // The ingredients usually weigh at least as much as what's made, so it fits once they're used; if it doesn't,
        // what the pack can't carry is left on the ground in front of the player rather than lost.
        int count = Mathf.Max(1, recipe.outputCount);
        int added = inventory.AddToPlayer(recipe.outputId, count);
        if (added < count)
        {
            PlayerController player = UnityEngine.Object.FindAnyObjectByType<PlayerController>();
            if (player != null)
                DroppedItems.Place(recipe.outputId, count - added, player.transform.position + player.transform.forward * 1.2f);
            LeftOnGround += count - added;
        }
        return true;
    }

    // How many of the last Craft call(s)' results had no room in the pack and went on the ground; the screen reads and
    // clears it to say so.
    public static int LeftOnGround;

    // Crafts up to `times` in a row (stopping when the materials run out) and returns how many were made.
    public static int Craft(Recipe recipe, int times)
    {
        int made = 0;
        while (made < times && Craft(recipe))
            made++;
        return made;
    }
}
