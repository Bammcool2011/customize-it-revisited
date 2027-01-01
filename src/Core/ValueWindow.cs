using System;
using System.Collections.Generic;
using System.Globalization;

namespace CustomizeItRevisited.Core
{
    public enum CityStatus
    {
        Inactive,
        ReadOnly,
        Active
    }

    public sealed class ValueSnapshot
    {
        public ValueSnapshot(string field, decimal original, decimal current, bool changed)
        {
            Field = field;
            Original = original;
            Current = current;
            Changed = changed;
        }

        public string Field { get; private set; }
        public decimal Original { get; private set; }
        public decimal Current { get; private set; }
        public bool Changed { get; private set; }
    }

    public sealed class ValueRowState
    {
        private ValueRowState(ValueRowState source, string currentText, string hint, bool invalid)
        {
            Field = source.Field;
            Label = source.Label;
            Category = source.Category;
            Kind = source.Kind;
            Min = source.Min;
            Max = source.Max;
            Original = source.Original;
            Current = source.Current;
            Changed = source.Changed;
            BaseHint = source.BaseHint;
            OriginalText = source.OriginalText;
            CurrentText = currentText;
            Hint = hint;
            Invalid = invalid;
        }

        internal ValueRowState(ValueDefinition definition, decimal original, decimal current, bool changed)
        {
            Field = definition.Field;
            Label = definition.Label;
            Category = definition.Category;
            Kind = definition.Kind;
            Min = definition.Min;
            Max = definition.Max;
            Original = original;
            Current = current;
            Changed = changed;
            BaseHint = ValueText.Hint(definition, current);
            OriginalText = ValueText.Original(definition, original);
            CurrentText = ValueText.Current(definition, current);
            Hint = BaseHint;
            Invalid = false;
        }

        public string Field { get; private set; }
        public string Label { get; private set; }
        public ValueCategory Category { get; private set; }
        public ValueKind Kind { get; private set; }
        public decimal Min { get; private set; }
        public decimal Max { get; private set; }
        public decimal Original { get; private set; }
        public decimal Current { get; private set; }
        public bool Changed { get; private set; }
        public string BaseHint { get; private set; }
        public string OriginalText { get; private set; }
        public string CurrentText { get; private set; }
        public string Hint { get; private set; }
        public bool Invalid { get; private set; }
        public bool ResetVisible { get { return Changed; } }

        public ValueRowState WithDraft(string draft, string refusal)
        {
            bool invalid = !string.IsNullOrEmpty(refusal);
            string currentText = draft == null ? CurrentText : draft;
            string hint = invalid ? refusal : BaseHint;
            return new ValueRowState(this, currentText, hint, invalid);
        }
    }

    public sealed class ValueGroup
    {
        internal ValueGroup(ValueCategory category, string title, IList<ValueRowState> rows)
        {
            Category = category;
            Title = title;
            Rows = rows;
        }

        public ValueCategory Category { get; private set; }
        public string Title { get; private set; }
        public IList<ValueRowState> Rows { get; private set; }
    }

    public sealed class ValueLine
    {
        internal ValueLine(bool isHeader, string header, ValueRowState row, float y, float height)
        {
            IsHeader = isHeader;
            Header = header;
            Row = row;
            Y = y;
            Height = height;
        }

        public bool IsHeader { get; private set; }
        public string Header { get; private set; }
        public ValueRowState Row { get; private set; }
        public float Y { get; private set; }
        public float Height { get; private set; }
    }

    public sealed class ValueList
    {
        internal ValueList(IList<ValueGroup> groups, IList<ValueLine> lines, float totalHeight,
            int changedCount, string subtitle, string emptyMessage)
        {
            Groups = groups;
            Lines = lines;
            TotalHeight = totalHeight;
            ChangedCount = changedCount;
            Subtitle = subtitle;
            EmptyMessage = emptyMessage;
        }

        public IList<ValueGroup> Groups { get; private set; }
        public IList<ValueLine> Lines { get; private set; }
        public float TotalHeight { get; private set; }
        public int ChangedCount { get; private set; }
        public string Subtitle { get; private set; }
        public string EmptyMessage { get; private set; }
        public bool HasLines { get { return Lines.Count > 0; } }

        public int FirstVisibleLine(float scrollOffset, float viewportHeight)
        {
            if (Lines.Count == 0 || viewportHeight <= 0f)
                return 0;
            float top = VirtualList.ClampScroll(scrollOffset, TotalHeight, viewportHeight);
            float bottom = top + viewportHeight;
            for (int i = 0; i < Lines.Count; i++)
            {
                ValueLine line = Lines[i];
                if (line.Y + line.Height > top && line.Y < bottom)
                    return i;
            }
            return Lines.Count;
        }

