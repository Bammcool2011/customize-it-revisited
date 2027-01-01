using System;
using System.Collections.Generic;
using System.Reflection;
using System.Runtime.CompilerServices;
using CustomizeItRevisited.Core;

namespace CustomizeItRevisited
{
    internal sealed class OriginalFieldValue
    {
        public OriginalFieldValue(string field, decimal value)
        {
            Field = field;
            Value = value;
        }

        public string Field { get; private set; }
        public decimal Value { get; private set; }
    }

    internal sealed class PrefabEntry
    {
        public string Name;
        public string Category;
        public BuildingInfo Info;
        public PlayerBuildingAI Ai;
        public bool ReadOnly;
        public AiSnapshot Snapshot;
        private string _title;

        public string GetTitle(ISessionLog log)
        {
            if (_title != null)
                return _title;
            string title = null;
            if (Info != null)
            {
                try
                {
                    title = Info.GetUncheckedLocalizedTitle();
                }
                catch (Exception ex)
                {
                    if (log != null)
                        log.Log("Could not read the title for '" + Name + "': " + ex.Message);
                }
            }
            if (string.IsNullOrEmpty(title))
                title = Info != null && !string.IsNullOrEmpty(Info.name) ? Info.name : Name;
            _title = title ?? string.Empty;
            return _title;
        }
    }

    internal sealed class FieldSnapshot
    {
        public FieldInfo Field;
        public object Original;
        public decimal OriginalValue;
        public bool Modified;
    }

    internal sealed class AiSnapshot
    {
        public PlayerBuildingAI Ai;
        public BuildingInfo Info;
        public string Building;
        public readonly Dictionary<string, FieldSnapshot> Fields =
            new Dictionary<string, FieldSnapshot>(StringComparer.Ordinal);
    }

    internal sealed class ReferenceComparer<T> : IEqualityComparer<T> where T : class
    {
        public static readonly ReferenceComparer<T> Instance = new ReferenceComparer<T>();

        public bool Equals(T left, T right)
        {
            return ReferenceEquals(left, right);
        }

        public int GetHashCode(T value)
        {
            return RuntimeHelpers.GetHashCode(value);
        }
    }

    internal sealed class PrefabValueStore : IPrefabValueStore
    {
        private const string CampusAttractivenessField = "m_campusAttractiveness";

        private readonly object _gate = new object();
        private readonly BuildingFieldCache _fields;
        private readonly ISessionLog _log;
        private readonly Action<string> _report;
        private readonly Dictionary<string, PrefabEntry> _entries =
            new Dictionary<string, PrefabEntry>(StringComparer.Ordinal);
        private readonly List<AiSnapshot> _snapshots = new List<AiSnapshot>();
        private readonly HashSet<string> _dirty = new HashSet<string>(StringComparer.Ordinal);
        private bool _poolReported;
        private bool _loading;
        private FieldInfo _hotelFocusField;
        private bool _hotelFocusFieldResolved;

        public PrefabValueStore(BuildingFieldCache fields, ISessionLog log, Action<string> report)
        {
            _fields = fields;
            _log = log;
            _report = report;
        }

