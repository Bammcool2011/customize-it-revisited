using System;
using System.Collections.Generic;

namespace CustomizeItRevisited.Core
{
    public delegate bool OriginalLookup(string building, string field, out decimal value);

    public enum SetOutcome
    {
        Applied,
        Unchanged,
        InvalidNumber,
        NotWhole,
        OutOfRange,
        InvalidBoolean,
        UnknownField,
        NotOnBuilding,
        RoomCostsOutOfOrder,
        NoCity
    }

    public sealed class SetResult
    {
        internal SetResult(SetOutcome outcome, ValueDefinition definition, bool changedState)
        {
            Outcome = outcome;
            Definition = definition;
            ChangedState = changedState;
            Min = definition == null ? 0m : definition.Min;
            Max = definition == null ? 0m : definition.Max;
        }

        public SetOutcome Outcome { get; private set; }
        public ValueDefinition Definition { get; private set; }
        public bool ChangedState { get; private set; }
        public decimal Min { get; private set; }
        public decimal Max { get; private set; }
        public bool Success { get { return Outcome == SetOutcome.Applied || Outcome == SetOutcome.Unchanged; } }
    }

    public sealed class CopiedValues
    {
        private readonly Dictionary<string, decimal> _values;

        internal CopiedValues(string sourceBuilding, Dictionary<string, decimal> values)
        {
            SourceBuilding = sourceBuilding;
            _values = values;
        }

        public string SourceBuilding { get; private set; }
        public int Count { get { return _values.Count; } }
        public IEnumerable<KeyValuePair<string, decimal>> Values { get { return _values; } }
        internal Dictionary<string, decimal> Fields { get { return _values; } }
    }

    public sealed class PasteResult
    {
        internal PasteResult(int applied, int skipped, bool changedState)
            : this(applied, skipped, changedState, false)
        {
        }

        internal PasteResult(int applied, int skipped, bool changedState, bool noCity)
        {
            Applied = applied;
            Skipped = skipped;
            ChangedState = changedState;
            NoCity = noCity;
        }

        public int Applied { get; private set; }
        public int Skipped { get; private set; }
        public bool ChangedState { get; private set; }
        public bool NoCity { get; private set; }

        internal static PasteResult Inactive(int skipped)
        {
            return new PasteResult(0, skipped, false, true);
        }
    }

    public enum MultiplyOutcome
    {
        Applied,
        InvalidFactor,
        NoCity
    }

    public sealed class MultiplyResult
    {
        internal MultiplyResult(MultiplyOutcome outcome, int buildingsChanged, int fieldsChanged,
            int skipped, bool changedState)
        {
            Outcome = outcome;
            BuildingsChanged = buildingsChanged;
            FieldsChanged = fieldsChanged;
            Skipped = skipped;
            ChangedState = changedState;
        }

        public MultiplyOutcome Outcome { get; private set; }
        public int BuildingsChanged { get; private set; }
        public int FieldsChanged { get; private set; }
        public int Skipped { get; private set; }
        public bool ChangedState { get; private set; }
        public bool Success { get { return Outcome == MultiplyOutcome.Applied; } }

        internal static MultiplyResult Inactive()
        {
            return new MultiplyResult(MultiplyOutcome.NoCity, 0, 0, 0, false);
        }
    }

    public enum UnappliedReason
    {
        InvalidNumber,
        NotWhole,
        OutOfRange,
        InvalidBoolean,
        HotelRoomCostsOutOfOrder
    }

    public sealed class HotelRoomPrice
    {
        public HotelRoomPrice(int buildingId, string building, int price)
        {
            BuildingId = buildingId;
            Building = building;
            Price = price;
        }

        public int BuildingId { get; private set; }
        public string Building { get; private set; }
        public int Price { get; private set; }
    }

    public sealed class UnappliedValue
    {
        internal UnappliedValue(string building, string field, string value, UnappliedReason reason)
        {
            Building = building;
            Field = field;
            Value = value;
            Reason = reason;
        }

        public string Building { get; private set; }
        public string Field { get; private set; }
        public string Value { get; private set; }
        public UnappliedReason Reason { get; private set; }
    }

    public sealed class CityChanges
    {
        private const string MinRoomCostField = "m_minRoomCost";
        private const string MaxRoomCostField = "m_maxRoomCost";

