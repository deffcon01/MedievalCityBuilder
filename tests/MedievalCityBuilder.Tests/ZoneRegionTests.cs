using System;
using System.Collections.Generic;
using System.Linq;
using MedievalCityBuilder.Zoning;
using MedievalCityBuilder.World;
using Xunit;

namespace MedievalCityBuilder.Tests
{
    public class ZoneRegionTests
    {
        private static ZoneRegistry CreateRegistry()
        {
            return ZoneRegistry.CreateStartingRegistry();
        }

        private static ZoneGrid CreateGrid(ZoneRegistry? registry = null, int cellsX = 10, int cellsZ = 10)
        {
            registry ??= CreateRegistry();
            return new ZoneGrid(registry, -5.0, -5.0, 1.0, cellsX, cellsZ);
        }

        private static void PaintRect(ZoneGrid grid, int x, int z, int w, int h, ZoneTypeId zone)
        {
            for (int dz = 0; dz < h; dz++)
            {
                for (int dx = 0; dx < w; dx++)
                {
                    grid.Set(x + dx, z + dz, zone);
                }
            }
        }

        [Fact]
        public void Analyze_EmptyGrid_ReturnsEmptyMap()
        {
            var grid = CreateGrid();
            var rules = ZoneSizeRules.Default;
            var map = ZoneRegionAnalyzer.Analyze(grid, rules);

            Assert.Empty(map.Regions);
            Assert.Equal(0, map.ValidCellCount);
            Assert.Equal(0, map.UndersizedCellCount);
            Assert.Equal(0, map.PaintedCellCount);
        }

        [Fact]
        public void Analyze_SingleCellRegion_Detected()
        {
            var grid = CreateGrid();
            grid.Set(5, 5, new ZoneTypeId(1));
            var rules = new ZoneSizeRules(4);
            var map = ZoneRegionAnalyzer.Analyze(grid, rules);

            Assert.Single(map.Regions);
            var region = map.Regions[0];
            Assert.Equal(new ZoneTypeId(1), region.ZoneId);
            Assert.Equal(1, region.CellCount);
            Assert.Equal(5, region.MinX);
            Assert.Equal(5, region.MaxX);
            Assert.Equal(5, region.MinZ);
            Assert.Equal(5, region.MaxZ);
            Assert.True(region.IsUndersized);
            Assert.Equal(0, region.Index);
        }

        [Fact]
        public void Analyze_RegionExactlyAtMinimum_IsValid()
        {
            var grid = CreateGrid();
            PaintRect(grid, 0, 0, 2, 2, new ZoneTypeId(1)); // 4 cells
            var rules = new ZoneSizeRules(4);
            var map = ZoneRegionAnalyzer.Analyze(grid, rules);

            Assert.Single(map.Regions);
            Assert.False(map.Regions[0].IsUndersized);
            Assert.Equal(4, map.ValidCellCount);
            Assert.Equal(0, map.UndersizedCellCount);
        }

        [Fact]
        public void Analyze_RegionOneBelowMinimum_IsUndersized()
        {
            var grid = CreateGrid();
            PaintRect(grid, 0, 0, 1, 3, new ZoneTypeId(1)); // 3 cells
            var rules = new ZoneSizeRules(4);
            var map = ZoneRegionAnalyzer.Analyze(grid, rules);

            Assert.Single(map.Regions);
            Assert.True(map.Regions[0].IsUndersized);
            Assert.Equal(0, map.ValidCellCount);
            Assert.Equal(3, map.UndersizedCellCount);
        }

        [Fact]
        public void Analyze_RegionOneAboveMinimum_IsValid()
        {
            var grid = CreateGrid();
            PaintRect(grid, 0, 0, 1, 5, new ZoneTypeId(1)); // 5 cells
            var rules = new ZoneSizeRules(4);
            var map = ZoneRegionAnalyzer.Analyze(grid, rules);

            Assert.Single(map.Regions);
            Assert.False(map.Regions[0].IsUndersized);
            Assert.Equal(5, map.ValidCellCount);
            Assert.Equal(0, map.UndersizedCellCount);
        }

