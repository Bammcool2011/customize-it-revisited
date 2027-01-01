using System;
using System.Collections.Generic;
using CustomizeItRevisited.Core;
using Xunit;

namespace CustomizeItRevisited.Tests
{
    public class FieldValuesTests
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
        public void Decimal_values_become_the_number_a_single_holds()
        {
            decimal normalized;
            Assert.True(FieldValues.TryNormalizeDecimal(1234.5678m, out normalized));
            Assert.Equal(1234.5677m, normalized);
            Assert.Equal((float)1234.5678m, (float)normalized);

            Assert.True(FieldValues.TryNormalizeDecimal(1234.567890123456789m, out normalized));
            Assert.Equal(1234.5679m, normalized);
            Assert.Equal((float)1234.567890123456789m, (float)normalized);
        }

        [Fact]
        public void Large_decimal_numbers_become_the_number_a_single_holds()
        {
            decimal normalized;
            Assert.True(FieldValues.TryNormalizeDecimal(49999.999999999m, out normalized));
            Assert.Equal(50000m, normalized);
            Assert.True(FieldValues.TryNormalizeDecimal(12345678.123456m, out normalized));
            Assert.Equal(12345678m, normalized);
        }

        [Fact]
        public void Zero_point_one_stays_zero_point_one()
        {
            decimal normalized;
            Assert.True(FieldValues.TryNormalizeDecimal(0.1m, out normalized));
            Assert.Equal(0.1m, normalized);
            Assert.Equal("0.1", Catalog.Find("m_fireDepartmentRadius").Format(normalized));
        }

        [Fact]
        public void Set_paste_and_undo_store_the_normalised_value()
        {
            var originals = Originals(
                "Fire House", "m_fireDepartmentRadius", 500m,
                "Fire Station", "m_fireDepartmentRadius", 300m);
            var city = new CityChanges();

            city.Set("Fire House", "m_fireDepartmentRadius", "1234.5678", Lookup(originals));
            Assert.True(city.TryGetChange("Fire House", "m_fireDepartmentRadius", out var stored));
            Assert.Equal(1234.5677m, stored);

            var paste = city.Paste("Fire Station", city.Copy("Fire House"), Lookup(originals));
            Assert.Equal(1, paste.Applied);
            Assert.True(city.TryGetChange("Fire Station", "m_fireDepartmentRadius", out var pasted));
            Assert.Equal(1234.5677m, pasted);

            Assert.True(city.Undo());
            Assert.False(city.TryGetChange("Fire Station", "m_fireDepartmentRadius", out _));
            Assert.True(city.Undo());
            Assert.Equal(0, city.TotalChanges);
        }

        [Fact]
        public void Multiply_stores_the_normalised_product()
        {
            var originals = Originals("Fire House", "m_fireDepartmentRadius", 123.4567m);
            var city = new CityChanges();

            var result = city.Multiply(new[] { "Fire House" }, ValueCategory.Service, "1.5",
                Lookup(originals));

            Assert.True(result.Success);
            Assert.True(city.TryGetChange("Fire House", "m_fireDepartmentRadius", out var stored));
            Assert.Equal(185.18504m, stored);
            Assert.Equal((float)(123.4567m * 1.5m), (float)stored);
        }

        [Fact]
        public void Loaded_values_are_stored_normalised_and_written_back_normalised()
        {
            var result = SaveCodec.Read(
                "CustomizeItRevisited v1\nFire House\tm_fireDepartmentRadius\t1234.5678\n");

            Assert.Equal(SaveStatus.Changes, result.Status);
            Assert.True(result.Changes.TryGetChange("Fire House", "m_fireDepartmentRadius", out var stored));
            Assert.Equal(1234.5677m, stored);

            var written = SaveCodec.Write(result);
            Assert.Contains("Fire House\tm_fireDepartmentRadius\t1234.5677\n", written);
            var reread = SaveCodec.Read(written);
            Assert.True(reread.Changes.TryGetChange("Fire House", "m_fireDepartmentRadius", out var again));
            Assert.Equal(1234.5677m, again);
        }
    }
}
