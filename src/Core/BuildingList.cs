using System;
using System.Collections.Generic;

namespace CustomizeItRevisited.Core
{
    public sealed class BuildingRow
    {
        public BuildingRow(string name, string title, string category, int changedCount)
        {
            Name = name;
            Title = title;
            Category = category;
            CategoryLabel = BuildingCategories.Label(category);
            ChangedCount = changedCount < 0 ? 0 : changedCount;
        }

        public string Name { get; private set; }
        public string Title { get; private set; }
        public string Category { get; private set; }
        public string CategoryLabel { get; private set; }
        public int ChangedCount { get; private set; }
        public bool Changed { get { return ChangedCount > 0; } }
    }

    public static class BuildingCategories
    {
        public static string Label(string category)
        {
            if (string.IsNullOrEmpty(category))
                return string.Empty;
            switch (category)
            {
                case "FireDepartment": return "Fire";
                case "HealthCare": return "Healthcare";
                case "PoliceDepartment": return "Police";
                case "PublicTransport": return "Public transport";
                case "Monument": return "Monuments";
                case "PlayerIndustry": return "Industry";
                case "PlayerEducation": return "Education";
                case "VarsitySports": return "Varsity sports";
                case "ServicePoint": return "Service point";
                case "Road": return "Roads";
                default: return category;
            }
        }
    }

    public sealed class BuildingSelection
    {
        private readonly List<string> _names = new List<string>();

        public int Count { get { return _names.Count; } }

        public bool Contains(string name)
        {
            return name != null && _names.Contains(name);
        }

        public void Set(string name, bool selected)
        {
            if (string.IsNullOrEmpty(name))
                return;
            bool has = _names.Contains(name);
            if (selected && !has)
                _names.Add(name);
            else if (!selected && has)
                _names.Remove(name);
        }

        public void Toggle(string name)
        {
            Set(name, !Contains(name));
        }

        public IList<string> Names()
        {
            var result = new List<string>(_names);
            result.Sort(StringComparer.Ordinal);
            return result;
        }
    }

    public sealed class BuildingListItemState
    {
        internal BuildingListItemState(BuildingRow row, bool selected, bool current)
        {
            Row = row;
            Selected = selected;
            Current = current;
        }

        public BuildingRow Row { get; private set; }
        public bool Selected { get; private set; }
        public bool Current { get; private set; }
        public bool Changed { get { return Row.Changed; } }
        public string StatusText { get { return Row.Changed ? Row.ChangedCount + " changed" : "Original"; } }
        public string CheckboxLabel { get { return "Select " + Row.Title; } }
    }

    public sealed class BuildingListResult
    {
        internal BuildingListResult(IList<BuildingListItemState> rows, string emptyMessage,
            IList<string> categoryOptions, int selectedCount, bool editsEnabled)
        {
            Rows = rows;
            EmptyMessage = emptyMessage;
            CategoryOptions = categoryOptions;
            SelectedCount = selectedCount;
            EditsEnabled = editsEnabled;
        }

        public IList<BuildingListItemState> Rows { get; private set; }
        public string EmptyMessage { get; private set; }
        public IList<string> CategoryOptions { get; private set; }
        public int SelectedCount { get; private set; }
        public bool EditsEnabled { get; private set; }
        public bool CanApply { get { return EditsEnabled && SelectedCount > 0; } }
    }

    public static class BuildingList
    {
        public const string AllCategories = "All categories";
        public const string ChangedOnly = "Changed only";
        public const string ApplyToSelected = "Apply to selected";
        public const string EmptyMessage = "No changed buildings in this category";

        public static IList<string> CategoryOptions(IList<BuildingRow> buildings)
        {
            var labels = new List<string>();
            if (buildings != null)
            {
                foreach (BuildingRow row in buildings)
                {
                    if (row == null || string.IsNullOrEmpty(row.CategoryLabel))
                        continue;
                    if (!labels.Contains(row.CategoryLabel))
                        labels.Add(row.CategoryLabel);
                }
            }
            labels.Sort(StringComparer.Ordinal);
            labels.Insert(0, AllCategories);
            return labels;
        }

        public static BuildingListResult Build(IList<BuildingRow> buildings, string categoryFilter,
            bool changedOnly, BuildingSelection selection, string currentName, CityStatus status)
        {
            if (selection == null)
                selection = new BuildingSelection();
            var filtered = new List<BuildingListItemState>();
            bool hasFilter = !string.IsNullOrEmpty(categoryFilter) &&
                !string.Equals(categoryFilter, AllCategories, StringComparison.Ordinal);
            if (buildings != null)
            {
                foreach (BuildingRow row in buildings)
                {
                    if (row == null)
                        continue;
                    if (hasFilter && !string.Equals(row.CategoryLabel, categoryFilter, StringComparison.Ordinal))
                        continue;
                    if (changedOnly && !row.Changed)
                        continue;
                    filtered.Add(new BuildingListItemState(row, selection.Contains(row.Name),
                        string.Equals(row.Name, currentName, StringComparison.Ordinal)));
                }
            }
            string empty = filtered.Count == 0 ? EmptyMessage : null;
            return new BuildingListResult(filtered, empty, CategoryOptions(buildings), selection.Count,
                status == CityStatus.Active);
        }
    }

    public sealed class FactorChoice
    {
        internal FactorChoice(string label, string factorText)
        {
            Label = label;
            FactorText = factorText;
        }

        public string Label { get; private set; }
        public string FactorText { get; private set; }
    }

    public static class ManageChoices
    {
        private static readonly ValueCategory[] CategoryValues =
        {
            ValueCategory.Service,
            ValueCategory.Workers,
            ValueCategory.Costs,
            ValueCategory.Utilities,
            ValueCategory.AreaEffects
        };

        private static readonly FactorChoice[] FactorValues =
        {
            new FactorChoice("+50%", "1.5"),
            new FactorChoice("Double", "2"),
            new FactorChoice("Half", "0.5")
        };

        public static IList<ValueCategory> ValueCategories()
        {
            return new List<ValueCategory>(CategoryValues);
        }

        public static IList<FactorChoice> Factors()
        {
            return new List<FactorChoice>(FactorValues);
        }

        public static string CategoryLabel(ValueCategory category)
        {
            return ValueText.CategoryTitle(category);
        }
    }
}
