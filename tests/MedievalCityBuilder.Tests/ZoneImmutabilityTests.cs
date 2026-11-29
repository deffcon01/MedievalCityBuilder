using System;
using System.Collections.Generic;
using MedievalCityBuilder.Zoning;
using Xunit;

namespace MedievalCityBuilder.Tests
{
    public class ZoneImmutabilityTests
    {
        [Fact]
        public void ZoneSizeRules_Overrides_CannotBeMutatedThroughCast()
        {
            var rules = new ZoneSizeRules(4, new Dictionary<int, int> { { 2, 9 } });

            if (rules.Overrides is IDictionary<int, int> asDictionary)
            {
                Assert.Throws<NotSupportedException>(() => asDictionary[3] = 7);
                Assert.Throws<NotSupportedException>(() => asDictionary.Remove(2));
            }

            Assert.Single(rules.Overrides);
            Assert.Equal(9, rules.GetMinSize(new ZoneTypeId(2)));
            Assert.Equal(4, rules.GetMinSize(new ZoneTypeId(3)));
        }

        [Fact]
        public void ZoneRegionMap_Regions_CannotBeMutatedThroughCast()
        {
            var grid = new ZoneGrid(ZoneRegistry.CreateStartingRegistry(), 0.0, 0.0, 1.0, 4, 4);
            grid.Set(0, 0, new ZoneTypeId(1));
            var map = ZoneRegionAnalyzer.Analyze(grid, ZoneSizeRules.Default);

            if (map.Regions is IList<ZoneRegion> asList)
            {
                Assert.Throws<NotSupportedException>(() => asList.Clear());
            }

            Assert.Single(map.Regions);
        }
    }
}
