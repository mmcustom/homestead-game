# Rock Art, South Ridge Rock Face and Spring Hollow Cascade Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Replace every rock on the property with a varied mix of the owned pack rocks, set the Terrain Demo ledge into the South Ridge outcrop, and dress Spring Hollow with a small rock-face cascade and its sound — without moving any stone or touching saves.

**Architecture:** A new editor class `RockArt` turns pack meshes into normalised mesh assets (the size `StonePlacer` already expects) and applies them in place to the existing `Stones` and `Rock Outcrop` objects in World.unity. A second editor class `SpringCascadePlacer` builds the cascade in Spring Hollow. At runtime only `WoodPile.Stone()` changes: it draws pile stones from a small-stone prefab (swap point) instead of a tinted sphere.

**Tech Stack:** Unity 6, HDRP, C#, NUnit EditMode tests (run through the Unity MCP `run_tests`, mode EditMode), Unity editor menus.

**Spec:** `docs/superpowers/specs/2026-12-25-rock-art-and-spring-cascade-design.md`

## Global Constraints

- No loose stone moves, disappears or changes id; `LooseStone` ids and every `Stone N` transform stay exactly as they are. No save-format change.
- The outcrop keeps `RockDeposit`; mining with the Stone Pick Axe is unchanged.
- Never use the Terrain Demo Overgrown rocks, the RockFREE pack, or anything outside the two packs named in the spec.
- Hundreds of stones share one material with GPU instancing on; loose stones use the packs' LOD1 meshes (small and many), boulders and the ledge LOD0 or the pack prefabs with their LODGroups.
- Every new visual has one swap point (a Resources prefab or a named asset that can be replaced).
- Mike's Blender rocks (`Resources/Art/world_rock_a/b/c`, `world_rock_stone`) are kept, untouched, as fallback.
- Pack paths: Terrain Demo = `Assets/TerrainDemoScene_HDRP/Prefabs/Rocks/` (Models, Materials, Prefabs); NatureManufacture = `Assets/NatureManufacture Assets/Forest Environment Dynamic Nature/Rocks/` (Models, Models/Materials `M_beech_forest_stones_01.mat` and `M_beech_forest_stones_01_Blend_Leaves.mat`, Prefabs).

## Review Focus

1. Re-running Homestead > Place Stone after this work must still produce the new art (not fall back to the old Blender rocks or the generated low-poly ones). Pinned in Task 2 (`PlaceStoneUsesThePackArt`).
2. Running Apply Rock Art twice must not stack anything (a second ledge, a second cascade, doubled materials). Pinned in Tasks 3 and 4 (`ApplyIsIdempotent`, `PlaceLedgeReplacesTheOldOne`, `CascadeReplacesTheOldOne`).
3. A boulder's collider must match its new shape, or the player walks into air or through rock. Pinned in Task 3 (`BouldersColliderUsesTheirMesh`).
4. Loose stones on steep banks must not float: the normalised mesh bottom must stay where the placer assumes (min y about -0.17). Pinned in Task 1 (`EachLooseMeshIsNormalised`).
5. A Rock Storage or Dirt Heap built before the change must still draw (and draw the new stones) on load, and still fall back to spheres if the prefab is missing. Pinned in Task 5 (`PileStonesFallBackToSpheres`).

---

### Task 1: Normalised pack rock meshes and materials

**Files:**
- Create: `Assets/Scripts/Editor/RockArt.cs`
- Modify: `Assets/Tests/EditMode/RockArtTests.cs` (replace the Blender-rock assertions with these)

