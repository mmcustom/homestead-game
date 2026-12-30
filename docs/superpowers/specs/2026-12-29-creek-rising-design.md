# The Creek Rises and Falls - Design

Date: 2026-12-29. Status: approved by Mike ("run with it") as proposed in chat. Branch: creek-rising.
Follows dug ponds (2026-12-29), which built water surfaces that move and made the Bass Hole rise and fall.

## 1. Why

- High water and flash floods exist (StreamManager's stream stage: rain fills it hour by hour, it drains with a ~6 h time constant; Normal, High water from 15 mm, Flash flood from 25 mm) but nothing on screen moves: the only signs are messages, murky water, crossing danger, Fish Traps tripping.
- Mike wants the creek to visibly rise and fall. Claude's reading (not corrected): floods become something you see coming and plan around, where to build and when it's safe to cross.

## 2. Decisions

| Question | Decision |
|---|---|
| Only seen, or does it matter where it spreads? | **It matters for wading and crossing; no damage this round** (Claude's proposal, Mike: "run with it"). |
| How high | High water up to about 0.3 m; a flash flood up to about 1 m at its peak, in step with the stage; drains with it. |
| How far | Onto any ground lower than the water, up to about 6 m either side of the channel. |
| Crossing | The crossing dangers follow the water's real edge, not only the channel. |
| Placing | Nothing can be placed on flooded ground while it is under water. |
| Spring and Bass Hole | Keep their own levels (the Bass Hole already rises and falls with its pond level). |
| Wake summary | Says how high the water got. |

## 3. Goals, non-goals, anti-goals

**Goals:** the creek's surface rises and falls with the stage; in a flood it spreads over low banks and floodplain; wading on flooded ground counts as being in the creek; flooded ground can't be built on while flooded; the wake-up flood summary gives the peak rise.

**Non-goals (this round):** damage, washed-away items or animals, floods reaching dug ponds' levels, the creek flowing visibly faster, sound changes, the spring rising, flooding beyond ~6 m of the channel.

**Anti-goals:** water floating in the air or a visible edge hanging over a bank; a step or gap where the creek meets the spring pool or the Bass Hole; the calm creek looking any different from today; any change to how the stage itself rises and drains, or to fishing, traps and water quality; a frame-rate drop near the creek.

## 4. Approaches

1. **A wide flat sheet that rises (chosen).** Each cross-section of the creek is drawn flat at that point's water height, wider than the channel; the ground hides it wherever it stands higher, so water appears exactly where ground is below it: in the channel when calm, over low banks in a flood. The same trick as dug ponds. Cheap, and the shoreline is always right.
2. **Raise today's strip as it is.** Simplest, but the strip is only a little wider than the channel: once the water passes the top of the bank its edges hang in the air and nothing spreads. Rejected.
3. **Flood-fill the valley from the heightmap each change.** Most exact (water could reach anywhere low), but heavier and unneeded within 6 m. Rejected for now.

## 5. Rules

### 5.1 How high (first-pass, public numbers)
- `Rise(stage)`: 0 below High water (15 mm); from 15 to 25 mm rising to 0.3 m; above 25 mm rising to 1.0 m at 45 mm; capped at 1.0 m. Follows the stage both ways, so the creek drains as the stage falls.
- Taper at the ends: the rise goes to 0 over the first 10 m below the spring pool (the spring keeps its level), and over the last 15 m it eases to the Bass Hole's own offset (BassHoleRules.Offset), so there is no step at either end.

### 5.2 How far
- Each cross-section's sheet is `half + 0.6 m` wide each side when calm (today's strip), widening with the rise to `half + 6 m` at a 1 m rise (linear in the rise). Several vertices across, so the sheet is flat at the section's water height.
- The water height along the creek is today's creek surface height at that point plus the rise (with the taper).

### 5.3 What it does
- The sheet is on the Water layer with a collider, part of the property's water (its WaterSource answers for it, as today for the creek). So without new rules: you drink and fill from it, aiming at it from a flooded bank works, Submersion (wading depth) reads it, dropped items and placement refuse it ("in water").
- CreekCrossing's channel test widens with the flood: the margin past the channel grows by the sheet's extra width, so standing in floodwater on a bank, ankle deep or more, counts as being in the creek (slow and tiring at high water; pushed and knocked down in a flash flood).
- Wake-up summary: StreamManager keeps the peak rise while away and adds it ("the creek rose about 0.8 m").

### 5.4 Drawn
- Rebuilt when the rise moves 0.02 m or more (the stage changes hourly), never every frame.
- The creek's part of the property water (from the dug-ponds split, "Creek Water") is split once more into the spring pool (stays as it is) and the creek strip (replaced by the rising sheet). The Bass Hole part is untouched.
- The creek's centreline and widths come from CreekFlow (the same path the terrain builder carved); its surface heights from today's creek strip.

## 6. Testing
- Edit-mode: `Rise` at 0, 15, 20, 25, 35, 45, 60 mm; width at 0 and 1 m rise; the taper at both ends (0 at the spring end, the Bass Hole's offset at the pond end); the crossing margin growing with the rise; the summary text with a rise.
- In play (Claude, then Mike): force rain to High water and to a flash flood; watch the creek rise in the channel then over the low banks; look at both ends for steps; wade on a flooded bank (slowed / pushed); try to place something on flooded ground (refused); let it drain; frame rate along the creek; the calm creek looks as before.

## 7. Left to the builder
- How many vertices across a section; how the spring/creek split is done; how sections are spaced (every CreekFlow sample, 1 m, is fine); class names (expected `CreekRules` pure, `CreekSurface` component).
