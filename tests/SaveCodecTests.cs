using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using System.Threading;
using CustomizeItRevisited.Core;
using Xunit;

namespace CustomizeItRevisited.Tests
{
    public class SaveCodecTests
    {
        private static OriginalLookup Lookup(IDictionary<string, decimal> values)
        {
            return delegate(string building, string field, out decimal value)
            {
                return values.TryGetValue(building + "\u0001" + field, out value);
            };
        }

        private static IDictionary<string, decimal> Originals(params object[] buildingFieldValue)
        {
            var map = new Dictionary<string, decimal>(StringComparer.Ordinal);
            for (int i = 0; i < buildingFieldValue.Length; i += 3)
                map[(string)buildingFieldValue[i] + "\u0001" + (string)buildingFieldValue[i + 1]] =
                    (decimal)buildingFieldValue[i + 2];
            return map;
        }

        [Fact]
        public void Write_and_read_round_trip_changes()
        {
            var originals = Originals(
                "Fire House", "m_fireTruckCount", 10m,
                "Fire House", "m_fireDepartmentRadius", 500m,
                "Water Pump", "m_useGroundWater", 0m);
            var holder = SaveCodec.Read((string)null);
            holder.Changes.Set("Fire House", "m_fireTruckCount", "12", Lookup(originals));
            holder.Changes.Set("Fire House", "m_fireDepartmentRadius", "12345.5", Lookup(originals));
            holder.Changes.Set("Water Pump", "m_useGroundWater", "true", Lookup(originals));

            var result = SaveCodec.Read(SaveCodec.Write(holder));
            Assert.Equal(SaveStatus.Changes, result.Status);
            Assert.True(result.CanWrite);
            Assert.Equal(3, result.Changes.TotalChanges);
            Assert.True(result.Changes.TryGetChange("Fire House", "m_fireTruckCount", out var trucks));
            Assert.Equal(12m, trucks);
            Assert.True(result.Changes.TryGetChange("Fire House", "m_fireDepartmentRadius", out var radius));
            Assert.Equal(12345.5m, radius);
            Assert.True(result.Changes.TryGetChange("Water Pump", "m_useGroundWater", out var ground));
            Assert.Equal(1m, ground);
        }

        [Fact]
        public void First_line_names_format_and_version()
        {
            var result = SaveCodec.Read(SaveCodec.Write(NewCityResult()));
            var text = SaveCodec.Write(NewCityResult());
            Assert.Equal("CustomizeItRevisited v1\n", text);
            Assert.Equal(SaveStatus.Changes, result.Status);
            Assert.Equal(0, result.Changes.TotalChanges);
        }

        private static SaveReadResult NewCityResult()
        {
            return SaveCodec.Read((string)null);
        }

        [Fact]
        public void Empty_input_is_reported_as_empty()
        {
            foreach (var text in new string[] { null, "", "   ", "\n\n" })
            {
                var result = SaveCodec.Read(text);
                Assert.Equal(SaveStatus.Empty, result.Status);
                Assert.True(result.CanWrite);
                Assert.NotNull(result.Changes);
                Assert.Equal(0, result.Changes.TotalChanges);
            }
            Assert.Equal(SaveStatus.Empty, SaveCodec.Read((byte[])null).Status);
            Assert.Equal(SaveStatus.Empty, SaveCodec.Read(new byte[0]).Status);
        }

        [Fact]
        public void Bytes_round_trip_utf8_without_bom()
        {
            var building = "Odd\tName\nWith\\Stuff\r\"Quote\" ไทย 😀";
            var originals = Originals(building, "m_rooms", 60m);
            var holder = SaveCodec.Read((string)null);
            holder.Changes.Set(building, "m_rooms", "80", Lookup(originals));

            var bytes = SaveCodec.WriteBytes(holder);
            Assert.False(bytes.Length >= 3 && bytes[0] == 0xEF && bytes[1] == 0xBB && bytes[2] == 0xBF);

            var result = SaveCodec.Read(bytes);
            Assert.Equal(SaveStatus.Changes, result.Status);
            Assert.True(result.Changes.TryGetChange(building, "m_rooms", out var rooms));
            Assert.Equal(80m, rooms);
            Assert.Equal(SaveCodec.Write(holder), Encoding.UTF8.GetString(bytes));
        }

