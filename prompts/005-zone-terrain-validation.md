# Task 005: Zone terrain suitability and the combined cell report

> **Read `prompts/_RULES.md` first and follow it. It overrides anything below that conflicts with it.**

## Objective
Flag painted zone cells on unsuitable terrain (outside the terrain, underwater, too steep) and combine ALL zoning conditions into one query that reports, for every cell, which problems it has: undersized, too far from a road, outside the terrain, underwater, too steep, or none (developable). Flag only: painting is never blocked and nothing is erased (decision already made in `prompts/_RULES.md`). Pure domain code, no scene work.

## Read first
1. `AGENTS.md`, then `prompts/_RULES.md`
2. `DESIGN.md` section 2 "Terrain" and section 5 "Zoning" (terrain suitability requirements)
3. `docs/PROGRESS.md`: the terrain surface, water, road validity (including its seed 12345 diagnostic), zone minimum size (P1-4c) and zone road distance (P1-4e) sections
4. `src/World/TerrainSurface.cs` (`Contains`, `SampleNormalized`, `SampleHeight`, bounds), `src/World/WaterSettings.cs`, `src/World/WaterAnalysis.cs` (the underwater rule is strictly less than sea level)
5. `src/Roads/RoadPlacementValidator.cs` (the slope rule: strictly greater than the maximum fails, equal passes)
6. `src/Zoning/ZoneGrid.cs`, `ZoneSizeRules.cs`, `ZoneRegionAnalyzer.cs`, `ZoneRoadRules.cs`, `ZoneRoadAccessAnalyzer.cs`, `ZoneDevelopabilityAnalyzer.cs`, `ZoneDevelopabilityMap.cs` and their tests (copy the patterns, including read-only collections and the "skip ranges entirely outside the grid BEFORE any cast" lesson)