        private Dictionary<string, Dictionary<string, decimal>> _changes =
            new Dictionary<string, Dictionary<string, decimal>>(StringComparer.Ordinal);

        private readonly Dictionary<string, Dictionary<string, string>> _unknown =
            new Dictionary<string, Dictionary<string, string>>(StringComparer.Ordinal);

        private readonly List<Dictionary<string, Dictionary<string, decimal>>> _undo =
            new List<Dictionary<string, Dictionary<string, decimal>>>();

        private readonly List<UnappliedValue> _unapplied = new List<UnappliedValue>();
        private readonly List<HotelRoomPrice> _hotelPrices = new List<HotelRoomPrice>();

        internal Dictionary<string, Dictionary<string, decimal>> Known { get { return _changes; } }
        internal Dictionary<string, Dictionary<string, string>> Unknown { get { return _unknown; } }

        public IList<UnappliedValue> Unapplied { get { return _unapplied.AsReadOnly(); } }
        public int UnappliedCount { get { return _unapplied.Count; } }
        public IList<HotelRoomPrice> HotelRoomPrices { get { return _hotelPrices.AsReadOnly(); } }

        public int UnknownCount
        {
            get
            {
                int count = 0;
                foreach (var fields in _unknown.Values)
                    count += fields.Count;
                return count;
            }
        }

        public int TotalChanges
        {
            get
            {
                int count = 0;
                foreach (var building in _changes.Values)
                    count += building.Count;
                return count;
            }
        }

        public bool CanUndo { get { return _undo.Count > 0; } }

        public IList<string> ChangedBuildings
        {
            get
            {
                var names = new List<string>();
                foreach (var building in _changes)
                {
                    if (building.Value.Count > 0)
                        names.Add(building.Key);
                }
                names.Sort(StringComparer.Ordinal);
                return names;
            }
        }

        public int ChangedFieldCount(string building)
        {
            Dictionary<string, decimal> fields;
            return building != null && _changes.TryGetValue(building, out fields) ? fields.Count : 0;
        }

        public bool HasChanges(string building)
        {
            return ChangedFieldCount(building) > 0;
        }

        public bool TryGetChange(string building, string field, out decimal value)
        {
            value = 0m;
            if (building == null || field == null)
                return false;

            Dictionary<string, decimal> fields;
            return _changes.TryGetValue(building, out fields) && fields.TryGetValue(field, out value);
        }

        public decimal GetCurrent(string building, string field, decimal original)
        {
            decimal value;
            return TryGetChange(building, field, out value) ? value : original;
        }

        public IList<KeyValuePair<string, decimal>> GetChanges(string building)
        {
            var list = new List<KeyValuePair<string, decimal>>();
            Dictionary<string, decimal> fields;
            if (building == null || !_changes.TryGetValue(building, out fields))
                return list;

            var keys = new List<string>(fields.Keys);
            keys.Sort(StringComparer.Ordinal);
            foreach (var key in keys)
                list.Add(new KeyValuePair<string, decimal>(key, fields[key]));
            return list;
        }

        public SetResult Set(string building, string field, string text, OriginalLookup originals)
        {
            if (originals == null)
                throw new ArgumentNullException("originals");

            var definition = Catalog.Find(field);
            if (definition == null)
                return new SetResult(SetOutcome.UnknownField, null, false);

            if (building == null)
                return new SetResult(SetOutcome.NotOnBuilding, definition, false);

            decimal original;
            if (!originals(building, field, out original))
                return new SetResult(SetOutcome.NotOnBuilding, definition, false);

            decimal value;
            ParseError error;
            if (!definition.TryParseUnchecked(text, out value, out error))
                return new SetResult(OutcomeFor(error), definition, false);

            decimal held;
            if (!FieldValues.TryNormalize(definition.Kind, value, out held))
                return new SetResult(SetOutcome.InvalidNumber, definition, false);

            decimal stored;
            bool hasStored = TryGetChange(building, field, out stored);

            if (held == original)
            {
                if (!hasStored)
                    return new SetResult(SetOutcome.Unchanged, definition, false);
                PushUndo();
                RemoveStored(building, field);
                return new SetResult(SetOutcome.Unchanged, definition, true);
            }

            decimal normalized;
            if (!definition.TryNormalize(value, out normalized, out error))
                return new SetResult(OutcomeFor(error), definition, false);
            value = normalized;

            if (!RoomCostsInOrder(building, field, value, originals))
                return new SetResult(SetOutcome.RoomCostsOutOfOrder, definition, false);

            if (hasStored && stored == value)
                return new SetResult(SetOutcome.Applied, definition, false);

            PushUndo();
            SetStored(building, field, value);
            return new SetResult(SetOutcome.Applied, definition, true);
        }