        public void CaptureOriginals()
        {
            lock (_gate)
            {
                if (_entries.Count > 0 || _snapshots.Count > 0)
                    RestoreOriginalsLocked(false);
                _poolReported = false;
                _loading = true;

                var seenNames = new HashSet<string>(StringComparer.Ordinal);
                var skippedDuplicates = new HashSet<string>(StringComparer.Ordinal);
                var names = new List<string>();
                int loaded = PrefabCollection<BuildingInfo>.LoadedCount();
                for (int i = 0; i < loaded; i++)
                {
                    BuildingInfo info = PrefabCollection<BuildingInfo>.GetLoaded((uint)i);
                    if (info == null)
                        continue;
                    string name = info.name;
                    if (string.IsNullOrEmpty(name))
                        continue;
                    if (seenNames.Add(name))
                        names.Add(name);
                    else if (skippedDuplicates.Add(name))
                        _log.Log("Duplicate prefab name '" + name + "' skipped; the resolved prefab is used.");
                }

                var owners = new Dictionary<PlayerBuildingAI, string>(ReferenceComparer<PlayerBuildingAI>.Instance);
                var sharedLogged = new HashSet<PlayerBuildingAI>(ReferenceComparer<PlayerBuildingAI>.Instance);
                foreach (var name in names)
                {
                    try
                    {
                        BuildingInfo info = PrefabCollection<BuildingInfo>.FindLoaded(name);
                        if (info == null || info.m_buildingAI == null)
                            continue;
                        var ai = info.m_buildingAI as PlayerBuildingAI;
                        if (ai == null)
                            continue;

                        string ownerName;
                        bool readOnly = owners.TryGetValue(ai, out ownerName);
                        var entry = new PrefabEntry
                        {
                            Name = name,
                            Category = CategoryOf(info),
                            Info = info,
                            Ai = ai,
                            ReadOnly = readOnly
                        };
                        if (readOnly)
                        {
                            if (sharedLogged.Add(ai))
                                _log.Log("Prefab '" + name + "' shares its AI object with '" + ownerName +
                                    "' and is read-only.");
                        }
                        else
                        {
                            owners.Add(ai, name);
                            var snapshot = CreateSnapshot(ai, info, name);
                            entry.Snapshot = snapshot;
                            _snapshots.Add(snapshot);
                        }
                        _entries[name] = entry;
                    }
                    catch (Exception ex)
                    {
                        _log.Log("Skipped prefab '" + name + "': " + ex.Message);
                    }
                }
            }
        }

        public void RestoreOriginals(bool adjustCampusTotals)
        {
            lock (_gate)
            {
                RestoreOriginalsLocked(adjustCampusTotals);
                _dirty.Clear();
                _poolReported = false;
                _loading = false;
            }
        }

        private void RestoreOriginalsLocked(bool adjustCampusTotals)
        {
            foreach (var snapshot in _snapshots)
            {
                foreach (var pair in snapshot.Fields)
                {
                    FieldSnapshot field = pair.Value;
                    if (!field.Modified)
                        continue;
                    decimal oldValue;
                    bool hasOld = TryReadCurrent(snapshot.Ai, snapshot.Building, pair.Key, field, out oldValue);
                    try
                    {
                        field.Field.SetValue(snapshot.Ai, field.Original);
                    }
                    catch (Exception ex)
                    {
                        _log.Log("Skipped restoring " + snapshot.Building + "." + pair.Key +
                            ": " + ex.Message);
                        continue;
                    }
                    field.Modified = false;
                    FollowOns(snapshot.Info, snapshot.Ai, snapshot.Building, pair.Key, hasOld,
                        oldValue, field.OriginalValue, adjustCampusTotals);
                }
            }
            _snapshots.Clear();
            _entries.Clear();
            _dirty.Clear();
        }

        public bool TryGetOriginal(string building, string field, out decimal value)
        {
            value = 0m;
            lock (_gate)
            {
                PrefabEntry entry;
                if (!_entries.TryGetValue(building, out entry) || entry.ReadOnly || entry.Snapshot == null)
                    return false;
                FieldSnapshot snapshot;
                if (!entry.Snapshot.Fields.TryGetValue(field, out snapshot))
                    return false;
                value = snapshot.OriginalValue;
                return true;
            }
        }

        public bool TryApply(string building, string field, decimal value)
        {
            lock (_gate)
            {
                PrefabEntry entry;
                if (!_entries.TryGetValue(building, out entry))
                    return true;
                if (entry.ReadOnly || entry.Snapshot == null)
                {
                    _log.Log("Skipped " + building + "." + field + ": prefab is read-only.");
                    return true;
                }
                FieldSnapshot snapshot;
                if (!entry.Snapshot.Fields.TryGetValue(field, out snapshot))
                    return true;
                decimal oldValue;
                bool hasOld = TryReadCurrent(entry.Ai, building, field, snapshot, out oldValue);
                try
                {
                    if (!_fields.TryWrite(snapshot.Field, entry.Ai, value))
                    {
                        _log.Log("Skipped " + building + "." + field +
                            ": value cannot be stored without loss.");
                        return false;
                    }
                }
                catch (Exception ex)
                {
                    _log.Log("Skipped " + building + "." + field + ": " + ex.Message);
                    return false;
                }
                snapshot.Modified = value != snapshot.OriginalValue;
                if (!hasOld || oldValue != value)
                {
                    FollowOns(entry.Info, entry.Ai, entry.Name, field, hasOld,
                        oldValue, value, !_loading);
                }
                _dirty.Add(entry.Name);
                return true;
            }
        }

