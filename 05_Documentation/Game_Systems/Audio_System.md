# Homestead
## Audio System v1.0

Status: Design Draft, content confirmed — all 22 original Alpha 0.1 files sourced, mapped, and implemented (2026-09-23). sfx_thunder added, sourced, and implemented 2026-09-24 (sliced into five clips — see Sourced Files); not yet confirmed by ear, since Claude Code can't listen.

---

# Purpose

AudioManager.cs exists as an empty template — no audio design and no audio assets exist yet. This document defines what Homestead should sound like and exactly what triggers each sound, so Claude Code has a real spec to hook up rather than an empty script.

This document defines what to play and when. It does not supply the actual audio files. Sourcing or creating those — a licensed library, an asset store pack, field recording, or AI-generated audio — is a separate practical decision, not something a docs pass can produce on its own; see the Sourcing section at the end.

---

# Core Philosophy

Sound should reinforce the same things every other system does: realism over spectacle, and knowledge earned through paying attention. A player should be able to hear weather changing before they see it, learn to recognize an animal by its call the way they'd learn a real deer trail, and hear a tool that sounds like the real tool. Homestead is a quiet game — ambience carries more weight than music.

---

# Mixer Groups

Four groups under one master mixer: Music, Ambient, SFX, UI. This costs nothing to set up now and means an independent-volume Settings menu (not Alpha 0.1 scope, but likely soon after) doesn't need AudioManager rebuilt later to support it.

---

# Alpha 0.1 — Systems That Already Have Code to Hook Into

Everything below ties to a manager or scene element that actually exists right now (TimeManager, WeatherManager, PlayerController, InventoryManager, DiscoveryManager, JournalManager, MainMenu, PauseMenu). Nothing here is blocked on a system that hasn't been built yet.

## Music

| id | Trigger | Notes |
|---|---|---|
| music_main_menu | MainMenu scene | One loop, calm and pastoral — first thing a player hears. |
| music_gameplay_day | Daytime in World | Sparse, ambient-leaning — not a constant score. Low enough in the mix that Ambient carries most of the atmosphere. |
| music_gameplay_night | Nighttime in World | Quieter and sparser than the day track; could even be silence with just a soft pad, given how ambient-heavy this game already is. |

Three tracks is deliberately minimal for Alpha 0.1 — season-variant or tension music is a Future System, not needed to prove the loop.

## Ambient