        public bool ResetValue(string building, string field)
        {
            if (building == null || field == null)
                return false;

            decimal stored;
            if (!TryGetChange(building, field, out stored))
                return false;

            PushUndo();
            RemoveStored(building, field);
            return true;
        }

        public bool ResetBuilding(string building)
        {
            if (building == null || ChangedFieldCount(building) == 0)
                return false;

            PushUndo();
            _changes.Remove(building);
            return true;
        }

        public bool Undo()
        {
            if (_undo.Count == 0)
                return false;

            int last = _undo.Count - 1;
            _changes = _undo[last];
            _undo.RemoveAt(last);
            return true;
        }

        public CopiedValues Copy(string building)
        {
            var values = new Dictionary<string, decimal>(StringComparer.Ordinal);
            Dictionary<string, decimal> fields;
            if (building != null && _changes.TryGetValue(building, out fields))
                foreach (var pair in fields)
                    values.Add(pair.Key, pair.Value);
            return new CopiedValues(building, values);
        }

        public PasteResult Paste(string building, CopiedValues copied, OriginalLookup originals)
        {
            if (copied == null)
                throw new ArgumentNullException("copied");
            if (originals == null)
                throw new ArgumentNullException("originals");

            var candidates = new List<Candidate>();
            if (building == null)
                return new PasteResult(0, copied.Count, false);

            foreach (var pair in copied.Fields)
            {
                var definition = Catalog.Find(pair.Key);
                if (definition == null)
                    continue;

                decimal original;
                if (!originals(building, pair.Key, out original))
                    continue;

                decimal held;
                if (!FieldValues.TryNormalize(definition.Kind, pair.Value, out held))
                    continue;

                if (held == original)
                {
                    candidates.Add(new Candidate(definition, original, original));
                    continue;
                }

                decimal normalized;
                ParseError error;
                if (!definition.TryNormalize(pair.Value, out normalized, out error))
                    continue;

                candidates.Add(new Candidate(definition, normalized, original));
            }

            while (!CandidatesKeepRoomCostsInOrder(building, candidates, originals))
            {
                int removeAt = FindRoomCostCandidate(candidates);
                if (removeAt < 0)
                    break;
                candidates.RemoveAt(removeAt);
            }

            bool undoPushed = false;
            bool changed = false;
            foreach (var candidate in candidates)
            {
                decimal stored;
                bool hasStored = TryGetChange(building, candidate.Definition.Field, out stored);
                if (candidate.Value == candidate.Original)
                {
                    if (hasStored)
                    {
                        if (!undoPushed) { PushUndo(); undoPushed = true; }
                        RemoveStored(building, candidate.Definition.Field);
                        changed = true;
                    }
                }
                else if (!hasStored || stored != candidate.Value)
                {
                    if (!undoPushed) { PushUndo(); undoPushed = true; }
                    SetStored(building, candidate.Definition.Field, candidate.Value);
                    changed = true;
                }
            }

            return new PasteResult(candidates.Count, copied.Count - candidates.Count, changed);
        }

        public MultiplyResult Multiply(IEnumerable<string> buildings, ValueCategory category, string factorText,
            OriginalLookup originals)
        {
            if (originals == null)
                throw new ArgumentNullException("originals");

            decimal factor;
            if (!Numbers.TryParse(factorText, out factor) || factor < 0m)
                return new MultiplyResult(MultiplyOutcome.InvalidFactor, 0, 0, 0, false);

            bool undoPushed = false;
            int buildingsChanged = 0;
            int fieldsChanged = 0;
            int skipped = 0;
            var seen = new HashSet<string>(StringComparer.Ordinal);
            var definitions = Catalog.InCategory(category);

            if (buildings != null)
            {
                foreach (var building in buildings)
                {
                    if (building == null || !seen.Add(building))
                        continue;

                    bool buildingChanged = false;
                    foreach (var definition in definitions)
                    {
                        decimal original;
                        if (!originals(building, definition.Field, out original))
                            continue;

                        if (definition.IsBool)
                        {
                            skipped++;
                            continue;
                        }

                        decimal stored;
                        bool hasStored = TryGetChange(building, definition.Field, out stored);
                        decimal current = hasStored ? stored : original;
                        decimal result = MultiplyValue(current, original, factor, definition);

                        if (result == original)
                        {
                            if (!hasStored)
                            {
                                skipped++;
                                continue;
                            }
                            if (!undoPushed) { PushUndo(); undoPushed = true; }
                            RemoveStored(building, definition.Field);
                            buildingChanged = true;
                            fieldsChanged++;
                        }
                        else if (!hasStored || stored != result)
                        {
                            if (!undoPushed) { PushUndo(); undoPushed = true; }
                            SetStored(building, definition.Field, result);
                            buildingChanged = true;
                            fieldsChanged++;
                        }
                        else
                        {
                            skipped++;
                        }
                    }

                    if (buildingChanged)
                        buildingsChanged++;
                }
            }

            return new MultiplyResult(MultiplyOutcome.Applied, buildingsChanged, fieldsChanged, skipped, undoPushed);
        }

