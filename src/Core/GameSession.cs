using System;
using System.Collections.Generic;
using System.Globalization;

namespace CustomizeItRevisited.Core
{
    public enum WorldKind
    {
        None,
        Game,
        Editor
    }

    public enum SaveAction
    {
        DoNothing,
        Erase,
        Write
    }

    public sealed class SaveOutput
    {
        public SaveOutput(SaveAction action, byte[] bytes)
        {
            Action = action;
            Bytes = bytes;
        }

        public SaveAction Action { get; private set; }
        public byte[] Bytes { get; private set; }
    }

    public interface IPrefabValueStore
    {
        void CaptureOriginals();
        void RestoreOriginals(bool adjustCampusTotals);
        bool TryGetOriginal(string building, string field, out decimal value);
        bool TryApply(string building, string field, decimal value);
        void ApplyFinished();
    }

    public interface IHotelPriceTargets
    {
        bool TryGetHotelType(int buildingId, out string building);
        void SetRoomCostTarget(int buildingId, int price);
    }

    public interface ISessionLog
    {
        void Log(string message);
    }

    public sealed class GameSession
    {
        private static readonly ISessionLog SilentLog = new NullLog();

        private readonly object _gate = new object();
        private readonly ISessionLog _log;
        private long _token;
        private WorldKind _world = WorldKind.None;
        private bool _active;
        private bool _readOnly;
        private bool _loadPending;
        private byte[] _pendingRaw;
        private byte[] _loadingRaw;
        private byte[] _rawData;
        private SaveReadResult _loadResult;
        private CityChanges _changes;
        private string _pendingReport;

        public GameSession(ISessionLog log)
        {
            _log = log ?? SilentLog;
        }

        public bool IsActive
        {
            get { lock (_gate) return _active; }
        }

        public bool IsReadOnly
        {
            get { lock (_gate) return _readOnly; }
        }

        public long CurrentToken
        {
            get { lock (_gate) return _token; }
        }

        public void OnLoadData(byte[] data)
        {
            lock (_gate)
            {
                _pendingRaw = data == null ? null : (byte[])data.Clone();
            }
        }

        public void SetEditor()
        {
            lock (_gate)
            {
                _token++;
                _world = WorldKind.Editor;
                ClearCityState();
            }
        }

        public long BeginGameLoad()
        {
            lock (_gate)
            {
                byte[] raw = _pendingRaw;
                _token++;
                _world = WorldKind.Game;
                ClearCityState();
                _loadingRaw = raw;
                _loadPending = true;
                return _token;
            }
        }

        public bool CompleteGameLoad(long token, IPrefabValueStore store, IHotelPriceTargets hotels)
        {
            lock (_gate)
            {
                if (token != _token || !_loadPending || _world != WorldKind.Game || store == null)
                    return false;

                _loadPending = false;
                byte[] raw = _loadingRaw;
                _loadingRaw = null;
                SaveReadResult result = SaveCodec.Read(raw);
                _loadResult = result;

                try
                {
                    store.CaptureOriginals();
                }
                catch (Exception ex)
                {
                    _log.Log("Could not capture building originals: " + ex.Message);
                    _rawData = raw;
                    _readOnly = true;
                    _active = true;
                    _changes = null;
                    return true;
                }

                if (result.Status == SaveStatus.Damaged || result.Status == SaveStatus.NewerVersion)
                {
                    _rawData = raw;
                    _readOnly = true;
                    _changes = null;
                    _active = true;
                    AddReportLocked(ReportForUnreadable(result));
                    return true;
                }

                _readOnly = false;
                _rawData = null;
                _changes = result.Changes;
                _active = true;

                try
                {
                    _changes.PruneEqualToOriginals(store.TryGetOriginal);
                }
                catch (Exception ex)
                {
                    _log.Log("Skipped pruning saved values: " + ex.Message);
                }

                ApplyKnownChanges(store);
                try
                {
                    store.ApplyFinished();
                }
                catch (Exception ex)
                {
                    _log.Log("Skipped finishing building values: " + ex.Message);
                }
                ApplyHotelPrices(result.HotelPrices, hotels);
                if (result.UnappliedCount > 0)
                    AddReportLocked(UnappliedReport(result));
                return true;
            }
        }

        public void Unload(IPrefabValueStore store)
        {
            RestoreAndClear(store, false);
        }

        public void Release(IPrefabValueStore store)
        {
            RestoreAndClear(store, true);
        }

        private void RestoreAndClear(IPrefabValueStore store, bool adjustCampusTotals)
        {
            lock (_gate)
            {
                _token++;
                _active = false;
                _world = WorldKind.None;
                ClearCityState();
                if (store == null)
                    return;
                try
                {
                    store.RestoreOriginals(adjustCampusTotals);
                }
                catch (Exception ex)
                {
                    _log.Log("Could not restore building originals: " + ex.Message);
                }
            }
        }

        private void ClearCityState()
        {
            _active = false;
            _readOnly = false;
            _loadPending = false;
            _loadingRaw = null;
            _pendingRaw = null;
            _rawData = null;
            _loadResult = null;
            _changes = null;
            _pendingReport = null;
        }

