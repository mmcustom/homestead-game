# Homestead
## Hands and Held Tools v0.7

UPDATE 2026-11-07: also BUILT since the status line below: Fists M0e-1 together with Hands v3 (dc19c67: realistic one-piece photo-skinned idle hands and a tool-grip hand, with the pose swap), Knife M0e-2 (1a25173), M0e-3 prompts, shared small-game list and Know-how entry (e915355), and the rifle held pose (6c18701, placeholder rifle model). See Melee_Fists_and_Knife.md and Art_Needed_List.md.

Status: planned 2026-11-04 from Claude Code's read-only plan; phases M0a (73ee84d), M0b (175a8c7), M0c-1 (0d6cdd3) and M0c-2 (c97f731) M0d (e13ebe4) and the see-through sleeve fix (6718c37) BUILT. Mike's wish: draw the player's hands holding and using tools on screen, so the permanent on-screen equipped-tool text can go. Rough primitive shapes for the Alpha; real art later, so every visual has one swap point (standing rule in Art_Readiness_and_Placeholders.md). Phase "Hands and tools M0" in the art phases. Depends on A1 (ArtSwap, ef52c25).

---

# How things work today (Claude Code's findings)

- Equip: InventoryManager holds one EquippedTool (ItemDefinition) and fires EquippedToolChanged. Ten hotkey slots (keys 1 to 9, then 0) map to tool ids; a press equips, a second press on the same key puts it away. Any Tool-category item can be equipped except Sleeping Bag, Tent and Weather Station (carried only). Dropping or selling an equipped tool unequips it. There is no tool slots bar on the HUD; hotkeys show only in the Inventory screen.
- 32 tool assets in Resources/Items/Tools: axe, primitive_axe, wood_saw, hammer, shovel, iron_shovel, stone_pick_axe, iron_pick_axe; fishing_rod, cane_pole, bucket, sap_bucket, canteen; torch, lantern, bow_drill, flint_and_steel; primitive_bow, recurve_bow, bolt_action_rifle, knife; box_trap, fish_trap, rabbit_snare; spile, clay_pot, cooking_pot, potash_kettle, pouch, tarp; carried-only: sleeping_bag, tent, weather_station.
- AxeTool (chop, dig, mine, build): hold click, one blow every 0.9 s (swingSeconds); each blow costs stamina and plays a sound. The blow happens at the instant of the click. Iron tools need 0.75 of the blows. Swing() is the single moment to hook.
- FishingRod (Rod and Cane Pole): cast, wait, bite (click within about 1.2 s), reel (hold, ease off on runs). HuntingWeapon: Bow (hold to draw, release), Rifle (right-click raises scope, click fires, bolt delay); the scope changes the main camera's field of view directly. PortableLight (Torch, Lantern): click to light or snuff; a point light "Held Light" is a child of the camera. BowDrill, TrapSetter (ghost, right-click places), WaterSource (Bucket, Canteen), Spile.
- HUD: ToolHud draws ToolStatus.Line under the crosshair, plus a bar, flash message, banners and weapon sights. Each tool script calls ToolStatus.Report(...) every frame it is equipped; most idle strings start with the tool's display name plus a generic hint.
- Carried things: the Hand Cart has a handle (E grabs; CartHandler keeps the cart about 0.45 m ahead). Nothing else carried is drawn (Logs, Stone, water and pouches are inventory weight only). Equippable non-tools (Cooking Pot, Clay Pot, Pouch, Canteen, Potash Kettle) sit in "equipped" with no visual.
- Camera: one "Main Camera" prefab nested under the Player, FOV 60, near clip 0.3, far 1000, HDRP 17.3.0 (HDAdditionalCameraData), no Cinemachine, no head bob (only crouch eye height changes). Layers used: Water (4), UI (5). A global Volume is built in code by DayNightCycle. HDRP has no camera stacking.
- Events today: EquippedToolChanged only; ToolStatus.Flash and Report are text. No public event for a blow, cast, bite or catch.

---

# The plan

Rendering (decision 1): hands on a new Viewmodel layer (layer 6, TagManager.asset change), drawn by a custom pass volume created in code (like the Cart and Volume are, no scene edit): a small pass renders that layer from a hidden second camera with its own field of view and a depth clear, before post-processing so the hands get the same exposure and lights as the world (night, cabin, torch). That layer is removed from the main camera's culling mask. Hands do not cast shadows but receive light. Performance: one extra cull and a few dozen draws; not measured. Fallback (plan B): hands in the world in front of the camera, pulled back by a raycast near walls (simpler, but clips at corners and zooms with the scope). M0a proves the custom pass first.

Poses without animation clips: a pure class HandPoseRules (no engine types, easy to test) returns position and rotation from a time in the swing. Idle breathing sway; walking step sway; sprint and crouch lower it; equip rises over about 0.3 s from the bottom of the screen (putting away reverses); chop and mine: raise, strike on the click, recover; dig: shorter downward push with a lean; hammer: short forward tap; cast: back-then-forward flick, reel: small crank while held, bite: quick dip; bow pulls back with the draw fraction; rifle moves to the scoped position as scope goes 0 to 1. The pose follows the existing 0.9 s swing and adds no game time (contact part in the first ~0.15 s, the rest is recovery). A finished job is a slightly bigger final swing; "too tired to swing" is a half-raise that droops.

Hooks: one static ToolEvents class (Swung(toolId, kind, point), Cast, Bite, Landed, Failed, Lit, Drew(power), Shot). Each tool calls one line where it already acts; the only invasive one is a single added line at the success point in AxeTool.Swing.

Swap points (through ArtSwap, A1 reused: loader, cache, ResetCache seam, Named and AnchorOf, state and On_ children by name, collider stripping; it needs a small second table keyed by item id, a TryAttachHands and a TryAttachTool; tool and hand prefabs get no Solid_* colliders):

