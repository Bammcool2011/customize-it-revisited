using System;
using System.Collections.Generic;
using System.Text;
using System.Threading.Tasks;
using CustomizeItRevisited.Core;
using Xunit;

namespace CustomizeItRevisited.Tests
{
    public class GameSessionTests
    {
        private const string FireHouse = "Fire House";
        private const string Hotel = "Hotel";

        private static string Key(string building, string field)
        {
            return building.Length + ":" + building + "|" + field;
        }

        private sealed class FakeStore : IPrefabValueStore
        {
            public readonly Dictionary<string, decimal> Current = new Dictionary<string, decimal>(
                StringComparer.Ordinal);
            public readonly HashSet<string> ThrowOn = new HashSet<string>(StringComparer.Ordinal);
            public readonly List<string> Events;
            private Dictionary<string, decimal> _originals;
            public int CaptureCount;
            public int RestoreCount;
            public int ApplyFinishedCount;

            public FakeStore(List<string> events = null)
            {
                Events = events ?? new List<string>();
            }

            public FakeStore With(string building, string field, decimal value)
            {
                Current[Key(building, field)] = value;
                return this;
            }

            public void CaptureOriginals()
            {
                CaptureCount++;
                Events.Add("capture");
                _originals = new Dictionary<string, decimal>(Current, StringComparer.Ordinal);
            }

            public void RestoreOriginals()
            {
                RestoreCount++;
                Events.Add("restore");
                if (_originals != null)
                {
                    foreach (var pair in _originals)
                        Current[pair.Key] = pair.Value;
                    _originals = null;
                }
            }

            public bool TryGetOriginal(string building, string field, out decimal value)
            {
                value = 0m;
                return _originals != null && _originals.TryGetValue(Key(building, field), out value);
            }

            public bool TryApply(string building, string field, decimal value)
            {
                string key = Key(building, field);
                if (ThrowOn.Contains(key))
                    throw new InvalidOperationException("boom");
                if (!Current.ContainsKey(key))
                    return false;
                Current[key] = value;
                Events.Add("apply:" + building + "." + field + "=" + value);
                return true;
            }

            public void ApplyFinished()
            {
                ApplyFinishedCount++;
                Events.Add("apply-finished");
            }

            public decimal Value(string building, string field)
            {
                return Current[Key(building, field)];
            }
        }

        private sealed class FakeHotels : IHotelPriceTargets
        {
            public readonly Dictionary<int, string> Types = new Dictionary<int, string>();
            public readonly List<string> Applied = new List<string>();
            public readonly List<string> Events;

            public FakeHotels(List<string> events)
            {
                Events = events;
            }

            public bool TryGetHotelType(int buildingId, out string building)
            {
                return Types.TryGetValue(buildingId, out building);
            }

            public void SetRoomCostTarget(int buildingId, int price)
            {
                Applied.Add(buildingId + "=" + price);
                Events.Add("hotel:" + buildingId + "=" + price);
            }
        }

        private sealed class FakeLog : ISessionLog
        {
            public readonly List<string> Lines = new List<string>();

            public void Log(string message)
            {
                Lines.Add(message);
            }
        }

        private static byte[] Saved(params string[] lines)
        {
            var builder = new StringBuilder();
            builder.Append("CustomizeItRevisited v2\n");
            foreach (var line in lines)
                builder.Append(line).Append('\n');
            return Encoding.UTF8.GetBytes(builder.ToString());
        }

        private static OriginalLookup Lookup(FakeStore store)
        {
            return store.TryGetOriginal;
        }

        private static FakeStore Store()
        {
            return new FakeStore()
                .With(FireHouse, "m_fireTruckCount", 10m)
                .With(FireHouse, "m_fireDepartmentRadius", 500m)
                .With(Hotel, "m_minRoomCost", 40m)
                .With(Hotel, "m_maxRoomCost", 120m)
                .With(Hotel, "m_rooms", 60m)
                .With("Library", "m_visitorCount", 100m);
        }

