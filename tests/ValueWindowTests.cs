using System.Collections.Generic;
using CustomizeItRevisited.Core;
using Xunit;

namespace CustomizeItRevisited.Tests
{
    public class ValueWindowTests
    {
        private static ValueSnapshot Snap(string field, decimal original, decimal current, bool changed)
        {
            return new ValueSnapshot(field, original, current, changed);
        }

        private static SetResult Refuse(string field, string text)
        {
            var changes = new CityChanges();
            decimal original;
            ValueDefinition definition = Catalog.Find(field);
            Assert.NotNull(definition);
            original = definition.Min;
            return changes.Set("x", field, text, delegate(string building, string name, out decimal value)
            {
                value = original;
                return building == "x" && name == field;
            });
        }

        [Fact]
        public void groups_rows_in_category_order_and_skips_empty_categories()
        {
            var values = new List<ValueSnapshot>
            {
                Snap("m_waterConsumption", 60m, 60m, false),
                Snap("m_constructionCost", 60000m, 60000m, false),
                Snap("m_workPlaceCount0", 5m, 8m, true),
                Snap("m_fireTruckCount", 10m, 10m, false)
            };

            ValueList list = ValueWindow.Build(values, null);

            Assert.Equal(4, list.Groups.Count);
            Assert.Equal("Service", list.Groups[0].Title);
            Assert.Equal("Workers", list.Groups[1].Title);
            Assert.Equal("Costs", list.Groups[2].Title);
            Assert.Equal("Utilities", list.Groups[3].Title);
            Assert.Equal("m_fireTruckCount", list.Groups[0].Rows[0].Field);
            Assert.Equal("m_workPlaceCount0", list.Groups[1].Rows[0].Field);
            Assert.Equal("m_constructionCost", list.Groups[2].Rows[0].Field);
            Assert.Equal("m_waterConsumption", list.Groups[3].Rows[0].Field);
            Assert.Equal(1, list.ChangedCount);
            Assert.Equal("1 changed, applies to every building of this type in this city", list.Subtitle);
            Assert.Equal(8, list.Lines.Count);
        }

        [Fact]
        public void no_changes_subtitle_when_nothing_changed()
        {
            ValueList list = ValueWindow.Build(new[] { Snap("m_fireTruckCount", 10m, 10m, false) }, null);
            Assert.Equal("No changes", list.Subtitle);
        }

        [Fact]
        public void search_filters_by_label_case_insensitive_and_keeps_total_changed_count()
        {
            var values = new List<ValueSnapshot>
            {
                Snap("m_serviceRadius", 500m, 500m, false),
                Snap("m_constructionCost", 60000m, 70000m, true),
                Snap("m_fireDepartmentRadius", 500m, 500m, false)
            };

            ValueList list = ValueWindow.Build(values, "  RADIUS ");

            Assert.Single(list.Groups);
            Assert.Equal(2, list.Groups[0].Rows.Count);
            Assert.Equal("m_fireDepartmentRadius", list.Groups[0].Rows[0].Field);
            Assert.Equal("m_serviceRadius", list.Groups[0].Rows[1].Field);
            Assert.Equal(1, list.ChangedCount);
        }

        [Fact]
        public void empty_search_shows_exact_message()
        {
            ValueList list = ValueWindow.Build(new[] { Snap("m_fireTruckCount", 10m, 10m, false) }, "nope");
            Assert.False(list.HasLines);
            Assert.Equal("No value matches \"nope\"", list.EmptyMessage);
            Assert.Equal(0, list.VisibleLineCount(0f, 400f));
        }

