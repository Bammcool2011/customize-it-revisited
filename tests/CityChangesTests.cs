using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading;
using CustomizeItRevisited.Core;
using Xunit;

namespace CustomizeItRevisited.Tests
{
    public class CityChangesTests
    {
        private sealed class Originals
        {
            private readonly Dictionary<string, decimal> _values = new Dictionary<string, decimal>(
                StringComparer.Ordinal);

            private static string Key(string building, string field)
            {
                return building.Length + ":" + building + "|" + field;
            }

            public Originals Add(string building, string field, decimal value)
            {
                _values[Key(building, field)] = value;
                return this;
            }

            public Originals RemoveBuilding(string building)
            {
                foreach (var key in _values.Keys.Where(k => k.StartsWith(building.Length + ":" + building + "|",
                             StringComparison.Ordinal)).ToList())
                    _values.Remove(key);
                return this;
            }

            public bool TryGet(string building, string field, out decimal value)
            {
                return _values.TryGetValue(Key(building, field), out value);
            }
        }

        private static OriginalLookup Lookup(Originals originals)
        {
            return originals.TryGet;
        }

        private static Originals FireHouse()
        {
            return new Originals()
                .Add("Fire House", "m_fireTruckCount", 10m)
                .Add("Fire House", "m_fireDepartmentRadius", 500m)
                .Add("Fire House", "m_fireDepartmentAccumulation", 100m)
                .Add("Fire House", "m_workPlaceCount0", 5m)
                .Add("Fire House", "m_constructionCost", 60000m)
                .Add("Fire House", "m_electricityConsumption", 90m);
        }

        [Fact]
        public void Set_stores_only_the_changed_value()
        {
            var originals = FireHouse();
            var city = new CityChanges();

            var result = city.Set("Fire House", "m_fireTruckCount", "12", Lookup(originals));

            Assert.True(result.Success);
            Assert.Equal(SetOutcome.Applied, result.Outcome);
            Assert.Equal(1, city.TotalChanges);
            Assert.True(city.TryGetChange("Fire House", "m_fireTruckCount", out var stored));
            Assert.Equal(12m, stored);
            Assert.Equal(12m, city.GetCurrent("Fire House", "m_fireTruckCount", 10m));
            Assert.Equal(5m, city.GetCurrent("Fire House", "m_workPlaceCount0", 5m));
            Assert.Equal(1, city.ChangedFieldCount("Fire House"));
        }

        [Fact]
        public void A_value_equal_to_the_original_is_not_stored()
        {
            var originals = FireHouse();
            var city = new CityChanges();

            var result = city.Set("Fire House", "m_fireTruckCount", "10", Lookup(originals));

            Assert.True(result.Success);
            Assert.Equal(SetOutcome.Unchanged, result.Outcome);
            Assert.Equal(0, city.TotalChanges);
            Assert.False(city.CanUndo);
        }

        [Fact]
        public void Setting_back_the_original_removes_the_change_and_can_be_undone()
        {
            var originals = FireHouse();
            var city = new CityChanges();
            city.Set("Fire House", "m_fireTruckCount", "12", Lookup(originals));

            var result = city.Set("Fire House", "m_fireTruckCount", "10", Lookup(originals));

            Assert.Equal(SetOutcome.Unchanged, result.Outcome);
            Assert.Equal(0, city.TotalChanges);
            Assert.True(city.CanUndo);
            Assert.True(city.Undo());
            Assert.True(city.TryGetChange("Fire House", "m_fireTruckCount", out var restored));
            Assert.Equal(12m, restored);
        }

        [Fact]
        public void Out_of_range_is_refused_with_the_range_and_changes_nothing()
        {
            var originals = FireHouse();
            var city = new CityChanges();

            var result = city.Set("Fire House", "m_fireDepartmentRadius", "50000.5", Lookup(originals));

            Assert.False(result.Success);
            Assert.Equal(SetOutcome.OutOfRange, result.Outcome);
            Assert.NotNull(result.Definition);
            Assert.Equal(0m, result.Definition.Min);
            Assert.Equal(50000m, result.Definition.Max);
            Assert.Equal(0m, result.Min);
            Assert.Equal(50000m, result.Max);
            Assert.Equal(0, city.TotalChanges);
            Assert.False(city.CanUndo);

            var negative = city.Set("Fire House", "m_fireTruckCount", "-1", Lookup(originals));
            Assert.Equal(SetOutcome.OutOfRange, negative.Outcome);
            Assert.Equal(0m, Catalog.Find("m_fireTruckCount").Min);
        }

