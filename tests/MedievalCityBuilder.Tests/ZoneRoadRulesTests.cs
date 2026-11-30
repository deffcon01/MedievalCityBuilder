using System;
using System.Collections.Generic;
using MedievalCityBuilder.Zoning;
using Xunit;

namespace MedievalCityBuilder.Tests
{
    public class ZoneRoadRulesTests
    {
        [Fact]
        public void Constructor_DefaultMaxDistanceMustBeFiniteAndPositive()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new ZoneRoadRules(0));
            Assert.Throws<ArgumentOutOfRangeException>(() => new ZoneRoadRules(-1));
            Assert.Throws<ArgumentOutOfRangeException>(() => new ZoneRoadRules(double.NaN));
            Assert.Throws<ArgumentOutOfRangeException>(() => new ZoneRoadRules(double.PositiveInfinity));
            Assert.Throws<ArgumentOutOfRangeException>(() => new ZoneRoadRules(double.NegativeInfinity));
        }

        [Fact]
        public void Constructor_OverrideMustBeFiniteAndPositive()
        {
            var overrides = new Dictionary<int, double> { { 1, 0 } };
            var ex = Assert.Throws<ArgumentOutOfRangeException>(() => new ZoneRoadRules(6.0, overrides));
            Assert.Equal("overrides", ex.ParamName);

            overrides = new Dictionary<int, double> { { 1, -1 } };
            ex = Assert.Throws<ArgumentOutOfRangeException>(() => new ZoneRoadRules(6.0, overrides));
            Assert.Equal("overrides", ex.ParamName);

            overrides = new Dictionary<int, double> { { 1, double.NaN } };
            ex = Assert.Throws<ArgumentOutOfRangeException>(() => new ZoneRoadRules(6.0, overrides));
            Assert.Equal("overrides", ex.ParamName);
        }

        [Fact]
        public void Constructor_OverrideForNoneThrows()
        {
            var overrides = new Dictionary<int, double> { { 0, 5.0 } };
            var ex = Assert.Throws<ArgumentException>(() => new ZoneRoadRules(6.0, overrides));
            Assert.Contains("None", ex.Message);
        }

        [Fact]
        public void GetMaxDistance_NoneReturnsZero()
        {
            var rules = new ZoneRoadRules(6.0);
            Assert.Equal(0, rules.GetMaxDistance(ZoneTypeId.None));
        }

        [Fact]
        public void GetMaxDistance_DefaultAppliedWhenNoOverride()
        {
            var rules = new ZoneRoadRules(6.0);
            Assert.Equal(6.0, rules.GetMaxDistance(new ZoneTypeId(1)));
            Assert.Equal(6.0, rules.GetMaxDistance(new ZoneTypeId(99)));
        }

        [Fact]
        public void GetMaxDistance_OverrideBeatsDefault()
        {
            var overrides = new Dictionary<int, double> { { 1, 10.0 }, { 2, 2.5 } };
            var rules = new ZoneRoadRules(6.0, overrides);
            Assert.Equal(10.0, rules.GetMaxDistance(new ZoneTypeId(1)));
            Assert.Equal(2.5, rules.GetMaxDistance(new ZoneTypeId(2)));
            Assert.Equal(6.0, rules.GetMaxDistance(new ZoneTypeId(3))); // default
        }

        [Fact]
        public void Default_RulesHasPlaceholderSix()
        {
            var rules = ZoneRoadRules.Default;
            Assert.Equal(6.0, rules.DefaultMaxDistance);
            Assert.Equal(6.0, rules.GetMaxDistance(new ZoneTypeId(1)));
        }

        [Fact]
        public void Overrides_AreStoredInSortedOrder()
        {
            var overrides = new Dictionary<int, double> { { 5, 10.0 }, { 2, 3.0 }, { 9, 1.0 } };
            var rules = new ZoneRoadRules(6.0, overrides);
            var keys = new List<int>(rules.Overrides.Keys);
            Assert.Equal(new[] { 2, 5, 9 }, keys);
        }

        [Fact]
        public void Overrides_CannotBeMutatedThroughCast()
        {
            var rules = new ZoneRoadRules(6.0, new Dictionary<int, double> { { 2, 9.0 } });

            if (rules.Overrides is IDictionary<int, double> asDictionary)
            {
                Assert.Throws<NotSupportedException>(() => asDictionary[3] = 7.0);
                Assert.Throws<NotSupportedException>(() => asDictionary.Remove(2));
            }

            Assert.Single(rules.Overrides);
            Assert.Equal(9.0, rules.GetMaxDistance(new ZoneTypeId(2)));
            Assert.Equal(6.0, rules.GetMaxDistance(new ZoneTypeId(3)));
        }

        [Fact]
        public void Deterministic_SameInputsGiveSameResults()
        {
            var overrides = new Dictionary<int, double> { { 3, 7.0 }, { 1, 5.0 } };
            var rules1 = new ZoneRoadRules(6.0, overrides);
            var rules2 = new ZoneRoadRules(6.0, overrides);

            for (int i = 1; i <= 10; i++)
            {
                Assert.Equal(rules1.GetMaxDistance(new ZoneTypeId(i)), rules2.GetMaxDistance(new ZoneTypeId(i)));
            }
        }
    }
}