        public int PruneEqualToOriginals(OriginalLookup originals)
        {
            if (originals == null)
                throw new ArgumentNullException("originals");

            int removed = 0;
            var emptyBuildings = new List<string>();
            foreach (var building in _changes)
            {
                var toRemove = new List<string>();
                foreach (var pair in building.Value)
                {
                    decimal original;
                    if (originals(building.Key, pair.Key, out original) && pair.Value == original)
                        toRemove.Add(pair.Key);
                }
                foreach (var field in toRemove)
                {
                    building.Value.Remove(field);
                    removed++;
                }
                if (building.Value.Count == 0)
                    emptyBuildings.Add(building.Key);
            }
            foreach (var name in emptyBuildings)
                _changes.Remove(name);
            return removed;
        }

        internal void AddLoadedKnown(string building, string field, decimal value)
        {
            var definition = Catalog.Find(field);
            decimal stored = value;
            if (definition != null)
                FieldValues.TryNormalize(definition.Kind, value, out stored);
            SetStored(building, field, stored);
        }

        internal void RemoveKnown(string building, string field)
        {
            RemoveStored(building, field);
        }

        internal void RestoreFieldForRollback(string building, string field, bool hadValue, decimal value)
        {
            if (hadValue)
                SetStored(building, field, value);
            else
                RemoveStored(building, field);
        }

        internal void AddLoadedUnknown(string building, string field, string rawValue)
        {
            Dictionary<string, string> fields;
            if (!_unknown.TryGetValue(building, out fields))
            {
                fields = new Dictionary<string, string>(StringComparer.Ordinal);
                _unknown.Add(building, fields);
            }
            fields.Add(field, rawValue);
        }

        internal void AddLoadedUnusable(string building, string field, string rawValue, UnappliedReason reason)
        {
            AddLoadedUnknown(building, field, rawValue);
            _unapplied.Add(new UnappliedValue(building, field, rawValue, reason));
        }

        internal void AddLoadedHotelPrice(HotelRoomPrice price)
        {
            _hotelPrices.Add(price);
        }

        internal void ReplaceHotelPrices(IList<HotelRoomPrice> prices)
        {
            _hotelPrices.Clear();
            if (prices == null)
                return;
            foreach (var price in prices)
            {
                if (price != null)
                    _hotelPrices.Add(price);
            }
        }

        private static SetOutcome OutcomeFor(ParseError error)
        {
            switch (error)
            {
                case ParseError.NotWhole: return SetOutcome.NotWhole;
                case ParseError.OutOfRange: return SetOutcome.OutOfRange;
                case ParseError.InvalidBoolean: return SetOutcome.InvalidBoolean;
                default: return SetOutcome.InvalidNumber;
            }
        }

        private bool RoomCostsInOrder(string building, string field, decimal newValue, OriginalLookup originals)
        {
            if (field != MinRoomCostField && field != MaxRoomCostField)
                return true;

            string otherField = field == MinRoomCostField ? MaxRoomCostField : MinRoomCostField;
            decimal otherOriginal;
            if (!originals(building, otherField, out otherOriginal))
                return true;

            decimal otherCurrent = GetCurrent(building, otherField, otherOriginal);
            return field == MinRoomCostField ? newValue <= otherCurrent : newValue >= otherCurrent;
        }

