using System;
using CustomizeItRevisited.Core;
using Xunit;

namespace CustomizeItRevisited.Tests
{
    public class UnitShortfallTests
    {
        [Theory]
        [InlineData(0, 0)]
        [InlineData(1, 1)]
        [InlineData(5, 1)]
        [InlineData(6, 2)]
        [InlineData(12, 3)]
        public void People_convert_to_city_units_by_fives_rounded_up(int people, int units)
        {
            Assert.Equal(units, UnitShortfall.UnitsForPeople(people));
        }

        [Fact]
        public void Plan_adds_only_the_shortfall_of_each_kind()
        {
            var needed = new UnitCounts(0, 3, 4, 2, 6);
            var existing = new UnitCounts(0, 1, 4, 5, 2);

            var result = UnitShortfall.Plan(needed, existing, 100000);

            Assert.False(result.StoppedForPool);
            Assert.Equal(2, result.Shortfall.Work);
            Assert.Equal(0, result.Shortfall.Visit);
            Assert.Equal(0, result.Shortfall.Student);
            Assert.Equal(4, result.Shortfall.Hotel);
            Assert.Equal(6, result.Add.Total);
            Assert.Equal(0, result.Add.Home);
            Assert.Equal(2, result.Add.Work);
            Assert.Equal(4, result.Add.Hotel);
            Assert.Equal(99994, result.RemainingFreeUnits);
        }

        [Fact]
        public void Plan_adds_nothing_when_the_value_is_lowered()
        {
            var needed = new UnitCounts(0, 1, 2, 0, 3);
            var existing = new UnitCounts(0, 5, 9, 4, 10);

            var result = UnitShortfall.Plan(needed, existing, 100000);

            Assert.False(result.StoppedForPool);
            Assert.Equal(0, result.Shortfall.Total);
            Assert.Equal(0, result.Add.Total);
            Assert.Equal(100000, result.RemainingFreeUnits);
        }

        [Fact]
        public void Plan_adds_nothing_when_nothing_is_needed()
        {
            var result = UnitShortfall.Plan(UnitCounts.None, UnitCounts.None, 0);

            Assert.False(result.StoppedForPool);
            Assert.Equal(0, result.Add.Total);
        }

        [Fact]
        public void Plan_stops_before_the_city_pool_falls_below_the_reserve()
        {
            var needed = new UnitCounts(0, 10, 0, 0, 0);
            var existing = new UnitCounts(0, 0, 0, 0, 0);
            int freeAtLimit = UnitShortfall.PoolReserve + needed.Total;

            var below = UnitShortfall.Plan(needed, existing, freeAtLimit - 1);
            Assert.True(below.StoppedForPool);
            Assert.Equal(0, below.Add.Total);
            Assert.Equal(10, below.Shortfall.Work);
            Assert.Equal(freeAtLimit - 1, below.RemainingFreeUnits);

            var exact = UnitShortfall.Plan(needed, existing, freeAtLimit);
            Assert.False(exact.StoppedForPool);
            Assert.Equal(10, exact.Add.Work);
            Assert.Equal(UnitShortfall.PoolReserve, exact.RemainingFreeUnits);
        }

        [Fact]
        public void City_pool_reserve_is_five_percent_of_the_capacity()
        {
            Assert.Equal(524288, UnitShortfall.CityPoolCapacity);
            Assert.Equal(26215, UnitShortfall.PoolReserve);
        }
    }
}
