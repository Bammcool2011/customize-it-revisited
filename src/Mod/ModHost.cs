using System;
using System.Collections.Generic;
using ColossalFramework.UI;
using CustomizeItRevisited.Core;
using ICities;
using UnityEngine;

namespace CustomizeItRevisited
{
    internal static class ModHost
    {
        private const string Prefix = "[CustomizeItRevisited] ";
        private static readonly object Gate = new object();
        private static bool _initialized;
        private static ILoading _loading;
        private static ISessionLog _log;
        private static GameSession _session;
        private static PrefabValueStore _store;
        private static HotelPriceTargets _hotels;

        internal static GameSession Session
        {
            get
            {
                EnsureInitialized();
                return _session;
            }
        }

        internal static PrefabValueStore Store
        {
            get
            {
                EnsureInitialized();
                return _store;
            }
        }

        internal static HotelPriceTargets Hotels
        {
            get
            {
                EnsureInitialized();
                return _hotels;
            }
        }

        internal static ISessionLog LogSink
        {
            get
            {
                EnsureInitialized();
                return _log;
            }
        }

        private static void EnsureInitialized()
        {
            lock (Gate)
            {
                if (_initialized)
                    return;
                _log = new UnityLog();
                _session = new GameSession(_log);
                _store = new PrefabValueStore(new BuildingFieldCache(), _log,
                    delegate(string message)
                    {
                        var session = _session;
                        if (session != null)
                            session.AddReport(message);
                    });
                _hotels = new HotelPriceTargets(_log);
                _initialized = true;
            }
        }

        internal static void AttachLoading(ILoading loading)
        {
            EnsureInitialized();
            lock (Gate)
            {
                _loading = loading;
            }
        }

        internal static void Log(string message)
        {
            try
            {
                Debug.LogWarning(Prefix + message);
            }
            catch (Exception)
            {
            }
        }

        internal static bool IsGameMode(LoadMode mode)
        {
            switch (mode)
            {
                case LoadMode.NewGame:
                case LoadMode.LoadGame:
                case LoadMode.NewScenarioFromGame:
                case LoadMode.NewScenarioFromMap:
                case LoadMode.LoadScenario:
                case LoadMode.NewGameFromScenario:
                case LoadMode.UpdateScenarioFromGame:
                case LoadMode.UpdateScenarioFromMap:
                    return true;
                default:
                    return false;
            }
        }

        internal static void SetEditor()
        {
            try
            {
                UnloadCity();
                Session.SetEditor();
            }
            catch (Exception ex)
            {
                Log("Could not enter editor mode: " + ex.Message);
            }
        }

        internal static void BeginGameLevel()
        {
            GameSession session = Session;
            PrefabValueStore store = Store;
            HotelPriceTargets hotels = Hotels;
            long token = session.BeginGameLoad();
            QueueSimulation(delegate
            {
                bool loaded;
                try
                {
                    loaded = session.CompleteGameLoad(token, store, hotels);
                }
                catch (Exception ex)
                {
                    Log("Could not apply saved values: " + ex.Message);
                    return;
                }
                if (!loaded)
                    return;
                QueueMain(delegate
                {
                    ShowPendingReport();
                    GameApi.RaiseValuesChangedForLoad();
                    GameApi.RaiseCityLoaded();
                });
            });
        }

        internal static void UnloadCity()
        {
            try
            {
                Session.Unload(Store);
            }
            catch (Exception ex)
            {
                Log("Could not restore originals on unload: " + ex.Message);
            }
        }

        internal static void ReleaseOriginals(string caller)
        {
            try
            {
                Session.Release(Store);
            }
            catch (Exception ex)
            {
                Log("Could not restore originals during " + caller + ": " + ex.Message);
            }
        }

        internal static void LoadData(byte[] raw)
        {
            try
            {
                Session.OnLoadData(raw);
            }
            catch (Exception ex)
            {
                Log("Could not read saved data: " + ex.Message);
            }
        }

        internal static void SaveCity(ISerializableData data, string id)
        {
            if (data == null)
                return;
            try
            {
                GameSession session = Session;
                if (!session.IsActive)
                    return;
                IList<HotelRoomPrice> prices = null;
                if (!session.IsReadOnly)
                {
                    try
                    {
                        prices = HotelPriceTargets.Collect(session, LogSink);
                    }
                    catch (Exception ex)
                    {
                        Log("Skipped collecting hotel prices: " + ex.Message);
                    }
                }
                SaveOutput output = session.Save(prices);
                if (output.Action == SaveAction.Write)
                    data.SaveData(id, output.Bytes);
                else if (output.Action == SaveAction.Erase)
                    data.EraseData(id);
            }
            catch (Exception ex)
            {
                Log("Could not save values: " + ex.Message);
            }
        }

        internal static bool QueueSimulation(Action action)
        {
            IThreading threading = GetThreading();
            if (threading == null)
            {
                Log("Skipped simulation action: simulation thread is unavailable.");
                return false;
            }
            try
            {
                threading.QueueSimulationThread(action);
                return true;
            }
            catch (Exception ex)
            {
                Log("Could not queue simulation action: " + ex.Message);
                return false;
            }
        }

        internal static bool QueueMain(Action action)
        {
            IThreading threading = GetThreading();
            if (threading == null)
            {
                Log("Skipped main thread action: main thread queue is unavailable.");
                return false;
            }
            try
            {
                threading.QueueMainThread(action);
                return true;
            }
            catch (Exception ex)
            {
                Log("Could not queue main thread action: " + ex.Message);
                return false;
            }
        }

        internal static void ShowPendingReport()
        {
            string report;
            try
            {
                report = Session.TakeReport();
            }
            catch (Exception ex)
            {
                Log("Could not read the pending report: " + ex.Message);
                return;
            }
            if (string.IsNullOrEmpty(report))
                return;
            try
            {
                ExceptionPanel panel = UIView.library.ShowModal<ExceptionPanel>("ExceptionPanel");
                if (panel != null)
                    panel.SetMessage("Customize It Revisited", report, false);
            }
            catch (Exception ex)
            {
                Log("Could not show the message panel: " + ex.Message);
            }
        }

        private static IThreading GetThreading()
        {
            ILoading loading;
            lock (Gate)
            {
                loading = _loading;
            }
            try
            {
                if (loading == null)
                    return null;
                IManagers managers = loading.managers;
                return managers == null ? null : managers.threading;
            }
            catch (Exception)
            {
                return null;
            }
        }

        private sealed class UnityLog : ISessionLog
        {
            public void Log(string message)
            {
                ModHost.Log(message);
            }
        }
    }
}
