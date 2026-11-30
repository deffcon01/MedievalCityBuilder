using System;
using System.Collections.Generic;
using MedievalCityBuilder.Roads;
using MedievalCityBuilder.Zoning;
using Xunit;

namespace MedievalCityBuilder.Tests
{
    public class ZoneDevelopabilityAnalyzerTests
    {
        private static ZoneRegistry CreateRegistry()
        {
            return ZoneRegistry.CreateStartingRegistry();
        }

        private static ZoneGrid CreateGrid(ZoneRegistry? registry = null, double minX = 0.0, double minZ = 0.0, double cellSize = 1.0, int cellsX = 10, int cellsZ = 10)
        {
            registry ??= CreateRegistry();
            return new ZoneGrid(registry, minX, minZ, cellSize, cellsX, cellsZ);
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

        private static RoadGraph CreateRoadGraph()
        {
            return new RoadGraph();
        }

        [Fact]
        public void Analyze_PaintedButUndersized_IsNotDevelopable()
        {
            var grid = CreateGrid();
            var roads = CreateRoadGraph();
            var n1 = roads.AddNode(0, 0);
            var n2 = roads.AddNode(0, 10);
            roads.AddSegment(n1, n2);

            // 3 cells (undersized, min is 4)
            PaintRect(grid, 0, 0, 1, 3, new ZoneTypeId(1));

            var sizeRules = new ZoneSizeRules(4);
            var roadRules = new ZoneRoadRules(10.0);

            var map = ZoneDevelopabilityAnalyzer.Analyze(grid, sizeRules, roadRules, roads);

            // Cell (0,0) is painted but undersized
            Assert.True(map.IsPainted(0, 0));
            Assert.False(map.HasValidSize(0, 0));
            Assert.True(map.HasRoadAccess(0, 0)); // Near road
            Assert.False(map.IsDevelopable(0, 0)); // Not developable due to undersized
        }

        [Fact]
        public void Analyze_PaintedValidSizeNearRoad_IsDevelopable()
        {
            var grid = CreateGrid();
            var roads = CreateRoadGraph();
            var n1 = roads.AddNode(0, 0);
            var n2 = roads.AddNode(0, 10);
            roads.AddSegment(n1, n2);

            // 4 cells (exactly at minimum)
            PaintRect(grid, 0, 0, 2, 2, new ZoneTypeId(1));

            var sizeRules = new ZoneSizeRules(4);
            var roadRules = new ZoneRoadRules(10.0);

            var map = ZoneDevelopabilityAnalyzer.Analyze(grid, sizeRules, roadRules, roads);

            // Cell (0,0) is painted, valid size, and near road
            Assert.True(map.IsPainted(0, 0));
            Assert.True(map.HasValidSize(0, 0));
            Assert.True(map.HasRoadAccess(0, 0));
            Assert.True(map.IsDevelopable(0, 0));
        }

        [Fact]
        public void Analyze_PaintedValidSizeFarFromRoad_IsNotDevelopable()
        {
            var grid = CreateGrid(minX: 0, minZ: 0, cellSize: 1.0, cellsX: 20, cellsZ: 10);
            var roads = CreateRoadGraph();
            var n1 = roads.AddNode(0, 0);
            var n2 = roads.AddNode(0, 10);
            roads.AddSegment(n1, n2);

            // 4 cells at x=10 (far from road at x=0, distance ~10.5)
            PaintRect(grid, 10, 0, 2, 2, new ZoneTypeId(1));

            var sizeRules = new ZoneSizeRules(4);
            var roadRules = new ZoneRoadRules(5.0); // max distance 5.0

            var map = ZoneDevelopabilityAnalyzer.Analyze(grid, sizeRules, roadRules, roads);

            // Cell (10,0) is painted, valid size, but far from road
            Assert.True(map.IsPainted(10, 0));
            Assert.True(map.HasValidSize(10, 0));
            Assert.False(map.HasRoadAccess(10, 0));
            Assert.False(map.IsDevelopable(10, 0));
        }

        [Fact]
        public void Analyze_EmptyCellsAreNeverDevelopable()
        {
            var grid = CreateGrid();
            var roads = CreateRoadGraph();
            var n1 = roads.AddNode(0, 0);
            var n2 = roads.AddNode(0, 10);
            roads.AddSegment(n1, n2);

            var sizeRules = new ZoneSizeRules(4);
            var roadRules = new ZoneRoadRules(10.0);

            var map = ZoneDevelopabilityAnalyzer.Analyze(grid, sizeRules, roadRules, roads);

            // Empty cell (0,0)
            Assert.False(map.IsPainted(0, 0));
            Assert.False(map.HasValidSize(0, 0));
            Assert.False(map.HasRoadAccess(0, 0));
            Assert.False(map.IsDevelopable(0, 0));
        }

        [Fact]
        public void Analyze_DevelopableCellCountEqualsGetDevelopableCellsLength()
        {
            var grid = CreateGrid();
            var roads = CreateRoadGraph();
            var n1 = roads.AddNode(0, 0);
            var n2 = roads.AddNode(0, 10);
            roads.AddSegment(n1, n2);

            // Two separate developable regions
            PaintRect(grid, 0, 0, 2, 2, new ZoneTypeId(1)); // 4 cells
            PaintRect(grid, 5, 5, 2, 2, new ZoneTypeId(1)); // 4 cells

            var sizeRules = new ZoneSizeRules(4);
            var roadRules = new ZoneRoadRules(10.0);

            var map = ZoneDevelopabilityAnalyzer.Analyze(grid, sizeRules, roadRules, roads);

            Assert.Equal(8, map.DevelopableCellCount);
            Assert.Equal(8, map.GetDevelopableCells().Count);
        }

        [Fact]
        public void Analyze_GetDevelopableCells_IsRowMajor()
        {
            var grid = CreateGrid();
            var roads = CreateRoadGraph();
            var n1 = roads.AddNode(0, 0);
            var n2 = roads.AddNode(0, 10);
            roads.AddSegment(n1, n2);

            // Paint in reverse row-major order
            PaintRect(grid, 5, 5, 2, 2, new ZoneTypeId(1)); // (5,5) to (6,6)
            PaintRect(grid, 0, 0, 2, 2, new ZoneTypeId(1)); // (0,0) to (1,1)

            var sizeRules = new ZoneSizeRules(4);
            var roadRules = new ZoneRoadRules(10.0);

            var map = ZoneDevelopabilityAnalyzer.Analyze(grid, sizeRules, roadRules, roads);

            var cells = map.GetDevelopableCells();
            Assert.Equal(8, cells.Count);

            // Should be in row-major: (0,0), (1,0), (0,1), (1,1), (5,5), (6,5), (5,6), (6,6)
            var expected = new[]
            {
                new ZoneCell(0, 0), new ZoneCell(1, 0),
                new ZoneCell(0, 1), new ZoneCell(1, 1),
                new ZoneCell(5, 5), new ZoneCell(6, 5),
                new ZoneCell(5, 6), new ZoneCell(6, 6)
            };

            for (int i = 0; i < expected.Length; i++)
            {
                Assert.Equal(expected[i], cells[i]);
            }
        }

        [Fact]
        public void Analyze_Get_OutOfRange_ThrowsWithParameterNameCoordinates()
        {
            var grid = CreateGrid(cellsX: 10, cellsZ: 10);
            var roads = CreateRoadGraph();
            var sizeRules = new ZoneSizeRules(4);
            var roadRules = new ZoneRoadRules(6.0);

            var map = ZoneDevelopabilityAnalyzer.Analyze(grid, sizeRules, roadRules, roads);

            var ex = Assert.Throws<ArgumentOutOfRangeException>(() => map.IsPainted(-1, 0));
            Assert.Equal("coordinates", ex.ParamName);

            ex = Assert.Throws<ArgumentOutOfRangeException>(() => map.HasValidSize(10, 0));
            Assert.Equal("coordinates", ex.ParamName);

            ex = Assert.Throws<ArgumentOutOfRangeException>(() => map.HasRoadAccess(0, -1));
            Assert.Equal("coordinates", ex.ParamName);

            ex = Assert.Throws<ArgumentOutOfRangeException>(() => map.IsDevelopable(0, 10));
            Assert.Equal("coordinates", ex.ParamName);
        }

        [Fact]
        public void Analyze_GridPropertyReturnsOriginalGrid()
        {
            var grid = CreateGrid();
            var roads = CreateRoadGraph();
            var n1 = roads.AddNode(0, 0);
            var n2 = roads.AddNode(0, 10);
            roads.AddSegment(n1, n2);

            var sizeRules = new ZoneSizeRules(4);
            var roadRules = new ZoneRoadRules(6.0);

            var map = ZoneDevelopabilityAnalyzer.Analyze(grid, sizeRules, roadRules, roads);

            Assert.Same(grid, map.Grid);
        }

        [Fact]
        public void Analyze_Validation_NullArguments()
        {
            var grid = CreateGrid();
            var roads = CreateRoadGraph();
            var sizeRules = new ZoneSizeRules(4);
            var roadRules = new ZoneRoadRules(6.0);

            Assert.Throws<ArgumentNullException>(() => ZoneDevelopabilityAnalyzer.Analyze(null!, sizeRules, roadRules, roads));
            Assert.Throws<ArgumentNullException>(() => ZoneDevelopabilityAnalyzer.Analyze(grid, null!, roadRules, roads));
            Assert.Throws<ArgumentNullException>(() => ZoneDevelopabilityAnalyzer.Analyze(grid, sizeRules, null!, roads));
            Assert.Throws<ArgumentNullException>(() => ZoneDevelopabilityAnalyzer.Analyze(grid, sizeRules, roadRules, null!));
        }

        [Fact]
        public void Analyze_Deterministic_SameInputsGiveIdenticalResults()
        {
            var grid1 = CreateGrid();
            var grid2 = CreateGrid();
            PaintRect(grid1, 0, 0, 3, 3, new ZoneTypeId(1));
            PaintRect(grid1, 5, 5, 2, 2, new ZoneTypeId(2));
            PaintRect(grid2, 0, 0, 3, 3, new ZoneTypeId(1));
            PaintRect(grid2, 5, 5, 2, 2, new ZoneTypeId(2));

            var roads1 = CreateRoadGraph();
            var n1 = roads1.AddNode(0, 0);
            var n2 = roads1.AddNode(0, 5);
            roads1.AddSegment(n1, n2);

            var roads2 = CreateRoadGraph();
            var m1 = roads2.AddNode(0, 0);
            var m2 = roads2.AddNode(0, 5);
            roads2.AddSegment(m1, m2);

            var sizeRules = new ZoneSizeRules(4, new Dictionary<int, int> { { 2, 6 } });
            var roadRules = new ZoneRoadRules(4.0, new Dictionary<int, double> { { 1, 8.0 } });

            var map1 = ZoneDevelopabilityAnalyzer.Analyze(grid1, sizeRules, roadRules, roads1);
            var map2 = ZoneDevelopabilityAnalyzer.Analyze(grid2, sizeRules, roadRules, roads2);

            Assert.Equal(map1.DevelopableCellCount, map2.DevelopableCellCount);
            Assert.Equal(map1.GetDevelopableCells().Count, map2.GetDevelopableCells().Count);

            var cells1 = map1.GetDevelopableCells();
            var cells2 = map2.GetDevelopableCells();
            for (int i = 0; i < cells1.Count; i++)
            {
                Assert.Equal(cells1[i], cells2[i]);
            }

            // Check all flags match
            for (int z = 0; z < grid1.CellsZ; z++)
            {
                for (int x = 0; x < grid1.CellsX; x++)
                {
                    Assert.Equal(map1.IsPainted(x, z), map2.IsPainted(x, z));
                    Assert.Equal(map1.HasValidSize(x, z), map2.HasValidSize(x, z));
                    Assert.Equal(map1.HasRoadAccess(x, z), map2.HasRoadAccess(x, z));
                    Assert.Equal(map1.IsDevelopable(x, z), map2.IsDevelopable(x, z));
                }
            }
        }

        [Fact]
        public void Analyze_MultipleZoneTypes_DifferentRulesApplied()
        {
            var grid = CreateGrid(minX: 0, minZ: 0, cellSize: 1.0, cellsX: 20, cellsZ: 10);
            var roads = CreateRoadGraph();
            var n1 = roads.AddNode(0, 0);
            var n2 = roads.AddNode(0, 10);
            roads.AddSegment(n1, n2);

            // Zone 1 at x=8 (distance 8.5), zone 2 at x=8 (distance 8.5)
            PaintRect(grid, 8, 0, 2, 2, new ZoneTypeId(1)); // 4 cells
            PaintRect(grid, 8, 5, 2, 2, new ZoneTypeId(2)); // 4 cells

            // Zone 1: max distance 10, min size 4
            // Zone 2: max distance 5, min size 4
            var sizeRules = new ZoneSizeRules(4);
            var roadRules = new ZoneRoadRules(10.0, new Dictionary<int, double> { { 2, 5.0 } });

            var map = ZoneDevelopabilityAnalyzer.Analyze(grid, sizeRules, roadRules, roads);

            // Zone 1 at distance 8.5 <= 10 -> developable
            Assert.True(map.IsDevelopable(8, 0));
            Assert.True(map.IsDevelopable(9, 0));
            Assert.True(map.IsDevelopable(8, 1));
            Assert.True(map.IsDevelopable(9, 1));

            // Zone 2 at distance 8.5 > 5 -> not developable (no road access)
            Assert.False(map.IsDevelopable(8, 5));
            Assert.False(map.IsDevelopable(9, 5));
            Assert.False(map.IsDevelopable(8, 6));
            Assert.False(map.IsDevelopable(9, 6));
        }

        [Fact]
        public void Analyze_NoRoads_NoDevelopableCells()
        {
            var grid = CreateGrid();
            var roads = CreateRoadGraph(); // No segments

            PaintRect(grid, 0, 0, 4, 4, new ZoneTypeId(1)); // 16 cells, valid size

            var sizeRules = new ZoneSizeRules(4);
            var roadRules = new ZoneRoadRules(100.0);

            var map = ZoneDevelopabilityAnalyzer.Analyze(grid, sizeRules, roadRules, roads);

            Assert.Equal(0, map.DevelopableCellCount);
            Assert.Empty(map.GetDevelopableCells());

            for (int z = 0; z < 4; z++)
            {
                for (int x = 0; x < 4; x++)
                {
                    Assert.True(map.IsPainted(x, z));
                    Assert.True(map.HasValidSize(x, z));
                    Assert.False(map.HasRoadAccess(x, z));
                    Assert.False(map.IsDevelopable(x, z));
                }
            }
        }

        [Fact]
        public void Analyze_NodeWithoutSegments_NoRoadAccess()
        {
            var grid = CreateGrid();
            var roads = CreateRoadGraph();
            roads.AddNode(5, 5); // Node but no segment

            PaintRect(grid, 5, 5, 4, 4, new ZoneTypeId(1));

            var sizeRules = new ZoneSizeRules(4);
            var roadRules = new ZoneRoadRules(100.0);

            var map = ZoneDevelopabilityAnalyzer.Analyze(grid, sizeRules, roadRules, roads);

            Assert.Equal(0, map.DevelopableCellCount);
            Assert.False(map.HasRoadAccess(5, 5));
            Assert.False(map.IsDevelopable(5, 5));
        }

        [Fact]
        public void Analyze_RoadPartlyOutsideGrid_HandlesCorrectly()
        {
            var grid = CreateGrid(minX: 0, minZ: 0, cellSize: 1.0, cellsX: 10, cellsZ: 10);
            var roads = CreateRoadGraph();
            var n1 = roads.AddNode(-5, 5);
            var n2 = roads.AddNode(15, 5);
            roads.AddSegment(n1, n2);

            PaintRect(grid, 5, 5, 2, 2, new ZoneTypeId(1));

            var sizeRules = new ZoneSizeRules(4);
            var roadRules = new ZoneRoadRules(2.0);

            var map = ZoneDevelopabilityAnalyzer.Analyze(grid, sizeRules, roadRules, roads);

            // Cells at (5,5), (6,5), (5,6), (6,6) should be near the road
            Assert.True(map.HasRoadAccess(5, 5));
            Assert.True(map.IsDevelopable(5, 5));
        }
    }
}