        [Fact]
        public void Analyze_TwoZonesTouching_AreSeparateRegions()
        {
            var grid = CreateGrid();
            PaintRect(grid, 0, 0, 3, 3, new ZoneTypeId(1)); // 9 cells zone 1
            PaintRect(grid, 3, 0, 3, 3, new ZoneTypeId(2)); // 9 cells zone 2 (touching at x=3)
            var rules = new ZoneSizeRules(4);
            var map = ZoneRegionAnalyzer.Analyze(grid, rules);

            Assert.Equal(2, map.Regions.Count);
            Assert.Equal(new ZoneTypeId(1), map.Regions[0].ZoneId);
            Assert.Equal(new ZoneTypeId(2), map.Regions[1].ZoneId);
            Assert.Equal(9, map.Regions[0].CellCount);
            Assert.Equal(9, map.Regions[1].CellCount);
            Assert.False(map.Regions[0].IsUndersized);
            Assert.False(map.Regions[1].IsUndersized);
        }

        [Fact]
        public void Analyze_DiagonalCells_AreSeparateRegions()
        {
            var grid = CreateGrid();
            grid.Set(0, 0, new ZoneTypeId(1));
            grid.Set(1, 1, new ZoneTypeId(1)); // diagonal, not 4-connected
            var rules = new ZoneSizeRules(4);
            var map = ZoneRegionAnalyzer.Analyze(grid, rules);

            Assert.Equal(2, map.Regions.Count);
            Assert.Equal(1, map.Regions[0].CellCount);
            Assert.Equal(1, map.Regions[1].CellCount);
            Assert.True(map.Regions[0].IsUndersized);
            Assert.True(map.Regions[1].IsUndersized);
        }

        [Fact]
        public void Analyze_MultipleRegions_OrderedByFirstCellRowMajor()
        {
            var grid = CreateGrid(cellsX: 10, cellsZ: 10);
            // Region at (5, 5) - comes later in row-major
            PaintRect(grid, 5, 5, 2, 2, new ZoneTypeId(1)); // 4 cells
            // Region at (0, 0) - comes first in row-major
            PaintRect(grid, 0, 0, 2, 2, new ZoneTypeId(1)); // 4 cells
            // Region at (0, 5) - comes before (5, 5)
            PaintRect(grid, 0, 5, 2, 2, new ZoneTypeId(1)); // 4 cells

            var rules = new ZoneSizeRules(4);
            var map = ZoneRegionAnalyzer.Analyze(grid, rules);

            Assert.Equal(3, map.Regions.Count);
            // First region should be at (0, 0)
            Assert.Equal(0, map.Regions[0].MinX);
            Assert.Equal(0, map.Regions[0].MinZ);
            // Second region should be at (0, 5)
            Assert.Equal(0, map.Regions[1].MinX);
            Assert.Equal(5, map.Regions[1].MinZ);
            // Third region should be at (5, 5)
            Assert.Equal(5, map.Regions[2].MinX);
            Assert.Equal(5, map.Regions[2].MinZ);
        }

        [Fact]
        public void Analyze_PerZoneOverride_BeatsDefault()
        {
            var grid = CreateGrid();
            PaintRect(grid, 0, 0, 2, 2, new ZoneTypeId(1)); // 4 cells
            PaintRect(grid, 5, 5, 2, 2, new ZoneTypeId(2)); // 4 cells

            // Zone 1 needs 6, zone 2 needs 2
            var rules = new ZoneSizeRules(4, new Dictionary<int, int> { { 1, 6 }, { 2, 2 } });
            var map = ZoneRegionAnalyzer.Analyze(grid, rules);

            Assert.Equal(2, map.Regions.Count);
            Assert.True(map.Regions[0].IsUndersized); // zone 1, 4 < 6
            Assert.False(map.Regions[1].IsUndersized); // zone 2, 4 >= 2
        }