        private static void Load(GameSession session, byte[] data, FakeStore store, FakeHotels hotels)
        {
            session.OnLoadData(data);
            long token = session.BeginGameLoad();
            Assert.True(session.CompleteGameLoad(token, store, hotels));
        }

        [Fact]
        public void Load_applies_that_citys_changes_and_unload_restores_originals()
        {
            var store = Store();
            var hotels = new FakeHotels(store.Events);
            var session = new GameSession(new FakeLog());

            Load(session, Saved(FireHouse + "\tm_fireTruckCount\t12", Hotel + "\tm_minRoomCost\t50"),
                store, hotels);

            Assert.Equal(12m, store.Value(FireHouse, "m_fireTruckCount"));
            Assert.Equal(50m, store.Value(Hotel, "m_minRoomCost"));
            Assert.Equal(1, store.ApplyFinishedCount);

            session.Unload(store);

            Assert.Equal(1, store.RestoreCount);
            Assert.Equal(10m, store.Value(FireHouse, "m_fireTruckCount"));
            Assert.Equal(40m, store.Value(Hotel, "m_minRoomCost"));
            Assert.False(session.IsActive);
        }

        [Fact]
        public void Release_restores_originals_and_drops_queued_changes()
        {
            var store = Store();
            var hotels = new FakeHotels(store.Events);
            var session = new GameSession(new FakeLog());
            Load(session, Saved(FireHouse + "\tm_fireTruckCount\t12"), store, hotels);
            long token = session.CurrentToken;

            session.Release(store);

            Assert.Equal(10m, store.Value(FireHouse, "m_fireTruckCount"));
            Assert.False(session.IsActive);
            Assert.False(session.RunQueued(token,
                c => c.Set(FireHouse, "m_fireTruckCount", "15", Lookup(store))));
            Assert.Equal(SaveAction.DoNothing, session.Save(null).Action);
        }

        [Fact]
        public void Switching_from_A_to_B_restores_A_originals_then_applies_only_B()
        {
            var store = Store();
            var hotels = new FakeHotels(store.Events);
            var session = new GameSession(new FakeLog());

            Load(session, Saved(FireHouse + "\tm_fireTruckCount\t12"), store, hotels);
            Assert.Equal(12m, store.Value(FireHouse, "m_fireTruckCount"));
            session.Unload(store);
            Assert.Equal(10m, store.Value(FireHouse, "m_fireTruckCount"));

            store.Current[Key(FireHouse, "m_fireTruckCount")] = 7m;
            Load(session, Saved(FireHouse + "\tm_fireTruckCount\t9"), store, hotels);

            Assert.Equal(9m, store.Value(FireHouse, "m_fireTruckCount"));
            session.Unload(store);
            Assert.Equal(7m, store.Value(FireHouse, "m_fireTruckCount"));
        }

        [Fact]
        public void Main_menu_then_the_same_city_applies_its_changes_again()
        {
            var store = Store();
            var hotels = new FakeHotels(store.Events);
            var session = new GameSession(new FakeLog());
            byte[] a = Saved(FireHouse + "\tm_fireTruckCount\t12");

            Load(session, a, store, hotels);
            session.Unload(store);
            Assert.Equal(10m, store.Value(FireHouse, "m_fireTruckCount"));

            Load(session, a, store, hotels);
            Assert.Equal(12m, store.Value(FireHouse, "m_fireTruckCount"));
        }

        [Fact]
        public void New_city_with_no_data_keeps_originals_and_saves_nothing()
        {
            var store = Store();
            var hotels = new FakeHotels(store.Events);
            var session = new GameSession(new FakeLog());

            Load(session, null, store, hotels);

            Assert.Equal(10m, store.Value(FireHouse, "m_fireTruckCount"));
            Assert.Equal(SaveAction.Erase, session.Save(null).Action);
            Assert.True(session.Edit(c => c.Set(FireHouse, "m_fireTruckCount", "12", Lookup(store))));
            decimal value = 0m;
            Assert.True(session.Read(c => c.TryGetChange(FireHouse, "m_fireTruckCount", out value)));
            Assert.Equal(12m, value);
            Assert.Equal(SaveAction.Write, session.Save(null).Action);
        }

