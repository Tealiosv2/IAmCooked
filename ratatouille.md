# Ratatouille — Recipe Specification

*Chapter 1, Recipe 1 (tutorial). This is the first recipe the player encounters and introduces all core mechanics.*

## Overview

| Field | Value |
|---|---|
| Recipe ID | `ratatouille` |
| Chapter | 1 |
| Unlock requirement | None (available from start) |
| Steps | 5 (Pick → Wash → Slice → Arrange → Oven) |
| Estimated play time | ~3 minutes |
| Rank thresholds | Gold ≥ 90, Silver ≥ 75, Bronze ≥ 50 |
| Unlocks | Chapter 1, Recipe 2 (Caprese Salad) at Bronze |

---

## Ingredients

| Ingredient | States | Models needed | Used in steps |
|---|---|---|---|
| Zucchini | Raw, Washed, Sliced, Placed, Cooked | 4 prefabs (1 per visual state, Cooked reuses Placed with tint) | Pick, Wash, Slice, Arrange, Oven |
| Eggplant | Raw, Washed, Sliced, Placed, Cooked | 4 prefabs | Pick, Wash, Slice, Arrange, Oven |
| Tomato | Raw, Washed, Sliced, Placed, Cooked | 4 prefabs | Pick, Wash, Slice, Arrange, Oven |
| Yellow Squash | Raw, Washed, Sliced, Placed, Cooked | 4 prefabs | Pick, Wash, Slice, Arrange, Oven |
| Bad Zucchini | Raw only | 1 prefab (bruised) | Pick |
| Bad Tomato | Raw only | 1 prefab (fly) | Pick |
| Bad Eggplant | Raw only | 1 prefab (discolored) | Pick |
| Bad Squash | Raw only | 1 prefab (bruised) | Pick |

Total unique models: 20 (16 good-ingredient states + 4 bad variants).
Bad variants can be the good Raw model with an overlay (bruise texture, fly particle, color shift) rather than fully separate meshes.

---

## Environment Objects

| Object | Step(s) | Model | Behavior |
|---|---|---|---|
| Garden plot | Pick | Ground plane with 12 spawn positions in a grid | Spawns vegetables at predefined positions |
| Faucet + sink | Wash | Sink basin with a tap above it | Tap runs water (particle effect) when ingredient is dragged under it |
| Cutting board | Slice | Flat board on a counter surface | Holds ingredient; displays cut-line guides |
| Knife | Slice | Follows the mouse cursor during drag | Visual only; the drag gesture is the input, not the knife collision |
| Plate / baking dish | Arrange | Round dish with 12 marked target slots in a spiral | Receives sliced pieces; slots highlight on hover |
| Oven | Oven | Oven front with a door, temperature dial, and interior glow | Door opens/closes on step transitions; interior glow intensifies with temperature |

---

## Step 1: Pick (Tap-Select)

**Input:** Left-click on a vegetable.

**Camera:** Fixed top-down view of the garden plot, all 12 positions visible at once. No camera movement.

**Setup:**
- 12 vegetables on screen: 8 good (2 of each type), 4 bad (1 of each type).
- Positions are predefined, not random. Bad vegetables are placed among good ones.
- Each bad vegetable has a visible tell: bruise mark, hovering fly particle, or discoloration. The tell is always readable before clicking.

**Win condition:** Player clicks 8 good vegetables. The step ends immediately when the 8th good one is picked.

**Scoring:**
- +12.5 points per good pick.
- −10 points per bad pick.
- Maximum score: 100 (8 good picks, 0 bad picks).
- Minimum score: 0 (clamped, never negative).
- Step weight: **20%** of recipe total.

**On miss (clicking a bad vegetable):**
- The vegetable shakes briefly, a negative sound plays, and it is removed from the garden.
- Score is deducted but the game continues — the player is never stuck.
- The bad vegetable does not enter the recipe.

**On success (clicking a good vegetable):**
- The vegetable pops with a small particle burst and a positive chime.
- It disappears from the garden and is added to the ingredient tray (visible at screen edge).

**Step complete:** After 8 good vegetables are collected, a brief transition animation moves the ingredients to the sink. Fade or camera slide to Step 2.

**Time limit:** None. This is the tutorial step; the player can take as long as they want.

---

## Step 2: Wash (Drag — unscored)

**Input:** Left-click and hold on a vegetable, drag it under the running faucet, hold for 1.5 seconds, release.

**Camera:** Fixed three-quarter view of the sink area. All 4 vegetables visible in a row beside the sink.

