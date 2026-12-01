using System;
using System.Collections.Generic;
using MedievalCityBuilder.Roads;

namespace MedievalCityBuilder.Zoning
{
    /// <summary>
    /// Analyzes zone road access for a zone grid against a road graph.
    /// For each segment, visits only the cells inside the segment's bounding box
    /// expanded by the largest relevant maximum distance, and tests those cells exactly.
    /// Clamps the index range in double space BEFORE casting to int (huge distances
    /// must not overflow). The cost must not be cells x segments for large inputs.
    /// Handles a graph with no segments (no cell has access) and grids that do not
    /// cover the roads.
    /// </summary>
    public static class ZoneRoadAccessAnalyzer
    {
        /// <summary>
        /// Computes road access flags for all cells in the grid.
        /// </summary>
        /// <param name="grid">Zone grid to analyze.</param>
        /// <param name="roadRules">Maximum distance rules for zones.</param>
        /// <param name="roads">Road graph to check against.</param>
        /// <returns>Boolean array (flattened, row-major Z outer X inner) indicating road access per cell.</returns>
        /// <exception cref="ArgumentNullException">Any argument is null.</exception>
        public static bool[] Analyze(ZoneGrid grid, ZoneRoadRules roadRules, RoadGraph roads)
        {
            if (grid == null)
                throw new ArgumentNullException(nameof(grid));
            if (roadRules == null)
                throw new ArgumentNullException(nameof(roadRules));
            if (roads == null)
                throw new ArgumentNullException(nameof(roads));

            int cellsX = grid.CellsX;
            int cellsZ = grid.CellsZ;
            int totalCells = cellsX * cellsZ;

            // Result array: false = no road access, true = has road access
            var hasAccess = new bool[totalCells];

            // If there are no road segments, no cell has access
            if (roads.SegmentCount == 0)
            {
                return hasAccess;
            }

            // Find the largest relevant maximum distance across all painted zone types in the grid
            double largestMaxDistance = roadRules.DefaultMaxDistance;
            var rawCells = grid.GetRawCells();
            for (int i = 0; i < totalCells; i++)
            {
                int zoneVal = rawCells[i];
                if (zoneVal != 0)
                {
                    double maxDist = roadRules.GetMaxDistance(new ZoneTypeId(zoneVal));
                    if (maxDist > largestMaxDistance)
                        largestMaxDistance = maxDist;
                }
            }

            // Precompute squared largest distance for bounding box expansion
            double largestMaxDistSq = largestMaxDistance * largestMaxDistance;

            // For each segment, compute its expanded bounding box and test only those cells
            foreach (var segment in roads.Segments)
            {
                // Get segment endpoints
                var nodeA = roads.GetNode(segment.A);
                var nodeB = roads.GetNode(segment.B);

                double x1 = nodeA.X;
                double z1 = nodeA.Z;
                double x2 = nodeB.X;
                double z2 = nodeB.Z;

                // Compute segment bounding box expanded by largestMaxDistance
                double minX = Math.Min(x1, x2) - largestMaxDistance;
                double maxX = Math.Max(x1, x2) + largestMaxDistance;
                double minZ = Math.Min(z1, z2) - largestMaxDistance;
                double maxZ = Math.Max(z1, z2) + largestMaxDistance;

                // Convert to grid cell indices, clamping in double space BEFORE casting to int
                // Cell centers: MinX + (x + 0.5) * CellSize
                // We need: MinX + (x + 0.5) * CellSize >= minX  =>  x >= (minX - MinX) / CellSize - 0.5
                // And:     MinX + (x + 0.5) * CellSize <= maxX  =>  x <= (maxX - MinX) / CellSize - 0.5

                double cellSize = grid.CellSize;
                double gridMinX = grid.MinX;
                double gridMinZ = grid.MinZ;

                // Compute index ranges in double space, then clamp to int
                double fMinX = Math.Floor((minX - gridMinX) / cellSize - 0.5);
                double fMaxX = Math.Floor((maxX - gridMinX) / cellSize - 0.5);
                double fMinZ = Math.Floor((minZ - gridMinZ) / cellSize - 0.5);
                double fMaxZ = Math.Floor((maxZ - gridMinZ) / cellSize - 0.5);

                // Skip when the range lies entirely outside the grid, BEFORE any cast (huge doubles cast differently on x64 and ARM)
                if (fMaxX < 0.0 || fMinX > cellsX - 1.0 || fMaxZ < 0.0 || fMinZ > cellsZ - 1.0)
                    continue;

                // Clamp in double space BEFORE casting to int
                int minXIdx = (int)Math.Max(0.0, fMinX);
                int maxXIdx = (int)Math.Min(cellsX - 1.0, fMaxX);
                int minZIdx = (int)Math.Max(0.0, fMinZ);
                int maxZIdx = (int)Math.Min(cellsZ - 1.0, fMaxZ);

                // Skip if range is empty
                if (minXIdx > maxXIdx || minZIdx > maxZIdx)
                    continue;

                // Test each cell in the expanded bounding box
                for (int z = minZIdx; z <= maxZIdx; z++)
                {
                    double centerZ = grid.CellCenterZ(z);
                    double dz1 = centerZ - z1;
                    double dz2 = centerZ - z2;

                    for (int x = minXIdx; x <= maxXIdx; x++)
                    {
                        // Skip if already has access (optimization)
                        int idx = z * cellsX + x;
                        if (hasAccess[idx])
                            continue;

                        int zoneVal = rawCells[idx];
                        if (zoneVal == 0)
                            continue; // Empty cells don't need road access

                        double maxDist = roadRules.GetMaxDistance(new ZoneTypeId(zoneVal));
                        double maxDistSq = maxDist * maxDist;

                        double centerX = grid.CellCenterX(x);
                        double dx1 = centerX - x1;
                        double dx2 = centerX - x2;

                        // Point-to-segment squared distance
                        double distSq = PointToSegmentSquared(centerX, centerZ, x1, z1, x2, z2);

                        if (distSq <= maxDistSq)
                        {
                            hasAccess[idx] = true;
                        }
                    }
                }
            }

            return hasAccess;
        }

        /// <summary>
        /// Computes the squared distance from a point to a line segment in the XZ plane.
        /// Handles zero-length segments (distance to the single point).
        /// </summary>
        private static double PointToSegmentSquared(double px, double pz, double x1, double z1, double x2, double z2)
        {
            double dx = x2 - x1;
            double dz = z2 - z1;

            double lenSq = dx * dx + dz * dz;

            // Zero-length segment: distance to the single point
            if (lenSq == 0)
            {
                double dpx = px - x1;
                double dpz = pz - z1;
                return dpx * dpx + dpz * dpz;
            }

            // Project point onto line: t = ((p - a) . (b - a)) / |b - a|^2
            double t = ((px - x1) * dx + (pz - z1) * dz) / lenSq;

            // Clamp t to [0, 1] for segment
            if (t < 0)
            {
                // Closest to endpoint A
                double dpx = px - x1;
                double dpz = pz - z1;
                return dpx * dpx + dpz * dpz;
            }
            else if (t > 1)
            {
                // Closest to endpoint B
                double dpx = px - x2;
                double dpz = pz - z2;
                return dpx * dpx + dpz * dpz;
            }
            else
            {
                // Closest to interior point
                double projX = x1 + t * dx;
                double projZ = z1 + t * dz;
                double dpx = px - projX;
                double dpz = pz - projZ;
                return dpx * dpx + dpz * dpz;
            }
        }
    }
}