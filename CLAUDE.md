# I Am Cooked — Unity Project

Solo 3D cooking game inspired by Cooking Mama. Built in Unity (URP) with C#.

## What This Project Is

A mini-game collection where the player picks a recipe and plays through a sequence of cooking steps (pick, wash, slice, arrange, oven). Each step uses one of three input types: tap-select (left-click), drag (click-hold-move), or timed-tap (click at the right moment). Scored per-step, aggregated to a recipe rank (Gold/Silver/Bronze).

## Architecture

- **ScriptableObject-driven**: Recipes are data, not code. A `RecipeDefinition` ScriptableObject holds an ordered list of `MiniGameConfig` entries. Adding a recipe = adding a new ScriptableObject, not writing new scripts.
- **Recipe Sequencer**: `RecipeSequencer.cs` loads a `RecipeDefinition` and steps through each mini-game in order.
- **MiniGameBase**: Abstract base class. Each mini-game type (TapSelectMiniGame, DragMiniGame, TimedTapMiniGame) extends it.
- **Input handlers**: `TapSelectHandler`, `DragHandler`, `TimedTapHandler` — one per input type, reused across recipes.
- **Scoring**: `ScoringSystem.cs` calculates per-action scores (0–100), weights them per step, and aggregates to a recipe total. Rank thresholds: Gold ≥ 90, Silver ≥ 75, Bronze ≥ 50.
- **Events**: `onActionStart`, `onActionComplete`, `onStepComplete`, `onScoreCalculated` — loosely coupled, don't wire systems directly.

## Code Conventions

- C# with Unity conventions: PascalCase for public members, _camelCase for private fields
- One class per file, file name matches class name
- Use `[SerializeField]` for inspector-exposed private fields, not public fields
- Namespace: `ImCooked.Core`, `ImCooked.MiniGames`, `ImCooked.Scoring`, `ImCooked.UI`
- Target: Unity 2022 LTS or newer, URP, PC standalone

## Directory Structure