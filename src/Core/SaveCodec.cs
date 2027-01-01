using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace CustomizeItOverhaul.Core
{
    public enum SaveStatus
    {
        Changes,
        Empty,
        Damaged,
        NewerVersion
    }

    public sealed class SaveReadResult
    {
        private readonly CityChanges _changes;

        internal SaveReadResult(SaveStatus status, CityChanges changes, string error)
        {
            Status = status;
            _changes = changes;
            Error = error;
        }

        public SaveStatus Status { get; private set; }
        public string Error { get; private set; }
        public bool CanWrite { get { return Status == SaveStatus.Changes || Status == SaveStatus.Empty; } }

        public CityChanges Changes
        {
            get
            {
                if (!CanWrite)
                    throw new InvalidOperationException(
                        "Save data was not read cleanly and must not be overwritten: " + Error);
                return _changes;
            }
        }

        public bool TryGetChanges(out CityChanges changes)
        {
            if (CanWrite)
            {
                changes = _changes;
                return true;
            }
            changes = null;
            return false;
        }
    }

    public static class SaveCodec
    {
        public const string FormatName = "CustomizeItOverhaul";
        public const int FormatVersion = 1;

        private static readonly UTF8Encoding StrictUtf8 = new UTF8Encoding(false, true);
        private static readonly UTF8Encoding PlainUtf8 = new UTF8Encoding(false);

        public static SaveReadResult Read(byte[] utf8)
        {
            if (utf8 == null || utf8.Length == 0)
                return new SaveReadResult(SaveStatus.Empty, new CityChanges(), null);

            string text;
            try
            {
                text = StrictUtf8.GetString(utf8);
            }
            catch (DecoderFallbackException)
            {
                return Damaged("Save data is not valid UTF-8.");
            }
            catch (ArgumentException)
            {
                return Damaged("Save data is not valid UTF-8.");
            }
            return Read(text);
        }

        public static SaveReadResult Read(string text)
        {
            if (text == null)
                return new SaveReadResult(SaveStatus.Empty, new CityChanges(), null);

            if (text.Length > 0 && text[0] == '\uFEFF')
                text = text.Substring(1);

            if (text.Trim().Length == 0)
                return new SaveReadResult(SaveStatus.Empty, new CityChanges(), null);

            int newline = text.IndexOf('\n');
            string header = newline < 0 ? text : text.Substring(0, newline);
            if (header.Length > 0 && header[header.Length - 1] == '\r')
                header = header.Substring(0, header.Length - 1);

            string prefix = FormatName + " v";
            if (!header.StartsWith(prefix, StringComparison.Ordinal))
                return Damaged("The first line does not name the CustomizeItOverhaul save format.");

            string versionText = header.Substring(prefix.Length);
            if (versionText.Length == 0 || !AllDigits(versionText))
                return Damaged("The save format version is not a number.");

            int version;
            if (!int.TryParse(versionText, NumberStyles.None, CultureInfo.InvariantCulture, out version))
                return new SaveReadResult(SaveStatus.NewerVersion, null,
                    "Save format version " + versionText +
                    " is newer than version " + FormatVersion.ToString(CultureInfo.InvariantCulture) + ".");

            if (version > FormatVersion)
                return new SaveReadResult(SaveStatus.NewerVersion, null,
                    "Save format version " + version.ToString(CultureInfo.InvariantCulture) +
                    " is newer than version " + FormatVersion.ToString(CultureInfo.InvariantCulture) + ".");

            if (version != FormatVersion)
                return Damaged("Unsupported save format version " +
                    version.ToString(CultureInfo.InvariantCulture) + ".");

            var city = new CityChanges();
            string body = newline < 0 ? string.Empty : text.Substring(newline + 1);
            string[] lines = body.Split('\n');
            int count = lines.Length;
            if (count > 0 && lines[count - 1].Length == 0)
                count--;

            for (int i = 0; i < count; i++)
            {
                string line = lines[i];
                if (line.Length > 0 && line[line.Length - 1] == '\r')
                    line = line.Substring(0, line.Length - 1);

                int lineNumber = i + 2;
                if (line.Length == 0)
                    return Damaged("Line " + lineNumber.ToString(CultureInfo.InvariantCulture) + " is empty.");

                int firstTab = line.IndexOf('\t');
                int secondTab = firstTab < 0 ? -1 : line.IndexOf('\t', firstTab + 1);
                if (firstTab < 0 || secondTab < 0 || line.IndexOf('\t', secondTab + 1) >= 0)
                    return Damaged("Line " + lineNumber.ToString(CultureInfo.InvariantCulture) +
                        " does not have building, field and value.");

                string building, field, valueText;
                if (!TryUnescape(line.Substring(0, firstTab), out building) ||
                    !TryUnescape(line.Substring(firstTab + 1, secondTab - firstTab - 1), out field) ||
                    !TryUnescape(line.Substring(secondTab + 1), out valueText))
                    return Damaged("Line " + lineNumber.ToString(CultureInfo.InvariantCulture) +
                        " has an invalid escape.");

                if (building.Length == 0 || field.Length == 0 || valueText.Length == 0)
                    return Damaged("Line " + lineNumber.ToString(CultureInfo.InvariantCulture) +
                        " has an empty building, field or value.");

                if (ContainsKey(city, building, field))
                    return Damaged("Line " + lineNumber.ToString(CultureInfo.InvariantCulture) +
                        " repeats a building and field.");

                ValueDefinition definition;
                if (Catalog.TryFind(field, out definition))
                {
                    decimal value;
                    ParseError error;
                    if (!definition.TryParse(valueText, out value, out error))
                        return Damaged("Line " + lineNumber.ToString(CultureInfo.InvariantCulture) +
                            " has an invalid value for " + field + ".");
                    city.AddLoadedKnown(building, field, value);
                }
                else
                {
                    city.AddLoadedUnknown(building, field, valueText);
                }
            }

            if (!RoomCostsAreOrdered(city))
                return Damaged("Saved hotel room costs are out of order.");

            return new SaveReadResult(SaveStatus.Changes, city, null);
        }

        public static string Write(SaveReadResult result)
        {
            if (result == null)
                throw new ArgumentNullException("result");
            if (!result.CanWrite)
                throw new InvalidOperationException(
                    "Damaged or newer save data is never overwritten: " + result.Error);

            CityChanges city = result.Changes;
            var entries = new List<Entry>();
            foreach (var building in city.Known)
            {
                foreach (var pair in building.Value)
                {
                    var definition = Catalog.Find(pair.Key);
                    entries.Add(new Entry(building.Key, pair.Key, definition.Format(pair.Value), false));
                }
            }
            foreach (var building in city.Unknown)
            {
                foreach (var pair in building.Value)
                    entries.Add(new Entry(building.Key, pair.Key, pair.Value, true));
            }
            entries.Sort(CompareEntries);

            var builder = new StringBuilder();
            builder.Append(FormatName).Append(" v")
                .Append(FormatVersion.ToString(CultureInfo.InvariantCulture)).Append('\n');
            foreach (var entry in entries)
            {
                builder.Append(Escape(entry.Building)).Append('\t')
                    .Append(Escape(entry.Field)).Append('\t')
                    .Append(entry.Raw ? Escape(entry.Value) : entry.Value).Append('\n');
            }
            return builder.ToString();
        }

        public static byte[] WriteBytes(SaveReadResult result)
        {
            return PlainUtf8.GetBytes(Write(result));
        }

        private static SaveReadResult Damaged(string error)
        {
            return new SaveReadResult(SaveStatus.Damaged, null, error);
        }

        private static bool AllDigits(string text)
        {
            foreach (char c in text)
                if (c < '0' || c > '9')
                    return false;
            return true;
        }

        private static bool ContainsKey(CityChanges city, string building, string field)
        {
            Dictionary<string, decimal> known;
            if (city.Known.TryGetValue(building, out known) && known.ContainsKey(field))
                return true;

            Dictionary<string, string> unknown;
            return city.Unknown.TryGetValue(building, out unknown) && unknown.ContainsKey(field);
        }

        private static bool RoomCostsAreOrdered(CityChanges city)
        {
            foreach (var building in city.Known.Values)
            {
                decimal minCost, maxCost;
                if (building.TryGetValue("m_minRoomCost", out minCost) &&
                    building.TryGetValue("m_maxRoomCost", out maxCost) &&
                    minCost > maxCost)
                    return false;
            }
            return true;
        }

        private static int CompareEntries(Entry left, Entry right)
        {
            int byBuilding = string.CompareOrdinal(left.Building, right.Building);
            return byBuilding != 0 ? byBuilding : string.CompareOrdinal(left.Field, right.Field);
        }

        private static string Escape(string value)
        {
            var builder = new StringBuilder(value.Length);
            foreach (char c in value)
            {
                switch (c)
                {
                    case '\\': builder.Append("\\\\"); break;
                    case '\t': builder.Append("\\t"); break;
                    case '\n': builder.Append("\\n"); break;
                    case '\r': builder.Append("\\r"); break;
                    default: builder.Append(c); break;
                }
            }
            return builder.ToString();
        }

        private static bool TryUnescape(string raw, out string value)
        {
            value = null;
            var builder = new StringBuilder(raw.Length);
            for (int i = 0; i < raw.Length; i++)
            {
                char c = raw[i];
                if (c != '\\')
                {
                    builder.Append(c);
                    continue;
                }

                i++;
                if (i >= raw.Length)
                    return false;

                switch (raw[i])
                {
                    case '\\': builder.Append('\\'); break;
                    case 't': builder.Append('\t'); break;
                    case 'n': builder.Append('\n'); break;
                    case 'r': builder.Append('\r'); break;
                    default: return false;
                }
            }
            value = builder.ToString();
            return true;
        }

        private sealed class Entry
        {
            public Entry(string building, string field, string value, bool raw)
            {
                Building = building;
                Field = field;
                Value = value;
                Raw = raw;
            }

            public readonly string Building;
            public readonly string Field;
            public readonly string Value;
            public readonly bool Raw;
        }
    }
}