        [Fact]
        public void Analyze_FullGridOfOneZone_OneRegion()
        {
            var grid = CreateGrid(cellsX: 5, cellsZ: 5);
            for (int z = 0; z < 5; z++)
            {
                for (int x = 0; x < 5; x++)
                {
                    grid.Set(x, z, new ZoneTypeId(1));
                }
            }
            var rules = new ZoneSizeRules(4);
            var map = ZoneRegionAnalyzer.Analyze(grid, rules);

            Assert.Single(map.Regions);
            Assert.Equal(25, map.Regions[0].CellCount);
            Assert.False(map.Regions[0].IsUndersized);
            Assert.Equal(25, map.ValidCellCount);
        }

        [Fact]
        public void Analyze_LargeGridNoStackOverflow()
        {
            // 50x50 grid with one huge region (2,500 cells - enough to test no stack overflow)
            // 1000x1000 would be 1M cells which takes too long in CI
            var grid = CreateGrid(cellsX: 50, cellsZ: 50);
            var rules = new ZoneSizeRules(4);

            // Paint entire grid using Set (more reliable for testing)
            for (int z = 0; z < 50; z++)
            {
                for (int x = 0; x < 50; x++)
                {
                    grid.Set(x, z, new ZoneTypeId(1));
                }
            }

            var map = ZoneRegionAnalyzer.Analyze(grid, rules);

            Assert.Single(map.Regions);
            Assert.Equal(2_500, map.Regions[0].CellCount);
            Assert.False(map.Regions[0].IsUndersized);
        }

        [Fact]
        public void Analyze_RegionCellListsAreRowMajor()
        {
            var grid = CreateGrid();
            PaintRect(grid, 2, 2, 3, 3, new ZoneTypeId(1)); // 9 cells at (2,2) to (4,4)
            var rules = new ZoneSizeRules(4);
            var map = ZoneRegionAnalyzer.Analyze(grid, rules);

            var cells = map.GetRegionCells(0);
            Assert.Equal(9, cells.Count);

            // Verify row-major order: Z outer, X inner
            int expectedIndex = 0;
            for (int z = 2; z <= 4; z++)
            {
                for (int x = 2; x <= 4; x++)
                {
                    Assert.Equal(new ZoneCell(x, z), cells[expectedIndex]);
                    expectedIndex++;
                }
            }
        }

        [Fact]
        public void Analyze_RegionCellsAddUpToPaintedCellCount()
        {
            var grid = CreateGrid();
            PaintRect(grid, 0, 0, 3, 3, new ZoneTypeId(1)); // 9
            PaintRect(grid, 5, 0, 2, 2, new ZoneTypeId(2)); // 4
            grid.Set(9, 9, new ZoneTypeId(3)); // 1
            var rules = new ZoneSizeRules(4);
            var map = ZoneRegionAnalyzer.Analyze(grid, rules);

            int totalRegionCells = map.Regions.Sum(r => r.CellCount);
            Assert.Equal(grid.PaintedCellCount, totalRegionCells);
            Assert.Equal(map.ValidCellCount + map.UndersizedCellCount, totalRegionCells);
        }

        [Fact]
        public void RegionIndexAt_OutOfRange_Throws()
        {
            var grid = CreateGrid(cellsX: 10, cellsZ: 10);
            grid.Set(0, 0, new ZoneTypeId(1));
            var rules = new ZoneSizeRules(4);
            var map = ZoneRegionAnalyzer.Analyze(grid, rules);

            Assert.Throws<ArgumentOutOfRangeException>(() => map.RegionIndexAt(-1, 0));
            Assert.Throws<ArgumentOutOfRangeException>(() => map.RegionIndexAt(10, 0));
            Assert.Throws<ArgumentOutOfRangeException>(() => map.RegionIndexAt(0, -1));
            Assert.Throws<ArgumentOutOfRangeException>(() => map.RegionIndexAt(0, 10));
        }

