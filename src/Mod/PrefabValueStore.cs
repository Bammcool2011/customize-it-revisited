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
        public string Title;
        public string Category;
        public BuildingInfo Info;
        public PlayerBuildingAI Ai;
        public bool ReadOnly;
        public AiSnapshot Snapshot;
    }

    internal sealed class FieldSnapshot
    {
        public FieldInfo Field;
        public object Original;
        public decimal OriginalValue;
    }

    internal sealed class AiSnapshot
    {
        public PlayerBuildingAI Ai;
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
        private readonly object _gate = new object();
        private readonly BuildingFieldCache _fields;
        private readonly ISessionLog _log;
        private readonly Action<string> _report;
        private readonly Dictionary<string, PrefabEntry> _entries =
            new Dictionary<string, PrefabEntry>(StringComparer.Ordinal);
        private readonly List<AiSnapshot> _snapshots = new List<AiSnapshot>();
        private readonly HashSet<string> _dirty = new HashSet<string>(StringComparer.Ordinal);
        private bool _poolReported;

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
                    RestoreOriginalsLocked();
                _poolReported = false;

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
                            Title = info.name,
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
                            var snapshot = CreateSnapshot(ai, name);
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

        public void RestoreOriginals()
        {
            lock (_gate)
            {
                RestoreOriginalsLocked();
            }
        }

        private void RestoreOriginalsLocked()
        {
            foreach (var snapshot in _snapshots)
            {
                foreach (var pair in snapshot.Fields)
                {
                    try
                    {
                        pair.Value.Field.SetValue(snapshot.Ai, pair.Value.Original);
                    }
                    catch (Exception ex)
                    {
                        _log.Log("Skipped restoring " + snapshot.Building + "." + pair.Key +
                            ": " + ex.Message);
                    }
                }
            }
            _snapshots.Clear();
            _entries.Clear();
            _dirty.Clear();
            _poolReported = false;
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
                    return false;
                if (entry.ReadOnly || entry.Snapshot == null)
                {
                    _log.Log("Skipped " + building + "." + field + ": prefab is read-only.");
                    return false;
                }
                FieldSnapshot snapshot;
                if (!entry.Snapshot.Fields.TryGetValue(field, out snapshot))
                    return false;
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
                _dirty.Add(entry.Name);
                return true;
            }
        }

        public bool RestoreFieldOriginal(string building, string field)
        {
            lock (_gate)
            {
                PrefabEntry entry;
                if (!_entries.TryGetValue(building, out entry) || entry.ReadOnly || entry.Snapshot == null)
                    return false;
                FieldSnapshot snapshot;
                if (!entry.Snapshot.Fields.TryGetValue(field, out snapshot))
                    return false;
                try
                {
                    snapshot.Field.SetValue(entry.Ai, snapshot.Original);
                }
                catch (Exception ex)
                {
                    _log.Log("Skipped restoring " + building + "." + field + ": " + ex.Message);
                    return false;
                }
                _dirty.Add(entry.Name);
                return true;
            }
        }

        public void ApplyFinished()
        {
            lock (_gate)
            {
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

        private AiSnapshot CreateSnapshot(PlayerBuildingAI ai, string building)
        {
            var snapshot = new AiSnapshot { Ai = ai, Building = building };
            Dictionary<string, FieldInfo> fields = _fields.GetFields(ai.GetType());
            foreach (var definition in Catalog.All)
            {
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