        [Fact]
        public void hints_follow_mock_numbers_through_invariant_culture()
        {
            ValueDefinition radius = Catalog.Find("m_serviceRadius");
            ValueDefinition maintenance = Catalog.Find("m_maintenanceCost");
            ValueDefinition construction = Catalog.Find("m_constructionCost");
            ValueDefinition room = Catalog.Find("m_minRoomCost");
            ValueDefinition percent = Catalog.Find("m_percentageChanceElementaryEducation");
            ValueDefinition times = Catalog.Find("m_reduceLeaveCityProbability");
            ValueDefinition truck = Catalog.Find("m_fireTruckCount");

            Assert.Equal("0.00 km", ValueText.Hint(radius, 0m));
            Assert.Equal("8.00 km", ValueText.Hint(radius, 8000m));
            Assert.Equal("Covers the whole map", ValueText.Hint(radius, 17000m));
            Assert.Equal("Covers the whole map", ValueText.Hint(radius, 50000m));
            Assert.Equal("\u20A11,440 per week", ValueText.Hint(maintenance, 9000m));
            Assert.Equal("\u20A160,000", ValueText.Hint(construction, 60000m));
            Assert.Equal("\u20A140", ValueText.Hint(room, 40m));
            Assert.Equal("0.5 %", ValueText.Hint(percent, 0.5m));
            Assert.Equal("1.5 times", ValueText.Hint(times, 1.5m));
            Assert.Null(ValueText.Hint(truck, 10m));
        }

        [Fact]
        public void formats_original_grouped_and_current_plain()
        {
            ValueDefinition truck = Catalog.Find("m_fireTruckCount");
            ValueDefinition radius = Catalog.Find("m_serviceRadius");
            ValueDefinition boolDef = Catalog.Find("m_useGroundWater");

            Assert.Equal("50,000", ValueText.Original(truck, 50000m));
            Assert.Equal("50000", ValueText.Current(truck, 50000m));
            Assert.Equal("0.5", ValueText.Original(radius, 0.5m));
            Assert.Equal("0.5", ValueText.Current(radius, 0.5m));
            Assert.Equal("true", ValueText.Original(boolDef, 1m));
            Assert.Equal("false", ValueText.Current(boolDef, 0m));
        }

        [Fact]
        public void row_state_marks_changed_and_invalid_draft()
        {
            ValueDefinition def = Catalog.Find("m_serviceRadius");
            var row = new ValueRowState(def, 500m, 800m, true);
            Assert.True(row.Changed);
            Assert.True(row.ResetVisible);
            Assert.Equal("500", row.OriginalText);
            Assert.Equal("800", row.CurrentText);
            Assert.Equal("0.80 km", row.Hint);
            Assert.False(row.Invalid);

            ValueRowState bad = row.WithDraft("50000.1", "Enter a number from 0 to 50,000");
            Assert.True(bad.Invalid);
            Assert.Equal("50000.1", bad.CurrentText);
            Assert.Equal("Enter a number from 0 to 50,000", bad.Hint);
            Assert.Equal("0.80 km", bad.BaseHint);

            ValueRowState unchanged = new ValueRowState(def, 500m, 500m, false);
            Assert.False(unchanged.ResetVisible);
        }

        [Fact]
        public void refusal_text_for_set_outcomes_shows_range()
        {
            SetResult range = Refuse("m_fireTruckCount", "500");
            Assert.Equal(SetOutcome.OutOfRange, range.Outcome);
            Assert.Equal("Enter a number from 0 to 200", RefusalText.For(range));

            SetResult whole = Refuse("m_fireTruckCount", "1.5");
            Assert.Equal(SetOutcome.NotWhole, whole.Outcome);
            Assert.Equal("Enter a whole number from 0 to 200", RefusalText.For(whole));

            SetResult number = Refuse("m_fireTruckCount", "abc");
            Assert.Equal(SetOutcome.InvalidNumber, number.Outcome);
            Assert.Equal("Enter a number from 0 to 200", RefusalText.For(number));

            SetResult numberComma = Refuse("m_constructionCost", "50,000");
            Assert.Equal(SetOutcome.InvalidNumber, numberComma.Outcome);
            Assert.Equal("Enter a number from 0 to 10,000,000", RefusalText.For(numberComma));

            SetResult radius = Refuse("m_serviceRadius", "50000.1");
            Assert.Equal(SetOutcome.OutOfRange, radius.Outcome);
            Assert.Equal("Enter a number from 0 to 50,000", RefusalText.For(radius));

            SetResult boolResult = Refuse("m_useGroundWater", "maybe");
            Assert.Equal(SetOutcome.InvalidBoolean, boolResult.Outcome);
            Assert.Equal("Enter true or false", RefusalText.For(boolResult));

            SetResult ok = Refuse("m_fireTruckCount", "20");
            Assert.Equal(SetOutcome.Applied, ok.Outcome);
            Assert.Null(RefusalText.For(ok));
        }