**Setup:**
- 4 good vegetables (1 of each type) sit in a row next to the sink.
- The faucet runs water continuously (particle effect).

**Win condition:** All 4 vegetables are washed.

**Scoring:**
- Unscored. Step weight: **0%**.
- Always contributes a normalized score of 1.0 regardless of player performance.
- This step exists as a pacing beat between Pick and Slice, not a skill test.

**Behavior:**
- Player drags a vegetable under the water stream.
- While under the stream, dirt particles wash off over 1.5 seconds.
- A circular progress indicator fills around the vegetable.
- On completion, the vegetable visually brightens (Raw → Washed state swap) and slides to a "done" area.
- If the player releases the vegetable before 1.5 seconds, it slides back to its starting position — no penalty, just try again.

**Step complete:** After all 4 vegetables are washed, transition to the cutting board.

**Time limit:** None.

---

## Step 3: Slice (Drag)

**Input:** Left-click and drag across the vegetable in a single motion. Release ends the cut.

**Camera:** Fixed close-up, top-down view of the cutting board. One vegetable at a time is centered.

**Setup:**
- 4 vegetables, presented one at a time on the cutting board.
- Each vegetable requires 3 cuts = 12 total cuts.
- A semi-transparent guide line shows the ideal cut position for each cut.

**Win condition:** All 12 cuts are completed.

**Scoring:**
- Per cut: measure the perpendicular distance from the drag path midpoint to the ideal cut line.
- Deviation as % of vegetable width → scoring tier:
  - Perfect: ≤ 5% deviation → 100 points
  - Good: ≤ 12% deviation → 70 points
  - OK: ≤ 25% deviation → 40 points
  - Miss: > 25% deviation → 10 points
- Step score = average of all 12 cut scores, normalized to 0–100.
- Step weight: **30%** of recipe total.

**On each cut:**
- The vegetable splits visually at the cut point (swap to sliced prefab or runtime split).
- A score popup appears briefly at the cut location ("Perfect!", "Good!", "OK...").
- Sound effect varies by tier: clean chop for Perfect, duller sound for OK/Miss.
- Slice particle effect (small pieces flying off).

**On miss (> 25% deviation):**
- The cut still happens — the player is never stuck.
- A weaker sound and smaller particle effect play.
- Score popup shows "Miss" or a lower tier label.
- The resulting slice is visually uneven (wider on one side) and carries that appearance into the Arrange step.

**Between vegetables:** After 3 cuts on one vegetable, the slices slide to a holding tray and the next vegetable slides onto the cutting board. Brief ~0.5s transition.

**Step complete:** After all 12 cuts, transition to the plate.

**Time limit:** None for Chapter 1. (Later chapters may add a time pressure.)

---

## Step 4: Arrange (Drag)

**Input:** Left-click and hold on a slice in the tray, drag it to a target slot on the plate, release to drop.

**Camera:** Fixed top-down view of the baking dish. The tray of sliced pieces is visible along the bottom edge.

**Setup:**
- 12 sliced pieces in the tray (from Step 3).
- The baking dish has 12 target slots arranged in a spiral pattern.
- Slots are numbered/highlighted in sequence to guide the player on placement order. The next target slot glows.

**Win condition:** All 12 slices are placed.

**Scoring:**
- Per placement: measure the distance from the drop point to the target slot center.
- Distance as % of slice width → scoring tier:
  - Perfect: ≤ 10% → 100 points
  - Good: ≤ 25% → 70 points
  - OK: ≤ 50% → 40 points
  - Too far: > 50% → slice returns to the tray, no score, try again
- Step score = average of all 12 placement scores, normalized to 0–100.
- Step weight: **25%** of recipe total.

**On placement:**
- The slice snaps into the slot with a small satisfying "click" sound.
- Score popup appears.
- If dropped too far from any slot, the slice slides back to the tray with a gentle "whoops" sound — no penalty, just retry.

**Visual payoff:** As slices fill the spiral, the dish progressively looks more like recognizable ratatouille. The final placement triggers a brief camera zoom and a completion chime — this is the recipe's "hero shot" moment (see Key Moments in the GDD).

**Step complete:** After all 12 slices are placed, the completed dish slides into the oven. Transition to Step 5.

**Time limit:** None for Chapter 1.

---

## Step 5: Oven (Timed-Tap) — two sub-steps

### Sub-step 5a: Set the Temperature

**Input:** Left-click (single tap) to confirm the temperature.

**Camera:** Fixed front view of the oven. The temperature dial is prominent.

**Setup:**
- A temperature gauge rises automatically from 100°C to 250°C over 5 seconds (linear, 30°C per second).
- A target zone is marked on the gauge at 190°C (±6°C for Perfect).
- The dish is visible on a tray beside the oven, ready to go in.