**Interfaces:**
- Produces:
  - `public static class RockArt` with `[MenuItem("Homestead/Art/Build Rock Art")] public static void BuildAssets()`
  - `public static Mesh Normalise(Mesh source, string assetPath, float width = 1f, float bottom = -0.17f)` — copies vertices/normals/tangents/uv, uniformly scales so `bounds.size.x == width`, offsets so `bounds.min.y == bottom` and x/z centred on 0, saves or overwrites the asset.
  - Mesh assets in `Assets/Art/Rocks/`: `Rock A.asset` (NM `beech_forest_stones_01_5` LOD1), `Rock B.asset` (NM `_14` LOD1), `Rock C.asset` (NM `_1` LOD1), `Boulder TD B.asset` (Terrain Demo `Rock_B_01` LOD00), `Boulder TD C.asset` (`Rock_C_01` LOD00), `Boulder NM 1.asset` (`_1` LOD0), `Boulder NM 6.asset` (`_6` LOD0).
  - Materials in `Assets/Art/Rocks/`: `Stone.mat` (properties copied from `M_beech_forest_stones_01`, instancing on), `StoneBank.mat` (copied from `M_beech_forest_stones_01_Blend_Leaves`, instancing on). Boulders use the packs' own `Rock_B.mat`, `Rock_C.mat` and `M_beech_forest_stones_01` (instancing switched on in place).
  - `public static readonly (string mesh, Material material)[] Boulders` order: TD B, NM 1, TD C, NM 6.

- [ ] **Step 1: Write the failing tests** in `RockArtTests.cs`

```csharp
[TestCase("Rock A", "beech_forest_stones_01_5_LOD1")]
[TestCase("Rock B", "beech_forest_stones_01_14_LOD1")]
[TestCase("Rock C", "beech_forest_stones_01_1_LOD1")]
public void EachLooseMeshIsNormalised(string name, string sourceMesh)
{
    var mesh = AssetDatabase.LoadAssetAtPath<Mesh>("Assets/Art/Rocks/" + name + ".asset");
    Assert.That(mesh, Is.Not.Null);
    Assert.That(mesh.vertexCount, Is.EqualTo(RockArtTestUtil.SourceMesh(sourceMesh).vertexCount));
    Assert.That(mesh.uv.Length, Is.EqualTo(mesh.vertexCount), "textured");
    Assert.That(mesh.bounds.size.x, Is.EqualTo(1f).Within(0.01f));
    Assert.That(mesh.bounds.min.y, Is.EqualTo(-0.17f).Within(0.01f));
    Assert.That(Mathf.Abs(mesh.bounds.center.x), Is.LessThan(0.01f));
}

[TestCase("Boulder TD B")] [TestCase("Boulder TD C")] [TestCase("Boulder NM 1")] [TestCase("Boulder NM 6")]
public void EachBoulderMeshIsNormalised(string name) { /* same size asserts as above */ }

[Test]
public void TheStoneMaterialIsTheForestStone()
{
    var m = AssetDatabase.LoadAssetAtPath<Material>("Assets/Art/Rocks/Stone.mat");
    Assert.That(m.GetTexture("_BaseColorMap").name, Is.EqualTo("T_beech_forest_stones_01_BC_SM"));
    Assert.That(m.GetTexture("_NormalMap"), Is.Not.Null);
    Assert.That(m.enableInstancing, Is.True, "hundreds of stones share it");
    Assert.That(AssetDatabase.LoadAssetAtPath<Material>("Assets/Art/Rocks/StoneBank.mat").enableInstancing, Is.True);
}
```
`RockArtTestUtil.SourceMesh(name)` (in the same test file) finds the named mesh inside the pack FBX via `AssetDatabase.LoadAllAssetsAtPath`.

- [ ] **Step 2: Run the tests and see them fail**

