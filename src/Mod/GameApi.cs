using System;
using System.Collections.Generic;
using ColossalFramework;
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
        private delegate TResult MutationBody<TResult>(CityChanges changes, PrefabValueStore store);
        private delegate TResult ResultMaker<TResult>();

        public static event EventHandler<ValuesChangedEventArgs> ValuesChanged;

        // Main thread. Raised once each time a city finishes loading, read-only included.
        public static event EventHandler CityLoaded;

        // Main thread.
        public static CityStatus GetCityStatus()
        {
            GameSession session = ModHost.Session;
            if (!session.IsActive)
                return CityStatus.Inactive;
            return session.IsReadOnly ? CityStatus.ReadOnly : CityStatus.Active;
        }

        // Main thread.
        public static bool CanUndo()
        {
            bool canUndo = false;
            ModHost.Session.Read(delegate(CityChanges changes)
            {
                canUndo = changes.CanUndo;
            });
            return canUndo;
        }

        // Main thread. The panel shows one placed building; edits apply to that building's prefab type.
        public static EditableBuildingInfo GetPlacedBuilding(ushort buildingId)
        {
            if (buildingId == 0)
                return null;
            GameSession session = ModHost.Session;
            if (!session.IsActive)
                return null;
            if (!Singleton<BuildingManager>.exists)
                return null;
            BuildingManager manager = Singleton<BuildingManager>.instance;
            if (manager == null || buildingId >= manager.m_buildings.m_buffer.Length)
                return null;
            Building building = manager.m_buildings.m_buffer[buildingId];
            BuildingInfo info = building.Info;
            if (info == null)
                return null;
            return FindEditableBuilding(info.name);
        }

        // Main thread.
        public static EditableBuildingInfo FindEditableBuilding(string name)
        {
            if (name == null)
                return null;
            GameSession session = ModHost.Session;
            if (!session.IsActive)
                return null;
            PrefabValueStore store = ModHost.Store;
            ISessionLog log = ModHost.LogSink;
            int changed = 0;
            session.Read(delegate(CityChanges changes)
            {
                changed = changes.ChangedFieldCount(name);
            });
            foreach (PrefabEntry entry in store.GetEntries())
            {
                if (!string.Equals(entry.Name, name, StringComparison.Ordinal) || entry.ReadOnly)
                    continue;
                return new EditableBuildingInfo(entry.Name, entry.GetTitle(log), entry.Category, changed);
            }
            return null;
        }

        // Main thread.
        public static IList<EditableBuildingInfo> ListEditableBuildings()
        {
            PrefabValueStore store = ModHost.Store;
            GameSession session = ModHost.Session;
            ISessionLog log = ModHost.LogSink;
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
                result.Add(new EditableBuildingInfo(entry.Name, entry.GetTitle(log), entry.Category, count));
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

        // Main thread. Callback always runs on the main thread, also when no city is active or nothing changed.
        public static void SetValue(string building, string field, string text, Action<SetResult> callback)
        {
            RunMutation("set", delegate(CityChanges changes, PrefabValueStore store)
            {
                return changes.Set(building, field, text, store.TryGetOriginal);
            }, delegate
            {
                return new SetResult(SetOutcome.NoCity, Catalog.Find(field), false);
            }, callback);
        }

        // Main thread. Callback always runs on the main thread, also when no city is active or nothing changed.
        public static void ResetValue(string building, string field, Action<bool> callback)
        {
            RunMutation("reset", delegate(CityChanges changes, PrefabValueStore store)
            {
                return changes.ResetValue(building, field);
            }, delegate
            {
                return false;
            }, callback);
        }

        // Main thread. Callback always runs on the main thread, also when no city is active or nothing changed.
        public static void ResetBuilding(string building, Action<bool> callback)
        {
            RunMutation("reset building", delegate(CityChanges changes, PrefabValueStore store)
            {
                return changes.ResetBuilding(building);
            }, delegate
            {
                return false;
            }, callback);
        }

        // Main thread. Callback always runs on the main thread, also when no city is active or nothing changed.
        public static void PasteValues(string building, CopiedValues copied, Action<PasteResult> callback)
        {
            RunMutation("paste", delegate(CityChanges changes, PrefabValueStore store)
            {
                return changes.Paste(building, copied, store.TryGetOriginal);
            }, delegate
            {
                return PasteResult.Inactive(copied == null ? 0 : copied.Count);
            }, callback);
        }

        // Main thread. Callback always runs on the main thread, also when no city is active or nothing changed.
        public static void MultiplyValues(IList<string> buildings, ValueCategory category, string factorText,
            Action<MultiplyResult> callback)
        {
            var names = buildings == null ? new List<string>() : new List<string>(buildings);
            RunMutation("multiply", delegate(CityChanges changes, PrefabValueStore store)
            {
                return changes.Multiply(names, category, factorText, store.TryGetOriginal);
            }, delegate
            {
                return MultiplyResult.Inactive();
            }, callback);
        }

        // Main thread. Callback always runs on the main thread, also when no city is active or nothing undone.
        public static void Undo(Action<bool> callback)
        {
            RunMutation("undo", delegate(CityChanges changes, PrefabValueStore store)
            {
                return changes.Undo();
            }, delegate
            {
                return false;
            }, callback);
        }

        internal static void RaiseCityLoaded()
        {
            EventHandler handler = CityLoaded;
            if (handler == null)
                return;
            foreach (Delegate subscriber in handler.GetInvocationList())
            {
                try
                {
                    ((EventHandler)subscriber)(null, EventArgs.Empty);
                }
                catch (Exception ex)
                {
                    ModHost.Log("A CityLoaded subscriber failed: " + ex.Message);
                }
            }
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

        private static void RunMutation<TResult>(string label, MutationBody<TResult> body,
            ResultMaker<TResult> inactiveResult, Action<TResult> callback)
        {
            GameSession session = ModHost.Session;
            if (!session.IsActive || session.IsReadOnly)
            {
                Deliver(callback, inactiveResult());
                return;
            }

            PrefabValueStore store = ModHost.Store;
            long token = session.CurrentToken;
            bool queued = ModHost.QueueSimulation(delegate
            {
                var affected = new List<string>();
                TResult result = inactiveResult();
                bool ran = session.RunQueued(token, delegate(CityChanges changes)
                {
                    result = inactiveResult();
                    var before = Snapshot(changes);
                    try
                    {
                        result = body(changes, store);
                    }
                    catch (Exception ex)
                    {
                        ModHost.Log("Skipped " + label + ": " + ex.Message);
                    }
                    var after = Snapshot(changes);
                    ApplyDiff(changes, store, before, after, affected);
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
                {
                    result = inactiveResult();
                    affected.Clear();
                }
                var sortedAffected = new List<string>(affected);
                sortedAffected.Sort(StringComparer.Ordinal);
                Action finish = delegate
                {
                    ModHost.ShowPendingReport();
                    if (sortedAffected.Count > 0)
                        RaiseValuesChanged(sortedAffected);
                    Deliver(callback, result);
                };
                if (!ModHost.QueueMain(finish))
                    finish();
            });
            if (!queued)
                Deliver(callback, inactiveResult());
        }

        private static void Deliver<TResult>(Action<TResult> callback, TResult result)
        {
            if (callback == null)
                return;
            try
            {
                callback(result);
            }
            catch (Exception ex)
            {
                ModHost.Log("A GameApi callback failed: " + ex.Message);
            }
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

        private static void ApplyDiff(CityChanges changes, PrefabValueStore store,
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

                    bool applied;
                    try
                    {
                        applied = hasAfter
                            ? store.TryApply(building, field, afterValue)
                            : store.RestoreFieldOriginal(building, field);
                    }
                    catch (Exception ex)
                    {
                        applied = false;
                        ModHost.Log("Skipped " + building + "." + field + ": " + ex.Message);
                    }
                    if (!applied)
                    {
                        changes.RestoreFieldForRollback(building, field, hadBefore, beforeValue);
                        ModHost.Log("Did not record " + building + "." + field +
                            ": the game value could not be written.");
                        continue;
                    }
                    buildingChanged = true;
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