        [Fact]
        public void Editor_does_nothing_and_saves_nothing()
        {
            var store = Store();
            var session = new GameSession(new FakeLog());
            session.OnLoadData(Saved(FireHouse + "\tm_fireTruckCount\t12"));

            session.SetEditor();

            Assert.Equal(10m, store.Value(FireHouse, "m_fireTruckCount"));
            Assert.Equal(0, store.CaptureCount);
            Assert.Equal(0, store.RestoreCount);
            Assert.Equal(SaveAction.DoNothing, session.Save(null).Action);
            Assert.False(session.Edit(c => c.Set(FireHouse, "m_fireTruckCount", "12", Lookup(store))));
        }

        [Fact]
        public void Damaged_data_is_preserved_byte_for_byte_and_reported_once()
        {
            var store = Store();
            var log = new FakeLog();
            var session = new GameSession(log);
            byte[] damaged = new byte[] { 0xFF, 0xFE, 0x00 };
            session.OnLoadData(damaged);
            long token = session.BeginGameLoad();
            Assert.True(session.CompleteGameLoad(token, store, null));

            Assert.True(session.IsReadOnly);
            Assert.Equal(10m, store.Value(FireHouse, "m_fireTruckCount"));
            Assert.False(session.Edit(c => c.Set(FireHouse, "m_fireTruckCount", "12", Lookup(store))));

            var save = session.Save(null);
            Assert.Equal(SaveAction.Write, save.Action);
            Assert.Equal(damaged, save.Bytes);

            string report = session.TakeReport();
            Assert.False(string.IsNullOrEmpty(report));
            Assert.Contains("damaged", report.ToLowerInvariant());
            Assert.Null(session.TakeReport());
        }

        [Fact]
        public void Newer_data_is_preserved_byte_for_byte_and_reported_once()
        {
            var store = Store();
            var session = new GameSession(new FakeLog());
            byte[] newer = Encoding.UTF8.GetBytes(
                "CustomizeItRevisited v99\n" + FireHouse + "\tm_fireTruckCount\t12\n");
            session.OnLoadData(newer);
            long token = session.BeginGameLoad();
            Assert.True(session.CompleteGameLoad(token, store, null));

            Assert.True(session.IsReadOnly);
            Assert.Equal(10m, store.Value(FireHouse, "m_fireTruckCount"));
            var save = session.Save(null);
            Assert.Equal(SaveAction.Write, save.Action);
            Assert.Equal(newer, save.Bytes);
            string report = session.TakeReport();
            Assert.Contains("newer", report.ToLowerInvariant());
            Assert.Null(session.TakeReport());
        }

        [Fact]
        public void Exception_in_one_building_or_field_is_logged_and_skipped()
        {
            var store = Store();
            store.ThrowOn.Add(Key(FireHouse, "m_fireDepartmentRadius"));
            var log = new FakeLog();
            var session = new GameSession(log);

            Load(session, Saved(
                FireHouse + "\tm_fireTruckCount\t12",
                FireHouse + "\tm_fireDepartmentRadius\t800",
                "Library\tm_visitorCount\t50"), store, null);

            Assert.Equal(12m, store.Value(FireHouse, "m_fireTruckCount"));
            Assert.Equal(500m, store.Value(FireHouse, "m_fireDepartmentRadius"));
            Assert.Equal(50m, store.Value("Library", "m_visitorCount"));
            Assert.True(log.Lines.Exists(line =>
                line.Contains("Skipped Fire House.m_fireDepartmentRadius") && line.Contains("boom")));
        }