        public int VisibleLineCount(float scrollOffset, float viewportHeight)
        {
            if (Lines.Count == 0 || viewportHeight <= 0f)
                return 0;
            float top = VirtualList.ClampScroll(scrollOffset, TotalHeight, viewportHeight);
            float bottom = top + viewportHeight;
            int first = FirstVisibleLine(scrollOffset, viewportHeight);
            int count = 0;
            for (int i = first; i < Lines.Count; i++)
            {
                ValueLine line = Lines[i];
                if (line.Y + line.Height > top && line.Y < bottom)
                    count++;
                else if (line.Y >= bottom)
                    break;
            }
            return count;
        }
    }

    public static class ValueWindow
    {
        public const float GroupHeaderHeight = 28f;
        public const float RowHeight = 46f;

        private static readonly ValueCategory[] CategoryOrder =
        {
            ValueCategory.Service,
            ValueCategory.Workers,
            ValueCategory.Costs,
            ValueCategory.Utilities,
            ValueCategory.AreaEffects
        };

        public static ValueList Build(IEnumerable<ValueSnapshot> values, string query)
        {
            string search = query == null ? string.Empty : query.Trim();
            var rows = new List<ValueRowState>();
            int changedCount = 0;
            if (values != null)
            {
                foreach (ValueSnapshot snapshot in values)
                {
                    if (snapshot == null)
                        continue;
                    ValueDefinition definition = Catalog.Find(snapshot.Field);
                    if (definition == null)
                        continue;
                    if (snapshot.Changed)
                        changedCount++;
                    if (search.Length > 0 &&
                        definition.Label.IndexOf(search, StringComparison.OrdinalIgnoreCase) < 0)
                        continue;
                    rows.Add(new ValueRowState(definition, snapshot.Original, snapshot.Current, snapshot.Changed));
                }
            }

            var groups = new List<ValueGroup>();
            var lines = new List<ValueLine>();
            float y = 0f;
            foreach (ValueCategory category in CategoryOrder)
            {
                var categoryRows = new List<ValueRowState>();
                foreach (ValueRowState row in rows)
                {
                    if (row.Category == category)
                        categoryRows.Add(row);
                }
                if (categoryRows.Count == 0)
                    continue;
                categoryRows.Sort(delegate(ValueRowState left, ValueRowState right)
                {
                    int byLabel = string.Compare(left.Label, right.Label, StringComparison.OrdinalIgnoreCase);
                    return byLabel != 0 ? byLabel : string.CompareOrdinal(left.Field, right.Field);
                });
                string title = ValueText.CategoryTitle(category);
                groups.Add(new ValueGroup(category, title, categoryRows));
                lines.Add(new ValueLine(true, title, null, y, GroupHeaderHeight));
                y += GroupHeaderHeight;
                foreach (ValueRowState row in categoryRows)
                {
                    lines.Add(new ValueLine(false, null, row, y, RowHeight));
                    y += RowHeight;
                }
            }

            string emptyMessage = null;
            if (lines.Count == 0)
                emptyMessage = search.Length > 0
                    ? WindowMessages.EmptySearch(search)
                    : WindowMessages.NoValues;
            return new ValueList(groups, lines, y, changedCount,
                WindowMessages.Subtitle(changedCount), emptyMessage);
        }
    }

    public static class ValueText
    {
        private const string Currency = "\u20A1";
        private const string PlainFormat = "0.############################";
        private const string GroupedFormat = "#,##0.############################";
        private const string WholeGroupedFormat = "#,##0";

        public static string CategoryTitle(ValueCategory category)
        {
            switch (category)
            {
                case ValueCategory.Service: return "Service";
                case ValueCategory.Workers: return "Workers";
                case ValueCategory.Costs: return "Costs";
                case ValueCategory.Utilities: return "Utilities";
                case ValueCategory.AreaEffects: return "Area effects";
                default: return category.ToString();
            }
        }

        public static string Plain(decimal value)
        {
            return value.ToString(PlainFormat, CultureInfo.InvariantCulture);
        }

        public static string Grouped(decimal value)
        {
            return value.ToString(GroupedFormat, CultureInfo.InvariantCulture);
        }

        public static string Current(ValueDefinition definition, decimal value)
        {
            return definition.IsBool ? definition.Format(value) : Plain(value);
        }

