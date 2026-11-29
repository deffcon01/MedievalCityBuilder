using System;
using System.Collections.Generic;
using MedievalCityBuilder.Zoning;
using Xunit;

namespace MedievalCityBuilder.Tests
{
    public class ZoneSizeRulesTests
    {
        [Fact]
        public void Constructor_DefaultMinSizeMustBeAtLeastOne()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new ZoneSizeRules(0));
            Assert.Throws<ArgumentOutOfRangeException>(() => new ZoneSizeRules(-1));
        }

        [Fact]
        public void Constructor_OverrideMustBeAtLeastOne()
        {
            var overrides = new Dictionary<int, int> { { 1, 0 } };
            var ex = Assert.Throws<ArgumentOutOfRangeException>(() => new ZoneSizeRules(4, overrides));
            Assert.Equal("overrides", ex.ParamName);
        }

        [Fact]
        public void Constructor_OverrideForNoneThrows()
        {
            var overrides = new Dictionary<int, int> { { 0, 5 } };
            var ex = Assert.Throws<ArgumentException>(() => new ZoneSizeRules(4, overrides));
            Assert.Contains("None", ex.Message);
        }

        [Fact]
        public void GetMinSize_NoneReturnsZero()
        {
            var rules = new ZoneSizeRules(4);
            Assert.Equal(0, rules.GetMinSize(ZoneTypeId.None));
        }

        [Fact]
        public void GetMinSize_DefaultAppliedWhenNoOverride()
        {
            var rules = new ZoneSizeRules(4);
            Assert.Equal(4, rules.GetMinSize(new ZoneTypeId(1)));
            Assert.Equal(4, rules.GetMinSize(new ZoneTypeId(99)));
        }

        [Fact]
        public void GetMinSize_OverrideBeatsDefault()
        {
            var overrides = new Dictionary<int, int> { { 1, 10 }, { 2, 2 } };
            var rules = new ZoneSizeRules(4, overrides);
            Assert.Equal(10, rules.GetMinSize(new ZoneTypeId(1)));
            Assert.Equal(2, rules.GetMinSize(new ZoneTypeId(2)));
            Assert.Equal(4, rules.GetMinSize(new ZoneTypeId(3))); // default
        }

        [Fact]
        public void Default_RulesHasPlaceholderFour()
        {
            var rules = ZoneSizeRules.Default;
            Assert.Equal(4, rules.DefaultMinSize);
            Assert.Equal(4, rules.GetMinSize(new ZoneTypeId(1)));
        }

        [Fact]
        public void Overrides_AreStoredInSortedOrder()
        {
            var overrides = new Dictionary<int, int> { { 5, 10 }, { 2, 3 }, { 9, 1 } };
            var rules = new ZoneSizeRules(4, overrides);
            var keys = new List<int>(rules.Overrides.Keys);
            Assert.Equal(new[] { 2, 5, 9 }, keys);
        }

        [Fact]
        public void Deterministic_SameInputsGiveSameResults()
        {
            var overrides = new Dictionary<int, int> { { 3, 7 }, { 1, 5 } };
            var rules1 = new ZoneSizeRules(4, overrides);
            var rules2 = new ZoneSizeRules(4, overrides);

            for (int i = 1; i <= 10; i++)
            {
                Assert.Equal(rules1.GetMinSize(new ZoneTypeId(i)), rules2.GetMinSize(new ZoneTypeId(i)));
            }
        }
    }
}