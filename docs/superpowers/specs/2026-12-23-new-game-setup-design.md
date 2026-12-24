# A simpler New Game: name, Male or Female, one starter parcel

Approved by Mike 2026-12-23 ("sounds good, run with it").

## Why

New Game asks for things that aren't real choices: the parcel list offers 5, 10 and 40 acres but only 5 can be picked, and the
"Your arms" row (Male or Female plus three skin tones) reads like a settings form. Mike wants starting a game to feel like becoming a
homesteader: who you are, how hard it is, and the deal on your land.

## Goals

- New Game's first screen: the three difficulties (unchanged), a **Name** box and **Male / Female**. No skin-tone buttons there.
- The land step opens straight on the 5-acre deal: savings split (skipped on Pioneer, as now), then the loan summary. No parcel list.
- The homesteader's name is saved with the game and shown on the save slot list and the journal's heading.

## Non-goals

- Buying more land later (a separate project, brainstormed next).
- Any change to the arms art or the pause menu's Arms panel (skin tone stays changeable there).
- Renaming the homesteader after the game starts.

## Rules

- Name: up to 24 characters, trimmed, inner runs of spaces collapsed, control characters and `<` `>` removed (the UI uses rich text).
  Blank (or nothing left after cleaning) gives "Homesteader".
- Male / Female sets the arms; a new game starts on Medium skin (tone 2). Old saves keep whatever they had; a save with no arms entry
  still gets the existing default.
- Saves from before this change have no name: they load as "Homesteader" and the slot list shows no name.
- Slot list: the Name column shows "Slot 3 · Mike" when the save has a homesteader name that isn't the default, else just "Slot 3".
- Journal heading: "Mike's Field Journal"; a name ending in s takes only an apostrophe ("James' Field Journal"); the default name
  keeps "Field Journal".

## Approaches

1. **Chosen:** a small engine-free `HomesteaderRules` plus a self-installing `HomesteaderManager` (saved in the player file), built the
   same way as the arms (`HandsLookRules` / `HandsLookManager`). Fits the codebase, tests cover the rules.
2. Store the name in `HandsLookManager`'s save data: fewer files, but mixes identity into a looks system.
3. Store it only in the slot info: the slot list would show it but nothing in the game could read it after a load.

## Calls made (Claude)

- The journal has no title page; its screen heading ("Field Journal") is where the name goes.
- The slot list shows the name beside the slot name, since the Name column already holds "Slot N".
- The arms picker class stays (the pause menu uses it); only the New Game screen stops using it.