        [Fact]
        public void Missing_asset_entries_stay_in_the_save()
        {
            var store = Store();
            var session = new GameSession(new FakeLog());

            Load(session, Saved(FireHouse + "\tm_fireTruckCount\t12", "Missing Asset\tm_rooms\t80"),
                store, null);

            Assert.Equal(12m, store.Value(FireHouse, "m_fireTruckCount"));
            var save = session.Save(null);
            Assert.Equal(SaveAction.Write, save.Action);
            var reread = SaveCodec.Read(save.Bytes);
            Assert.Equal(SaveStatus.Changes, reread.Status);
            Assert.True(reread.Changes.TryGetChange("Missing Asset", "m_rooms", out var rooms));
            Assert.Equal(80m, rooms);
        }

        [Fact]
        public void A_queued_change_from_the_old_city_never_lands_in_the_next_one()
        {
            var store = Store();
            var hotels = new FakeHotels(store.Events);
            var session = new GameSession(new FakeLog());

            Load(session, Saved(FireHouse + "\tm_fireTruckCount\t12"), store, hotels);
            long oldToken = session.CurrentToken;
            session.Unload(store);

            Load(session, Saved(FireHouse + "\tm_fireTruckCount\t8"), store, hotels);
            bool ran = session.RunQueued(oldToken,
                c => c.Set(FireHouse, "m_fireTruckCount", "99", Lookup(store)));

            Assert.False(ran);
            Assert.Equal(8m, store.Value(FireHouse, "m_fireTruckCount"));
            decimal value = 0m;
            bool got = false;
            session.Read(c => got = c.TryGetChange(FireHouse, "m_fireTruckCount", out value));
            Assert.True(got);
            Assert.Equal(8m, value);

            long current = session.CurrentToken;
            Assert.True(session.RunQueued(current,
                c => c.Set(FireHouse, "m_fireTruckCount", "15", Lookup(store))));
            session.Read(c => c.TryGetChange(FireHouse, "m_fireTruckCount", out value));
            Assert.Equal(15m, value);
        }

        [Fact]
        public void Save_erases_only_when_no_changes_unknown_or_unapplied_entries_are_left()
        {
            var store = Store();
            var session = new GameSession(new FakeLog());
            Load(session, Saved(FireHouse + "\tm_fireTruckCount\t12"), store, null);
            Assert.Equal(SaveAction.Write, session.Save(null).Action);
            Assert.True(session.Edit(c => c.ResetValue(FireHouse, "m_fireTruckCount")));
            Assert.Equal(SaveAction.Erase, session.Save(null).Action);
            session.Unload(store);

            var store2 = Store();
            session = new GameSession(new FakeLog());
            Load(session, Saved(FireHouse + "\tm_fireTruckCount\t12", "Unknown Building\tm_futureField\traw text"),
                store2, null);
            Assert.True(session.Edit(c => c.ResetValue(FireHouse, "m_fireTruckCount")));
            var saveUnknown = session.Save(null);
            Assert.Equal(SaveAction.Write, saveUnknown.Action);
            Assert.Contains("Unknown Building\tm_futureField\traw text", Encoding.UTF8.GetString(saveUnknown.Bytes));
            session.Unload(store2);

            var store3 = Store();
            session = new GameSession(new FakeLog());
            Load(session, Saved(FireHouse + "\tm_fireTruckCount\t12", Hotel + "\tm_rooms\t5000"), store3, null);
            Assert.True(session.Edit(c => c.ResetValue(FireHouse, "m_fireTruckCount")));
            var saveUnapplied = session.Save(null);
            Assert.Equal(SaveAction.Write, saveUnapplied.Action);
            Assert.Contains("Hotel\tm_rooms\t5000", Encoding.UTF8.GetString(saveUnapplied.Bytes));
            session.Unload(store3);

            var store4 = Store();
            session = new GameSession(new FakeLog());
            Load(session, Saved(Hotel + "\tm_rooms\t5000"), store4, null);
            Assert.Equal(SaveAction.Write, session.Save(null).Action);
            Assert.True(session.Edit(c =>
            {
                var result = c.Set(Hotel, "m_rooms", "80", Lookup(store4));
                Assert.Equal(SetOutcome.Applied, result.Outcome);
            }));
            Assert.True(session.Edit(c => c.ResetValue(Hotel, "m_rooms")));
            Assert.Equal(SaveAction.Erase, session.Save(null).Action);
        }