        private bool CandidatesKeepRoomCostsInOrder(string building, List<Candidate> candidates,
            OriginalLookup originals)
        {
            decimal minValue, maxValue;
            if (!TryEffectiveRoomCost(building, MinRoomCostField, candidates, originals, out minValue) ||
                !TryEffectiveRoomCost(building, MaxRoomCostField, candidates, originals, out maxValue))
                return true;
            return minValue <= maxValue;
        }

        private bool TryEffectiveRoomCost(string building, string field, List<Candidate> candidates,
            OriginalLookup originals, out decimal value)
        {
            foreach (var candidate in candidates)
            {
                if (candidate.Definition.Field == field)
                {
                    value = candidate.Value;
                    return true;
                }
            }

            Dictionary<string, decimal> fields;
            if (_changes.TryGetValue(building, out fields) && fields.TryGetValue(field, out value))
                return true;

            return originals(building, field, out value);
        }

        private static int FindRoomCostCandidate(List<Candidate> candidates)
        {
            int maxIndex = -1;
            for (int i = 0; i < candidates.Count; i++)
            {
                if (candidates[i].Definition.Field == MinRoomCostField)
                    return i;
                if (candidates[i].Definition.Field == MaxRoomCostField)
                    maxIndex = i;
            }
            return maxIndex;
        }

        private static decimal MultiplyValue(decimal current, decimal original, decimal factor,
            ValueDefinition definition)
        {
            decimal low = factor > 1m ? definition.Min : Math.Min(definition.Min, current);
            decimal high = factor > 1m ? Math.Max(definition.Max, current) : definition.Max;
            decimal product;
            try
            {
                product = current * factor;
            }
            catch (OverflowException)
            {
                return NormalizeBound(current < 0m ? low : high, definition);
            }

            if (definition.Kind == ValueKind.Whole)
                product = Math.Round(product, 0, MidpointRounding.AwayFromZero);

            decimal normalized;
            if (!FieldValues.TryNormalize(definition.Kind, product, out normalized))
                return current;
            product = normalized;

            if (factor > 1m && product < current)
                return current;
            if (factor < 1m && product > current)
                return current;
            if (product == original)
                return original;
            if (product < low)
                product = low;
            if (product > high)
                product = high;
            return NormalizeBound(product, definition);
        }

        private static decimal NormalizeBound(decimal value, ValueDefinition definition)
        {
            decimal normalized;
            return FieldValues.TryNormalize(definition.Kind, value, out normalized) ? normalized : value;
        }

        private void SetStored(string building, string field, decimal value)
        {
            RemoveUnusable(building, field);
            Dictionary<string, decimal> fields;
            if (!_changes.TryGetValue(building, out fields))
            {
                fields = new Dictionary<string, decimal>(StringComparer.Ordinal);
                _changes.Add(building, fields);
            }
            fields[field] = value;
        }

        private void RemoveUnusable(string building, string field)
        {
            Dictionary<string, string> rawFields;
            if (_unknown.TryGetValue(building, out rawFields) && rawFields.Remove(field) &&
                rawFields.Count == 0)
                _unknown.Remove(building);

            for (int i = _unapplied.Count - 1; i >= 0; i--)
            {
                if (_unapplied[i].Building == building && _unapplied[i].Field == field)
                    _unapplied.RemoveAt(i);
            }
        }

        private void RemoveStored(string building, string field)
        {
            Dictionary<string, decimal> fields;
            if (!_changes.TryGetValue(building, out fields))
                return;

            fields.Remove(field);
            if (fields.Count == 0)
                _changes.Remove(building);
        }

        private void PushUndo()
        {
            _undo.Add(CloneChanges(_changes));
        }

        private static Dictionary<string, Dictionary<string, decimal>> CloneChanges(
            Dictionary<string, Dictionary<string, decimal>> source)
        {
            var clone = new Dictionary<string, Dictionary<string, decimal>>(StringComparer.Ordinal);
            foreach (var building in source)
            {
                var fields = new Dictionary<string, decimal>(StringComparer.Ordinal);
                foreach (var pair in building.Value)
                    fields.Add(pair.Key, pair.Value);
                clone.Add(building.Key, fields);
            }
            return clone;
        }

        private sealed class Candidate
        {
            public Candidate(ValueDefinition definition, decimal value, decimal original)
            {
                Definition = definition;
                Value = value;
                Original = original;
            }

            public ValueDefinition Definition;
            public decimal Value;
            public decimal Original;
        }
    }
}
