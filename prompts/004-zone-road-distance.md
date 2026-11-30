# Task 004: Zone maximum distance from road, and the developability query

> **Read `prompts/_RULES.md` first and follow it. It overrides anything below that conflicts with it.**

## Objective
Implement the zoning rule that a painted zone cell is developable only if it is within a maximum distance of a road, and combine it with the minimum-size result from task 003 into one query: "which painted cells are currently developable?" Pure domain code. Do not build the development system itself.

## Read first
1. `AGENTS.md`, then `prompts/_RULES.md`
2. `DESIGN.md` section 5 "Zoning" (maximum distance from a valid path or road) and section 7 (development events)
3. `docs/PROGRESS.md`: the zone grid (P1-4a), the road graph (P1-3a) and minimum zone size (P1-4c) sections
4. `src/Roads/RoadGraph.cs` (`Nodes`, `Segments`, `GetNode`; a node without segments is NOT a road)
5. `src/Zoning/ZoneGrid.cs`, `ZoneSizeRules.cs`, `ZoneRegionAnalyzer.cs`, `ZoneRegionMap.cs` and their tests (copy the patterns, including immutability: never return an internal collection typed as a read-only interface; return a read-only wrapper or a copy)

## Allowed changes
- New files under `src/Zoning/` (pure C#) and new tests
- `docs/PROGRESS.md` (append-only), `TODO.md` ("Maximum distance from road/path" only)
- Do NOT change `ZoneGrid`, `ZoneRegistry`, `ZoneSizeRules`, the region classes, `RoadGraph` or any `src/Presentation` file.

## Requirements
1. `ZoneRoadRules`: immutable; a default maximum distance in WORLD units (finite, greater than 0; PLACEHOLDER default 6.0) and optional per-zone overrides (zone id to distance, each finite and greater than 0, no override for `ZoneTypeId.None`), stored in sorted order, exposed only through a read-only wrapper. `GetMaxDistance(ZoneTypeId)`. A static `Default` labeled PLACEHOLDER. Validate every argument.
2. Distance metric, documented in the class comment: straight-line (Euclidean, in the XZ plane) distance from the CENTER of a cell to the nearest point on any road SEGMENT (point-to-segment distance, including the endpoint regions and zero-length segments). Only segments count; a node without segments is not a road. The limit is inclusive: a cell exactly at the maximum distance has road access. Compare squared distances so no square root is needed.
3. `ZoneRoadAccessAnalyzer`: compute the per-cell access flags efficiently. For each segment visit only the cells inside the segment's bounding box expanded by the largest relevant maximum distance, and test those cells exactly. Clamp the index range in double space BEFORE casting to int (huge distances must not overflow). The cost must not be cells x segments for large inputs. Handle a graph with no segments (no cell has access) and grids that do not cover the roads.
4. `ZoneDevelopabilityMap`, produced by `ZoneDevelopabilityAnalyzer.Analyze(ZoneGrid grid, ZoneSizeRules sizeRules, ZoneRoadRules roadRules, RoadGraph roads)`: for every cell it reports `IsPainted`, `HasValidSize` (from `ZoneRegionAnalyzer`, task 003), `HasRoadAccess`, and `IsDevelopable` (painted AND valid size AND road access). It also exposes `DevelopableCellCount`, `GetDevelopableCells()` (row-major `ZoneCell` list), and `Get(x, z)` with the parameter name `"coordinates"` for out-of-range input. Task 005 will add terrain suitability as one more condition, so keep each condition as a separate flag. The map is a snapshot: document that callers must analyze again after the grid or the roads change.
5. Deterministic, iterative, no recursion, no `System.Random`.
6. Tests:
   - Point-to-segment distance cases: perpendicular foot inside the segment, nearest point at an endpoint, a zero-length segment, a diagonal segment; exactly at the limit (has access), just beyond the limit (no access).
   - Hand-built fixtures with binary-exact values AND a non-binary fixture (cell size 0.3 or 0.1, origin 0.1 or -0.3).
   - A cell adjacent to a road, several roads (nearest wins), no roads at all, a node without segments (no access), a road partly outside the grid, a very large maximum distance such as 1e12 (every cell near any road has access, no overflow, same result as a large finite limit), per-zone override beats the default.
   - Developability: painted but undersized is not developable; painted, valid size and near a road is developable; painted, valid size and far from roads is not; empty cells are never developable; `DevelopableCellCount` equals the length of `GetDevelopableCells()`.
   - Validation of every public argument; the immutability of the rules (a cast cannot change them); determinism (same input twice gives identical output).
   - Scale: 5,000 segments on a 128 by 128 grid and 20 segments on a 2,000 by 2,000 grid both finish quickly (no timing assertions).
   - A seeded fuzz test (`DeterministicRandom`): random small graphs and grids, comparing the analyzer with a brute-force reference that checks every cell against every segment using an independent point-to-segment formula. Skip a cell when its distance is within 1e-9 of the limit (floating-point ties).

## Definition of done
- Every verification step in `_RULES.md` passes with real output; the test total increased.
- `docs/PROGRESS.md` updated by append only; TODO.md "Maximum distance from road/path" checked.

## Stop conditions
- Stop and report when complete and verified.
- Do not implement building development, terrain suitability or any scene code in this task.
- If a distance definition other than straight-line seems required by DESIGN.md, stop and report instead of guessing.

## Commit
`P1-4e: zone road distance and developability query` (final commit; one commit per numbered item before it).