- Hands: Resources/Art/hands_player.prefab, anchors Anchor_Hand_R and Anchor_Hand_L (a tool's grip is placed on the matching hand anchor); optional Hand_R and Hand_L children the code hides or shows. Code: ArtSwap.TryAttachHands.
- Each tool: Resources/Art/tool_<itemid>.prefab using the item id; anchors Anchor_Grip_R (required), Anchor_Grip_L (optional), Anchor_Tip (working point), Anchor_Flame (Torch, Lantern), Anchor_Line (Rod, Cane Pole, where the line starts), Anchor_Muzzle (Bow, Rifle); State_* children for lit/unlit, drawn/relaxed bow. Code: ArtSwap.TryAttachTool. Primitive default: a new ToolViewPrimitives builds the rough shape per tool (one shape builder with a head colour: stone grey, iron dark steel).
- Stone and iron are separate ids with no fallback: tool_shovel, tool_iron_shovel, tool_stone_pick_axe, tool_iron_pick_axe.
- Hand Cart grip belongs to the Hand Cart's structure swap (A2); in M0c it is a fixed forward pushing pose.

Text: stays: the short fade-in name on switching (new), all aimed-target prompts ("Stump: hold click to dig it out"), progress bars, banners, sights, flash messages, all "Equip the Hammer to build" messages, and the Inventory screen's equipped display. Goes: the idle name-plus-generic-hint line under the crosshair. The fade-in name is part of the same phase as the removal, so a hotkey press always has on-screen confirmation.

---

# Decisions (Claude Code's recommendations; ALL 8 ACCEPTED by Mike, 2026-11-04; on no wind-up, Mike will see how it feels in play and can ask for one later)

1. Draw the hands with a custom pass on a Viewmodel layer (own FOV, depth clear); plan B is raycast pull-back.
2. Hand style: simple forearms with mitten hands, skin-tone tint, sleeve cuff (a raw capsule reads as a robot arm).
3. Empty-handed: both hands drawn, relaxed and low at the screen edges, slight breathing sway.
4. Left hand drawn on two-handed tools (Axe, Saw, Shovels, Pick Axes, Rod, Bows, Rifle) at Anchor_Grip_L; hidden on one-handed (Hammer, Torch, Knife).
5. Swing timing: the pose follows the existing 0.9 s swing and adds no game time (strike first, recovery after); no wind-up delay.
6. Drop the idle equipped line; show the name once as a fade-in for about 2.5 s on switching; keep all aimed-target prompts, bars and messages.
7. Equipping a non-tool item (Cooking Pot, Clay Pot, Pouch, Canteen, Potash Kettle): a small generic held shape in the category colour; real shapes with the item art phase.
8. Hands show only while the world is live (GameState.Playing); hidden behind Inventory, Journal, pause and sleep screens.

---

# Phases (one commit each, each ends with a playtest checklist)

- M0a Hands and viewmodel: two primitive hands at the screen edges that breathe and sway; press a tool key and a placeholder rises; walk against a wall and nothing clips; the rifle scope does not magnify the hands; hands_player prefab appears when dropped in Resources/Art; menu items to make and remove a test hands prefab. New: ViewModelPass, PlayerHands, HandPoseRules; ArtSwap hands method; TagManager.asset. About 20 tests. Medium.
- M0b Tools and swings: Axe, Saw, Hammer, both Shovels and both Pick Axes drawn in hand with chop, strike, mine, dig and build poses on the existing timing; iron looks steel-headed; menu item for a test tool_axe. New: ToolViewPrimitives, ToolEvents; one line in AxeTool.Swing; ArtSwap tool table. About 22 tests. Medium to large.
- M0c Rod, weapons, light, carried: Rod and Cane Pole (cast, wait, bite, reel); Torch and Lantern with flame (Held Light moves to Anchor_Flame); Bow and Rifle (draw, scope); Bow Drill; Bucket and Canteen; traps; Knife; generic shape for the rest; pushing pose on the Hand Cart. Hooks in FishingRod, HuntingWeapon, PortableLight, BowDrill, TrapSetter, WaterSource, CartHandler. About 20 tests. Large; split c1 fishing and light, c2 weapons and the rest.
- M0d Remove the equipped line: idle line gone, name fades in about 2.5 s on switching, aimed-target prompts stay. ToolHud and the idle strings across the tool scripts. About 10 tests. Small to medium.

---

# Risks and not verified

- The custom pass is untested: HDRP 17.3 classes exist (CustomPassUtils.RenderFromCamera, DrawRenderers), but whether the Custom Pass feature is enabled in the HDRP asset in use, and whether a second camera's field of view is honoured as expected, is not confirmed. M0a tests it first; decision 1's fallback is plan B.
- The 47 MB scene file was not read: scene volumes, camera overrides on the nested prefab, cabin interior lights reaching the hands.
- Not checked: whether Player.prefab has a body mesh; each of the Pause, Journal, Inventory and sleep screens' state handling (hands hide there is an assumption); the equipped tool is restored on load so hands should start already raised (needs a test); the torch's Held Light position versus a prefab flame; Hand Cart handle geometry; mouse-wheel build rotation and the placement ghost while a tool is in hand; tool pose conflicts with PlacementMode; performance (a guess).
- Not exhaustive: Claude Code did not search every script for anything that attaches to the player.


---

# BUILT: Hands and tools M0a, the first-person hands (2026-11-04, playtest 1 to 22 and re-test R1 to R8 passed, committed 73ee84d)

Two primitive hands at the bottom corners of the screen, drawn on top of the world. Tools are not drawn yet (a generic placeholder shape rises into the hands); no swing poses; the old equipped line under the crosshair is unchanged. All 8 decisions applied as accepted.

Rendering: a new Viewmodel layer (layer 6, TagManager.asset). ViewmodelPass (Scripts/Player), a custom pass created in code, renders that layer from a hidden camera with its own 60 degree field of view and its own depth buffer, into the main camera's colour buffer before post-processing, so the hands are lit like the world, never clip into walls and are not zoomed by the rifle scope. The layer is taken out of the main camera's culling mask; the pass adds it to its own cull (HDRP culls custom passes separately); hand renderers have very large bounds so the narrowed scope frustum cannot cull them; the hands cast no shadows. The rig is scaled 0.5 toward the eye so it sits inside the player's 0.35 m body radius and a wall cannot shade the hands alone. A width scale (1 to 1.5 by window aspect) keeps the hands at the screen edges on wide windows.

The HDRP lesson: the hands first did not show with the default Lit material. Lit Shader Mode "Both" did not help (tried and reverted; all four HDRP assets stay at supportedLitShaderMode 2, Deferred only, and a test pins it). The real cause: the Lit forward pass tests depth as Equal for opaque objects (_ZTestDepthEqualForOpaque 3), which can never pass against the pass's own cleared depth. Fix: ViewmodelPass draws with a render-state override, depth test LessEqual and depth write on. World comparison pass on versus off: mean difference 0.6 to 1.0 out of 255 (noise). Frame time about 16 ms with and without (rough: editor in the background, 60 fps cap).

Files: HandPoseRules.cs (Scripts/Economy: pure pose math, HeldTools two-handed table, HandRaise, scope rules), PlayerHands.cs (runtime object added in PlayerController.Awake like the Cart handler; no prefab or scene edit), ViewmodelPass.cs, ArtSwap hands methods, ArtSwapMenu test hands items, DroppedItems.Tint made internal (placeholder colour = item category colour), HuntingWeapon.ScopeFraction (one read-only line, the only tool-script change).

Poses: idle breathing sway, step sway, sprint and crouch lower the hands, equip raise over about 0.3 s from the bottom with the tool changing at the bottom (put away reverses), loaded game starts already raised. Left hand shown on two-handed tools (Axe, primitive_axe, Saw, Shovels, Pick Axes, Rod, Cane Pole, bows, Rifle), hidden on one-handed. Hands show only in GameState.Playing; they hide behind Inventory, Journal, Finances, pause, sleep. Rifle scope: the raise is scaled down as the scope rises (ScopeLowering, to 0 at 0.5) and the hands are not drawn at all from 0.5, where the overlay appears (HiddenByScope); the bows read 0.

Look (primitives): skin forearm about 15 cm, lighter blue cuff band thicker than the arm, denim-blue sleeve (the first olive was invisible in shade), flat mitten palm, rounded finger block, separate thumb (mirrored). Skin 0.74, 0.54, 0.42. Held placeholder: a long staff for two-handed tools, a short block for one-handed, in the item's category colour.

Swap point: Resources/Art/hands_player.prefab through ArtSwap.TryAttachHands (PlayerHands.BuildRig is the one caller; primitives only when it returns null). Separate table ViewSpecs keyed by id. Anchor_Hand_R and Anchor_Hand_L (grip, in the palm; a missing one is made at the palm; one found outside its hand is moved under it); optional Hand_R and Hand_L (the objects the code moves and hides; a missing one is made empty). Author at normal size (the rig is scaled 0.5 toward the eye). Colliders removed, layer and no-shadow set, a prefab's own Animator is not driven. Menu Homestead/Art/Create Test Hands Prefab and Remove Test Hands Prefab (a blue right and magenta left hand; never commit Assets/Resources/Art).

Not covered yet: the hands stay up in placement mode, while pushing the Hand Cart and after the creek knock-down (all GameState.Playing; M0c); real rifle aim was seen by Mike, and re-checked only with a manual scope fraction by Claude Code; TAA at slow movement; ultrawide wider than about 21:9 (at 32:9 the hands sit about a third in from each edge).

Save and gameplay: none changed. Files: 14 paths (8 new, 6 modified), 1674 insertions and 6 deletions. Edit-mode suite 1671 of 1671 (62 new tests in all).

Next: M0b, tools drawn in hand with swing poses (Axe, Saw, Hammer, both Shovels, both Pick Axes), ToolEvents hooks (one line in AxeTool.Swing), tool_<itemid> swap points with Anchor_Grip_R/L and Anchor_Tip, ToolViewPrimitives; then M0c (Rod, weapons, light, carried), M0d (remove the idle equipped line).


---

# BUILT: Hands and tools M0b, tools in hand with swing poses (2026-11-05, playtest passed incl. the pull-back re-test P1 to P8, committed 175a8c7)

Eight tools are drawn in the hands as primitives: Axe, Primitive Axe, Saw, Hammer, Shovel, Iron Shovel, Stone Pick Axe, Iron Pick Axe. Every other tool keeps the generic M0a placeholder until M0c. The crosshair text line is unchanged (M0d).

Shapes (ToolViewPrimitives): one shape builder with a head colour: stone grey for the stone tools, dark steel for the iron ones and for the Axe and Saw, wood for handles; the Hammer is a wooden mallet; matt parts (smoothness 0.12, a flat blade facing the sun otherwise blazed white). Tools are rolled 24 to 55 degrees about the handle so heads and blades show three-quarter, not edge-on. The right hand holds the tool at Anchor_Grip_R; the left hand goes to Anchor_Grip_L on two-handed tools (moved nearer the right hand on the Axes and Pick Axes so the left sleeve stays low); the Hammer keeps the left hand hidden.

Swap point: Resources/Art/tool_<itemid>.prefab through ArtSwap.TryAttachTool. A ToolSpecs table keyed by item id sits next to the hands table and apart from the structure table. Ids: tool_axe, tool_primitive_axe, tool_wood_saw, tool_hammer, tool_shovel, tool_iron_shovel, tool_stone_pick_axe, tool_iron_pick_axe; stone and iron are separate ids with no fallback. Anchors: Anchor_Grip_R (required), Anchor_Grip_L (two-handed tools only), Anchor_Tip (working point); a missing one is made at the primitive's own grip. Tool space for a prefab author: the origin where the right hand grips, +Z along the handle toward the working end, -Y the cutting side; authored at normal size (the hands rig scales 0.5 toward the eye). Viewmodel layer, colliders removed, no shadows. PlayerHands.ShowHeld is the one place that decides: prefab first, then the primitive for the eight tools, then the generic placeholder. Menu Homestead/Art/Create Test Axe Prefab and Remove Test Axe Prefab (orange handle, cyan and magenta double heads, marker cubes; never commit Assets/Resources/Art).

Swings (SwingRules, pure; HandPoseRules unchanged except small additions): the blow, its sound, its count and its stamina cost happen at the instant of the click, nothing about gameplay timing changed. The picture shows the strike landing ContactSeconds = 0.15 s later (the one number to change a feel), a DwellSeconds = 0.05 hold, then follow-through; the cycle ends exactly at SwingSeconds = 0.9 s so a held click chains. The hand and tool turn about an elbow ElbowBack = 0.20 m behind the wrist (HandPitchShare 0.35: the hand turns 35% of each pitch change, the tool tilts about its grip for 65%), so the sleeve never sweeps across the screen. Strikes: chop and split 24 degrees and 0.12 m forward; mine 18 and 0.14; dig 16 plus a lean; build (hammer tap) 13; saw a push of 0.11 m and a pull of 0.07 m, no arc. The finishing blow of a job is 1.35 times bigger (FinishingScale); "too tired to swing" is a half raise that droops with no strike (TiredSeconds 0.5, matching the game's retry).

Pull-back (Mike's playtest feel feedback, decision: visual only, no delay): the Axe, Primitive Axe, Hammer, Stone Pick Axe and Iron Pick Axe rest COCKED (tool drawn back and up behind the hand), so even the first blow after a pause strikes from a pulled-back hand. Each swing ends LOADED, a little farther back than cocked, so a held click shows a pull-back before every blow; with no new blow the hands settle from loaded to cocked over SettleSeconds = 0.25. Constants (pitch / back): chop cock -14 degrees / -0.04, load -24 / -0.07; mine -12 / -0.03 and -21 / -0.06; build -10 / -0.02 and -16 / -0.04; CockUp 0.015, LoadUp 0.03, CockYaw 4, LoadYaw 6 (the head turns away from the crosshair). The Saw and both Shovels are not cocked (neutral hold). Mike: "the drawback looks good for now."

Hooks (ToolEvents, static, Scripts/Player): Swung (tool, kind, finishing), Tired, WorkingOn(Split), JobFinished. AxeTool got 11 single-statement hook lines (11 insertions, no behaviour change): one where a blow lands, one for the stamina refusal, one before the blow at a wood pile (so a split is told from a chop), and one at each of eight job-finishing points (fell a tree, split, stump, stone, Clay or Sand, hammer build, Well shaft, Outhouse pit). A finishing blow raises Swung a second time in the same frame with the flag set; the hands treat that as the same swing made bigger. No other tool script mentions ToolEvents (a test pins it).

Diagnostics: PlayerHands.HoldSwing and SwingState.Seek let a screenshot look at one moment of a swing.

Not covered yet: the Fishing Rod, Cane Pole, bows, Rifle, Torch, Lantern, Bow Drill, traps, Bucket, Canteen, Knife and the rest (M0c); the hands staying up in placement mode, while pushing the Hand Cart and after the creek knock-down (M0c); ultrawide, night and TAA with tools were checked on the hands in M0a only.

Save and gameplay: none changed. Files: 14 paths (8 new: SwingRules.cs, ToolEvents.cs, ToolViewPrimitives.cs, ToolsInHandTests.cs plus metas; 6 modified: AxeTool.cs, PlayerHands.cs, ArtSwap.cs, ArtSwapMenu.cs, HandPoseRules.cs, HandsTests.cs), 1887 insertions and 12 deletions. Edit-mode suite 1735 of 1735. SavesBackup49 made.

Next: M0c (Fishing Rod and Cane Pole with cast, wait, bite and reel; Torch and Lantern with flame at Anchor_Flame; Bow and Rifle with draw and scope; Bow Drill; Bucket and Canteen; traps; Knife; generic shape for the rest; pushing pose on the Hand Cart; split c1 fishing and light, c2 weapons and the rest), then M0d (remove the idle equipped line). Idea logged 2026-11-05: melee (fists on an empty-handed click; Knife slash and stab for defense), a read-only plan request first; it uses the M0b swing poses and ToolEvents.


# BUILT: Hands and tools M0c-1, Fishing Rod, Cane Pole, Torch and Lantern in hand (2026-11-05, playtest 1 to 35 passed with Mike's feel answers, committed 0d6cdd3)

Four more tools are drawn in the hands as primitives: Fishing Rod, Cane Pole, Torch, Lantern. Suite 1770 of 1770 (1735 plus 35 new in RodsAndLightsInHandTests), Console 0 errors and 0 warnings. No HDRP, ProjectSettings.asset or HUD text change; fishing and light behaviour are unchanged.

- Poses: new pure ToolActionRules and ToolActionState (Scripts/Economy) drive the hand poses, like SwingRules does for swings. Cast 0.6 s (pull back, then whip forward), bite dip 0.35 s, catch hook-set 0.6 s, miss or line snap 0.45 s, light-up 0.45 s, snuff 0.4 s. While reeling the right hand cranks at 2.2 turns per second, eased in over 0.15 s. The Lantern ready pose is raised 0.10 m. The Torch flame flickers.
- ToolEvents gained Cast, Bite, Landed, Failed, ReelStart and ReelStop (SetReeling), LineIn, Lit and Snuffed. Hook lines are single statements: 13 in FishingRod.cs (cast, bite, landed, three failed, two reel, one line-in, plus the RodTip edit) and 2 in PortableLight.cs (Lit, Snuffed). No behaviour change.
- Swap points (standing rule): fishing_rod, cane_pole, torch and lantern use ArtSwap tool_<itemid>. Anchors: Anchor_Grip_R (required), Anchor_Grip_L (two-handed), Anchor_Tip, Anchor_Line (rods, where the line leaves the tip), Anchor_Flame (Torch, Lantern), and State_Lit and State_Unlit children. Missing anchors fall back to the primitive coordinates. The primitive version stays the default. ArtSwap ToolSpecs now has 12 rows.
- Held Light: while lit and the hands are shown, the Held Light point light moves to the flame anchor with a 0.18 m offset ahead of the flame (it blew the hand out white without the offset); it returns to its old home (0.45, -0.3, 0.35) when unlit, when the hands are hidden or when the tool changes. Light strength and reach are unchanged.
- FishingRod.RodTip uses the rod's Anchor_Line when the hands show one (visual only; the line start moves, fishing logic does not).
- Editor menu: Homestead > Art > Create/Remove Test Rod Prefab and Create/Remove Test Torch Prefab, for trying a prefab in hand (Play Mode stopped); the playtest confirmed nothing is left under Assets/Resources/Art.
- Some M0a and M0b tests used Torch and Fishing Rod as examples of a generic placeholder tool; they now use Bucket, Recurve Bow and Knife. The ToolEvents-mention test now allows FishingRod and PortableLight.

Mike's feel answers: poses feel right, crank speed good, flame light position ok, Lantern position good, nothing wrong at wide aspect.

Not verified by Claude Code (Mike covered most in the playtest): shader stripping of the HDRP/Unlit flame in a player build (a bright lit fallback material exists), TAA at slow movement.

Next: M0c-2 (Bow, Recurve Bow and Rifle with draw and scope; Bow Drill; Bucket and Canteen; Spile; traps; Knife shape; generic shapes for the rest; pushing pose on the Hand Cart; hands staying up in placement mode, with the cart and after the creek knock-down), then M0d (remove the idle equipped line, short fade-in tool name), then melee (see Melee_Fists_and_Knife.md).

# BUILT: Hands and tools M0c-2, the rest of the tools in hand (2026-11-05, playtest 1 to 42 passed, then five fix rounds, re-tests through V1 to V8 passed, committed c97f731)

All remaining tools are drawn in the hands as primitives behind swap points. Suite 1824 of 1824 (1770 plus 54 new, mostly RestOfToolsInHandTests), Console 0 errors and 0 warnings, no HDRP asset or ProjectSettings.asset change, no HUD text change, no gameplay number changed. ArtSwap ToolSpecs grew from 12 to 30 rows (a test pins that every equippable tool asset has a row; Sleeping Bag, Tent and Weather Station are carried-only and excluded). Eighteen new shapes: Primitive Bow, Recurve Bow, Bolt-Action Rifle, Bow Drill, Bucket, Sap Bucket, Canteen, Spile, Box Trap, Fish Trap, Rabbit Snare, Knife, Flint and Steel, Pouch, Clay Pot, Cooking Pot, Potash Kettle, Tarp. The old generic placeholder only shows for an item id nobody has shaped.

- ToolEvents gained Draw, Shot, Working, Filled, Drank, Tapped and Placed. 14 single-statement hook lines: HuntingWeapon 4 (draw each frame, draw to 0 on release, bow shot, rifle shot), BowDrill 4, WaterSource 2 (filled, drank), TapManager 3 (inside a brace added to the existing if), TrapSetter 1. No behaviour change.
- Poses (ToolActionRules): bow release snap 0.25 s; rifle kick then bolt 1.2 s (the rifle's own bolt time is 1.3 s); Bow Drill sawing 0.05 m at 3 strokes a second, eased in and out; dip 1.0 s; drink 1.1 s; Spile tap 0.7 s (two drives); trap place-down 0.7 s; Hand Cart two-handed forward push pose (the hands drop the tool and take it, reading CartHandler.Pushing). All visual only, no delay.
- Hands states: placement mode keeps the hands up with the tool; pushing the Hand Cart and the creek knock-down (CreekCrossing.InputLocked) drop the tool. Neither CartHandler nor CreekCrossing was modified. PlayerHands has off-by-default diagnostics (ForcePushing, ForceMotion, ForceStepPhase).
- Bows (Primitive Bow, Recurve Bow only): the bow is held in the LEFT hand and never moves during a draw or release; only the right hand goes to Anchor_Nock, pulls back toward the eye (0.14 back, 0.04 up, 0.03 right, 14 degrees), trembles faintly at full draw and springs forward on release. The primitive string is two halves that stretch from the tip caps to the right palm and always end on the caps (test pins within 1 cm). Shape: mirror-image limbs above and below the grip, roll 0, yaw -20 degrees, the bend in depth only (middle forward 0.06 or 0.05, tips 3 to 3.5 cm behind the grip, Recurve flick 0.06 in depth), flat wide limbs (3.6 cm tapering to 2 cm, 1.2 cm deep), leather grip wrap, square tip caps, about 0.75 m total with the lower tip off the bottom of the screen on purpose. Primitive Bow pale wood, Recurve medium reddish brown. Mike's decision: a straight full-size staff from the shooting position is what he wants; the real bow shape comes with a prefab. A test pins that neither arm covers the crosshair (a box of plus or minus 4.6 degrees around the screen centre) at ready, half draw and full draw.
- Hanging items (ToolActionRules.HangingIds, 8: Bucket, Sap Bucket, Canteen, Cooking Pot, Potash Kettle, Pouch, Fish Trap, Box Trap): no tilt, they hang straight down from the grip in the view, with a carry pose (lift 0.10, hand turned 22 degrees left), a small walk swing (about 3.5 degrees pitch and 2 degrees roll, 1.7 times that in a sprint) and an equip settle (at most 5 degrees, gone in 1.2 s). The Lantern, Rabbit Snare, Clay Pot, Tarp, Knife and Flint and Steel were left alone.
- Arm length: nothing scales the arm. The poses had lifted the wrist too high, so more sleeve showed. HandPoseRules.Rise() measures how far a wrist is above the bottom edge of the screen (Axe at ready 0.09, Rod about 0.10, Lantern 0.21, bow left hand 0.215) and MaxRise is 0.22; tests pin the reach for the bows and all eight hanging items at ready and during their motions.
- See-through sleeve: first guessed to be world shadows (receiveShadows false in ArtSwap.SetViewLayer). That was WRONG: HDRP ignores the Receive Shadows flag, so the change did nothing. The real cause and fix are in the "BUILT: Hands sleeve fix" section below (commit 6718c37).

Swap points and anchors: unchanged mechanism, Resources/Art/tool_<itemid>.prefab through ArtSwap.TryAttachTool (decided in PlayerHands.ShowHeld). New anchors: Anchor_Nock on the two bows (the string hand, on the string line 7 cm below the grip) and Anchor_Muzzle on the rifle (optional, nothing attaches yet). On the bows Anchor_Grip_L is now required (the bow handle where the left hand holds it) and Anchor_Grip_R is not used. A prefab bow's own string is not moved by the code. Hanging items: author the grip at the top with the body below along -Y. Prefab author's bow: grip at the origin, limbs mirrored above and below (about 0.37 to 0.38 each way), the bend in depth, tips a few centimetres behind the grip. A missing anchor falls back to the primitive coordinates.

Mike's feel answers: rifle kick and bolt fine, Bow Drill sawing good, Hand Cart push pose good, bow draw good after round 3.

Known weak spots: the bows read from behind as a straight staff with a grip wrap and a thin string (a prefab will carry the real shape); the Pot and Kettle read as dark silhouettes; the Fish Trap's lower end can touch the bottom edge; Spile and trap motions fire as the item is consumed, so the hands may lower the tool right after. One NullReferenceException with no stack appeared once in the Console after a full suite run in round 2 or 3 and did not recur (112 hands tests re-ran clean); treat it as unexplained until seen again.

Process notes: Claude Code missed the SavesBeforeM0c2 copy at the start of the first build (made it at the end; hash-identical to SavesBackup50), and left the editor on the World scene with a custom Game view size once; from round 2 it restores Bootstrap and Full HD at the end of every build.

Next: M0d (remove the idle equipped-tool line at the crosshair, short fade-in tool name on switching, keep the teaching prompts), then the melee phases (see Melee_Fists_and_Knife.md).

# BUILT: Hands and tools M0d, the equipped-tool line becomes a fade-in name (2026-11-05, playtest passed except the see-through arms, committed e13ebe4)

The permanent idle equipped-tool line at the crosshair is gone. The hands draw every tool now, so the same text fades in for 2.5 seconds when a tool is picked up and then disappears. Suite 1836 of 1836 (1824 plus 12 new in EquipNameFadeTests), Console 0 errors and 0 warnings, no HDRP asset or ProjectSettings.asset change, no gameplay change, no new swap point (UI text only).

- New pure class EquipNameFade (Scripts/Economy): FadeInSeconds 0.25, HoldSeconds 1.75, FadeOutSeconds 0.5, TotalSeconds 2.5. A new tool restarts it, and so does a changed count on the same tool (Arrows for the bows, Rounds for the Rifle, the number of that trap in the pack). Switching mid-fade restarts it with the new tool's text. Empty hands show nothing. It shows nothing while a prompt is up.
- ToolStatus gained ReportIdle (same as Report but marked idle), LineIsIdle, ReportCount and Count. Each tool script's idle line now calls ReportIdle with the same wording (AxeTool, FishingRod, TapManager, TrapSetter, BowDrill, PortableLight, HuntingWeapon); three ReportCount lines (two in HuntingWeapon, one in TrapSetter). Every old idle string is pinned word for word by a test.
- ToolHud draws a separate fade-in label at size 28 (the old status line was 22), in the same place, font, colour and shadow as the old line. Prompts, bars and every other HUD text keep their old size and wording.
- Tools that never had an idle line (Bucket, Sap Bucket, Canteen, Pouch, Knife, Saw, Flint and Steel, pots, Tarp, Cart items) now show their display name for 2.5 s on equip (M0d decision 6).
- Torch and Lantern: their whole status line (lit or unlit, hours left, click to light or snuff) became the fade-in on equip; lighting or snuffing does not restart it. Mike did not object in the playtest.
- Kept as in-use prompts, unchanged: drawing and full-draw lines with their bars, the Rifle's bolt line and scope Rounds, the Rod's cast, waiting, bite and reeling lines and refusals, chop, split, mine, build, dig (including "too deep"), Spile, Bow Drill, water Fill and the Cart's pushing line.

Mike's answers: text timing (2.5 s) and size (28) are good; name-only text is fine.

Not verified by Claude Code (Mike checked in play): a real cast and bite on water, Torch or Lantern in use, Spile on a tree, trap setting, Bow Drill and Hammer prompts.

# BUILT: Hands sleeve fix, see-through arms in interiors (2026-11-05, playtest X1 to X10 passed, committed 6718c37)

Found in Mike's M0d playtest: inside the Small Cabin with the Rifle at 06:05 both sleeves looked partly see-through, with the cabin wall showing through. Suite 1839 of 1839 (1836 plus 3 new in ViewmodelAmbientOcclusionTests), Console 0 errors and 0 warnings.

- Reproduced in a real Small Cabin (the game's DebugPlace, test inventory in Play Mode, nothing touching Saves): dark bands across the sleeves and the bare forearms at the log boundaries of the wall behind, with the Rifle, Axe and empty hands, at 06:05 and midday.
- Two wrong guesses, both removed: the sun's shadow map (receiveShadows false does nothing in HDRP; the M0c-2 round 2 change only looked like a fix), and a light-layer rig with shadowless sun copies (ViewmodelLights, ViewmodelLightRules and their tests, fully reverted).
- Cause, found by changing one thing at a time in the same spot and then bisecting seven screen-space frame settings: only Screen Space Ambient Occlusion removes the bands. HDRP's forward Lit shader multiplies the world's ambient-occlusion texture onto the hands at every pixel they cover. That texture comes from the world's depth, so the dark creases between the cabin logs darkened the sleeves at the same screen spots. It existed since M0a and also explains the dotted stripes under a slat fence.
- Fix: one line in ViewmodelPass.Execute sets the global _AmbientOcclusionTexture to HDRP's white texture while the hands are drawn (only when they are drawn, before RenderFromCamera; HDRP binds the real texture again next frame). It covers the hands, every primitive tool and every prefab tool in one place. The world keeps its own occlusion. No HDRP asset, Volume profile, frame setting, ProjectSettings.asset or Lit Shader Mode change (Deferred only, still pinned by a test). The receiveShadows line in ArtSwap.SetViewLayer stays, with a comment saying it does nothing in HDRP.
- Prefab authors: keep the renderers on the Viewmodel layer (ArtSwap.SetViewLayer does that when it attaches a prefab). Nothing else is needed.
- Side effect: the creases under the sleeve and cuff get no occlusion shading; at night the hands stay nearly black like the world. Mike saw no problem.
- Tests pin: the texture name and where the line sits, every renderer of the hands and several tools (including an ArtSwap prefab) on the Viewmodel layer, no HDRP asset or Volume or ProjectSettings change, Lit Shader Mode still Deferred only. The pass itself needs a real render, so the cabin frames are the proof.

Not verified by Claude Code (Mike checked in play): a second shaded place such as a shelter roof.

Next: the melee phases (Melee_Fists_and_Knife.md): M0e-1 fists, M0e-2 Knife (alternate slash and stab), M0e-3 reactions, teaching and a Know-how entry.

# New hands: decisions (Mike, 2026-11-30)

The hands move to NatureManufacture's VR Hands and FP Arms Pack (bought 2026-11-30, in `Assets/NatureManufacture Assets/VR Hands FP Arms`, gitignored like the other packs). Each arm has a full finger skeleton (three joints per finger and thumb), about 5,200 triangles and 4K textures, with 16 pose and animation clips (idles, fist clench and open, fist, sword and pistol holds, catch, punch). The pack's own skin shader is built-in only, so the materials are rebuilt on HDRP with the Skin diffusion profile.

- **Arms:** the player picks male or female arms and one of the 3 skin tones at New Game; saved with the game.
- **Sleeves follow what the player wears:** the everyday shirt when nothing is worn on the Upper Body; the Buckskin Coat's sleeve when it is worn; Fur Mittens cover the hands when worn on Hands. Every future Upper Body or Hands piece brings its own look.
- **Empty hands drop out of view.** They come up to punch, for a quick reach when picking something up, and when using things (doors, chests, stations and other interactions), then go back down.
- **Dirt:** the hands get grimier with work (digging, wood, butchering) and washing at water or a basin cleans them. Looks only.

Planned phases (one commit each, playtest after each):
- **H1:** the new arms in, HDRP skin, grips posed with the finger bones for every tool in hand, empty hands lowered out of view, up for punches, pick-ups and using things.
- **H2:** the male/female and skin-tone choice at New Game; sleeves and mittens from what is worn.
- **H3:** dirt and washing.

# BUILT (awaiting playtest): New hands H1 (2026-11-30)

- **The arms:** `HandsArmsBuilder` (menu **Homestead > Art > Build Hands From Arms Pack**) rebuilds `Resources/Art/hands_player` (fingers relaxed, the pack's neutral_pose) and `hands_player_grip` (fingers wrapped, sword_holding_pose) from the pack's male arm, skin tone 1.
  - Each prefab: Hand_R holds Arm_R; Hand_L holds Mirror_L (x scale -1) holding Arm_L. The arm is turned so its wrist bone is at the hand's origin, fingers along +z, thumb up. Anchor_Hand_R/L at the palm (0.025 m in, 0.075 m out).
  - Copied into Resources/Art (in Git), so the game doesn't need the pack: `hands_arm_male_mesh.asset`, the colour (`_basecolor_01.tga`) and normal maps at 2048, a mask built from the pack's gloss map, and the material `hands_arm_male_skin_01.mat` (a copy of hands_skin with the new maps).
  - The arms are bare to the shoulder for now (sleeves come in H2). The old Blender rifle and flint grip meshes no longer apply (their parts aren't in the new prefabs), so those tools use the usual grip.
- **Empty hands out of view** (HandPoseRules): each empty hand has an "up" (0 = out of the bottom of the view and not drawn) that scales the usual raise.
  - Up in 0.1 s, down in 0.3 s.
  - A punch brings both fists up (the grip pose), and they stay up 0.8 s after the last punch.
  - Picking something up or using something (E, or the second interaction) raises `ToolEvents.Reached` from PlayerController. With empty hands the right hand reaches toward the middle of the view and out over 0.55 s, the fingers closing at 45% of the way, then drops back.
  - A tool in hand, the Hand Cart and the phone are unchanged.
- **Tests:** HandsTests updated (empty hands now start out of view) plus four new ones: out of view until a punch or a reach, a reach only with empty hands, the up/down and reach rules, and the hooks and new prefabs (two arms with finger bones, the mesh in Resources/Art). 66 of 66 HandsTests pass; the other hands suites passed.

## H1 playtest 1 fixes (Mike, 2026-11-30)

- **Upper arm in view** (bucket, canteen, watering can, axe, rifle, hoe, shovel): the pack's pose put the shoulder level with the eye.
  - The builder now drops the shoulder below the elbow (`HandsArmsBuilder.DropUpperArm`).
  - Every frame, `PlayerHands.AimUpperArms` turns each upper arm to run from the elbow toward the player's shoulder (`ShoulderR` = 0.36, -0.62, -0.05 in the rig, mirrored on the left), so it leaves through the bottom of the view. The forearm and hand are put back exactly.
- **Finger poses** (`FingerRules`, `PlayerHands.PoseFingers`): each finger is set between its relaxed pose (hands_player) and its wrapped pose (hands_player_grip).
  - Flint and steel: thumb 0.6 and first finger 0.8, the rest wrapped round the steel. The flint was moved in `tool_flint_and_steel` to sit between thumb and first finger.
  - Rifle: first finger 0.35, along the trigger guard.
  - Phone: thumbs 0.25, fingers 0.55.
- **Phone hold** (`HandPoseRules.PhoneTarget`): from below the phone's lower corners (0.08, -0.19, 0.17, pitch -55, yaw -15).
  - In the playtest no hands and no phone body showed with the phone up, only its screen. That isn't explained yet; to check in the next playtest.
- `HandsPreview` (Editor) renders the hands holding any tool, or the phone, to Temp/McpShots without Play mode, for checking art.
- **Mike's look-check, tool by tool:** draw knife, knife, mallet, wood saw and the unlit torch were right first time; the rest were fixed as above.
- Tests: HandsTests, PhoneP1Tests, ArtSwapTests and the four hands-in-hand suites, 277 of 277 pass.

# New hands H2: decisions (Mike, 2026-11-30)

- The male/female arms and skin tone (1 to 3) are chosen at New Game and can be changed any time in Settings (looks only), saved with the game.
- With nothing on the Upper Body: a plaid flannel work shirt, sleeves rolled to mid-forearm.
- Buckskin Coat worn: its buckskin sleeve to the wrist.
- Fur Mittens worn: fur mittens over the hands, fingers hidden; tools are held the same way.
- Split in two: **H2a** the choice at New Game and in Settings; **H2b** the sleeves and mittens (skinned to the arm's bones, made in Blender).

# BUILT (awaiting playtest): New hands H2a, choosing the arms (2026-11-30)

- `HandsLookRules` (Economy): Male or Female arms, skin tone 1 to 3 (Light, Medium, Dark: the pack's colour variants, checked by their average colour). The prefabs are hands_player / hands_player_grip (male, the original swap point) and hands_player_female / hands_player_female_grip. The materials are hands_arm_<sex>_skin_0<tone>.
- `HandsLookManager`: self-installing, saved in the player file under "handslook". GameManager.ResetManagers resets it for a new game from `PendingNewGame` (or the default), and a load then restores its own. A save from before H2a keeps the default (male, light).
- **New Game screen:** a "Your arms" row (`HandsLookPicker`) on the difficulty screen, under the tier text. The note line moved up to make room.
- **Pause menu:** "Arms..." under Save / Load opens a panel with the same row and Done. A pick changes the arms at once.
- `PlayerHands.AttachArt` / `RefreshLook`: the female prefabs when chosen (the male ones if missing), the tone's material on every arm. A change swaps the arms and puts the tool in hand back.
- `HandsArmsBuilder` builds both sexes and all six skin materials (menu builds both).
- Tests: HandsLookH2aTests (2), with HandsTests, PhoneP1Tests and ArtSwapTests: 115 of 115 pass.

# BUILT (awaiting playtest): New hands H2b, sleeves and mittens (2026-11-30)

- `HandsClothesBuilder` (Editor, run by HandsArmsBuilder for every arm) makes the garments from the arm mesh itself, so they bend with the same bones. No Blender round trip: it copies the arm's triangles over a stretch of the arm, pushes them out along the welded surface normal, and gives them wrap-around UVs (u around the arm, v along it, one repeat per 10 cm).
  - **Sleeve_Flannel:** shoulder to mid-forearm, 6 mm out, with a 14 mm rolled cuff over its last 3.5 cm. Generated red and black buffalo check with a thin gold line.
  - **Sleeve_Buckskin:** to just past the wrist, 9 mm out. Generated smoked-tan leather.
  - **Mittens:** from 1.2 cm above the wrist over the hand, swollen 16 mm and smoothed 12 times (the open wrist edge pinned) so the fingers merge into a mitten. Generated brown fur.
  - Meshes `hands_sleeve_flannel_<sex>`, `hands_sleeve_buckskin_<sex>`, `hands_mittens_<sex>`; textures and double-sided materials `hands_sleeve_flannel`, `hands_sleeve_buckskin`, `hands_mittens_fur`, all in Resources/Art.
- `HandsClothes` (Economy): Flannel unless the Buckskin Coat is worn, Buckskin while it is, Mittens while the Fur Mittens are. `PlayerHands.UpdateClothes` checks InventoryManager.IsWorn each frame and switches only on a change. The skin material is no longer put on the garments.
- Tests: HandsClothesH2bTests (2); HandsTests updated to count only the arms. 68 of 68 pass, and the earlier hands, phone and art suites still pass.
- Later: grey squirrels and any new Upper Body or Hands clothing need a garment here too.