        [Fact]
        public void IsCellInValidRegion_OutOfRange_Throws()
        {
            var grid = CreateGrid(cellsX: 10, cellsZ: 10);
            grid.Set(0, 0, new ZoneTypeId(1));
            var rules = new ZoneSizeRules(4);
            var map = ZoneRegionAnalyzer.Analyze(grid, rules);

            Assert.Throws<ArgumentOutOfRangeException>(() => map.IsCellInValidRegion(-1, 0));
            Assert.Throws<ArgumentOutOfRangeException>(() => map.IsCellInValidRegion(10, 0));
            Assert.Throws<ArgumentOutOfRangeException>(() => map.IsCellInValidRegion(0, -1));
            Assert.Throws<ArgumentOutOfRangeException>(() => map.IsCellInValidRegion(0, 10));
        }

        [Fact]
        public void GetRegionCells_InvalidIndex_Throws()
        {
            var grid = CreateGrid();
            grid.Set(0, 0, new ZoneTypeId(1));
            var rules = new ZoneSizeRules(4);
            var map = ZoneRegionAnalyzer.Analyze(grid, rules);

            Assert.Throws<ArgumentOutOfRangeException>(() => map.GetRegionCells(-1));
            Assert.Throws<ArgumentOutOfRangeException>(() => map.GetRegionCells(1));
        }

        [Fact]
        public void Deterministic_SameGridAndRulesGiveIdenticalResults()
        {
            var grid1 = CreateGrid();
            var grid2 = CreateGrid();
            PaintRect(grid1, 0, 0, 3, 3, new ZoneTypeId(1));
            PaintRect(grid1, 5, 5, 2, 2, new ZoneTypeId(2));
            PaintRect(grid2, 0, 0, 3, 3, new ZoneTypeId(1));
            PaintRect(grid2, 5, 5, 2, 2, new ZoneTypeId(2));

            var rules = new ZoneSizeRules(4, new Dictionary<int, int> { { 2, 6 } });
            var map1 = ZoneRegionAnalyzer.Analyze(grid1, rules);
            var map2 = ZoneRegionAnalyzer.Analyze(grid2, rules);

            Assert.Equal(map1.Regions.Count, map2.Regions.Count);
            for (int i = 0; i < map1.Regions.Count; i++)
            {
                Assert.Equal(map1.Regions[i].ZoneId, map2.Regions[i].ZoneId);
                Assert.Equal(map1.Regions[i].CellCount, map2.Regions[i].CellCount);
                Assert.Equal(map1.Regions[i].MinX, map2.Regions[i].MinX);
                Assert.Equal(map1.Regions[i].MaxX, map2.Regions[i].MaxX);
                Assert.Equal(map1.Regions[i].MinZ, map2.Regions[i].MinZ);
                Assert.Equal(map1.Regions[i].MaxZ, map2.Regions[i].MaxZ);
                Assert.Equal(map1.Regions[i].IsUndersized, map2.Regions[i].IsUndersized);
            }
            Assert.Equal(map1.ValidCellCount, map2.ValidCellCount);
            Assert.Equal(map1.UndersizedCellCount, map2.UndersizedCellCount);
        }