        [Fact]
        public void refusal_for_room_cost_order()
        {
            var changes = new CityChanges();
            OriginalLookup originals = delegate(string building, string name, out decimal value)
            {
                if (name == "m_minRoomCost") { value = 0m; return true; }
                if (name == "m_maxRoomCost") { value = 100m; return true; }
                value = 0m;
                return false;
            };
            SetResult lower = changes.Set("x", "m_maxRoomCost", "40", originals);
            Assert.Equal(SetOutcome.Applied, lower.Outcome);
            SetResult raiseMin = changes.Set("x", "m_minRoomCost", "100", originals);
            Assert.Equal(SetOutcome.RoomCostsOutOfOrder, raiseMin.Outcome);
            Assert.Equal("Min Room Cost cannot be more than Max Room Cost", RefusalText.For(raiseMin));
        }

        [Fact]
        public void actions_enable_only_when_allowed()
        {
            WindowActions active = WindowRules.Compute(CityStatus.Active, 2, true, 3);
            Assert.True(active.CanEdit);
            Assert.True(active.CanUndo);
            Assert.True(active.CanResetAll);
            Assert.True(active.CanPaste);
            Assert.True(active.CanCopy);

            WindowActions empty = WindowRules.Compute(CityStatus.Active, 0, false, 0);
            Assert.False(empty.CanUndo);
            Assert.False(empty.CanResetAll);
            Assert.False(empty.CanPaste);
            Assert.True(empty.CanCopy);

            WindowActions readOnly = WindowRules.Compute(CityStatus.ReadOnly, 2, true, 3);
            Assert.False(readOnly.CanEdit);
            Assert.False(readOnly.CanUndo);
            Assert.False(readOnly.CanResetAll);
            Assert.False(readOnly.CanPaste);
            Assert.False(readOnly.CanCopy);

            WindowActions inactive = WindowRules.Compute(CityStatus.Inactive, 2, true, 3);
            Assert.False(inactive.CanEdit);
        }

        [Fact]
        public void status_lines_and_messages_match_mock()
        {
            Assert.Equal("No city is open. Values cannot be edited.", WindowMessages.Status(CityStatus.Inactive));
            Assert.Equal("This save is read-only. Values cannot be edited.", WindowMessages.Status(CityStatus.ReadOnly));
            Assert.Null(WindowMessages.Status(CityStatus.Active));
            Assert.Equal("Copied 3 values from Fire House", WindowMessages.Copied(3, "Fire House"));
            Assert.Equal("Pasted 2 values, skipped 1 this building does not have", WindowMessages.Pasted(2, 1));
            Assert.Equal("2 building types changed, you can undo this", WindowMessages.Multiplied(2));
            Assert.Equal("All values reset, you can undo this", WindowMessages.AllReset);
            Assert.Equal("Undone", WindowMessages.Undone);
        }

        [Fact]
        public void visible_slice_tracks_scroll_and_viewport()
        {
            var values = new List<ValueSnapshot>();
            foreach (ValueDefinition def in Catalog.All)
                values.Add(Snap(def.Field, def.Min, def.Min, false));
            ValueList list = ValueWindow.Build(values, null);
            Assert.True(list.TotalHeight > 2000f);

            int first = list.FirstVisibleLine(0f, 300f);
            int count = list.VisibleLineCount(0f, 300f);
            Assert.Equal(0, first);
            Assert.True(count > 0 && count < 12);

            int lowerFirst = list.FirstVisibleLine(500f, 300f);
            Assert.True(lowerFirst > first);
            Assert.True(list.VisibleLineCount(500f, 300f) > 0);

            int bottomFirst = list.FirstVisibleLine(999999f, 300f);
            Assert.True(bottomFirst < list.Lines.Count);
            Assert.True(bottomFirst + list.VisibleLineCount(999999f, 300f) <= list.Lines.Count);
        }
    }
}