        [Fact]
        public void Damaged_numbers_are_refused()
        {
            var originals = FireHouse();
            var city = new CityChanges();

            foreach (var text in new[] { "", "abc", "NaN", "Infinity", "1e5", "12,5", "999999999999999999999999999999999999" })
            {
                var result = city.Set("Fire House", "m_fireTruckCount", text, Lookup(originals));
                Assert.False(result.Success, text);
                Assert.Equal(SetOutcome.InvalidNumber, result.Outcome);
            }
            Assert.Equal(0, city.TotalChanges);
        }

        [Fact]
        public void Whole_fields_refuse_fractions_and_unknown_fields_are_refused()
        {
            var originals = FireHouse();
            var city = new CityChanges();

            var fraction = city.Set("Fire House", "m_fireTruckCount", "12.5", Lookup(originals));
            Assert.Equal(SetOutcome.NotWhole, fraction.Outcome);
            Assert.Equal(ParseError.NotWhole, fraction.Definition.TryParse("12.5", out _, out var error) ? ParseError.None : error);

            var unknown = city.Set("Fire House", "m_notAField", "1", Lookup(originals));
            Assert.Equal(SetOutcome.UnknownField, unknown.Outcome);
            Assert.Null(unknown.Definition);

            var missing = city.Set("Fire House", "m_rooms", "10", Lookup(originals));
            Assert.Equal(SetOutcome.NotOnBuilding, missing.Outcome);
            Assert.Equal(0, city.TotalChanges);
        }

        [Fact]
        public void Decimals_work_and_parse_in_invariant_culture()
        {
            var originals = FireHouse();
            var city = new CityChanges();

            var previous = Thread.CurrentThread.CurrentCulture;
            try
            {
                Thread.CurrentThread.CurrentCulture = new CultureInfo("de-DE");
                var result = city.Set("Fire House", "m_fireDepartmentRadius", "12345.5", Lookup(originals));
                Assert.Equal(SetOutcome.Applied, result.Outcome);
                Assert.True(city.TryGetChange("Fire House", "m_fireDepartmentRadius", out var stored));
                Assert.Equal(12345.5m, stored);
                Assert.Equal("12345.5", Catalog.Find("m_fireDepartmentRadius").Format(stored));

                var comma = city.Set("Fire House", "m_fireDepartmentRadius", "12345,5", Lookup(originals));
                Assert.Equal(SetOutcome.InvalidNumber, comma.Outcome);
            }
            finally
            {
                Thread.CurrentThread.CurrentCulture = previous;
            }
        }

        [Fact]
        public void Yes_no_values_are_stored_and_reset()
        {
            var originals = new Originals().Add("Water Pump", "m_useGroundWater", 0m);
            var city = new CityChanges();

            var result = city.Set("Water Pump", "m_useGroundWater", "true", Lookup(originals));
            Assert.Equal(SetOutcome.Applied, result.Outcome);
            Assert.True(city.TryGetChange("Water Pump", "m_useGroundWater", out var stored));
            Assert.Equal(1m, stored);

            var bad = city.Set("Water Pump", "m_useGroundWater", "maybe", Lookup(originals));
            Assert.Equal(SetOutcome.InvalidBoolean, bad.Outcome);

            var reset = city.Set("Water Pump", "m_useGroundWater", "false", Lookup(originals));
            Assert.Equal(SetOutcome.Unchanged, reset.Outcome);
            Assert.Equal(0, city.TotalChanges);
        }

