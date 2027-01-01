using System;
using System.Collections.Generic;
using CustomizeItRevisited.Core;

namespace CustomizeItRevisited
{
    public sealed class EditableBuildingInfo
    {
        internal EditableBuildingInfo(string name, string title, string category, int changedFieldCount)
        {
            Name = name;
            Title = title;
            Category = category;
            ChangedFieldCount = changedFieldCount;
        }

        public string Name { get; private set; }
        public string Title { get; private set; }
        public string Category { get; private set; }
        public int ChangedFieldCount { get; private set; }
        public bool Changed { get { return ChangedFieldCount > 0; } }
    }

    public sealed class BuildingValueInfo
    {
        internal BuildingValueInfo(ValueDefinition definition, decimal original, decimal current, bool changed)
        {
            Field = definition.Field;
            Label = definition.Label;
            Category = definition.Category;
            Kind = definition.Kind;
            Min = definition.Min;
            Max = definition.Max;
            UnitHint = definition.UnitHint;
            Original = original;
            Current = current;
            Changed = changed;
        }

        public string Field { get; private set; }
        public string Label { get; private set; }
        public ValueCategory Category { get; private set; }
        public ValueKind Kind { get; private set; }
        public decimal Min { get; private set; }
        public decimal Max { get; private set; }
        public string UnitHint { get; private set; }
        public decimal Original { get; private set; }
        public decimal Current { get; private set; }
        public bool Changed { get; private set; }
    }

    public sealed class ValuesChangedEventArgs : EventArgs
    {
        public ValuesChangedEventArgs(IList<string> buildings)
        {
            Buildings = buildings;
        }

        public IList<string> Buildings { get; private set; }
    }

    public static class GameApi
    {
        private delegate void MutationBody(CityChanges changes, PrefabValueStore store);

        public static event EventHandler<ValuesChangedEventArgs> ValuesChanged;

        // Main thread.
        public static IList<EditableBuildingInfo> ListEditableBuildings()
        {
            PrefabValueStore store = ModHost.Store;
            GameSession session = ModHost.Session;
            var changedCounts = new Dictionary<string, int>(StringComparer.Ordinal);
            session.Read(delegate(CityChanges changes)
            {
                foreach (var name in changes.ChangedBuildings)
                    changedCounts[name] = changes.ChangedFieldCount(name);
            });

            var result = new List<EditableBuildingInfo>();
            foreach (var entry in store.GetEntries())
            {
                if (entry.ReadOnly)
                    continue;
                int count;
                changedCounts.TryGetValue(entry.Name, out count);
                result.Add(new EditableBuildingInfo(entry.Name, entry.Title, entry.Category, count));
            }
            result.Sort(delegate(EditableBuildingInfo left, EditableBuildingInfo right)
            {
                return string.CompareOrdinal(left.Title, right.Title);
            });
            return result;
        }

        // Main thread.
        public static IList<BuildingValueInfo> ReadValues(string building)
        {
            var result = new List<BuildingValueInfo>();
            if (building == null)
                return result;
            PrefabValueStore store = ModHost.Store;
            GameSession session = ModHost.Session;
            IList<OriginalFieldValue> originals = store.GetOriginalFields(building);
            var changed = new Dictionary<string, decimal>(StringComparer.Ordinal);
            session.Read(delegate(CityChanges changes)
            {
                foreach (var pair in changes.GetChanges(building))
                    changed[pair.Key] = pair.Value;
            });

            foreach (var original in originals)
            {
                var definition = Catalog.Find(original.Field);
                if (definition == null)
                    continue;
                decimal stored;
                bool isChanged = changed.TryGetValue(original.Field, out stored);
                result.Add(new BuildingValueInfo(definition, original.Value,
                    isChanged ? stored : original.Value, isChanged));
            }
            return result;
        }

        // Main thread.
        public static CopiedValues CopyValues(string building)
        {
            CopiedValues copied = null;
            ModHost.Session.Read(delegate(CityChanges changes)
            {
                copied = changes.Copy(building);
            });
            return copied;
        }

        // Main thread; the change runs on the simulation thread and raises ValuesChanged on the main thread.
        public static void SetValue(string building, string field, string text)
        {
            QueueMutation("set", building, delegate(CityChanges changes, PrefabValueStore store)
            {
                changes.Set(building, field, text, store.TryGetOriginal);
            });
        }

        // Main thread; the change runs on the simulation thread and raises ValuesChanged on the main thread.
        public static void ResetValue(string building, string field)
        {
            QueueMutation("reset", building, delegate(CityChanges changes, PrefabValueStore store)
            {
                changes.ResetValue(building, field);
            });
        }

        // Main thread; the change runs on the simulation thread and raises ValuesChanged on the main thread.
        public static void ResetBuilding(string building)
        {
            QueueMutation("reset building", building, delegate(CityChanges changes, PrefabValueStore store)
            {
                changes.ResetBuilding(building);
            });
        }

        // Main thread; the change runs on the simulation thread and raises ValuesChanged on the main thread.
        public static void PasteValues(string building, CopiedValues copied)
        {
            QueueMutation("paste", building, delegate(CityChanges changes, PrefabValueStore store)
            {
                changes.Paste(building, copied, store.TryGetOriginal);
            });
        }