        [Fact]
        public void Building_names_may_hold_any_character()
        {
            var names = new[]
            {
                "Plain Building",
                "Tab\tHere",
                "Line\r\nBreak",
                "Back\\Slash\\",
                "Unicode ไทย 日本語 😀",
                " leading and trailing ",
            };
            var holder = SaveCodec.Read((string)null);
            var originals = new Dictionary<string, decimal>(StringComparer.Ordinal);
            foreach (var name in names)
            {
                originals[name + "\u0001m_rooms"] = 60m;
                var set = holder.Changes.Set(name, "m_rooms", "70", Lookup(originals));
                Assert.Equal(SetOutcome.Applied, set.Outcome);
            }

            var result = SaveCodec.Read(SaveCodec.Write(holder));
            Assert.Equal(SaveStatus.Changes, result.Status);
            Assert.Equal(names.Length, result.Changes.TotalChanges);
            foreach (var name in names)
            {
                Assert.True(result.Changes.TryGetChange(name, "m_rooms", out var rooms), name);
                Assert.Equal(70m, rooms);
            }
            Assert.Equal(SaveCodec.Write(holder), SaveCodec.Write(result));
        }

        [Fact]
        public void Unknown_buildings_and_fields_survive_read_and_write_unchanged()
        {
            var header = "CustomizeItRevisited v1\n";
            var unknownField = "Line1\\nLine2\\tTab\\\\Slash\\r"; // escaped newline, tab, backslash, carriage return
            var text = header
                + "Missing Building\tm_futureField\tsome\\tvalue\\n\\r\\\\\n"
                + "Missing Asset\tm_rooms\t80\n"
                + unknownField + "\tm_otherFuture\t42\n";

            var result = SaveCodec.Read(text);
            Assert.Equal(SaveStatus.Changes, result.Status);
            Assert.True(result.Changes.TryGetChange("Missing Asset", "m_rooms", out var rooms));
            Assert.Equal(80m, rooms);
            Assert.Equal(1, result.Changes.TotalChanges);

            // Editing a known value leaves the unknown entries in the written text.
            var originals = Originals("Missing Asset", "m_rooms", 80m);
            result.Changes.Set("Missing Asset", "m_rooms", "90", Lookup(originals));
            var written = SaveCodec.Write(result);
            Assert.Contains("Missing Building\tm_futureField\tsome\\tvalue\\n\\r\\\\\n", written);
            Assert.Contains(unknownField + "\tm_otherFuture\t42\n", written);
            Assert.Contains("Missing Asset\tm_rooms\t90\n", written);

            var reread = SaveCodec.Read(written);
            Assert.Equal(SaveStatus.Changes, reread.Status);
            Assert.Equal(SaveCodec.Write(reread), written);
            Assert.False(reread.Changes.TryGetChange("Missing Building", "m_futureField", out _));
        }

        [Fact]
        public void Unknown_building_with_an_unknown_field_round_trips_exactly()
        {
            var text = "CustomizeItRevisited v1\nGone Building\tm_goneField\tplain text\n";
            var result = SaveCodec.Read(text);
            Assert.Equal(SaveStatus.Changes, result.Status);
            Assert.Equal(text, SaveCodec.Write(result));
        }