        public static string Original(ValueDefinition definition, decimal value)
        {
            return definition.IsBool ? definition.Format(value) : Grouped(value);
        }

        public static string Hint(ValueDefinition definition, decimal value)
        {
            if (definition == null)
                return null;

            if (definition.Field == "m_maintenanceCost")
            {
                decimal weekly = decimal.Round(value * 0.16m, 0, MidpointRounding.AwayFromZero);
                return Currency + weekly.ToString(WholeGroupedFormat, CultureInfo.InvariantCulture) + " per week";
            }
            if (definition.Field == "m_constructionCost")
                return Currency + Grouped(value);
            if (definition.Field == "m_minRoomCost" || definition.Field == "m_maxRoomCost")
                return Currency + Plain(value);

            if (definition.UnitHint == "m")
            {
                if (value >= 17000m)
                    return "Covers the whole map";
                return (value / 1000m).ToString("0.00", CultureInfo.InvariantCulture) + " km";
            }
            if (definition.UnitHint == "%")
                return Plain(value) + " %";
            if (definition.UnitHint == "times")
                return Plain(value) + " times";
            return null;
        }
    }

    public static class RefusalText
    {
        public static string For(SetResult result)
        {
            if (result == null)
                return null;
            switch (result.Outcome)
            {
                case SetOutcome.Applied:
                case SetOutcome.Unchanged:
                    return null;
                case SetOutcome.InvalidNumber:
                    return "Enter a number" + Range(result);
                case SetOutcome.NotWhole:
                    return "Enter a whole number" + Range(result);
                case SetOutcome.OutOfRange:
                    return "Enter a number" + Range(result);
                case SetOutcome.InvalidBoolean:
                    return "Enter true or false";
                case SetOutcome.RoomCostsOutOfOrder:
                    return "Min Room Cost cannot be more than Max Room Cost";
                case SetOutcome.UnknownField:
                case SetOutcome.NotOnBuilding:
                    return "This value is not on this building";
                case SetOutcome.NoCity:
                    return WindowMessages.Status(CityStatus.Inactive);
                default:
                    return "This value cannot be changed";
            }
        }

        private static string Range(SetResult result)
        {
            if (result.Definition == null || result.Definition.IsBool)
                return string.Empty;
            return " from " + ValueText.Grouped(result.Min) + " to " + ValueText.Grouped(result.Max);
        }
    }

    public static class WindowMessages
    {
        public const string NoValues = "No values on this building";
        public const string ApplyHint = "Applied to every building of this type";
        public const string AllReset = "All values reset, you can undo this";
        public const string Undone = "Undone";

        public static string Subtitle(int changedCount)
        {
            return changedCount > 0
                ? changedCount + " changed, applies to every building of this type in this city"
                : "No changes";
        }

        public static string EmptySearch(string query)
        {
            return "No value matches \"" + (query ?? string.Empty) + "\"";
        }

        public static string Copied(int count, string title)
        {
            return "Copied " + count + " values from " + (title ?? string.Empty);
        }

        public static string Pasted(int applied, int skipped)
        {
            return "Pasted " + applied + " values, skipped " + skipped + " this building does not have";
        }

        public static string Multiplied(int buildingsChanged)
        {
            return buildingsChanged + " building types changed, you can undo this";
        }

        public static string Status(CityStatus status)
        {
            switch (status)
            {
                case CityStatus.Inactive:
                    return "No city is open. Values cannot be edited.";
                case CityStatus.ReadOnly:
                    return "This save is read-only. Values cannot be edited.";
                default:
                    return null;
            }
        }
    }

    public sealed class WindowActions
    {
        internal WindowActions(bool canEdit, bool canUndo, bool canResetAll, bool canCopy, bool canPaste)
        {
            CanEdit = canEdit;
            CanUndo = canUndo;
            CanResetAll = canResetAll;
            CanCopy = canCopy;
            CanPaste = canPaste;
        }

        public bool CanEdit { get; private set; }
        public bool CanUndo { get; private set; }
        public bool CanResetAll { get; private set; }
        public bool CanCopy { get; private set; }
        public bool CanPaste { get; private set; }
    }

    public static class WindowRules
    {
        public static WindowActions Compute(CityStatus status, int changedCount, bool canUndo, int clipboardCount)
        {
            bool active = status == CityStatus.Active;
            return new WindowActions(
                active,
                active && canUndo,
                active && changedCount > 0,
                active,
                active && clipboardCount > 0);
        }
    }
}
