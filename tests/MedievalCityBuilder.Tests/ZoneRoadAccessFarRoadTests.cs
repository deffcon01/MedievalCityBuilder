using System;
using MedievalCityBuilder.Roads;
using MedievalCityBuilder.Zoning;
using Xunit;

namespace MedievalCityBuilder.Tests
{
    public class ZoneRoadAccessFarRoadTests
    {
        private static ZoneGrid FullGrid()
        {
            var grid = new ZoneGrid(ZoneRegistry.CreateStartingRegistry(), -5.0, -5.0, 1.0, 10, 10);
            grid.Paint(0.0, 0.0, 100.0, new ZoneTypeId(1));
            return grid;
        }

        private static RoadGraph Road(double x1, double z1, double x2, double z2)
        {
            var graph = new RoadGraph();
            var a = graph.AddNode(x1, z1);
            var b = graph.AddNode(x2, z2);
            graph.AddSegment(a, b);
            return graph;
        }

        [Theory]
        [InlineData(1e12, 0.0, 1e12 + 10.0, 0.0)]
        [InlineData(-1e12, 0.0, -1e12 - 10.0, 0.0)]
        [InlineData(0.0, 1e12, 10.0, 1e12)]
        [InlineData(0.0, -1e12, 10.0, -1e12)]
        [InlineData(1e300, 1e300, 1e300, 1e299)]
        public void FarRoad_GivesNoAccess_AndDoesNotThrow(double x1, double z1, double x2, double z2)
        {
            var access = ZoneRoadAccessAnalyzer.Analyze(FullGrid(), ZoneRoadRules.Default, Road(x1, z1, x2, z2));
            Assert.Equal(100, access.Length);
            Assert.DoesNotContain(true, access);
        }

        [Fact]
        public void FarRoad_WithHugeMaxDistance_GivesAccessToEveryPaintedCell()
        {
            var rules = new ZoneRoadRules(1e15);
            var access = ZoneRoadAccessAnalyzer.Analyze(FullGrid(), rules, Road(1e12, 0.0, 1e12 + 10.0, 0.0));
            Assert.DoesNotContain(false, access);
        }

        [Fact]
        public void NearRoad_StillGivesAccess_Control()
        {
            var access = ZoneRoadAccessAnalyzer.Analyze(FullGrid(), ZoneRoadRules.Default, Road(-5.0, 0.0, 5.0, 0.0));
            Assert.DoesNotContain(false, access);
        }
    }
}