        [Theory]
        [InlineData("no header\n")]
        [InlineData("CustomizeItRevisited v\n")]
        [InlineData("CustomizeItRevisited v0\n")]
        [InlineData("CustomizeItRevisited v-1\n")]
        [InlineData("CustomizeItRevisited v1x\n")]
        [InlineData("CustomizeItRevisited v1\nOnly one column\n")]
        [InlineData("CustomizeItRevisited v1\nA\tm_rooms\n")]
        [InlineData("CustomizeItRevisited v1\nA\tm_rooms\t80\textra\n")]
        [InlineData("CustomizeItRevisited v1\n\tm_rooms\t80\n")]
        [InlineData("CustomizeItRevisited v1\nA\t\t80\n")]
        [InlineData("CustomizeItRevisited v1\nA\tm_rooms\t\n")]
        [InlineData("CustomizeItRevisited v1\nA\tm_rooms\t80\nA\tm_rooms\t90\n")]
        [InlineData("CustomizeItRevisited v1\nA\tm_rooms\t80\n\n")]
        [InlineData("CustomizeItRevisited v1\nA\\x\tm_rooms\t80\n")]
        [InlineData("CustomizeItRevisited v1\nA\\\tm_rooms\t80\n")]
        [InlineData("CustomizeItRevisited v1\nA\tm_future\\q\t80\n")]
        public void Damaged_data_is_reported_as_damaged_and_never_written_over(string text)
        {
            var result = SaveCodec.Read(text);
            Assert.Equal(SaveStatus.Damaged, result.Status);
            Assert.False(result.CanWrite);
            Assert.False(string.IsNullOrEmpty(result.Error));
            Assert.Throws<InvalidOperationException>(() => result.Changes);
            Assert.False(result.TryGetChanges(out _));
            Assert.Throws<InvalidOperationException>(() => SaveCodec.Write(result));
            Assert.Throws<InvalidOperationException>(() => SaveCodec.WriteBytes(result));
        }

        [Fact]
        public void Newer_version_is_reported_and_never_written_over()
        {
            foreach (var header in new[] { "CustomizeItRevisited v2", "CustomizeItRevisited v99999999999999999999" })
            {
                var result = SaveCodec.Read(header + "\nA\tm_rooms\t80\n");
                Assert.Equal(SaveStatus.NewerVersion, result.Status);
                Assert.False(result.CanWrite);
                Assert.Contains("newer", result.Error);
                Assert.Throws<InvalidOperationException>(() => result.Changes);
                Assert.False(result.TryGetChanges(out _));
                Assert.Throws<InvalidOperationException>(() => SaveCodec.Write(result));
                Assert.Throws<InvalidOperationException>(() => SaveCodec.WriteBytes(result));
            }
        }

        [Fact]
        public void Invalid_utf8_bytes_are_damaged()
        {
            var result = SaveCodec.Read(new byte[] { 0xFF, 0xFE, 0x00 });
            Assert.Equal(SaveStatus.Damaged, result.Status);
            Assert.False(result.CanWrite);
        }

        [Fact]
        public void Values_are_written_in_invariant_culture()
        {
            var previous = Thread.CurrentThread.CurrentCulture;
            try
            {
                Thread.CurrentThread.CurrentCulture = new CultureInfo("de-DE");
                var originals = Originals("Fire House", "m_fireDepartmentRadius", 500m);
                var holder = SaveCodec.Read((string)null);
                holder.Changes.Set("Fire House", "m_fireDepartmentRadius", "12345.5", Lookup(originals));

                var text = SaveCodec.Write(holder);
                Assert.Contains("Fire House\tm_fireDepartmentRadius\t12345.5\n", text);
                Assert.Equal(SaveStatus.Changes, SaveCodec.Read(text).Status);
            }
            finally
            {
                Thread.CurrentThread.CurrentCulture = previous;
            }
        }

        [Fact]
        public void Crlf_line_endings_are_accepted()
        {
            var result = SaveCodec.Read("CustomizeItRevisited v1\r\nFire House\tm_fireTruckCount\t12\r\n");
            Assert.Equal(SaveStatus.Changes, result.Status);
            Assert.True(result.Changes.TryGetChange("Fire House", "m_fireTruckCount", out var value));
            Assert.Equal(12m, value);
        }