        [Fact]
        public void Hotel_min_and_max_room_cost_stay_in_order()
        {
            var originals = new Originals()
                .Add("Hotel", "m_minRoomCost", 40m)
                .Add("Hotel", "m_maxRoomCost", 120m)
                .Add("Hotel", "m_rooms", 60m);
            var city = new CityChanges();

            var minTooHigh = city.Set("Hotel", "m_minRoomCost", "130", Lookup(originals));
            Assert.Equal(SetOutcome.RoomCostsOutOfOrder, minTooHigh.Outcome);
            Assert.False(minTooHigh.Success);
            Assert.Equal(0, city.TotalChanges);

            var maxTooLow = city.Set("Hotel", "m_maxRoomCost", "30", Lookup(originals));
            Assert.Equal(SetOutcome.RoomCostsOutOfOrder, maxTooLow.Outcome);

            Assert.Equal(SetOutcome.Applied, city.Set("Hotel", "m_minRoomCost", "60", Lookup(originals)).Outcome);
            Assert.Equal(SetOutcome.Applied, city.Set("Hotel", "m_maxRoomCost", "60", Lookup(originals)).Outcome);
            Assert.Equal(SetOutcome.RoomCostsOutOfOrder,
                city.Set("Hotel", "m_maxRoomCost", "59", Lookup(originals)).Outcome);
            Assert.Equal(SetOutcome.Applied, city.Set("Hotel", "m_maxRoomCost", "150", Lookup(originals)).Outcome);
            Assert.Equal(SetOutcome.Applied, city.Set("Hotel", "m_minRoomCost", "150", Lookup(originals)).Outcome);
            Assert.Equal(SetOutcome.RoomCostsOutOfOrder,
                city.Set("Hotel", "m_minRoomCost", "151", Lookup(originals)).Outcome);
        }

        [Fact]
        public void Undo_restores_one_step_at_a_time()
        {
            var originals = FireHouse();
            var city = new CityChanges();
            city.Set("Fire House", "m_fireTruckCount", "12", Lookup(originals));
            city.Set("Fire House", "m_workPlaceCount0", "8", Lookup(originals));
            city.Set("Other House", "m_fireTruckCount", "3", Lookup(new Originals()
                .Add("Other House", "m_fireTruckCount", 1m)));

            Assert.True(city.Undo());
            Assert.Equal(0, city.ChangedFieldCount("Other House"));
            Assert.Equal(2, city.ChangedFieldCount("Fire House"));
            Assert.True(city.Undo());
            Assert.Equal(1, city.ChangedFieldCount("Fire House"));
            Assert.True(city.CanUndo);
            Assert.True(city.Undo());
            Assert.Equal(0, city.TotalChanges);
            Assert.False(city.CanUndo);
            Assert.False(city.Undo());
        }

        [Fact]
        public void Reset_building_removes_all_its_changes_as_one_step()
        {
            var originals = FireHouse();
            var city = new CityChanges();
            city.Set("Fire House", "m_fireTruckCount", "12", Lookup(originals));
            city.Set("Fire House", "m_workPlaceCount0", "8", Lookup(originals));
            city.Set("Fire House", "m_constructionCost", "70000", Lookup(originals));

            Assert.True(city.ResetBuilding("Fire House"));
            Assert.Equal(0, city.TotalChanges);
            Assert.False(city.ResetBuilding("Fire House"));
            Assert.True(city.Undo());
            Assert.Equal(3, city.TotalChanges);

            Assert.True(city.ResetValue("Fire House", "m_workPlaceCount0"));
            Assert.Equal(2, city.TotalChanges);
            Assert.False(city.ResetValue("Fire House", "m_workPlaceCount0"));
            Assert.True(city.Undo());
            Assert.Equal(3, city.TotalChanges);
        }

        [Fact]
        public void Undo_after_a_building_asset_is_gone_does_not_crash()
        {
            var originals = FireHouse();
            var city = new CityChanges();
            city.Set("Fire House", "m_fireTruckCount", "12", Lookup(originals));
            originals.RemoveBuilding("Fire House");

            Assert.True(city.Undo());
            Assert.Equal(0, city.TotalChanges);
        }