        [Fact]
        public void Hotel_prices_round_trip_and_restore_only_matching_hotels()
        {
            var store = Store();
            var hotels = new FakeHotels(store.Events);
            var session = new GameSession(new FakeLog());
            Load(session, Saved(Hotel + "\tm_maxRoomCost\t300"), store, hotels);

            var prices = new List<HotelRoomPrice>
            {
                new HotelRoomPrice(7, Hotel, 300),
                new HotelRoomPrice(5, Hotel, 250),
                new HotelRoomPrice(6, Hotel, 280),
            };
            var save = session.Save(prices);
            Assert.Equal(SaveAction.Write, save.Action);
            var reread = SaveCodec.Read(save.Bytes);
            Assert.Equal(3, reread.HotelPrices.Count);
            Assert.Equal(5, reread.HotelPrices[0].BuildingId);
            Assert.Equal(Hotel, reread.HotelPrices[0].Building);
            Assert.Equal(250, reread.HotelPrices[0].Price);
            Assert.Equal(7, reread.HotelPrices[2].BuildingId);
            session.Unload(store);

            var store2 = Store();
            var targets = new FakeHotels(store2.Events);
            targets.Types[5] = Hotel;
            targets.Types[6] = "Office";
            var session2 = new GameSession(new FakeLog());
            session2.OnLoadData(save.Bytes);
            long token = session2.BeginGameLoad();
            Assert.True(session2.CompleteGameLoad(token, store2, targets));

            Assert.Equal(300m, store2.Value(Hotel, "m_maxRoomCost"));
            Assert.Equal(new[] { "5=250" }, targets.Applied.ToArray());
            int applyIndex = store2.Events.IndexOf("apply:Hotel.m_maxRoomCost=300");
            int hotelIndex = store2.Events.IndexOf("hotel:5=250");
            Assert.True(applyIndex >= 0 && hotelIndex > applyIndex);
        }

        [Fact]
        public async Task Autosave_snapshot_while_values_change_is_always_readable()
        {
            var store = Store();
            var session = new GameSession(new FakeLog());
            Load(session, Saved(FireHouse + "\tm_fireTruckCount\t12"), store, null);
            var errors = new List<Exception>();

            Task writer = Task.Run(() =>
            {
                try
                {
                    for (int i = 0; i < 200; i++)
                    {
                        int value = 11 + (i % 2);
                        session.Edit(c => c.Set(FireHouse, "m_fireTruckCount",
                            value.ToString(System.Globalization.CultureInfo.InvariantCulture), Lookup(store)));
                    }
                }
                catch (Exception ex) { errors.Add(ex); }
            });
            Task saver = Task.Run(() =>
            {
                try
                {
                    for (int i = 0; i < 200; i++)
                    {
                        var saved = session.Save(null);
                        if (saved.Action == SaveAction.Write)
                        {
                            var result = SaveCodec.Read(saved.Bytes);
                            Assert.True(result.CanWrite);
                            Assert.Equal(SaveStatus.Changes, result.Status);
                            Assert.True(result.Changes.TotalChanges > 0);
                        }
                        else
                        {
                            Assert.Equal(SaveAction.Erase, saved.Action);
                        }
                    }
                }
                catch (Exception ex) { errors.Add(ex); }
            });
            await Task.WhenAll(writer, saver);

            Assert.Empty(errors);
            var final = session.Save(null);
            Assert.Equal(SaveAction.Write, final.Action);
            Assert.True(SaveCodec.Read(final.Bytes).CanWrite);
        }
    }
}