**Scoring:**
- On click, record the current temperature value.
- Error = |temperature at click − 190|.
- Scoring tiers:
  - Perfect: ≤ 6°C error (within ±0.2s of the target moment) → 100 points
  - Good: ≤ 15°C error → 70 points
  - OK: ≤ 30°C error → 40 points
  - Miss: > 30°C error → 10 points
- Sub-step weight: **12.5%** of recipe total.

**Behavior:**
- On click: the oven door opens, the dish slides in, the door closes.
- The gauge stops and flashes the player's result tier.
- Score popup appears.
- If the gauge reaches 250°C without a click, it auto-triggers at max temperature (scored as a large miss).

**Transition:** Immediately into sub-step 5b.

### Sub-step 5b: Take It Out

**Input:** Left-click (single tap) to remove the dish.

**Camera:** Same front view. The oven door is closed; a timer is now prominent.

**Setup:**
- A timer counts up from 0 to 60 in-game minutes over 6 seconds (10 in-game minutes per real second).
- Target time: 40 minutes (= 4.0 seconds real time into the countdown).
- The oven window glows progressively warmer as time passes.
- At ~50 minutes the glow turns orange-ish as a visual warning that the dish is close to overdone.

**Scoring:**
- On click, record the timer value.
- Error = |time at click − 40|.
- Scoring tiers:
  - Perfect: ≤ 2 min error (±0.2s real time) → 100 points
  - Good: ≤ 5 min error → 70 points
  - OK: ≤ 10 min error → 40 points
  - Miss: > 10 min error → 10 points
- Sub-step weight: **12.5%** of recipe total.

**Behavior:**
- On click: oven door opens, dish slides out with a steam particle burst, oven ding sound.
- The dish's appearance reflects the timing: a golden-brown tint for Perfect/Good, slightly darker for OK, visibly overdone for Miss.
- If the timer reaches 60 minutes without a click, it auto-triggers at max time (burnt appearance, scored as a large miss).
- Score popup and tier display.

**Step complete:** Transition to the Results Screen.

---

## Results Screen

**What's on screen:**
- The finished dish, centered (using actual placement and doneness from gameplay).
- Per-step score breakdown:

| Step | Weight | Score |
|---|---|---|
| Pick | 20% | [calculated] |
| Wash | 0% | — |
| Slice | 30% | [calculated] |
| Arrange | 25% | [calculated] |
| Oven: Temp | 12.5% | [calculated] |
| Oven: Time | 12.5% | [calculated] |
| **Total** | **100%** | **[weighted sum]** |

- Rank display: Gold / Silver / Bronze / No Rank.
- If a new recipe is unlocked: unlock notification with the next recipe's name and preview image.
- Buttons: "Retry" (replay this recipe) and "Back to Menu" (return to recipe select).

---

## Score Aggregation Example

A sample playthrough to verify the math:

| Step | Raw score | Weight | Weighted |
|---|---|---|---|
| Pick | 85 | 0.20 | 17.0 |
| Wash | 100 | 0.00 | 0.0 |
| Slice | 72 | 0.30 | 21.6 |
| Arrange | 90 | 0.25 | 22.5 |
| Oven: Temp | 70 | 0.125 | 8.75 |
| Oven: Time | 100 | 0.125 | 12.5 |
| **Total** | | | **82.35** |

Result: 82.35 → Silver rank (≥ 75, < 90). Caprese Salad unlocks (requires Bronze ≥ 50).

---

## Milestone 1 Scope

For Milestone 1 (due Nov 9), the ratatouille recipe is playable end-to-end with placeholder art:

**Must have:**
- Recipe sequencer loads ratatouille and plays all 5 steps in order
- All 3 input types functional (tap-select, drag, timed-tap)
- Scoring system calculates per-step and recipe-level scores using the formulas above
- Rank assignment (Gold/Silver/Bronze/No Rank) based on thresholds
- Results screen shows score breakdown and rank
- Greybox geometry is acceptable for all models
- Placeholder sounds are acceptable (free/temp assets)

**Not needed for M1:**
- Final 3D art, textures, or animations
- Recipe-select menu (can launch directly into ratatouille)
- Save/load system
- Unlock/progression logic (only one recipe exists)
- Polish: particles, screen transitions, camera animations
- Music

**Done when:**
- A playtester can complete ratatouille from Step 1 through the Results Screen without errors
- Scores match the formulas in this document (verify with the example above)
- Runs at 60 FPS at 1080p