        public bool RestoreFieldOriginal(string building, string field)
        {
            lock (_gate)
            {
                PrefabEntry entry;
                if (!_entries.TryGetValue(building, out entry))
                    return true;
                if (entry.ReadOnly || entry.Snapshot == null)
                    return true;
                FieldSnapshot snapshot;
                if (!entry.Snapshot.Fields.TryGetValue(field, out snapshot))
                    return true;
                if (!snapshot.Modified)
                    return true;
                decimal oldValue;
                bool hasOld = TryReadCurrent(entry.Ai, building, field, snapshot, out oldValue);
                try
                {
                    snapshot.Field.SetValue(entry.Ai, snapshot.Original);
                }
                catch (Exception ex)
                {
                    _log.Log("Skipped restoring " + building + "." + field + ": " + ex.Message);
                    return false;
                }
                snapshot.Modified = false;
                FollowOns(entry.Info, entry.Ai, entry.Name, field, hasOld,
                    oldValue, snapshot.OriginalValue, true);
                _dirty.Add(entry.Name);
                return true;
            }
        }

        public void ApplyFinished()
        {
            lock (_gate)
            {
                _loading = false;
                if (_dirty.Count == 0)
                    return;
                var names = new List<string>(_dirty);
                _dirty.Clear();
                names.Sort(StringComparer.Ordinal);
                foreach (var name in names)
                {
                    PrefabEntry entry;
                    if (_entries.TryGetValue(name, out entry))
                        ResizeStanding(entry);
                }
            }
        }

        public IList<PrefabEntry> GetEntries()
        {
            lock (_gate)
            {
                return new List<PrefabEntry>(_entries.Values);
            }
        }

        public IList<OriginalFieldValue> GetOriginalFields(string building)
        {
            var list = new List<OriginalFieldValue>();
            lock (_gate)
            {
                PrefabEntry entry;
                if (!_entries.TryGetValue(building, out entry) || entry.ReadOnly || entry.Snapshot == null)
                    return list;
                foreach (var definition in Catalog.All)
                {
                    FieldSnapshot snapshot;
                    if (entry.Snapshot.Fields.TryGetValue(definition.Field, out snapshot))
                        list.Add(new OriginalFieldValue(definition.Field, snapshot.OriginalValue));
                }
            }
            return list;
        }

        private AiSnapshot CreateSnapshot(PlayerBuildingAI ai, BuildingInfo info, string building)
        {
            var snapshot = new AiSnapshot { Ai = ai, Info = info, Building = building };
            Dictionary<string, FieldInfo> fields = _fields.GetFields(ai.GetType());
            foreach (var definition in Catalog.All)
            {
                if (Catalog.IsExcludedForClass(definition.Field, ai.GetType()))
                    continue;
                FieldInfo field;
                if (!fields.TryGetValue(definition.Field, out field))
                    continue;
                decimal original;
                try
                {
                    if (!_fields.TryRead(field, ai, out original))
                    {
                        _log.Log("Skipped reading " + building + "." + definition.Field + ".");
                        continue;
                    }
                    snapshot.Fields.Add(definition.Field, new FieldSnapshot
                    {
                        Field = field,
                        Original = field.GetValue(ai),
                        OriginalValue = original
                    });
                }
                catch (Exception ex)
                {
                    _log.Log("Skipped reading " + building + "." + definition.Field + ": " + ex.Message);
                }
            }
            return snapshot;
        }

        private bool TryReadCurrent(PlayerBuildingAI ai, string building, string fieldName,
            FieldSnapshot field, out decimal value)
        {
            value = 0m;
            if (_fields.TryRead(field.Field, ai, out value))
                return true;
            _log.Log("Could not read " + building + "." + fieldName + " before changing it.");
            return false;
        }