        public bool RunQueued(long token, Action<CityChanges> action)
        {
            lock (_gate)
            {
                if (token != _token)
                    return false;
                return EditLocked(token, action);
            }
        }

        public bool Read(Action<CityChanges> reader)
        {
            if (reader == null)
                return false;
            lock (_gate)
            {
                if (!_active || _world != WorldKind.Game || _readOnly || _changes == null)
                    return false;
                try
                {
                    reader(_changes);
                    return true;
                }
                catch (Exception ex)
                {
                    _log.Log("Could not read city values: " + ex.Message);
                    return false;
                }
            }
        }

        private bool EditLocked(long token, Action<CityChanges> action)
        {
            if (action == null || token != _token || !_active || _world != WorldKind.Game ||
                _readOnly || _changes == null)
                return false;
            try
            {
                action(_changes);
                return true;
            }
            catch (Exception ex)
            {
                _log.Log("Could not change city values: " + ex.Message);
                return false;
            }
        }

        public SaveOutput Save(IList<HotelRoomPrice> hotelPrices)
        {
            lock (_gate)
            {
                if (!_active || _world != WorldKind.Game)
                    return new SaveOutput(SaveAction.DoNothing, null);

                if (_readOnly)
                    return new SaveOutput(SaveAction.Write, _rawData == null ? new byte[0] : (byte[])_rawData.Clone());

                if (_loadResult == null || _changes == null)
                    return new SaveOutput(SaveAction.DoNothing, null);

                if (hotelPrices != null)
                    _changes.ReplaceHotelPrices(hotelPrices);

                if (_changes.TotalChanges == 0 && _changes.UnknownCount == 0 && _changes.UnappliedCount == 0)
                    return new SaveOutput(SaveAction.Erase, null);

                return new SaveOutput(SaveAction.Write, SaveCodec.WriteBytes(_loadResult));
            }
        }

        public void AddReport(string message)
        {
            if (string.IsNullOrEmpty(message))
                return;
            lock (_gate)
            {
                AddReportLocked(message);
            }
        }

        public string TakeReport()
        {
            lock (_gate)
            {
                string report = _pendingReport;
                _pendingReport = null;
                return report;
            }
        }

        private void AddReportLocked(string message)
        {
            if (string.IsNullOrEmpty(message))
                return;
            _pendingReport = string.IsNullOrEmpty(_pendingReport)
                ? message
                : _pendingReport + "\n" + message;
        }

        private void ApplyKnownChanges(IPrefabValueStore store)
        {
            var buildings = new List<string>(_changes.Known.Keys);
            buildings.Sort(StringComparer.Ordinal);
            foreach (var building in buildings)
            {
                Dictionary<string, decimal> fields;
                if (!_changes.Known.TryGetValue(building, out fields))
                    continue;
                var names = new List<string>(fields.Keys);
                names.Sort(StringComparer.Ordinal);
                foreach (var field in names)
                {
                    decimal value = fields[field];
                    bool applied;
                    string failure = null;
                    try
                    {
                        applied = store.TryApply(building, field, value);
                    }
                    catch (Exception ex)
                    {
                        applied = false;
                        failure = ex.Message;
                    }
                    if (!applied)
                    {
                        if (HasOriginal(store, building, field))
                            _changes.RemoveKnown(building, field);
                        if (failure != null)
                            _log.Log("Skipped " + building + "." + field + ": " + failure);
                    }
                }
            }
        }

        private bool HasOriginal(IPrefabValueStore store, string building, string field)
        {
            try
            {
                decimal original;
                return store.TryGetOriginal(building, field, out original);
            }
            catch (Exception)
            {
                return false;
            }
        }

        private void ApplyHotelPrices(IList<HotelRoomPrice> prices, IHotelPriceTargets hotels)
        {
            if (hotels == null || prices == null)
                return;
            foreach (var price in prices)
            {
                try
                {
                    string building;
                    if (!hotels.TryGetHotelType(price.BuildingId, out building) ||
                        !string.Equals(building, price.Building, StringComparison.Ordinal))
                        continue;
                    hotels.SetRoomCostTarget(price.BuildingId, price.Price);
                }
                catch (Exception ex)
                {
                    _log.Log("Skipped hotel price for building " +
                        price.BuildingId.ToString(CultureInfo.InvariantCulture) + ": " + ex.Message);
                }
            }
        }

        private static string ReportForUnreadable(SaveReadResult result)
        {
            if (result.Status == SaveStatus.NewerVersion)
                return "The saved Customize It Revisited data was made by a newer version and was not changed.";
            return "The saved Customize It Revisited data is damaged and was not changed.";
        }

        private static string UnappliedReport(SaveReadResult result)
        {
            var names = new List<string>();
            foreach (var entry in result.Unapplied)
                names.Add(entry.Building + "." + entry.Field);
            return result.UnappliedCount.ToString(CultureInfo.InvariantCulture) +
                " saved value(s) were kept but not applied: " + string.Join(", ", names.ToArray());
        }

        private sealed class NullLog : ISessionLog
        {
            public void Log(string message)
            {
            }
        }
    }
}
