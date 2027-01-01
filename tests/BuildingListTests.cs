using System.Collections.Generic;
using CustomizeItRevisited.Core;
using Xunit;

namespace CustomizeItRevisited.Tests
{
    public class BuildingListTests
    {
        private static IList<BuildingRow> Sample()
        {
            return new List<BuildingRow>
            {
                new BuildingRow("fire", "Fire House", "FireDepartment", 2),
                new BuildingRow("lib", "Public Library", "Education", 0),
                new BuildingRow("hotel", "Hotel", "Hotel", 1),
                new BuildingRow("hosp", "Hospital", "HealthCare", 0)
            };
        }

        [Fact]
        public void category_labels_map_service_names_and_keep_unknown()
        {
            Assert.Equal("Fire", BuildingCategories.Label("FireDepartment"));
            Assert.Equal("Healthcare", BuildingCategories.Label("HealthCare"));
            Assert.Equal("Police", BuildingCategories.Label("PoliceDepartment"));
            Assert.Equal("Education", BuildingCategories.Label("Education"));
            Assert.Equal("Hotel", BuildingCategories.Label("Hotel"));
            Assert.Equal("Custom Service", BuildingCategories.Label("Custom Service"));
            Assert.Equal(string.Empty, BuildingCategories.Label(null));
        }

        [Fact]
        public void category_options_start_with_all_categories_and_are_unique_sorted()
        {
            IList<string> options = BuildingList.CategoryOptions(Sample());
            Assert.Equal(new[] { "All categories", "Education", "Fire", "Healthcare", "Hotel" }, options);
        }

        [Fact]
        public void filters_by_category_and_changed_only()
        {
            var selection = new BuildingSelection();
            BuildingListResult fire = BuildingList.Build(Sample(), "Fire", false, selection, "fire", CityStatus.Active);
            Assert.Single(fire.Rows);
            Assert.Equal("fire", fire.Rows[0].Row.Name);
            Assert.Equal("2 changed", fire.Rows[0].StatusText);
            Assert.True(fire.Rows[0].Current);
            Assert.False(fire.Rows[0].Selected);

            BuildingListResult changed = BuildingList.Build(Sample(), "All categories", true, selection, null, CityStatus.Active);
            Assert.Equal(2, changed.Rows.Count);
            Assert.Equal("fire", changed.Rows[0].Row.Name);
            Assert.Equal("2 changed", changed.Rows[0].StatusText);
            Assert.Equal("hotel", changed.Rows[1].Row.Name);
            Assert.Equal("1 changed", changed.Rows[1].StatusText);
            foreach (BuildingListItemState row in changed.Rows)
            {
                Assert.True(row.Changed);
                Assert.NotEqual("Original", row.StatusText);
            }

            BuildingListResult empty = BuildingList.Build(Sample(), "Education", true, selection, null, CityStatus.Active);
            Assert.Empty(empty.Rows);
            Assert.Equal("No changed buildings in this category", empty.EmptyMessage);
        }

        [Fact]
        public void selection_toggles_persists_across_filters_and_controls_apply()
        {
            var selection = new BuildingSelection();
            selection.Toggle("fire");
            Assert.True(selection.Contains("fire"));
            Assert.Equal(1, selection.Count);
            Assert.Equal("Select Fire House", new BuildingListItemState(new BuildingRow("fire", "Fire House", "FireDepartment", 2), true, false).CheckboxLabel);

            BuildingListResult filtered = BuildingList.Build(Sample(), "Education", false, selection, null, CityStatus.Active);
            Assert.Equal(1, filtered.SelectedCount);
            Assert.True(filtered.CanApply);
            Assert.False(filtered.Rows[0].Selected);

            selection.Toggle("fire");
            Assert.False(selection.Contains("fire"));
            BuildingListResult none = BuildingList.Build(Sample(), null, false, selection, null, CityStatus.Active);
            Assert.Equal(0, none.SelectedCount);
            Assert.False(none.CanApply);
        }

        [Fact]
        public void apply_disabled_when_city_not_active()
        {
            var selection = new BuildingSelection();
            selection.Set("fire", true);
            BuildingListResult readOnly = BuildingList.Build(Sample(), null, false, selection, null, CityStatus.ReadOnly);
            Assert.False(readOnly.EditsEnabled);
            Assert.False(readOnly.CanApply);

            BuildingListResult inactive = BuildingList.Build(Sample(), null, false, selection, null, CityStatus.Inactive);
            Assert.False(inactive.CanApply);
        }

        [Fact]
        public void multiply_choices_cover_five_categories_and_three_factors()
        {
            IList<ValueCategory> categories = ManageChoices.ValueCategories();
            Assert.Equal(new[]
            {
                ValueCategory.Service, ValueCategory.Workers, ValueCategory.Costs,
                ValueCategory.Utilities, ValueCategory.AreaEffects
            }, categories);

            IList<FactorChoice> factors = ManageChoices.Factors();
            Assert.Equal(3, factors.Count);
            Assert.Equal("+50%", factors[0].Label);
            Assert.Equal("1.5", factors[0].FactorText);
            Assert.Equal("Double", factors[1].Label);
            Assert.Equal("2", factors[1].FactorText);
            Assert.Equal("Half", factors[2].Label);
            Assert.Equal("0.5", factors[2].FactorText);
            Assert.Equal("Area effects", ValueText.CategoryTitle(ValueCategory.AreaEffects));
        }
    }
}