        private void FollowOns(BuildingInfo info, PlayerBuildingAI ai, string building, string field,
            bool hasOld, decimal oldValue, decimal newValue, bool adjustCampusTotals)
        {
            try
            {
                if (IsHotelAttractivenessField(field) && ai is HotelAI)
                    UpdateHotelFocus((HotelAI)ai, building);
                if (IsExtractField(field) && ai is ExtractingFacilityAI)
                    CopyExtract((ExtractingFacilityAI)ai, building);
                if (adjustCampusTotals && hasOld && oldValue != newValue && ai is CampusBuildingAI &&
                    field == CampusAttractivenessField)
                {
                    StandingCampus.Adjust(info, (CampusBuildingAI)ai, (long)oldValue,
                        (long)newValue, _log);
                }
            }
            catch (Exception ex)
            {
                _log.Log("Skipped updating copied values for '" + building + "." + field +
                    "': " + ex.Message);
            }
        }

        private static bool IsHotelAttractivenessField(string field)
        {
            return field == "m_sightseeingAttractiveness" ||
                field == "m_shoppingAttractiveness" ||
                field == "m_businessAttractiveness" ||
                field == "m_natureAttractiveness";
        }

        private static bool IsExtractField(string field)
        {
            return field == "m_extractRadius" || field == "m_extractRate" || field == "m_outputRate";
        }

        private void UpdateHotelFocus(HotelAI hotel, string building)
        {
            if (!_hotelFocusFieldResolved)
            {
                _hotelFocusField = typeof(HotelAI).GetField("m_focus",
                    BindingFlags.NonPublic | BindingFlags.Instance);
                _hotelFocusFieldResolved = true;
                if (_hotelFocusField == null)
                    _log.Log("Could not find HotelAI.m_focus to update hotel focus.");
            }
            if (_hotelFocusField == null)
                return;
            HotelAI.HotelFocus focus = HotelAI.HotelFocus.None;
            if (hotel.m_sightseeingAttractiveness > 0)
                focus |= HotelAI.HotelFocus.Sightseeing;
            if (hotel.m_shoppingAttractiveness > 0)
                focus |= HotelAI.HotelFocus.Shopping;
            if (hotel.m_businessAttractiveness > 0)
                focus |= HotelAI.HotelFocus.Business;
            if (hotel.m_natureAttractiveness > 0)
                focus |= HotelAI.HotelFocus.Nature;
            try
            {
                _hotelFocusField.SetValue(hotel, focus);
            }
            catch (Exception ex)
            {
                _log.Log("Skipped updating hotel focus for '" + building + "': " + ex.Message);
            }
        }

        private void CopyExtract(ExtractingFacilityAI facility, string building)
        {
            if (facility.m_info == null || facility.m_info.m_subBuildings == null)
                return;
            for (int i = 0; i < facility.m_info.m_subBuildings.Length; i++)
            {
                BuildingInfo subInfo = facility.m_info.m_subBuildings[i].m_buildingInfo;
                if (subInfo == null)
                    continue;
                ExtractingDummyAI dummy = subInfo.m_buildingAI as ExtractingDummyAI;
                if (dummy == null)
                    dummy = subInfo.GetComponent<ExtractingDummyAI>();
                if (dummy == null)
                    continue;
                dummy.m_extractRadius = facility.m_extractRadius;
                dummy.m_extractRate = facility.m_extractRate;
                dummy.m_outputRate = facility.m_outputRate;
            }
        }

        private void ResizeStanding(PrefabEntry entry)
        {
            try
            {
                bool reported = _poolReported;
                StandingBuildingUnits.Resize(entry.Info, entry.Ai, _log, _report, ref reported);
                _poolReported = reported;
            }
            catch (Exception ex)
            {
                _log.Log("Skipped resizing standing buildings for '" + entry.Name + "': " + ex.Message);
            }
        }

        private static string CategoryOf(BuildingInfo info)
        {
            if (info == null || info.m_class == null)
                return string.Empty;
            return info.m_class.m_service.ToString();
        }
    }
}
