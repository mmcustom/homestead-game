# Cabin add-ons: shutters, flower boxes and the porch — Design

Date: 2026-12-26. Status: **approved by Mike 2026-12-26** ("sound great, run with it"). Decisions marked *(Mike)* are his; the rest are Claude's calls, open to correction.

## 1. Why

- These three add-ons are next in the cabin build order *(Mike, 2026-12-18)*: wood stove, stone fireplace, then shutters and flower boxes, then the porch. The stove and fireplace are done.
- They make the cabin look like Mike's full cabin picture (`Art/Modular Cabin/mod_cabin_full.jpg`): shuttered windows with flower boxes under them and a covered porch along the front.
- The front steps move to the porch once the porch is built *(Mike, 2026-12-11)*.
- Claude's reading: they give the finished cabin more to work on, and each one is useful as well as good-looking.

## 2. Decisions

| Decision | Choice |
|---|---|
| Optional or required | **Optional add-ons**, never needed to finish the cabin *(Mike, 2026-12-11)*. |
| Shutters | A pair per main window, each pair built on its own. **E opens or closes them.** Closed shutters keep the cabin a little warmer *(approved)*. |
| Flower boxes | One under each main window. **Looks only:** flowers in spring and summer, an empty box in winter *(approved)*. |
| Porch | A deck the full width of the front on log posts, built in pieces: deck, posts and roof, railings, steps at the door. **The porch steps replace the front steps. It keeps the rain off, and furniture can go on it** *(approved)*. |
| Old saves | A cabin saved before this loads unchanged and can have the add-ons built *(approved)*. |
| Art | **Mike's ComfyUI models**, already made, in `Art/Modular Cabin/`: `mod_window_shutters`, `mod_window_flowerbox`, `mod_porch`, `mod_porch_full`, `Modular Porch Roof.glb` (cover roof), `mod_stairs`, `mod_stair_handrail`, `mod_wooden_handrail`, `mod_wooden_post`. Claude cuts them down and scales them, as with the door. |

## 3. Goals, non-goals, anti-goals

**Goals**
- Three new add-ons for the modular Small Cabin, each started from the Build tab on the cabin, then stocked and hammered piece by piece like the fireplace.
- Shutters that open and close with E and visibly swing; a warmth bonus while all built shutters are closed.
- Flower boxes that follow the season.
- A covered porch the player walks onto, stays dry under and can put furniture on, with its own steps at the door.

**Non-goals**
- Planting in flower boxes, watering them or harvesting from them.
- Shutters on the small gable window.
- A porch on any side but the front, or on other buildings.
- Storm damage to unshuttered windows (glass breaking).

**Anti-goals: it fails even if it "works" if**
- A cabin saved before this change loses anything, or changes how it looks or works.
- Building or taking down an add-on loses materials (taking one down gives back what the fireplace does).
- The porch blocks the door, traps the player, or leaves a gap or a step the player catches on.
- Frame rate drops near the cabin (the source models are about 50 MB each).
- On-screen text gets smaller or more crowded.

## 4. Approaches

- **A (chosen): three more add-ons on the cabin's blueprint, on the fireplace's system.** The blueprint already has optional pieces grouped by add-on, a piece that replaces another once built (`replaces`), refunds and resets per add-on, and a Build-tab start for the fireplace. Today parts of that are written for the fireplace by name (`FireplaceRules.AddOn` in WoodManager, BlueprintPieceView, PlacementGhost, ItemIconRenderer); the build makes those parts work for any add-on, then adds the three. Nothing new is needed per building later.
- B: separate placed structures that snap to the cabin (like fences snapping to walls). More freedom in where they go, but a second building system next to the blueprint one, and the porch steps couldn't replace the cabin's front steps cleanly. Rejected.
- C: fold them into the cabin's required steps. Simpler, but breaks the "optional, never needed" decision and every half-built cabin in old saves. Rejected.

## 5. How it plays

**Starting an add-on.** On a finished modular Small Cabin, the Build tab lists **Shutters**, **Flower Boxes** and **Porch** next to Fireplace & Chimney. Choosing one lays out its pieces as ghosts on the cabin. Each add-on is started once and its pieces built in any order within its steps, as the fireplace works now.