Run (Unity MCP): `run_tests` mode EditMode, filter `RockArtTests`. Expected: FAIL (vertex counts are the Blender rocks'; texture name is `world_rock_stone_basecolor`).

- [ ] **Step 3: Implement `RockArt.BuildAssets()` and `RockArt.Normalise(...)`**

Load each source mesh from its FBX sub-assets by name; apply the FBX node's rotation into the copied vertices if the mesh is authored Z-up (check `bounds` after import: height must be the smaller axis for the flat stones), then normalise. Materials: `new Material(src)` saved with `AssetDatabase.CreateAsset` or `CopyPropertiesFromMaterial` onto the existing `Stone.mat` (keeps its GUID, so every stone already pointing at it updates), then `HDMaterial.ValidateMaterial`.

- [ ] **Step 4: Run Homestead > Art > Build Rock Art, then the tests**

Run: menu item via `execute_menu_item` "Homestead/Art/Build Rock Art", then `run_tests` EditMode filter `RockArtTests`. Expected: PASS. Every loose stone in World.unity already shows the new art (same mesh and material GUIDs).

- [ ] **Step 5: Commit**

```
git add -- "01_Unity_Project/Homestead/Assets/Scripts/Editor/RockArt.cs*" "01_Unity_Project/Homestead/Assets/Tests/EditMode/RockArtTests.cs" "01_Unity_Project/Homestead/Assets/Art/Rocks"
git commit -m "Rock art: normalised pack rock meshes and forest-stone material"
```

### Task 2: Apply the art in place to loose stones and boulders

**Files:**
- Modify: `Assets/Scripts/Editor/RockArt.cs`, `Assets/Scripts/Editor/StonePlacer.cs`
- Test: `Assets/Tests/EditMode/RockArtApplyTests.cs` (new)

**Interfaces:**
- Consumes: Task 1's mesh assets, `Stone.mat`, `StoneBank.mat`, `RockArt.Boulders`.
- Produces: `public static void ApplyToScene(Transform stonesRoot, Transform outcropRoot, System.Func<Vector3, bool> nearWater)`; `public static bool NearWater(Vector3 p)` (true when `Animal.IsOverWater` hits within 4 m in any of 8 directions); `StonePlacer.ApplyRockArt()` now calls `RockArt.BuildAssets()` then `ApplyToScene(GameObject.Find("Stones"), GameObject.Find("Rock Outcrop"), RockArt.NearWater)`; `StonePlacer.RockMesh` returns the Task 1 asset when it exists (so Place Stone keeps the pack art).

- [ ] **Step 1: Write the failing tests** (build a throwaway hierarchy in the test, no scene needed)

```csharp
[Test] public void ApplyKeepsEveryStonesIdAndTransform()   // 3 stones with LooseStone ids 7, 1003, 2004
// after ApplyToScene: same count, same ids, same position/rotation/scale; MeshFilter.sharedMesh is one of Rock A/B/C.
[Test] public void StonesNearWaterGetTheBankMaterial()     // nearWater = p => p.x > 0; stone at x=5 -> StoneBank.mat, x=-5 -> Stone.mat
[Test] public void BouldersCycleThroughTheMixAndColliderUsesTheirMesh()
// 8 boulders: boulder i gets RockArt.Boulders[i % 4]; MeshCollider.sharedMesh == MeshFilter.sharedMesh; RockDeposit still on the root.
[Test] public void ApplyIsIdempotent()                     // apply twice: same meshes/materials, no added children.
[Test] public void PlaceStoneUsesThePackArt()               // StonePlacer.RockMesh("Rock A", 1) returns the asset whose vertexCount equals Task 1's.
```

- [ ] **Step 2: Run and see them fail** — `run_tests` EditMode filter `RockArtApplyTests`. Expected: FAIL (`ApplyToScene` not defined).

- [ ] **Step 3: Implement `ApplyToScene`, `NearWater`, and the `StonePlacer` changes** — loose stone mesh picked by `id % 3` (stable, so the same stone keeps the same shape across runs); `StonePlacer.ArtMesh` checks the Task 1 asset before the Blender rocks.

- [ ] **Step 4: Run Homestead > Art > Apply Rock Art in World.unity, then the tests** — Expected: tests PASS; the console line reports the same stone count as before (compare with the count logged before the change); save the scene.

- [ ] **Step 5: Commit** `RockArt.cs`, `StonePlacer.cs`, `RockArtApplyTests.cs`, `World.unity` — message "Rock art: apply the pack mix to loose stones and outcrop boulders in place".

### Task 3: The ledge as the South Ridge rock face

**Files:**
- Modify: `Assets/Scripts/Editor/RockArt.cs`
- Test: `Assets/Tests/EditMode/RockArtApplyTests.cs`

**Interfaces:**
- Produces: `public static (Vector3 position, Quaternion rotation) LedgePose(Vector3 site, Vector3 downhill, float groundY, Bounds ledgeBounds, float exposed = 2.5f)` — position `site - downhill * 3f`, y = `groundY + exposed - ledgeBounds.max.y` (so `exposed` metres stand above ground), rotation turns the ledge's longest axis to `Vector3.Cross(Vector3.up, downhill)` with its face toward `downhill`. `public static GameObject PlaceLedge(Transform outcropRoot, Terrain terrain)` instantiates the Terrain Demo `Rock_D` prefab (keeps its LODGroup) as child `"Rock Face"`, adds a `MeshCollider` from LOD1, replaces any existing `"Rock Face"`. Called from `ApplyRockArt`.

- [ ] **Step 1: Write the failing tests**

```csharp
[Test] public void LedgeStandsTwoAndAHalfMetresAboveGround()
// bounds center (0,1.8,0) size (11,3.6,2.3), groundY 10 -> position.y + bounds.max.y == 12.5 (±0.01)
[Test] public void LedgeLiesAcrossTheSlopeFacingDownhill()
// downhill (0,0,1): rotation * longest axis is parallel to Vector3.right (|dot| > 0.99); position.z == site.z - 3
[Test] public void PlaceLedgeReplacesTheOldOne()
// call PlaceLedge twice on a test root (flat test terrain): exactly one child named "Rock Face"
```

- [ ] **Step 2: Run and see them fail** — filter `RockArtApplyTests`. Expected: FAIL.

- [ ] **Step 3: Implement `LedgePose` and `PlaceLedge`.**

- [ ] **Step 4: Apply Rock Art in World.unity; screenshot the outcrop** with the Unity MCP (`manage_camera` screenshot from about 20 m downhill) and check: no floating edges, no visible underside, the ledge doesn't bury the cabin path or a tree; nudge `exposed` or the 3 m offset only if the screenshot shows a problem. Tests PASS. Save the scene.

- [ ] **Step 5: Commit** — message "Rock art: Terrain Demo ledge as the South Ridge rock face".

### Task 4: Spring Hollow cascade

**Files:**
- Create: `Assets/Scripts/Editor/SpringCascadePlacer.cs`, `Assets/Scripts/World/SpringCascade.cs`
- Test: `Assets/Tests/EditMode/SpringCascadeTests.cs`

**Interfaces:**
- Produces:
  - `public static class CascadeLayout { public static Vector3[] FacePoints(Vector2 spring, Vector2 downstream, int count = 5); }` — points on an arc of radius 3.5 m centred on `spring`, on the side opposite `downstream` (each point's dot with `downstream` < 0), spread over 100°.
  - `SpringCascadePlacer`: `[MenuItem("Homestead/Place Spring Cascade")]` builds `"Spring Cascade"` at `PropertyTerrainBuilder`'s SpringCenter (-15, 115), downstream toward the first creek control point (-118, -30): face rocks NM `_10`, `_2`, `_10`, Terrain Demo `Rock_C_01`, NM `_2` prefabs at `FacePoints`, sunk so the lip stands about 1.2 m above the spring's water; 6 NM `_14`/`_1` prefabs along the first 15 m of creek bank using `StoneBank.mat`. Replaces any existing `"Spring Cascade"`.
  - `SpringCascade : MonoBehaviour` (runtime, on the root): owns a thin falling-water particle system from the lip into the pool (made like `WorldFx`'s looping systems) and a looping 3D AudioSource on the Ambient channel via `AudioManager.CreateSource(…, AudioChannel.Ambient, loop: true)` using the clip AudioManager already uses for its water records, max distance 25 m. Swap point: `Resources/Art/fx_spring_trickle` prefab used instead of the particle system when present.

- [ ] **Step 1: Write the failing tests**

```csharp
[Test] public void FacePointsAreUpstreamOfTheSpring()      // spring (0,0), downstream (1,0): every point.x < 0, distance 3.5 ±0.01
[Test] public void FacePointsSpreadAcrossTheHollow()       // 5 points, angle between first and last ≈ 100° ±1
[Test] public void CascadeReplacesTheOldOne()              // run the menu twice in a test scene with a flat terrain: one "Spring Cascade"
[Test] public void CascadeHasItsSoundAndWater()            // root has SpringCascade; after Awake an AudioSource with loop && spatialBlend 1
```

- [ ] **Step 2: Run and see them fail** — filter `SpringCascadeTests`. Expected: FAIL.

- [ ] **Step 3: Implement `CascadeLayout`, `SpringCascadePlacer`, `SpringCascade`.**

- [ ] **Step 4: Run Homestead > Place Spring Cascade in World.unity; screenshot it** from about 8 m away and from the pool's edge; check the trickle meets the pool, the rocks sit in the ground, the creek's walkable crossing points still work (walk it in Play mode once). Tests PASS. Save the scene.

- [ ] **Step 5: Commit** — message "Spring Hollow: rock-face cascade with running-water sound".

### Task 5: Rock Storage, Dirt Heap and the carried Stone

**Files:**
- Modify: `Assets/Scripts/World/WoodPile.cs` (`Stone(...)`), `Assets/Scripts/Editor/RockArt.cs`
- Create (by `RockArt.BuildAssets`): `Assets/Resources/Art/stone_pile_a.prefab`, `stone_pile_b.prefab` (Rock B and Rock A meshes, `Stone.mat`, no collider), and the rebuilt `Assets/Resources/Art/item_stone.prefab` (NM `_14` LOD0 normalised to the old item_stone's size, `Stone.mat`)
- Test: `Assets/Tests/EditMode/RockArtTests.cs`

**Interfaces:**
- Produces: `WoodPile.Stone(Vector3 position, float size, System.Random random)` keeps its signature; it instantiates `stone_pile_a`/`_b` (alternating by `random`) scaled to `size`, and falls back to today's tinted sphere when neither prefab loads. `ContentDressing` keeps loading `Resources/Art/item_stone` (unchanged code).

- [ ] **Step 1: Write the failing tests**

```csharp
[Test] public void PileStonePrefabsUseTheForestStone()     // both load, have MeshRenderer.sharedMaterial == Stone.mat, no Collider
[Test] public void TheCarriedStoneIsTheSmallForestStone()  // item_stone mesh vertexCount == NM _14 LOD0's; bounds.size.x within ±10% of the old item_stone (0.3 m)
[Test] public void PileStonesFallBackToSpheres()           // with the prefab loader stubbed to null, a built RockStorage still has 6 ring children
```

- [ ] **Step 2: Run and see them fail.**
- [ ] **Step 3: Implement** (a `static System.Func<string, GameObject> LoadArt = Resources.Load<GameObject>` hook on `WoodPile` for the fallback test).
- [ ] **Step 4: Build Rock Art, run tests (PASS), then in Play mode build a Rock Storage, store 20 Stone, and screenshot it.**
- [ ] **Step 5: Commit** — message "Rock art: pile stones and the carried Stone use the forest stones".

### Task 6: Credits, art checklist, final check

**Files:**
- Modify: the in-game credits list (where the other Asset Store packs are credited; grep `NatureManufacture` / `Credits`), `05_Documentation/Game_Systems/Art_Checklist.md`

- [ ] **Step 1:** Add "Forest Environment – Dynamic Nature (NatureManufacture)" if missing and "Terrain Demo Scene HDRP (Unity Technologies)" to the credits.
- [ ] **Step 2:** In `Art_Checklist.md` add a `## Done 2026-12-25` section (keep the layout rules: `## ` headings, `- [x]` items, update the "Refreshed" line) listing: loose stones, outcrop boulders, South Ridge rock face, Spring Hollow cascade, Rock Storage stones, carried Stone. Move nothing else.
- [ ] **Step 3:** Run the full EditMode suite (`run_tests` EditMode, no filter). Expected: everything that passed before still passes, plus the new tests. Read the Unity console for errors (`read_console`, types error).
- [ ] **Step 4:** Commit — message "Rock art: credits and art checklist".
- [ ] **Step 5:** Hand to Mike for a playtest: walk the South Ridge face, mine it with the Stone Pick Axe, visit Spring Hollow, pick up a few stones by the creek, load an older save and confirm picked-up stones stay gone.