## Allowed changes
- New files under `src/Zoning/` (pure C#) and new tests
- `docs/PROGRESS.md` (append-only), `TODO.md` ("Terrain validation" only)
- Do NOT change any existing file under `src/` (including `ZoneDevelopabilityMap` and `ZoneDevelopabilityAnalyzer` from task 004) and do not change existing tests. The 004 classes stay as the "size and road only" query; the new combined report is the full query later tasks will use.

## Requirements
1. `ZoneTerrainRules`: immutable; `MaxSlope` (finite, greater than or equal to 0; PLACEHOLDER default 0.5, rise over run). A static `Default` labeled PLACEHOLDER. Validate arguments.
2. Definition of terrain suitability for ONE zone cell (document it in the class comment). Sample the terrain at five world points: the cell center and its four corners; sample points outside the terrain are clamped into the terrain bounds, except that the cell is `OutsideTerrain` when its CENTER is not inside `surface.Contains`. Status precedence: `OutsideTerrain`, then `Underwater`, then `TooSteep`, then `Valid`. A cell is `Underwater` when the normalized height at ANY of the five points is strictly less than `water.SeaLevel` (equal is not underwater). The slope is the average gradient across the cell from the four corner heights: `dx = ((h10 + h11) - (h00 + h01)) / (2 * cellSize)`, `dz = ((h01 + h11) - (h00 + h10)) / (2 * cellSize)`, `slope = sqrt(dx*dx + dz*dz)` (exact for a tilted plane), and the cell is `TooSteep` when `slope > MaxSlope` (equal passes). Use world heights (`SampleHeight`), not normalized values. Consume the existing terrain classes; do not duplicate terrain data.
3. `ZoneTerrainStatus` enum (Valid, OutsideTerrain, Underwater, TooSteep) and a pure static `ZoneTerrainEvaluator.Evaluate(TerrainSurface surface, WaterSettings water, ZoneTerrainRules rules, double cellMinX, double cellMinZ, double cellSize)` for one cell (argument validation: null, NaN, infinite, cellSize not greater than 0).
4. `ZoneTerrainMap` produced by `ZoneTerrainAnalyzer.Analyze(ZoneGrid grid, TerrainSurface surface, WaterSettings water, ZoneTerrainRules rules)`: evaluates ONLY painted cells (empty cells are not evaluated; their status query returns `Valid` and the documentation says so), exposes `GetStatus(x, z)` (out-of-range coordinates throw `ArgumentOutOfRangeException` with the parameter name `"coordinates"` first), counts per status, and is a snapshot (document that callers must analyze again after the grid or terrain changes).
5. Combined report. A `[Flags]` enum `ZoneCellProblem` with the values None = 0, Undersized = 1, NoRoadAccess = 2, OutsideTerrain = 4, Underwater = 8, TooSteep = 16. `ZoneCellReportAnalyzer.Analyze(ZoneGrid grid, ZoneSizeRules sizeRules, ZoneRoadRules roadRules, RoadGraph roads, TerrainSurface surface, WaterSettings water, ZoneTerrainRules terrainRules)` returns a `ZoneCellReport` with: `GetProblems(x, z)` (ALL problems of a cell as flags; an empty cell has `None` and is not painted), `IsPainted(x, z)`, `IsDevelopable(x, z)` (painted and no problem), `DevelopableCellCount`, `GetDevelopableCells()` (row-major `ZoneCell` list) and `CountWithProblem(ZoneCellProblem)`. Build it by calling the existing analyzers from tasks 003 and 004 and the new terrain analyzer; do not re-implement their logic. Row-major, deterministic, no recursion, no `System.Random`.
6. Tests:
   - Evaluator: a valid flat cell; a cell with one corner below sea level is `Underwater`; a cell exactly at sea level is not underwater; a cell tilted exactly to `MaxSlope` is valid and slightly steeper is `TooSteep` (binary-exact ramp fixtures: heights in multiples of 0.25, cell size 1 or 2); a diagonal tilt (the gradient formula gives the true plane slope); `OutsideTerrain` for a cell whose center is outside; a cell half outside whose center is inside (clamped corners, no exception); precedence when several conditions apply.
   - Non-binary fixture: terrain cell size 0.1 and zone cell size 0.3, origins at odd offsets.
   - Grid far from the terrain (origin around 1e12 and around -1e12): every painted cell is `OutsideTerrain`, no exception.
   - `ZoneTerrainMap`: painted-only evaluation, counts add up to the painted count, out-of-range coordinates throw, determinism (same input twice gives identical results).
   - Combined report: each single problem alone; several problems at once (flags combine); a fully valid cell is developable; undersized is reported together with the other problems; the report agrees with the 004 `ZoneDevelopabilityMap` for size and road access on a shared fixture; `DevelopableCellCount` equals the length of `GetDevelopableCells()`; `CountWithProblem` for each flag; validation of every public argument.
   - A seeded fuzz test (`DeterministicRandom`): random small heightmaps, random grids and brush strokes, random roads, comparing the combined report with a brute-force reference that recomputes every definition independently (skip a cell when any decision is within 1e-9 of a threshold).
   - A DIAGNOSTIC test (assert only that the counts add up and are repeatable): on the terrain of seed 12345, generator version 1, `TerrainSettings.Default`, Small size through `TerrainGenerator` and the default `WorldSizeTable`, with `TerrainSurface.Centered(heightmap, 1.0, 10.0)`, `WaterSettings.Default`, a zone grid covering the terrain with cell size 1.0 fully painted with zone 1, and `ZoneTerrainRules.Default`, count how many cells are `Valid`, `Underwater`, `TooSteep` and `OutsideTerrain`. Write the counts to the test output and record them in `docs/PROGRESS.md`, noting whether the placeholder slope limit rejects anything on this terrain.

## Definition of done
- Every verification step in `_RULES.md` passes with real output; the test total increased; the seed 12345 diagnostic line printed by the older road test is unchanged.
- `docs/PROGRESS.md` updated by append only; TODO.md "Terrain validation" checked.

## Stop conditions
- Stop and report when complete and verified.
- Do not implement building development or any scene code in this task.
- If DESIGN.md requires a different suitability rule than the one above, stop and report instead of guessing.

## Commit
`P1-4f: zone terrain suitability and combined cell report` (final commit; one commit per numbered item before it).
