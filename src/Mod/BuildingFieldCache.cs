using System;
using System.Collections.Generic;
using System.Globalization;
using System.Reflection;
using CustomizeItRevisited.Core;

namespace CustomizeItRevisited
{
    internal sealed class BuildingFieldCache
    {
        private readonly object _gate = new object();
        private readonly Dictionary<Type, Dictionary<string, FieldInfo>> _cache =
            new Dictionary<Type, Dictionary<string, FieldInfo>>();

        public Dictionary<string, FieldInfo> GetFields(Type aiType)
        {
            lock (_gate)
            {
                Dictionary<string, FieldInfo> cached;
                if (_cache.TryGetValue(aiType, out cached))
                    return cached;
            }

            var fields = new Dictionary<string, FieldInfo>(StringComparer.Ordinal);
            foreach (var field in aiType.GetFields(BindingFlags.Public | BindingFlags.Instance))
            {
                if (!field.IsInitOnly && !field.IsLiteral && IsSupported(field.FieldType))
                    fields[field.Name] = field;
            }

            lock (_gate)
            {
                Dictionary<string, FieldInfo> existing;
                if (_cache.TryGetValue(aiType, out existing))
                    return existing;
                _cache[aiType] = fields;
                return fields;
            }
        }

        public bool TryGetField(Type aiType, string name, out FieldInfo field)
        {
            return GetFields(aiType).TryGetValue(name, out field);
        }

        public static bool IsSupported(Type type)
        {
            return type == typeof(int) || type == typeof(uint) || type == typeof(ushort) ||
                type == typeof(float) || type == typeof(bool);
        }

        public bool TryRead(FieldInfo field, object target, out decimal value)
        {
            value = 0m;
            object raw;
            try
            {
                raw = field.GetValue(target);
            }
            catch (Exception)
            {
                return false;
            }

            if (raw == null)
                return false;

            Type type = field.FieldType;
            if (type == typeof(int))
            {
                value = (int)raw;
                return true;
            }
            if (type == typeof(uint))
            {
                value = (uint)raw;
                return true;
            }
            if (type == typeof(ushort))
            {
                value = (ushort)raw;
                return true;
            }
            if (type == typeof(bool))
            {
                value = (bool)raw ? 1m : 0m;
                return true;
            }
            if (type == typeof(float))
                return TryReadFloat((float)raw, out value);
            return false;
        }

        public bool TryWrite(FieldInfo field, object target, decimal value)
        {
            object converted;
            if (!TryConvert(field.FieldType, value, out converted))
                return false;
            field.SetValue(target, converted);
            return true;
        }

        public static bool TryConvert(Type type, decimal value, out object converted)
        {
            converted = null;
            if (type == typeof(int))
            {
                if (value != Math.Truncate(value) || value < int.MinValue || value > int.MaxValue)
                    return false;
                converted = (int)value;
                return true;
            }
            if (type == typeof(uint))
            {
                if (value != Math.Truncate(value) || value < 0m || value > uint.MaxValue)
                    return false;
                converted = (uint)value;
                return true;
            }
            if (type == typeof(ushort))
            {
                if (value != Math.Truncate(value) || value < 0m || value > ushort.MaxValue)
                    return false;
                converted = (ushort)value;
                return true;
            }
            if (type == typeof(bool))
            {
                if (value != 0m && value != 1m)
                    return false;
                converted = value == 1m;
                return true;
            }
            if (type == typeof(float))
            {
                var f = (float)value;
                decimal roundTrip;
                if (float.IsNaN(f) || float.IsInfinity(f) || !TryReadFloat(f, out roundTrip) ||
                    roundTrip != value)
                    return false;
                converted = f;
                return true;
            }
            return false;
        }

        private static bool TryReadFloat(float value, out decimal decoded)
        {
            decoded = 0m;
            if (float.IsNaN(value) || float.IsInfinity(value))
                return false;

            string text = value.ToString("R", CultureInfo.InvariantCulture);
            string shorter = value.ToString("G7", CultureInfo.InvariantCulture);
            decimal candidate;
            if (decimal.TryParse(shorter, NumberStyles.Float, CultureInfo.InvariantCulture,
                    out candidate) && (float)candidate == value)
                text = shorter;

            return decimal.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture,
                out decoded);
        }
    }
}
