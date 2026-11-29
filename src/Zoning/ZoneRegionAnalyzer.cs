using System;
using System.Collections.Generic;

namespace MedievalCityBuilder.Zoning
{
    /// <summary>
    /// Analyzes a ZoneGrid to find connected regions of the same zone type
    /// and flags regions that are smaller than their minimum size.
    /// This is a pure flagging operation; the grid is never modified.
    /// </summary>
    public static class ZoneRegionAnalyzer
    {
        /// <summary>
        /// Analyzes the grid and returns a ZoneRegionMap with all connected regions.
        /// Connected regions use 4-neighbour connectivity (diagonal cells are NOT connected).
        /// Regions are ordered by their first cell in a row-major scan (Z outer, X inner).
        /// Uses iterative flood fill (no recursion) to handle very large regions.
        /// </summary>
        /// <param name="grid">Zone grid to analyze.</param>
        /// <param name="rules">Minimum size rules for zone types.</param>
        /// <returns>ZoneRegionMap containing all regions and query helpers.</returns>
        /// <exception cref="ArgumentNullException">grid or rules is null.</exception>
        public static ZoneRegionMap Analyze(ZoneGrid grid, ZoneSizeRules rules)
        {
            if (grid == null)
                throw new ArgumentNullException(nameof(grid));
            if (rules == null)
                throw new ArgumentNullException(nameof(rules));

            int cellsX = grid.CellsX;
            int cellsZ = grid.CellsZ;
            int totalCells = cellsX * cellsZ;

            // Get raw cells ONCE to avoid repeated array copies
            int[] rawCells = new int[totalCells];
            var rawList = grid.GetRawCells();
            for (int i = 0; i < totalCells; i++)
            {
                rawCells[i] = rawList[i];
            }

            // Region index grid: -1 = empty/unassigned, >= 0 = region index
            int[] regionIndexGrid = new int[totalCells];
            Array.Fill(regionIndexGrid, -1);

            var regions = new List<ZoneRegion>();
            int regionIndex = 0;

            // 4-neighbour offsets: right, down, left, up (row-major order for consistency)
            var neighbors = new (int dx, int dz)[]
            {
                (1, 0),  // right (+X)
                (0, 1),  // down (+Z)
                (-1, 0), // left (-X)
                (0, -1)  // up (-Z)
            };

            // Row-major scan: Z outer, X inner
            for (int z = 0; z < cellsZ; z++)
            {
                for (int x = 0; x < cellsX; x++)
                {
                    int idx = z * cellsX + x;
                    ZoneTypeId zoneId = new ZoneTypeId(rawCells[idx]);

                    // Skip empty cells and already assigned cells
                    if (zoneId.IsNone || regionIndexGrid[idx] != -1)
                        continue;

                    // Start flood fill for a new region
                    var queue = new Queue<int>();
                    queue.Enqueue(idx);
                    regionIndexGrid[idx] = regionIndex;

                    int cellCount = 0;
                    int minX = x, maxX = x;
                    int minZ = z, maxZ = z;

                    while (queue.Count > 0)
                    {
                        int currentIdx = queue.Dequeue();
                        int currentX = currentIdx % cellsX;
                        int currentZ = currentIdx / cellsX;

                        cellCount++;
                        if (currentX < minX) minX = currentX;
                        if (currentX > maxX) maxX = currentX;
                        if (currentZ < minZ) minZ = currentZ;
                        if (currentZ > maxZ) maxZ = currentZ;

                        // Check 4 neighbours
                        foreach (var (dx, dz) in neighbors)
                        {
                            int nx = currentX + dx;
                            int nz = currentZ + dz;

                            if (nx < 0 || nx >= cellsX || nz < 0 || nz >= cellsZ)
                                continue;

                            int nIdx = nz * cellsX + nx;
                            if (regionIndexGrid[nIdx] != -1)
                                continue;

                            ZoneTypeId nZoneId = new ZoneTypeId(rawCells[nIdx]);
                            if (!nZoneId.IsNone && nZoneId.Value == zoneId.Value)
                            {
                                regionIndexGrid[nIdx] = regionIndex;
                                queue.Enqueue(nIdx);
                            }
                        }
                    }

                    // Determine if this region is undersized
                    int minSize = rules.GetMinSize(zoneId);
                    bool isUndersized = cellCount < minSize;

                    var region = new ZoneRegion(zoneId, cellCount, minX, maxX, minZ, maxZ, isUndersized, regionIndex);
                    regions.Add(region);
                    regionIndex++;
                }
            }

            // Count valid and undersized cells
            int validCellCount = 0;
            int undersizedCellCount = 0;
            foreach (var region in regions)
            {
                if (region.IsUndersized)
                    undersizedCellCount += region.CellCount;
                else
                    validCellCount += region.CellCount;
            }

            return new ZoneRegionMap(grid, rules, regions, regionIndexGrid, validCellCount, undersizedCellCount);
        }
    }
}