        [Fact]
        public void Copy_copies_only_changed_values_and_paste_applies_what_the_building_has()
        {
            var originals = FireHouse();
            originals
                .Add("Fire Station", "m_fireTruckCount", 4m)
                .Add("Fire Station", "m_fireDepartmentRadius", 300m)
                .Add("Fire Station", "m_workPlaceCount0", 6m);
            var city = new CityChanges();
            city.Set("Fire House", "m_fireTruckCount", "12", Lookup(originals));
            city.Set("Fire House", "m_fireDepartmentRadius", "800", Lookup(originals));
            city.Set("Fire House", "m_constructionCost", "65000", Lookup(originals));

            var copied = city.Copy("Fire House");
            Assert.Equal(3, copied.Count);
            Assert.Equal("Fire House", copied.SourceBuilding);

            var paste = city.Paste("Fire Station", copied, Lookup(originals));

            Assert.Equal(2, paste.Applied);
            Assert.Equal(1, paste.Skipped);
            Assert.True(city.TryGetChange("Fire Station", "m_fireTruckCount", out var trucks));
            Assert.Equal(12m, trucks);
            Assert.True(city.TryGetChange("Fire Station", "m_fireDepartmentRadius", out var radius));
            Assert.Equal(800m, radius);
            Assert.False(city.TryGetChange("Fire Station", "m_constructionCost", out _));
            Assert.False(city.TryGetChange("Fire Station", "m_workPlaceCount0", out _));

            Assert.True(city.Undo());
            Assert.Equal(0, city.ChangedFieldCount("Fire Station"));
        }

        [Fact]
        public void Paste_is_one_undo_step_even_across_many_fields()
        {
            var originals = FireHouse();
            originals
                .Add("Fire Station", "m_fireTruckCount", 4m)
                .Add("Fire Station", "m_fireDepartmentRadius", 300m)
                .Add("Fire Station", "m_fireDepartmentAccumulation", 100m)
                .Add("Fire Station", "m_workPlaceCount0", 6m)
                .Add("Fire Station", "m_constructionCost", 12000m)
                .Add("Fire Station", "m_electricityConsumption", 40m);
            var city = new CityChanges();
            city.Set("Fire House", "m_fireTruckCount", "12", Lookup(originals));
            city.Set("Fire House", "m_fireDepartmentRadius", "800", Lookup(originals));
            city.Set("Fire House", "m_constructionCost", "65000", Lookup(originals));

            var paste = city.Paste("Fire Station", city.Copy("Fire House"), Lookup(originals));
            Assert.Equal(3, paste.Applied);
            Assert.Equal(3, city.ChangedFieldCount("Fire Station"));

            Assert.True(city.Undo());
            Assert.Equal(0, city.ChangedFieldCount("Fire Station"));
        }

        [Fact]
        public void Pasting_a_value_equal_to_the_destination_original_removes_its_change()
        {
            var originals = FireHouse();
            originals.Add("Fire Station", "m_fireTruckCount", 12m);
            var city = new CityChanges();
            city.Set("Fire House", "m_fireTruckCount", "12", Lookup(originals));
            city.Set("Fire Station", "m_fireTruckCount", "7", Lookup(originals));

            var paste = city.Paste("Fire Station", city.Copy("Fire House"), Lookup(originals));

            Assert.Equal(1, paste.Applied);
            Assert.Equal(0, paste.Skipped);
            Assert.Equal(1, city.TotalChanges);
            Assert.False(city.TryGetChange("Fire Station", "m_fireTruckCount", out _));
            Assert.True(city.Undo());
            Assert.True(city.TryGetChange("Fire Station", "m_fireTruckCount", out var restored));
            Assert.Equal(7m, restored);
        }

        [Fact]
        public void Pasting_onto_a_building_without_any_of_the_fields_skips_all_and_adds_no_undo_step()
        {
            var originals = FireHouse();
            originals.Add("Library", "m_libraryAccumulation", 100m);
            var city = new CityChanges();
            city.Set("Fire House", "m_fireTruckCount", "12", Lookup(originals));

            var paste = city.Paste("Library", city.Copy("Fire House"), Lookup(originals));

            Assert.Equal(0, paste.Applied);
            Assert.Equal(1, paste.Skipped);
            Assert.Equal(0, city.ChangedFieldCount("Library"));
            Assert.Equal(1, city.TotalChanges);
            Assert.True(city.Undo());
            Assert.Equal(0, city.TotalChanges);
            Assert.False(city.CanUndo);
        }