        [Fact]
        public void Saved_hotel_room_costs_out_of_order_are_kept_unapplied_not_damaged()
        {
            var text = "CustomizeItRevisited v1\nHotel\tm_minRoomCost\t200\nHotel\tm_maxRoomCost\t100\n";
            var result = SaveCodec.Read(text);

            Assert.Equal(SaveStatus.Changes, result.Status);
            Assert.True(result.CanWrite);
            Assert.Equal(0, result.Changes.TotalChanges);
            Assert.Equal(2, result.UnappliedCount);
            foreach (var entry in result.Unapplied)
            {
                Assert.Equal("Hotel", entry.Building);
                Assert.Equal(UnappliedReason.HotelRoomCostsOutOfOrder, entry.Reason);
            }
            Assert.Contains("Hotel\tm_minRoomCost\t200\n", SaveCodec.Write(result));
            Assert.Contains("Hotel\tm_maxRoomCost\t100\n", SaveCodec.Write(result));

            var ordered = SaveCodec.Read("CustomizeItRevisited v1\nHotel\tm_minRoomCost\t40\nHotel\tm_maxRoomCost\t120\n");
            Assert.Equal(SaveStatus.Changes, ordered.Status);
            Assert.Equal(0, ordered.UnappliedCount);
        }

        [Theory]
        [InlineData("Fire House\tm_rooms\tabc", UnappliedReason.InvalidNumber, "abc")]
        [InlineData("Fire House\tm_rooms\t12.5", UnappliedReason.NotWhole, "12.5")]
        [InlineData("Fire House\tm_rooms\t5000", UnappliedReason.OutOfRange, "5000")]
        [InlineData("Fire House\tm_useGroundWater\tmaybe", UnappliedReason.InvalidBoolean, "maybe")]
        public void One_unusable_value_is_named_and_kept_while_the_rest_of_the_city_loads(
            string badLine, UnappliedReason reason, string rawValue)
        {
            var text = "CustomizeItRevisited v1\n" + badLine + "\nFire House\tm_fireTruckCount\t12\n";
            var result = SaveCodec.Read(text);

            Assert.Equal(SaveStatus.Changes, result.Status);
            Assert.True(result.CanWrite);
            Assert.Equal(1, result.Changes.TotalChanges);
            Assert.True(result.Changes.TryGetChange("Fire House", "m_fireTruckCount", out var trucks));
            Assert.Equal(12m, trucks);
            Assert.False(result.Changes.TryGetChange("Fire House", "m_rooms", out _));

            Assert.Equal(1, result.UnappliedCount);
            var entry = result.Unapplied[0];
            Assert.Equal("Fire House", entry.Building);
            Assert.Equal(badLine.Split('\t')[1], entry.Field);
            Assert.Equal(rawValue, entry.Value);
            Assert.Equal(reason, entry.Reason);

            var written = SaveCodec.Write(result);
            Assert.Contains(badLine + "\n", written);
            var reread = SaveCodec.Read(written);
            Assert.Equal(SaveStatus.Changes, reread.Status);
            Assert.Equal(1, reread.Changes.TotalChanges);
            Assert.Equal(1, reread.UnappliedCount);
            Assert.Equal(reason, reread.Unapplied[0].Reason);
        }

        [Fact]
        public void Prune_removes_values_equal_to_the_original_and_keeps_missing_assets()
        {
            var text = "CustomizeItRevisited v1\n"
                + "Fire House\tm_fireTruckCount\t10\n"
                + "Missing Asset\tm_rooms\t80\n"
                + "Unknown Building\tm_futureField\tkeep me\n";
            var result = SaveCodec.Read(text);
            var originals = Originals("Fire House", "m_fireTruckCount", 10m);

            var removed = result.Changes.PruneEqualToOriginals(Lookup(originals));

            Assert.Equal(1, removed);
            Assert.Equal(1, result.Changes.TotalChanges);
            Assert.True(result.Changes.TryGetChange("Missing Asset", "m_rooms", out _));
            var written = SaveCodec.Write(result);
            Assert.DoesNotContain("Fire House", written);
            Assert.Contains("Unknown Building\tm_futureField\tkeep me\n", written);
        }
    }
}