        // Main thread; the change runs on the simulation thread and raises ValuesChanged on the main thread.
        public static void MultiplyValues(IList<string> buildings, ValueCategory category, string factorText)
        {
            var names = buildings == null ? new List<string>() : new List<string>(buildings);
            QueueMutation("multiply", null, delegate(CityChanges changes, PrefabValueStore store)
            {
                changes.Multiply(names, category, factorText, store.TryGetOriginal);
            });
        }

        // Main thread; the change runs on the simulation thread and raises ValuesChanged on the main thread.
        public static void Undo()
        {
            QueueMutation("undo", null, delegate(CityChanges changes, PrefabValueStore store)
            {
                changes.Undo();
            });
        }

        internal static void RaiseValuesChangedForLoad()
        {
            var buildings = new List<string>();
            ModHost.Session.Read(delegate(CityChanges changes)
            {
                foreach (var name in changes.ChangedBuildings)
                    buildings.Add(name);
            });
            if (buildings.Count > 0)
                RaiseValuesChanged(buildings);
        }

        private static void QueueMutation(string label, string building, MutationBody body)
        {
            GameSession session = ModHost.Session;
            PrefabValueStore store = ModHost.Store;
            long token = session.CurrentToken;
            ModHost.QueueSimulation(delegate
            {
                var affected = new List<string>();
                bool ran = session.RunQueued(token, delegate(CityChanges changes)
                {
                    var before = Snapshot(changes);
                    try
                    {
                        body(changes, store);
                    }
                    catch (Exception ex)
                    {
                        ModHost.Log("Skipped " + label + ": " + ex.Message);
                    }
                    var after = Snapshot(changes);
                    ApplyDiff(store, before, after, affected);
                    try
                    {
                        store.ApplyFinished();
                    }
                    catch (Exception ex)
                    {
                        ModHost.Log("Skipped finishing building values: " + ex.Message);
                    }
                });
                if (!ran)
                    return;
                var sortedAffected = new List<string>(affected);
                sortedAffected.Sort(StringComparer.Ordinal);
                ModHost.QueueMain(delegate
                {
                    ModHost.ShowPendingReport();
                    if (sortedAffected.Count > 0)
                        RaiseValuesChanged(sortedAffected);
                });
            });
        }

        private static Dictionary<string, Dictionary<string, decimal>> Snapshot(CityChanges changes)
        {
            var snapshot = new Dictionary<string, Dictionary<string, decimal>>(StringComparer.Ordinal);
            foreach (var building in changes.ChangedBuildings)
            {
                var fields = new Dictionary<string, decimal>(StringComparer.Ordinal);
                foreach (var pair in changes.GetChanges(building))
                    fields[pair.Key] = pair.Value;
                snapshot[building] = fields;
            }
            return snapshot;
        }

        private static void ApplyDiff(PrefabValueStore store,
            Dictionary<string, Dictionary<string, decimal>> before,
            Dictionary<string, Dictionary<string, decimal>> after,
            List<string> affected)
        {
            var buildings = new HashSet<string>(StringComparer.Ordinal);
            foreach (var name in before.Keys)
                buildings.Add(name);
            foreach (var name in after.Keys)
                buildings.Add(name);

            foreach (var building in buildings)
            {
                Dictionary<string, decimal> beforeFields;
                Dictionary<string, decimal> afterFields;
                if (!before.TryGetValue(building, out beforeFields))
                    beforeFields = new Dictionary<string, decimal>(StringComparer.Ordinal);
                if (!after.TryGetValue(building, out afterFields))
                    afterFields = new Dictionary<string, decimal>(StringComparer.Ordinal);

                var fields = new HashSet<string>(StringComparer.Ordinal);
                foreach (var field in beforeFields.Keys)
                    fields.Add(field);
                foreach (var field in afterFields.Keys)
                    fields.Add(field);

                bool buildingChanged = false;
                foreach (var field in fields)
                {
                    decimal beforeValue, afterValue;
                    bool hadBefore = beforeFields.TryGetValue(field, out beforeValue);
                    bool hasAfter = afterFields.TryGetValue(field, out afterValue);
                    if (hadBefore && hasAfter && beforeValue == afterValue)
                        continue;
                    if (!hadBefore && !hasAfter)
                        continue;
                    buildingChanged = true;
                    if (hasAfter)
                        store.TryApply(building, field, afterValue);
                    else
                        store.RestoreFieldOriginal(building, field);
                }
                if (buildingChanged)
                    affected.Add(building);
            }
        }

        private static void RaiseValuesChanged(IList<string> buildings)
        {
            EventHandler<ValuesChangedEventArgs> handler = ValuesChanged;
            if (handler == null)
                return;
            var args = new ValuesChangedEventArgs(buildings);
            foreach (Delegate subscriber in handler.GetInvocationList())
            {
                try
                {
                    ((EventHandler<ValuesChangedEventArgs>)subscriber)(null, args);
                }
                catch (Exception ex)
                {
                    ModHost.Log("A ValuesChanged subscriber failed: " + ex.Message);
                }
            }
        }
    }
}