        [Fact]
        public void Paste_skips_a_room_cost_that_would_break_the_order()
        {
            var originals = new Originals()
                .Add("Hotel A", "m_minRoomCost", 40m)
                .Add("Hotel A", "m_maxRoomCost", 500m)
                .Add("Hotel B", "m_minRoomCost", 40m)
                .Add("Hotel B", "m_maxRoomCost", 120m);
            var city = new CityChanges();
            city.Set("Hotel A", "m_minRoomCost", "300", Lookup(originals));

            var paste = city.Paste("Hotel B", city.Copy("Hotel A"), Lookup(originals));

            Assert.Equal(0, paste.Applied);
            Assert.Equal(1, paste.Skipped);
            Assert.Equal(0, city.ChangedFieldCount("Hotel B"));
        }

        [Fact]
        public void Multiply_rounds_whole_values_and_is_one_undo_step()
        {
            var originals = FireHouse();
            originals.Add("Fire Station", "m_fireTruckCount", 5m)
                .Add("Fire Station", "m_fireDepartmentRadius", 40000m)
                .Add("Fire Station", "m_fireDepartmentAccumulation", 0m);
            var city = new CityChanges();

            var result = city.Multiply(new[] { "Fire House", "Fire Station" }, ValueCategory.Service, "1.5",
                Lookup(originals));

            Assert.True(result.Success);
            Assert.Equal(2, result.BuildingsChanged);
            Assert.True(city.TryGetChange("Fire House", "m_fireTruckCount", out var trucks));
            Assert.Equal(15m, trucks);
            Assert.True(city.TryGetChange("Fire House", "m_fireDepartmentAccumulation", out var acc));
            Assert.Equal(150m, acc);
            Assert.True(city.TryGetChange("Fire Station", "m_fireTruckCount", out var rounded));
            Assert.Equal(8m, rounded);
            Assert.True(city.TryGetChange("Fire Station", "m_fireDepartmentRadius", out var stationRadius));
            Assert.Equal(50000m, stationRadius);
            Assert.True(city.TryGetChange("Fire House", "m_fireDepartmentRadius", out var houseRadius));
            Assert.Equal(750m, houseRadius);
            Assert.False(city.TryGetChange("Fire Station", "m_fireDepartmentAccumulation", out _));

            Assert.True(city.Undo());
            Assert.Equal(0, city.TotalChanges);
            Assert.False(city.CanUndo);
        }

        [Fact]
        public void Multiply_clamps_a_radius_into_range()
        {
            var originals = FireHouse().Add("Fire Station", "m_fireDepartmentRadius", 40000m);
            var city = new CityChanges();
            city.Set("Fire Station", "m_fireDepartmentRadius", "40000", Lookup(originals));

            city.Multiply(new[] { "Fire Station" }, ValueCategory.Service, "2", Lookup(originals));

            Assert.True(city.TryGetChange("Fire Station", "m_fireDepartmentRadius", out var clamped));
            Assert.Equal(50000m, clamped);
        }

        [Fact]
        public void Multiply_never_lowers_an_original_above_the_range_when_raising_it()
        {
            var originals = new Originals()
                .Add("Hospital", "m_patientCapacity", 6000m)
                .Add("Hospital", "m_rooms", 0m)
                .Add("Hospital", "m_visitorCount", 6000m);
            var city = new CityChanges();

            var result = city.Multiply(new[] { "Hospital" }, ValueCategory.Service, "1.5", Lookup(originals));

            Assert.True(result.Success);
            Assert.Equal(0, result.FieldsChanged);
            Assert.Equal(0, result.BuildingsChanged);
            Assert.Equal(0, city.TotalChanges);
            Assert.False(city.CanUndo);
            Assert.Equal(6000m, city.GetCurrent("Hospital", "m_patientCapacity", 6000m));
            Assert.Equal(6000m, city.GetCurrent("Hospital", "m_visitorCount", 6000m));
        }