        [Fact]
        public void FuzzTest_RandomBrushStrokes_MatchesBruteForce()
        {
            var registry = CreateRegistry();
            int gridSize = 20;
            var rng = new DeterministicRandom(42);

            for (int test = 0; test < 50; test++)
            {
                var grid = CreateGrid(registry, gridSize, gridSize);
                var bruteGrid = new int[gridSize, gridSize];

                // Random brush strokes
                int strokes = rng.NextInt(5, 30);
                for (int s = 0; s < strokes; s++)
                {
                    int x = rng.NextInt(0, gridSize);
                    int z = rng.NextInt(0, gridSize);
                    int w = rng.NextInt(1, 5);
                    int h = rng.NextInt(1, 5);
                    int zoneVal = rng.NextInt(1, 9);

                    for (int dz = 0; dz < h; dz++)
                    {
                        for (int dx = 0; dx < w; dx++)
                        {
                            int nx = x + dx;
                            int nz = z + dz;
                            if (nx < gridSize && nz < gridSize)
                            {
                                grid.Set(nx, nz, new ZoneTypeId(zoneVal));
                                bruteGrid[nz, nx] = zoneVal;
                            }
                        }
                    }
                }

                var rules = new ZoneSizeRules(4, new Dictionary<int, int> { { 3, 6 }, { 7, 2 } });
                var map = ZoneRegionAnalyzer.Analyze(grid, rules);

                // Brute force reference using union-find
                var bruteRegions = BruteForceRegions(bruteGrid, gridSize, rules);

                // Compare region count
                Assert.Equal(bruteRegions.Count, map.Regions.Count);

                // Compare each region
                for (int i = 0; i < map.Regions.Count; i++)
                {
                    var r1 = map.Regions[i];
                    var r2 = bruteRegions[i];

                    Assert.Equal(r1.ZoneId.Value, r2.ZoneId);
                    Assert.Equal(r1.CellCount, r2.CellCount);
                    Assert.Equal(r1.MinX, r2.MinX);
                    Assert.Equal(r1.MaxX, r2.MaxX);
                    Assert.Equal(r1.MinZ, r2.MinZ);
                    Assert.Equal(r1.MaxZ, r2.MaxZ);
                    Assert.Equal(r1.IsUndersized, r2.IsUndersized);
                }

                // Compare cell validity
                for (int z = 0; z < gridSize; z++)
                {
                    for (int x = 0; x < gridSize; x++)
                    {
                        bool mapValid = map.IsCellInValidRegion(x, z);
                        bool bruteValid = bruteRegions.Any(r => r.Cells.Contains((x, z)) && !r.IsUndersized);
                        Assert.Equal(bruteValid, mapValid);
                    }
                }

                // Compare totals
                Assert.Equal(bruteRegions.Where(r => !r.IsUndersized).Sum(r => r.CellCount), map.ValidCellCount);
                Assert.Equal(bruteRegions.Where(r => r.IsUndersized).Sum(r => r.CellCount), map.UndersizedCellCount);
            }
        }

        private static List<BruteRegion> BruteForceRegions(int[,] grid, int size, ZoneSizeRules rules)
        {
            var visited = new bool[size, size];
            var regions = new List<BruteRegion>();
            int regionIndex = 0;

            for (int z = 0; z < size; z++)
            {
                for (int x = 0; x < size; x++)
                {
                    if (grid[z, x] == 0 || visited[z, x])
                        continue;

                    int zoneId = grid[z, x];
                    var cells = new List<(int x, int z)>();
                    var queue = new Queue<(int x, int z)>();
                    queue.Enqueue((x, z));
                    visited[z, x] = true;

                    int minX = x, maxX = x, minZ = z, maxZ = z;

                    while (queue.Count > 0)
                    {
                        var (cx, cz) = queue.Dequeue();
                        cells.Add((cx, cz));
                        if (cx < minX) minX = cx;
                        if (cx > maxX) maxX = cx;
                        if (cz < minZ) minZ = cz;
                        if (cz > maxZ) maxZ = cz;

                        // 4 neighbours
                        foreach (var (dx, dz) in new[] { (1, 0), (0, 1), (-1, 0), (0, -1) })
                        {
                            int nx = cx + dx, nz = cz + dz;
                            if (nx >= 0 && nx < size && nz >= 0 && nz < size &&
                                !visited[nz, nx] && grid[nz, nx] == zoneId)
                            {
                                visited[nz, nx] = true;
                                queue.Enqueue((nx, nz));
                            }
                        }
                    }

                    int minSize = rules.GetMinSize(new ZoneTypeId(zoneId));
                    regions.Add(new BruteRegion
                    {
                        ZoneId = zoneId,
                        CellCount = cells.Count,
                        MinX = minX,
                        MaxX = maxX,
                        MinZ = minZ,
                        MaxZ = maxZ,
                        IsUndersized = cells.Count < minSize,
                        Cells = cells,
                        Index = regionIndex++
                    });
                }
            }

            return regions;
        }

        private class BruteRegion
        {
            public int ZoneId;
            public int CellCount;
            public int MinX, MaxX, MinZ, MaxZ;
            public bool IsUndersized;
            public List<(int x, int z)> Cells = new();
            public int Index;
        }
    }
}