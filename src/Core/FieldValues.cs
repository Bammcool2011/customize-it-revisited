using System.Globalization;

namespace CustomizeItRevisited.Core
{
    public static class FieldValues
    {
        public static bool TryNormalize(ValueKind kind, decimal value, out decimal normalized)
        {
            switch (kind)
            {
                case ValueKind.Decimal:
                    return TryNormalizeDecimal(value, out normalized);
                case ValueKind.Whole:
                    if (value != decimal.Truncate(value))
                    {
                        normalized = value;
                        return false;
                    }
                    normalized = decimal.Truncate(value);
                    return true;
                case ValueKind.YesNo:
                    if (value != 0m && value != 1m)
                    {
                        normalized = value;
                        return false;
                    }
                    normalized = value == 0m ? 0m : 1m;
                    return true;
                default:
                    normalized = value;
                    return false;
            }
        }

        public static bool TryNormalizeDecimal(decimal value, out decimal normalized)
        {
            normalized = value;
            var single = (float)value;
            if (float.IsNaN(single) || float.IsInfinity(single))
                return false;
            return TryFromSingle(single, out normalized);
        }

        public static bool TryFromSingle(float value, out decimal decoded)
        {
            decoded = 0m;
            if (float.IsNaN(value) || float.IsInfinity(value))
                return false;

            string text = value.ToString("G7", CultureInfo.InvariantCulture);
            decimal candidate;
            if (decimal.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture,
                    out candidate) && (float)candidate == value)
            {
                decoded = candidate;
                return true;
            }

            text = value.ToString("R", CultureInfo.InvariantCulture);
            if (decimal.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture,
                    out candidate) && (float)candidate == value)
            {
                decoded = candidate;
                return true;
            }

            text = value.ToString("G9", CultureInfo.InvariantCulture);
            if (decimal.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture,
                    out candidate) && (float)candidate == value)
            {
                decoded = candidate;
                return true;
            }

            return false;
        }
    }

    public sealed class CampusAttractivenessTotal
    {
        public CampusAttractivenessTotal(long savedTotal)
        {
            Value = savedTotal < 0 ? 0 : savedTotal;
        }

        public long Value { get; private set; }

        public void Edit(int countedBuildings, long oldValue, long newValue)
        {
            Apply(countedBuildings, newValue - oldValue);
        }

        public void Reset(int countedBuildings, long changedValue, long originalValue)
        {
            Apply(countedBuildings, originalValue - changedValue);
        }

        private void Apply(int countedBuildings, long difference)
        {
            if (countedBuildings <= 0 || difference == 0)
                return;
            long delta;
            try
            {
                delta = difference * countedBuildings;
            }
            catch (System.OverflowException)
            {
                Value = difference > 0 ? long.MaxValue : 0;
                return;
            }
            long next;
            try
            {
                next = Value + delta;
            }
            catch (System.OverflowException)
            {
                next = delta > 0 ? long.MaxValue : 0;
            }
            Value = next < 0 ? 0 : next;
        }
    }
}
