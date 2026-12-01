using System;
using System.Collections.Generic;
using MedievalCityBuilder.Roads;

namespace MedievalCityBuilder.Zoning
{
    /// <summary>
    /// Analyzes zone developability by combining painted status, minimum size validity,
    /// and road access into a single developability map.
    /// </summary>
    public static class ZoneDevelopabilityAnalyzer
    {
        /// <summary>
        /// Analyzes the zone grid and produces a developability map.
        /// Combines: painted status, minimum size validity (from ZoneRegionAnalyzer),
        /// and road access (from ZoneRoadAccessAnalyzer).
        /// A cell is developable only if it is painted AND has valid size AND has road access.
        /// </summary>
        /// <param name="grid">Zone grid to analyze.</param>
        /// <param name="sizeRules">Minimum size rules for zones.</param>
        /// <param name="roadRules">Maximum distance rules for road access.</param>
        /// <param name="roads">Road graph to check against.</param>
        /// <returns>ZoneDevelopabilityMap with per-cell flags and query helpers.</returns>
        /// <exception cref="ArgumentNullException">Any argument is null.</exception>
        public static ZoneDevelopabilityMap Analyze(
            ZoneGrid grid,
            ZoneSizeRules sizeRules,
            ZoneRoadRules roadRules,
            RoadGraph roads)
        {
            if (grid == null)
                throw new ArgumentNullException(nameof(grid));
            if (sizeRules == null)
                throw new ArgumentNullException(nameof(sizeRules));
            if (roadRules == null)
                throw new ArgumentNullException(nameof(roadRules));
            if (roads == null)
                throw new ArgumentNullException(nameof(roads));

            int cellsX = grid.CellsX;
            int cellsZ = grid.CellsZ;
            int totalCells = cellsX * cellsZ;

            // Get painted status from grid
            var rawCells = grid.GetRawCells();
            var isPainted = new bool[totalCells];
            for (int i = 0; i < totalCells; i++)
            {
                isPainted[i] = rawCells[i] != 0;
            }

            // Get valid size from ZoneRegionAnalyzer
            var regionMap = ZoneRegionAnalyzer.Analyze(grid, sizeRules);
            var hasValidSize = new bool[totalCells];
            for (int z = 0; z < cellsZ; z++)
            {
                for (int x = 0; x < cellsX; x++)
                {
                    int idx = z * cellsX + x;
                    hasValidSize[idx] = regionMap.IsCellInValidRegion(x, z);
                }
            }

            // Get road access from ZoneRoadAccessAnalyzer
            var hasRoadAccess = ZoneRoadAccessAnalyzer.Analyze(grid, roadRules, roads);

            // Combine: developable = painted AND valid size AND road access
            var isDevelopable = new bool[totalCells];
            var developableCells = new List<ZoneCell>();

            for (int z = 0; z < cellsZ; z++)
            {
                for (int x = 0; x < cellsX; x++)
                {
                    int idx = z * cellsX + x;
                    bool developable = isPainted[idx] && hasValidSize[idx] && hasRoadAccess[idx];
                    isDevelopable[idx] = developable;
                    if (developable)
                    {
                        developableCells.Add(new ZoneCell(x, z));
                    }
                }
            }

            return new ZoneDevelopabilityMap(
                grid,
                isPainted,
                hasValidSize,
                hasRoadAccess,
                isDevelopable,
                developableCells);
        }
    }
}