**Shutters.**
- One piece per main window: the two front windows, the back window and both side windows. The right side window is skipped when the fireplace has replaced it (and the fireplace can't be started there once shutters are built on that window; the Build tab says why).
- Cost per pair: about **2 Lumber** *(Claude's number)*. Hammer blows like a wall section.
- Built shutters stand **open**. **E** on a shutter opens or closes that pair; they swing on their hinges (about half a second).
- **Warmth:** with every built shutter closed, the cabin keeps heat a little better: about **1 °C** warmer inside in cold weather *(Claude's number; tuned in play)*. Open shutters give nothing extra.
- Closed shutters darken the room (the window light is blocked).

**Flower boxes.**
- One piece per main window (the same windows as the shutters), hung under the sill.
- Cost: about **1 Log and 2 Dirt** *(Claude's numbers; Dirt is the soil)*.
- Spring and summer: flowers in the box. Fall: fading flowers. Winter: soil only. No care needed.

**Porch.** Along the front wall, **about 2 m deep** *(Claude's number)*, the full width between the corner blocks, the deck at the cabin's floor level.
- Step 1: **Deck** in sections (three 2.1 m sections on log posts).
- Step 2: **Posts and Roof:** front posts and a lean-to shake roof from just under the cabin's eave to the posts.
- Step 3: **Railings** at the front and both ends, leaving the gap for the steps, and **Porch Steps** down from the deck in front of the door.
- Once the Porch Steps are built, they **replace the cabin's Front Steps** (the old steps stop showing, as the window wall does under the fireplace).
- Costs: about **Logs and Lumber** per piece, close to the cabin's wall pieces; the roof also takes Branches like the cabin's roof panels *(Claude's numbers)*.
- Under the porch roof the player and any fire count as under cover (rain doesn't reach them). Furniture can be placed on the deck.

**Taking it down.** With the Hammer, an add-on comes down and gives back what the fireplace gives back. Taking the porch down brings the cabin's front steps back. Dismantling the cabin takes its add-ons down first.

## 6. How it's built (for the builder)

- **General add-ons.** Replace the fireplace-only checks with ones that read the add-on from the piece (`BlueprintPiece.addOn`): starting, laying out, ghosts, the piece view's name, icons, refunds and removal. A small rules class per add-on (like `FireplaceRules`) holds its id, display name, costs and numbers. The fireplace keeps working exactly as now.
- **Blueprint.** New optional pieces appended to `SmallCabinBlueprint.Default()` and added to the saved asset if it predates them (the fireplace's `AddOnPieces` pattern), so Mike's tuned values in the asset stay.
- **Shutter state.** Open/closed is per shutter piece and is saved with the cabin's piece states. New save field allowed if needed, defaulting to open, so old saves load.
- **Warmth.** Fed into the existing cabin heat (CabinHeat / H1) as a small bonus while all built shutters are closed.
- **Season.** Flower boxes pick their look from the season (spring/summer flowers, fall faded, winter soil), with one swap point per look.
- **Porch.** Colliders in code (deck, steps as a smooth ramp, railings, roof), as the cabin's are. The roof has a collider so `OverheadCover.Roofed` sees it. The porch steps' `replaces` the front steps.
- **Art.** Each source model decimated to a game budget (in the range of the door, about 10k triangles; the deck and roof may need more), scaled to the numbers above, one swap point per visual (`Resources/Art/Modular/<artId>`), the primitive fallback standing in until then.
- **Teaching.** The cabin's Know-how entry and the Build-tab help for each add-on, per the standing rule.
- **Art checklist.** Mark the add-on pieces done in `Art_Checklist.md` section 1b as they go in, keeping its layout.

## 7. Testing

- Edit-mode: each add-on's pieces and costs; starting, refunding and removing each add-on; the fireplace unchanged; the shutters skipped on a fireplace wall and the fireplace blocked by shutters there; shutter open/close and its save; the warmth bonus only with all built shutters closed; the flower box's look by season; the porch steps replacing the front steps and the front steps coming back when the porch is taken down; old saves loading unchanged.
- In play (Claude, then Mike): build each add-on on a finished cabin; open and close shutters; walk onto the porch, up and down its steps, through the door; stand under the porch roof in rain; place a chair on the porch; check the frame rate near the cabin; save and load; take each add-on down.

## 8. Left to the builder

- Exact costs, blow weights and the warmth number (starting values, tuned in play).
- Exact porch depth and section count within the numbers above, once the models are scaled.
- How the add-ons share the Build tab (one entry each, as the fireplace has).
- The shutters' swing speed and the porch roof's pitch.