| id | Trigger | Notes |
|---|---|---|
| ambient_day | Daytime, clear weather | Birds, insects, light wind. Loudness scales gently by season — Summer fullest, Winter sparsest (per Season_System.md's existing seasonal character). |
| ambient_night | Nighttime, clear weather | Crickets, occasional owl, quieter wind. |
| ambient_rain_light | WeatherManager: light Rain | |
| ambient_rain_heavy | WeatherManager: heavy Rain | |
| ambient_wind | WeatherManager: Wind (its weather-type role, per Weather_System.md's confirmed dual-role) | Layers under whatever else is playing rather than replacing it — Wind was confirmed to also be a standing property, so this should scale with wind strength, not just switch on/off. |
| ambient_snow | WeatherManager: Snow | Quiet, muffled — snow should sound like it's dampening the world, not adding to it. |
| ambient_water_proximity | Player near a discovered Water Source site (Spring Hollow, etc.) | Soft trickle/flow, distance-faded. Ties discovery to a lasting sensory reward — you don't just see the marker, the place sounds different once you know it. |
| ambient_campfire_crackle | Player near a lit campfire (`FireManager`'s lit state, added 2026-09-25 with Fire Building) | Not part of the original 22 — added once Fire Building existed to trigger it. **Implemented 2026-09-25 (Claude Code):** Mike's sourced `campfire.wav` (originally 141s/96kHz/32-bit float stereo, 108 MB) is now on the Campfire prefab's AudioSource, imported mono/compressed (~1 MB at runtime) so it positions correctly in 3D — the original stays in LFS. Plays at volume 0.5 via a new Crackle Volume setting on the prefab, dropping as the fire dies down, and still follows the Ambient mixer slider. The earlier synthesized crackle is now only a fallback. |

**Confirmed 2026-09-24 (Mike, from playtest):** ambient_rain_light, ambient_rain_heavy, and ambient_snow should get quieter under overhead cover, the same way the falling particles already do — Mike checked in-game and the particles visibly thin out under a tree crown, but the rain/snow sound stayed exactly as loud. `OverheadCover.cs` already computes this per-frame for `Precipitation.cs`; AudioManager should read the same value and pull these ambient layers down under partial cover, quieter still (or off) under full cover. Mike described the target as "a little bit softer," not necessarily matching the particles' exact 30%/0% curve — the precise attenuation amount is Claude Code's call.

| sfx_thunder | WeatherManager: Thunderstorm, timed with a lightning flash per Weather_System.md's Visual Feedback section (2026-09-24) | Implemented 2026-09-24 (Claude Code). `Thunderstorm.wav` turned out to be a 4½-minute storm recording rather than a single one-shot, so AudioManager holds five hand-picked slices cut from it (7s, 45.8s, 92.8s, 198.8s, 232.2s; 8–12s each), chosen by loudness/low-frequency analysis as the clearest thunderclaps standing above the rain bed. Each strike plays a random slice with a fade-out, never the same one twice in a row — more variety than the single-clip plan assumed. Routed to the Ambient mixer group; distant strikes play through a low-pass filter (~600Hz) for the rumble, close strikes unfiltered for the crack. Import changed from 96kHz/uncompressed to Compressed In Memory / Vorbis / 48kHz so slices can seek without loading the whole file. **Not yet confirmed by ear** — Claude Code picked the slices from measurements, not listening; Mike should confirm they actually sound like thunder and not just louder rain. |

## Player SFX

| id | Trigger | Notes |
|---|---|---|
| sfx_footstep_grass / _dirt / _gravel | PlayerController movement, by ground material | Needs a surface-tag lookup if one doesn't exist yet — flag to Claude Code as a small prerequisite. **Bug (2026-09-24, Mike's playtest):** grass footsteps play at almost double the cadence of dirt and gravel. Step rate should be driven by the player's actual movement speed/stride, the same for every surface — only the sound played each step should change with ground material. Likely cause is the three source clips being pre-baked footstep-sequence loops of different lengths/step-spacing (per the Sourced Files table: `footsteps grass loop.wav` / `footsteps dirt loop.wav` / `footsteps gravel loop.mp3`), so looping each at its own native length produces a different apparent cadence per surface instead of one driven by the player. Worth checking whether footsteps are event-triggered per stride (correct) or just looping a clip that already has its own internal step timing (the likely bug). |
| sfx_sprint_breathing | PlayerController: sprinting, Stamina draining | Per First_Person_Controller.md's confirmed Stamina numbers. |
| sfx_encumbered_breathing | InventoryManager: at/above 30 kg | Distinct from sprint breathing — heavier, slower. |
| sfx_item_pickup / sfx_item_drop | InventoryManager: item added/removed | |
| sfx_drink | Drinking — the "[Hold E] Drink" interaction at a water source, and clicking a water row in the Inventory screen (both added 2026-09-25 with Water Collection) | Not part of the original 22 — Water Collection didn't exist when this doc was written, and this action had no sound at all until now. **Implemented 2026-09-25 (Claude Code):** `drink.mp3` is wired as a new `SoundCue.Drink` on AudioManager, at volume 0.24 to match the measured loudness of the pickup/drop sounds. Plays for both drink paths, since they're the same action mechanically (+20 Hydration either way). Two bugs fixed along the way: drinking carried water from the Inventory was also triggering the generic item-drop sound (any item leaving Inventory played it) — consuming an item now plays only its own sound, a fix that'll also suit sfx_eating below; and building a campfire was playing the item-drop sound twice — now plays once. |
| sfx_eating | Eating — clicking a food row in the Inventory screen | Not part of the original 22. **Implemented 2026-09-25 (Claude Code, Phase 3 — built, tested, committed and pushed `0563b9e`):** `eating.mp3` moved into `Assets/Audio/SFX/`. Plays the first 2.4s of the chewing with a fade-out, at a level matched to the other effects. Only sfx_eating plays on an eat action — it replaces rather than stacks with the item-drop sound, same fix pattern as sfx_drink. |

## Cooking / Water Purification / Sickness SFX

Not part of the original 22 — added 2026-09-25 once Cooking, Water Purification, and the new Sickness mechanic shipped in Phase 3 (see Current_Task_List.md). **Implemented 2026-09-26 (Claude Code, Phase 3 — built, tested, committed and pushed `0563b9e`):** sfx_cooking and sfx_boiling are both wired in now, sourced from the fire itself and crossfading based on what's in the cook queue — sizzle plays while meat/fish cooks, boiling plays while water boils, and if both are queued together the sizzle fades out as the meat finishes while the boiling loop fades in for the water. `cooking.mp3` is the sizzle. Boiling uses a separate new file, `boiling_water.wav` — a 59-second recording that starts as a quiet simmer, builds to a rolling boil around 20s, then dies away; only the steady rolling-boil stretch (roughly 17.5–31s) is looped, so it doesn't drift back through a simmer every cycle. Both volumes matched to the other sound effects. Tested in Play Mode: queued 1 venison and 2 litres of water — the sizzle played while the venison cooked, switched to the boiling loop for the water, and the fire went quiet once the queue finished; save restored and hash-checked after, project settings file unchanged. `water-pouring-a.wav`, the file originally guessed as the Boiling candidate, wasn't the one used — `boiling_water.wav` is a separate file Mike sourced specifically for this. **Update 2026-09-26 (Mike):** `water-pouring-a.wav` got a real, confirmed use — Water_System.md's Boiling section was corrected to require a new metal cooking pot instead of the Bucket (a wooden Bucket would burn over a fire), and this file is the sound of pouring carried water out of the Bucket into that pot before boiling. **Implemented 2026-09-26 (Claude Code) — committed and pushed** as part of commit `4145888` (`8b3ea6e` carries the doc updates) — see sfx_pour_water below. sfx_sickness is still unresolved — see below.

| id | Trigger | Sourced file |
|---|---|---|
| sfx_cooking | Cooking a raw meat/fish item at a lit campfire | `cooking.mp3` — **implemented 2026-09-26** |
| sfx_boiling | Boiling raw water into Purified Water at a lit campfire | `boiling_water.wav` — **implemented 2026-09-26** |
| sfx_pour_water | Pouring carried water from the Bucket into the new metal cooking pot before boiling, up to 4 L at a time (Water_System.md's Boiling correction) | `water-pouring-a.wav` — **implemented 2026-09-26, committed and pushed** (`4145888`) |
| sfx_sickness | The Sickness mechanic triggering (getting sick from raw meat/fish or unpurified water) | `Upset stomach.wav` — confirmed by Mike as the intended sound (2026-09-25), but **not confirmed wired in**. A 2026-09-26 screenshot's git-diff panel showed `upset stomach.wav` and a not-otherwise-mentioned `vomiting.wav` already sitting as untracked files under `Assets/Audio/SFX/`, with no accompanying text saying either is actually hooked to the Sickness trigger. **Update 2026-09-26 (Mike):** Mike will confirm this himself via his own playtest and report back, rather than this going to Claude Code as a question — holding off on asking until he does. |

## Chopping / Foraging SFX

**Implemented 2026-09-26 (Claude Code, Wood Gathering — built, tested, committed and pushed `0563b9e`):** both sfx_foraging and the two chopping sounds are wired in. `chopping-wood.wav` is 34s of separate chops; rather than looping or pitch-shifting one clip, it's sliced into 11 clean single chops and each swing plays one at random, never repeating the last one played back-to-back — covers both sfx_chop_tree (felling) and sfx_chop_firewood (splitting Logs/Branches), one file for both as anticipated. Volume matched to the other sound effects. `foraging.wav` is sfx_foraging — harvesting a forage patch now plays it instead of the generic item-pickup sound, confirmed in Play Mode along with the next normal pickup correctly reverting to the usual sound.

**Sourced 2026-09-26 (Mike), implemented 2026-09-26 (Claude Code) — committed and pushed (`0563b9e`).** A third file, `tree-fall.wav`, added to `Xtra Sound files/` for the moment a tree actually falls — Mike's own description covered two triggers: a tree coming down from being chopped, and a tree coming down on its own "naturally from the wind or storms." Only the chopped-down half was sent to Claude Code and built: it's wired as the felling-crash sound, starting 2.8s into the 4.5s creak-then-crash recording so the crash itself lands the instant the tree hits the ground, and it plays for hardwoods only — shrubs stay silent since they don't have a visible fall to match. The wind/storm half was a confirmed real ask, and is now also built — Mike wanted standing trees able to fall on their own after/during heavy Thunderstorms or a long snowy Winter, independent of the player. Full spec is in Wood_Gathering_System.md's new Natural Tree Fall (Windthrow) section, with cross-references added to Weather_System.md's Thunderstorm and Snow sections. **Implemented 2026-09-26 (Claude Code) — committed and pushed** as part of commit `4145888` (`8b3ea6e` carries the doc updates) — windthrow reuses this same sfx_tree_fall trigger, hardwoods only, same as the chopped-down case.

| id | Trigger | Sourced file |
|---|---|---|
| sfx_foraging | Foraging — harvesting from a growing resource | `foraging.wav` — **implemented 2026-09-26** |
| sfx_chop_tree | Chopping down a tree with the Axe (Wood_Gathering_System.md) | `chopping-wood.wav` — **implemented 2026-09-26** (11 sliced single-chop clips, random no-repeat) |
| sfx_chop_firewood | Chopping a carried/dropped Log or Branch into Firewood with the Axe (Wood_Gathering_System.md) | `chopping-wood.wav` (same file, same 11 clips) — **implemented 2026-09-26** |
| sfx_tree_fall | The crash/impact when a hardwood tree is felled — chopped-down or windthrow from Thunderstorm/Winter snow (Wood_Gathering_System.md's Natural Tree Fall section) | `tree-fall.wav` — **implemented 2026-09-26** for both triggers, 2.8s start offset into the 4.5s recording, hardwoods only |

## Stone Gathering / Digging SFX

**Implemented 2026-09-26 (Claude Code, Stone Gathering + Primitive Shovel — built, tested, committed and pushed as part of commit `4145888`, `8b3ea6e` carries the doc updates).** Both files are wired in. `pick-axe.wav` plays one of six clean strikes per blow when mining the cliff-side rock deposit. `digging.wav` plays one of 16 clean scrapes per push when using the Primitive Shovel on a stump.

| id | Trigger | Sourced file |
|---|---|---|
| sfx_pickaxe | Mining Stone from the cliff-side rock deposit with the Stone Pick Axe equipped (Stone_Gathering_System.md) | `pick-axe.wav` — **implemented 2026-09-26** (six clean strikes, one per blow) |
| sfx_digging | Using the Primitive Shovel — stump removal now, ground clearing/leveling once Building_Housing_System.md exists (Wood_Gathering_System.md's Tools: Primitive Shovel section) | `digging.wav` — **implemented 2026-09-26** (16 clean scrapes, one per push) |

## Hunting / Fishing / Trapping SFX

Not part of the original 22 — added 2026-09-25 once Hunting and Fishing (including Fish Traps) actually shipped (see Current_Task_List.md). **Implemented 2026-09-25 (Claude Code):** all six moved into `Assets/Audio/SFX/` and wired, verified in Play Mode. Volumes set from each file's measured loudness to sit alongside the pickup/drop sounds; the gunshot is deliberately the loudest. The five heard from a spot in the world are imported mono so they position correctly in 3D; the reel stays as-is since it's the player's own sound, not positional. Two clips had dead air Claude Code trimmed with a new adjustable start-time/loop-end on AudioManager's sound config rather than re-editing the files: `arrow-strike.mp3` has ~0.25s of silence before the sound, and `fishing reel.wav` has ~0.8s at the start and ~1s at the end (it now loops without gaps). Fixed along the way: firing an arrow/rifle round and setting a snare/box trap also remove an item from the pack, which was playing the generic item-dropped sound on top of the new ones — those slots now play only their own sound (same fix pattern as sfx_drink). The old synthesized placeholders are kept as a fallback, only playing if one of these six clips is ever removed.

| id | Trigger | Notes |
|---|---|---|
| sfx_gunshot | Bolt-Action Rifle fired | `Rifle.wav`, volume 0.30. |
| sfx_bow_release | Recurve Bow fired | `arrow-strike.mp3`, volume 0.06. **Worth knowing (Claude Code):** this clip reads more like an arrow hitting a target than being released — a separate release-specific recording might suit better later. |
| sfx_fish_bite | The bobber dipping ("plop") when a fish bites during active fishing | `fish-jumping-splash.wav`, volume 0.05 (down from 0.12). **Resolved 2026-09-25 (Claude Code):** the recording spends its first ~0.9s quietly building up before the real splash hits around 1s, then runs four more seconds of repeated splashing — that lead-in was why it felt slow. Now starts at 0.95s (the splash lands the instant the bobber dips), plays 10% faster, and stops after 0.75s with a quarter-second fade-out instead of running to the end. Volume dropped to 0.05 since the splash section reads about 3x louder than the clip's average, so it now sits level with the other sound effects. Made possible by new Max Duration/Fade Out/Pitch settings added to every sound on AudioManager (Bootstrap → Managers → AudioManager, per-sound in the Inspector) — Fish Bite is the only one using them so far, but they're available for any future sound that needs trimming or a pitch nudge. Confirmed in the editor sampler that it starts at 0.95s/1.1x speed and cuts off early rather than playing fully; the fade-out itself couldn't be directly sampled (checks run ~2s apart), so give it a listen. |
| sfx_splash | Casting a line, a shot duck hitting the water, a fish trap going in, or the player stepping from dry ground into water | `water-splash.wav`, volume 0.09. Trigger scope was Claude Code's call, chosen as above. The wading splash plays once on stepping in, then not again for 2 seconds — not on every step. |
| sfx_fishing_reel | Reeling in during active fishing | `fishing reel.wav`, volume 0.20. Loops while winding in; pauses when the fish runs or the line is let go; stops when the fish is landed or lost. |
| sfx_trap_set | Setting a Rabbit Snare or Box Trap on the ground | `snaretrap sound.wav`, volume 0.07. |

**Not yet re-tested (Claude Code):** the arrow/rifle-round item-drop-sound fix went in after this batch's Play Mode test run — it uses the same mechanism already confirmed working on the snare, but wasn't re-run for those two specifically.

All six Hunting/Fishing/Trapping sounds are now sourced and implemented — nothing left outstanding from the original placeholder-sound list.

## Wildlife Call SFX

**Sourced 2026-09-26 (Mike) — "for whenever we're ready to add them," filenames not yet given.** A few files added to `Xtra Sound files/` for wild turkey and duck calls. Both species already exist and are huntable (Hunting_System.md's Medium Game tier — turkey by dawn, ducks on the pond once Bass Hole is discovered), but neither currently has a sound of its own; this doc's own Core Philosophy already calls for exactly this ("learn to recognize an animal by its call the way they'd learn a real deer trail"), so the natural fit is an ambient/proximity call — heard when a turkey or duck is nearby, whether or not the player has spotted it, the same way ambient_water_proximity rewards a discovered water source with its own sound. Nothing built or requested yet; logging the sourcing only. Will ask Mike for filenames and confirm the intended trigger (ambient proximity call vs. something else, e.g. a flush/spook sound) before this goes to Claude Code.

## UI / System SFX

| id | Trigger | Notes |
|---|---|---|
| sfx_ui_click / sfx_ui_back | MainMenu, PauseMenu navigation | Standard menu feedback. |
| sfx_discovery_chime | DiscoveryManager.Discovered — pairs with the new HUD popup | A distinct, pleasant "ding," not a generic UI click — Discovery_System.md's Core Philosophy calls this a rewarded moment ("Knowledge Is Power"), the sound should say so too. |
| sfx_journal_updated | Same event, paired with the HUD's "Journal Updated" line | Subtler than the discovery chime — a confirmation, not the reward itself. |
| sfx_milestone | A History "first found" entry (first-of-category or a system's own first, e.g. First Successful Deer Harvest) | Slightly more prominent than the discovery chime — these are rarer, bigger moments. |

---

# Future System — Documented for Later, No Manager Exists Yet

These need real content eventually but don't have anything in the Unity project to hook into right now (no Hunting/Fishing/Trapping/Livestock/Wildlife managers, no interior scenes). Recording them here so the design isn't lost, per this doc set's usual Future System pattern — not asking Claude Code to build any of this yet.

- **Wildlife SFX** — per-species calls (Turkey gobble, Waterfowl calls; Deer and rabbits are mostly silent/skittish per their own docs), triggered near a discovered Wildlife site or on a Hunting_System.md encounter.
- **Livestock SFX** — Goat bleat, Chicken cluck/egg-lay chirp, Rabbit (quiet, occasional thump), looping near pens once Livestock husbandry gameplay actually exists in Unity, not just in the Livestock docs.
- **Tool-specific SFX** — all sourced now (2026-09-25) — see the Hunting / Fishing / Trapping SFX table above; nothing left on this bullet.
- **Indoor/Cabin ambient** — once building/interiors exist (Stage 2+ per Development_Roadmap.md).

---

# Sourcing

The Alpha 0.1 list above is 22 files (counting the 3 footstep surfaces and 2 UI click sounds individually) — small enough to be a realistic first pass. Unlike Item_Data.md and Discovery_Test_Sites.md, this isn't something a docs pass can fully deliver: those were numbers and facts I could specify outright, but actual playable audio needs real files from somewhere. Three practical routes, roughly cheapest to most control:

1. **Royalty-free/CC0 libraries** — freesound.org, Pixabay Audio, or similar. Free, but takes time to find matching-quality clips and confirm license terms per file.
2. **A Unity Asset Store pack** — several "Farm," "Nature Ambience," and "Footsteps/Fantasy SFX" packs exist bundled and pre-mixed for consistency. Costs money but saves the search-and-vet time above.
3. **AI-generated audio** — fastest if Mike wants to try it, but quality and consistency across all 22 files would need spot-checking before committing to the mixer.

This is Mike's call, not a design decision — flagging it rather than picking one, since it involves cost/time tradeoffs I can't weigh for him.

**Resolved (2026-09-23):** Mike sourced all 22 files from free libraries. See "Sourced Files" below for the exact filename-to-id mapping.

**Resolved (2026-09-24):** Mike already had a thunder sound sitting in the repo root's `Xtra Sound files/` folder (`Thunderstorm.wav`) — moved into `Assets/Audio/SFX/Thunderstorm.wav` alongside the other sourced SFX. Only one clip for now, not the 2–3 suggested above; fine as a first pass, more variations can be added later if repetition becomes noticeable. See the Sourced Files table below for the filename-to-id mapping.

## Folder and Naming (2026-09-23)

Unity_Architecture_Plan.md already reserves `Assets/Audio` as the top-level folder for this content. Save sourced files under `01_Unity_Project/Homestead/Assets/Audio/`, in subfolders matching the four mixer groups above: `Music/`, `Ambient/`, `SFX/`, `UI/`. Name each file after its id from the tables above (e.g. `music_main_menu.mp3`, `sfx_discovery_chime.wav`) — that's not required for Unity to import them, but it means Claude Code can wire up triggers by filename instead of having to ask which file is which.

## Search Terms (2026-09-23, for sourcing)

Loop vs. one-shot matters when searching — a loop needs to be seamless at the edit point, a one-shot doesn't. Noted per item.

**Music (loops)** — music_main_menu: "acoustic pastoral folk loop", "calm farm theme instrumental" · music_gameplay_day: "peaceful ambient pad loop", "calm acoustic background loop" · music_gameplay_night: "soft night ambient pad", "quiet minimal loop"

**Ambient (loops)** — ambient_day: "birds chirping forest loop", "daytime nature ambience" · ambient_night: "crickets night ambience loop", "owl night forest ambience" · ambient_rain_light: "light rain loop", "gentle rain ambience" · ambient_rain_heavy: "heavy rain loop", "rainstorm ambience" · ambient_wind: "wind loop layered", "howling wind loop" (look for a set with multiple intensities if possible) · ambient_snow: "snow ambience muffled", "winter quiet wind loop" · ambient_water_proximity: "stream trickle loop", "small creek water loop", "spring water flowing loop"

**Player SFX** — footsteps (loops or short step sequences): "footsteps grass loop" / "footsteps dirt loop" / "footsteps gravel loop" · sfx_sprint_breathing (loop): "heavy breathing loop running", "out of breath loop" · sfx_encumbered_breathing (loop): "heavy labored breathing loop", "strained breathing loop" · sfx_item_pickup (one-shot): "inventory pickup sound", "item pickup click" · sfx_item_drop (one-shot): "item drop thud", "object drop sound"

**UI / System SFX (all one-shots)** — sfx_ui_click: "UI click sound", "menu button click" · sfx_ui_back: "UI back sound", "menu cancel click" · sfx_discovery_chime: "achievement chime", "discovery bell ding", "soft reward chime" · sfx_journal_updated: "soft notification chime", "subtle confirm chime", "page turn sound" · sfx_milestone: "success fanfare short", "achievement unlock sound"

## Sourced Files (2026-09-23)

All 22 files are in place under `Assets/Audio/`, verified by folder listing. Files weren't renamed to match their ids exactly, so this table is the filename-to-id mapping Claude Code needs to wire triggers correctly.

**Music/** — `Main Menu theme.wav` → music_main_menu · `Gameplay Day.wav` → music_gameplay_day · `Gameplay Night.wav` → music_gameplay_night

**Ambient/** — `Day.wav` → ambient_day · `Night.wav` → ambient_night · `Rain, light.wav` → ambient_rain_light · `Rain, heavy.wav` → ambient_rain_heavy · `Wind.flac` → ambient_wind · `Snow.wav` → ambient_snow · `Water.wav` → ambient_water_proximity

**SFX/** — `footsteps grass loop.wav` → sfx_footstep_grass · `footsteps dirt loop.wav` → sfx_footstep_dirt · `footsteps gravel loop.mp3` → sfx_footstep_gravel · `Sprint breathing (2).wav` → sfx_sprint_breathing · `strained breathing loop.wav` → sfx_encumbered_breathing · `inventory pickup sound.wav` → sfx_item_pickup · `object drop sound.wav` → sfx_item_drop

**UI/** — `menu button click.wav` → sfx_ui_click · `menu cancel click.wav` → sfx_ui_back · `discovery bell ding.wav` → sfx_discovery_chime · `page turn sound.wav` → sfx_journal_updated · `success fanfare short.wav` → sfx_milestone

Not part of the 22-file spec: `SFX/footsteps rain.wav`. Mike kept this on purpose as a possible future rain-footstep variant — leave it unwired for now, it isn't tied to any documented trigger.

**Added 2026-09-24:** `SFX/Thunderstorm.wav` → sfx_thunder. Turned out to be a 4½-minute storm recording rather than a single clip — see the Ambient table's sfx_thunder row above for how Claude Code sliced it into five reusable thunderclaps.

**Resolved 2026-09-25 (Claude Code):** `campfire.wav` moved from the repo root's `Xtra Sound files/` folder into `Assets/Audio/Ambient/Campfire.wav`, on the Campfire prefab's AudioSource — see the ambient_campfire_crackle row above for the import/volume detail. The original 108 MB source stays in LFS.

**Resolved 2026-09-25 (Claude Code):** `drink.mp3` moved from `Xtra Sound files/` into `Assets/Audio/SFX/drink.mp3`, wired as sfx_drink — see the Player SFX table above.

**Resolved 2026-09-25 (Claude Code, Phase 3 — built, tested, committed and pushed `0563b9e`):** `eating.mp3` moved from `Xtra Sound files/` into `Assets/Audio/SFX/`, wired as sfx_eating — see the Player SFX table above.

**Resolved 2026-09-26 (Claude Code, Phase 3 — built, tested, committed and pushed `0563b9e`):** `cooking.mp3` moved from `Xtra Sound files/` into `Assets/Audio/SFX/`, wired as sfx_cooking. Mike separately sourced a new file, `boiling_water.wav`, straight into `Xtra Sound files/` for this batch — also moved into `Assets/Audio/SFX/` and wired as sfx_boiling. See the Cooking / Water Purification / Sickness SFX section above for the crossfade detail.

**Still sourced but not confirmed wired (as of 2026-09-26):** `Upset stomach.wav` — Mike confirmed this is meant for the Sickness trigger, but no report has confirmed it's actually hooked up; a git-diff panel showed it already sitting under `Assets/Audio/SFX/` alongside a new, unexplained `vomiting.wav`, but neither is described as wired anywhere in what's been relayed. **Update 2026-09-26 (Mike):** Mike will confirm both sounds himself via his own playtest and report back — no longer an open question for Claude Code, holding off until he does.

**Update 2026-09-26 (Mike):** `water-pouring-a.wav`, previously unaccounted for, is now assigned — see sfx_pour_water in the Cooking / Water Purification / Sickness SFX section above and Water_System.md's Boiling Correction note. It's the sound of pouring carried water into the new metal cooking pot, not related to `boiling_water.wav`.

**Resolved 2026-09-25 (Claude Code):** all six Hunting/Fishing/Trapping files — `Rifle.wav`, `arrow-strike.mp3`, `fish-jumping-splash.wav`, `water-splash.wav`, `fishing reel.wav`, `snaretrap sound.wav` — moved from `Xtra Sound files/` into `Assets/Audio/SFX/` and wired to their triggers. See the Hunting / Fishing / Trapping SFX table above for the id/volume/detail on each.

**Decided (2026-09-23):** `menu button click.wav` and `menu cancel click.wav` turned out to be byte-for-byte identical. Rather than sourcing a distinct file, Mike confirmed reusing the same sound for both sfx_ui_click and sfx_ui_back — they don't play at the same time, so there's no doubling issue like the Day.wav/Gameplay Day.wav pair below. No replacement needed for this pair; `menu cancel click.wav` can stay as-is (redundant but harmless) or be dropped in favor of pointing both ids at `menu button click.wav` — implementation detail, Claude Code's call.

**Resolved (2026-09-23):** `Ambient/Day.wav` and `Music/Gameplay Day.wav` were also byte-for-byte identical — Mike sourced a new recording and replaced `Ambient/Day.wav`'s content in place (same filename, mapping above still applies). All 22 files are now distinct; nothing left blocking the commit.

---

# Design Rules

1. Ambience carries more weight than music — Homestead is a quiet game, not a scored one. When in doubt, cut a music cue before cutting an ambient layer.

2. Every Alpha 0.1 sound listed above ties to a manager or scene element that already exists in the Unity project. If Claude Code finds a listed trigger doesn't actually exist yet (e.g. no surface-tag system for footsteps), that's a prerequisite to flag back, not something to skip silently.

3. The Future System list exists so this design isn't lost, not as a request to build it now — those wait for their respective managers (Hunting, Fishing, Trapping, Livestock, Wildlife, interiors) to exist first.

4. This is a first pass, not locked — the same balancing-pass status as every other content doc in this set. Expect additions once playtesting reveals silence where a sound would help, or noise where one doesn't.

## Saws (2026-11-28)

| id | Trigger | Sourced file |
|---|---|---|
| sfx_saw | Each stroke of the Wood Saw, both when felling and at the Saw Pit | `hand_saw-cutting-wood.wav`, copied into `Assets/Audio/SFX/`. **Implemented 2026-11-28.** It plays one of 22 strokes, never the same one twice running. Each lasts 0.85 s at volume 0.2, the same as the chop. |
| sfx_chainsaw | Each cut of the cordless Chainsaw, both felling and splitting | `chainsaw.flac`, copied into `Assets/Audio/SFX/`. **Implemented 2026-11-28.** It plays one of 7 loud cutting runs, each 1.1 s at volume 0.14. |

How it is wired: `AudioManager.PlaySaw` / `PlayChainsaw`, called from `AxeTool.PlayBlow` according to the tool in hand. The slices are set on the AudioManager in `Bootstrap.unity`. If either clip is missing, it falls back to the axe's chop.

The Circular Saw and Impact Driver still use the chop. They need recordings of their own; see "Still needed" below.

## Still needed (2026-11-28, Mike to source)

**Already in `Xtra Sound files/` but not wired yet**
- `hammering.wav`: Hammer blows
- `rolling-on-wood.wav` / `wooden rollers.wav`: Hand Cart
- `chicken.wav`, `roosters.mp3`, `billy-goats.wav`: livestock
- `duck.wav`, `wild-turkey.wav`: wildlife calls
- `jump.wav`: jumping
- `zippers.wav`: the Tent or the pack
- the spare chimes

**To source**

*Fire*
- Flint and Steel strike
- Bow Drill friction (loop)
- A log going onto the fire
- The stove door clanking
- Putting the fire out (hiss)

*Tools*
- Impact Driver whirr
- Circular Saw (loop)
- Work Light click
- Dismantling (creak or clatter)
- Placing a structure (thud)

*Industry*
- Anvil strikes and forge bellows
- Bloomery roar
- Kiln and Charcoal Pit fire (loop)
- Pottery wheel
- Sawmill water wheel and blade
- Scraping a hide

*Water*
- Pitcher pump squeak
- Faucet running
- Watering can or hose spray
- Filling a bucket

*Garden*
- Hoe in soil
- Planting a seed
- Picking or harvesting
- Greenhouse vent motor
- Gate creak

*Power and heat*
- Generator: start, then running (loop)
- Inverter or charger hum
- Well pump running
- Radiator tick
- Propane heater ignite and hiss
- Fan
- Light switch

*Home*
- Cabin door creak
- Footsteps on a wood floor
- Indoor ambience

*Trading Post and phone*
- Phone tap and notification
- Purchase (register)
- Delivery truck
- Drill rig
- Work crews

*Player*
- Snow footsteps
- Wading
- Swing whoosh