        [Fact]
        public void Multiply_moves_every_non_bool_field_only_in_the_factor_direction()
        {
            var factors = new[] { "2", "0.5", "1" };
            foreach (var definition in Catalog.All)
            {
                if (definition.IsBool)
                    continue;

                var originals = new List<decimal>
                {
                    definition.Min, definition.Max, Math.Max(0m, definition.Min) + 1m,
                    definition.Max + 1000m, Math.Min(0m, definition.Min) - 1000m,
                    definition.Min == 0m ? 0m : Math.Max(definition.Min - 1m, -1000000m),
                };
                foreach (var original in originals)
                {
                    foreach (var factorText in factors)
                    {
                        decimal factor;
                        Assert.True(Numbers.TryParse(factorText, out factor));
                        decimal current = original;
                        var city = new CityChanges();
                        var lookup = new Originals().Add("B", definition.Field, original);

                        city.Multiply(new[] { "B" }, ValueCategory.Service, factorText, Lookup(lookup));
                        city.Multiply(new[] { "B" }, ValueCategory.Workers, factorText, Lookup(lookup));
                        city.Multiply(new[] { "B" }, ValueCategory.Costs, factorText, Lookup(lookup));
                        city.Multiply(new[] { "B" }, ValueCategory.Utilities, factorText, Lookup(lookup));
                        city.Multiply(new[] { "B" }, ValueCategory.AreaEffects, factorText, Lookup(lookup));

                        decimal result = city.GetCurrent("B", definition.Field, original);
                        string context = definition.Field + " original=" + original + " factor=" + factorText;
                        if (factor > 1m)
                            Assert.True(result >= current, context + " lowered to " + result);
                        else if (factor < 1m)
                            Assert.True(result <= current, context + " raised to " + result);
                        Assert.True(result >= definition.Min || result == original, context + " below Min");
                        Assert.True(result <= definition.Max || result == original, context + " above Max");
                    }
                }
            }
        }

        [Fact]
        public void Multiply_of_a_category_with_no_values_adds_no_undo_step()
        {
            var originals = new Originals().Add("Library", "m_visitorCount", 100m);
            var city = new CityChanges();

            var result = city.Multiply(new[] { "Library" }, ValueCategory.Costs, "2", Lookup(originals));

            Assert.True(result.Success);
            Assert.Equal(0, result.BuildingsChanged);
            Assert.Equal(0, result.FieldsChanged);
            Assert.Equal(0, city.TotalChanges);
            Assert.False(city.CanUndo);
        }

        [Fact]
        public void Multiply_of_an_original_zero_stays_zero_and_is_not_a_change()
        {
            var originals = new Originals()
                .Add("Fire House", "m_fireDepartmentAccumulation", 0m)
                .Add("Fire House", "m_fireTruckCount", 0m)
                .Add("Hotel", "m_rooms", 0m);
            var city = new CityChanges();

            var result = city.Multiply(new[] { "Fire House", "Hotel" }, ValueCategory.Service, "2",
                Lookup(originals));

            Assert.Equal(0, result.BuildingsChanged);
            Assert.Equal(0, city.TotalChanges);
            Assert.False(city.CanUndo);
        }

        [Fact]
        public void Multiply_uses_the_current_value_when_one_is_already_changed()
        {
            var originals = FireHouse();
            var city = new CityChanges();
            city.Set("Fire House", "m_fireTruckCount", "20", Lookup(originals));

            city.Multiply(new[] { "Fire House" }, ValueCategory.Service, "2", Lookup(originals));

            Assert.True(city.TryGetChange("Fire House", "m_fireTruckCount", out var value));
            Assert.Equal(40m, value);
        }

        [Fact]
        public void Multiply_of_a_factor_of_one_reports_the_values_it_left_alone()
        {
            var originals = FireHouse();
            var city = new CityChanges();

            var result = city.Multiply(new[] { "Fire House" }, ValueCategory.Service, "1",
                Lookup(originals));

            Assert.Equal(0, result.FieldsChanged);
            Assert.Equal(0, result.BuildingsChanged);
            Assert.True(result.Skipped > 0);
            Assert.Equal(0, city.TotalChanges);
        }

        [Fact]
        public void Multiply_refuses_a_bad_factor_and_counts_repeated_buildings_once()
        {
            var originals = FireHouse();
            var city = new CityChanges();

            foreach (var factor in new[] { "", "abc", "NaN", "Infinity", "-1", "1e5" })
            {
                var result = city.Multiply(new[] { "Fire House" }, ValueCategory.Service, factor, Lookup(originals));
                Assert.False(result.Success, factor);
                Assert.Equal(MultiplyOutcome.InvalidFactor, result.Outcome);
            }
            Assert.False(city.CanUndo);

            var doubled = city.Multiply(new[] { "Fire House", "Fire House", "Fire House" }, ValueCategory.Service, "2",
                Lookup(originals));
            Assert.True(doubled.Success);
            Assert.True(city.TryGetChange("Fire House", "m_fireTruckCount", out var value));
            Assert.Equal(20m, value);
            Assert.Equal(1, doubled.BuildingsChanged);
        }

