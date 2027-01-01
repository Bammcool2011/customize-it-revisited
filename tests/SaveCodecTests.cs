using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using System.Threading;
using CustomizeItOverhaul.Core;
using Xunit;

namespace CustomizeItOverhaul.Tests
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
            Assert.Equal("CustomizeItOverhaul v1\n", text);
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
            var header = "CustomizeItOverhaul v1\n";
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
            var text = "CustomizeItOverhaul v1\nGone Building\tm_goneField\tplain text\n";
            var result = SaveCodec.Read(text);
            Assert.Equal(SaveStatus.Changes, result.Status);
            Assert.Equal(text, SaveCodec.Write(result));
        }

        [Theory]
        [InlineData("no header\n")]
        [InlineData("CustomizeItOverhaul v\n")]
        [InlineData("CustomizeItOverhaul v0\n")]
        [InlineData("CustomizeItOverhaul v-1\n")]
        [InlineData("CustomizeItOverhaul v1x\n")]
        [InlineData("CustomizeItOverhaul v1\nOnly one column\n")]
        [InlineData("CustomizeItOverhaul v1\nA\tm_rooms\n")]
        [InlineData("CustomizeItOverhaul v1\nA\tm_rooms\t80\textra\n")]
        [InlineData("CustomizeItOverhaul v1\n\tm_rooms\t80\n")]
        [InlineData("CustomizeItOverhaul v1\nA\t\t80\n")]
        [InlineData("CustomizeItOverhaul v1\nA\tm_rooms\t\n")]
        [InlineData("CustomizeItOverhaul v1\nA\tm_rooms\tabc\n")]
        [InlineData("CustomizeItOverhaul v1\nA\tm_rooms\t12.5\n")]
        [InlineData("CustomizeItOverhaul v1\nA\tm_rooms\t5000\n")]
        [InlineData("CustomizeItOverhaul v1\nA\tm_useGroundWater\tmaybe\n")]
        [InlineData("CustomizeItOverhaul v1\nA\tm_rooms\t80\nA\tm_rooms\t90\n")]
        [InlineData("CustomizeItOverhaul v1\nA\tm_rooms\t80\n\n")]
        [InlineData("CustomizeItOverhaul v1\nA\\x\tm_rooms\t80\n")]
        [InlineData("CustomizeItOverhaul v1\nA\\\tm_rooms\t80\n")]
        [InlineData("CustomizeItOverhaul v1\nA\tm_future\\q\t80\n")]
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
            foreach (var header in new[] { "CustomizeItOverhaul v2", "CustomizeItOverhaul v99999999999999999999" })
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
            var result = SaveCodec.Read("CustomizeItOverhaul v1\r\nFire House\tm_fireTruckCount\t12\r\n");
            Assert.Equal(SaveStatus.Changes, result.Status);
            Assert.True(result.Changes.TryGetChange("Fire House", "m_fireTruckCount", out var value));
            Assert.Equal(12m, value);
        }

        [Fact]
        public void Saved_hotel_room_costs_out_of_order_are_damaged()
        {
            var result = SaveCodec.Read("CustomizeItOverhaul v1\nHotel\tm_minRoomCost\t200\nHotel\tm_maxRoomCost\t100\n");
            Assert.Equal(SaveStatus.Damaged, result.Status);
            Assert.False(result.CanWrite);

            var ordered = SaveCodec.Read("CustomizeItOverhaul v1\nHotel\tm_minRoomCost\t40\nHotel\tm_maxRoomCost\t120\n");
            Assert.Equal(SaveStatus.Changes, ordered.Status);
        }

        [Fact]
        public void Prune_removes_values_equal_to_the_original_and_keeps_missing_assets()
        {
            var text = "CustomizeItOverhaul v1\n"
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