        [Fact]
        public void Multiply_leaves_a_building_without_the_category_alone()
        {
            var originals = FireHouse().Add("Library", "m_visitorCount", 100m);
            var city = new CityChanges();

            var result = city.Multiply(new[] { "Library" }, ValueCategory.Workers, "2", Lookup(originals));

            Assert.Equal(0, result.BuildingsChanged);
            Assert.Equal(0, city.TotalChanges);
            Assert.False(city.CanUndo);
        }

        [Fact]
        public void Multiply_of_cost_category_changes_only_costs()
        {
            var originals = FireHouse();
            var city = new CityChanges();

            city.Multiply(new[] { "Fire House" }, ValueCategory.Costs, "2", Lookup(originals));

            Assert.True(city.TryGetChange("Fire House", "m_constructionCost", out var cost));
            Assert.Equal(120000m, cost);
            Assert.Equal(1, city.TotalChanges);
        }

        [Fact]
        public void Multiply_back_to_the_original_removes_the_change_and_undo_restores_it()
        {
            var originals = new Originals().Add("Fire House", "m_fireTruckCount", 10m);
            var city = new CityChanges();
            city.Set("Fire House", "m_fireTruckCount", "20", Lookup(originals));

            city.Multiply(new[] { "Fire House" }, ValueCategory.Service, "0.5", Lookup(originals));

            Assert.Equal(0, city.TotalChanges);
            Assert.True(city.Undo());
            Assert.True(city.TryGetChange("Fire House", "m_fireTruckCount", out var restored));
            Assert.Equal(20m, restored);
        }

        [Fact]
        public void Setting_the_original_value_outside_the_catalog_range_is_still_unchanged()
        {
            var originals = new Originals().Add("Hotel", "m_rooms", 0m);
            var city = new CityChanges();

            var same = city.Set("Hotel", "m_rooms", "0", Lookup(originals));
            Assert.True(same.Success);
            Assert.Equal(SetOutcome.Unchanged, same.Outcome);
            Assert.Equal(0, city.TotalChanges);

            Assert.Equal(SetOutcome.Applied, city.Set("Hotel", "m_rooms", "5", Lookup(originals)).Outcome);
            var back = city.Set("Hotel", "m_rooms", "0", Lookup(originals));
            Assert.True(back.Success);
            Assert.Equal(SetOutcome.Unchanged, back.Outcome);
            Assert.Equal(0, city.TotalChanges);
        }

        [Fact]
        public void Paste_copies_yes_no_values()
        {
            var originals = new Originals()
                .Add("Water Pump A", "m_useGroundWater", 0m)
                .Add("Water Pump B", "m_useGroundWater", 0m);
            var city = new CityChanges();
            city.Set("Water Pump A", "m_useGroundWater", "true", Lookup(originals));

            var paste = city.Paste("Water Pump B", city.Copy("Water Pump A"), Lookup(originals));

            Assert.Equal(1, paste.Applied);
            Assert.Equal(0, paste.Skipped);
            Assert.True(city.TryGetChange("Water Pump B", "m_useGroundWater", out var ground));
            Assert.Equal(1m, ground);
            Assert.True(city.Undo());
            Assert.False(city.TryGetChange("Water Pump B", "m_useGroundWater", out _));
        }

        [Fact]
        public void Copy_of_a_building_with_no_changes_is_empty_and_paste_changes_nothing()
        {
            var originals = FireHouse().Add("Fire Station", "m_fireTruckCount", 4m);
            var city = new CityChanges();

            var copied = city.Copy("Fire House");
            Assert.Equal(0, copied.Count);

            var paste = city.Paste("Fire Station", copied, Lookup(originals));

            Assert.Equal(0, paste.Applied);
            Assert.Equal(0, paste.Skipped);
            Assert.False(paste.ChangedState);
            Assert.False(city.CanUndo);
        }
    }
}
