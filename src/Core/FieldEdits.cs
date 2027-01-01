using System;
using System.Collections.Generic;

namespace CustomizeItRevisited.Core
{
    public enum FieldEditStatus
    {
        Draft,
        Submitted,
        Refused
    }

    public sealed class FieldEditInfo
    {
        internal FieldEditInfo(string building, string field, string text, FieldEditStatus status, string reason)
        {
            Building = building;
            Field = field;
            Text = text;
            Status = status;
            Reason = reason;
        }

        public string Building { get; private set; }
        public string Field { get; private set; }
        public string Text { get; private set; }
        public FieldEditStatus Status { get; private set; }
        public string Reason { get; private set; }
    }

    public sealed class PendingEditToken
    {
        internal PendingEditToken(string building, string field, string text, long version)
        {
            Building = building;
            Field = field;
            Text = text;
            Version = version;
        }

        public string Building { get; private set; }
        public string Field { get; private set; }
        public string Text { get; private set; }
        internal long Version { get; private set; }
    }

    // Draft text belongs to a building and field pair, not to a row widget, and is submitted at most once per edit.
    public sealed class FieldEdits
    {
        private sealed class Entry
        {
            public string Building;
            public string Field;
            public string Text;
            public string Reason;
            public FieldEditStatus Status;
            public long Version;
        }

        private readonly List<Entry> _entries = new List<Entry>();

        public int Count { get { return _entries.Count; } }

        private Entry Find(string building, string field)
        {
            for (int i = 0; i < _entries.Count; i++)
            {
                Entry entry = _entries[i];
                if (string.Equals(entry.Building, building, StringComparison.Ordinal) &&
                    string.Equals(entry.Field, field, StringComparison.Ordinal))
                    return entry;
            }
            return null;
        }

        public bool TryGet(string building, string field, out FieldEditInfo info)
        {
            Entry entry = Find(building, field);
            if (entry == null)
            {
                info = null;
                return false;
            }
            info = new FieldEditInfo(entry.Building, entry.Field, entry.Text, entry.Status, entry.Reason);
            return true;
        }

        public void Set(string building, string field, string text)
        {
            if (string.IsNullOrEmpty(building) || string.IsNullOrEmpty(field))
                return;
            string value = text ?? string.Empty;
            Entry entry = Find(building, field);
            if (entry == null)
            {
                entry = new Entry();
                entry.Building = building;
                entry.Field = field;
                entry.Text = value;
                entry.Status = FieldEditStatus.Draft;
                entry.Version = 1;
                _entries.Add(entry);
                return;
            }
            if (entry.Status == FieldEditStatus.Draft && string.Equals(entry.Text, value, StringComparison.Ordinal))
                return;
            entry.Text = value;
            entry.Reason = null;
            entry.Status = FieldEditStatus.Draft;
            entry.Version++;
        }

        public PendingEditToken BeginCommit(string building, string field)
        {
            Entry entry = Find(building, field);
            if (entry == null || entry.Status != FieldEditStatus.Draft)
                return null;
            entry.Status = FieldEditStatus.Submitted;
            return new PendingEditToken(entry.Building, entry.Field, entry.Text, entry.Version);
        }

        public IList<PendingEditToken> BeginCommitBuilding(string building)
        {
            var tokens = new List<PendingEditToken>();
            if (string.IsNullOrEmpty(building))
                return tokens;
            for (int i = 0; i < _entries.Count; i++)
            {
                Entry entry = _entries[i];
                if (entry.Status != FieldEditStatus.Draft ||
                    !string.Equals(entry.Building, building, StringComparison.Ordinal))
                    continue;
                entry.Status = FieldEditStatus.Submitted;
                tokens.Add(new PendingEditToken(entry.Building, entry.Field, entry.Text, entry.Version));
            }
            return tokens;
        }

        public IList<PendingEditToken> BeginCommitAll()
        {
            var tokens = new List<PendingEditToken>();
            for (int i = 0; i < _entries.Count; i++)
            {
                Entry entry = _entries[i];
                if (entry.Status != FieldEditStatus.Draft)
                    continue;
                entry.Status = FieldEditStatus.Submitted;
                tokens.Add(new PendingEditToken(entry.Building, entry.Field, entry.Text, entry.Version));
            }
            return tokens;
        }

        private bool IsSubmitted(string building, string field, long version)
        {
            Entry entry = Find(building, field);
            return entry != null && entry.Status == FieldEditStatus.Submitted && entry.Version == version;
        }

        public void Applied(string building, string field, long version)
        {
            if (!IsSubmitted(building, field, version))
                return;
            Entry entry = Find(building, field);
            _entries.Remove(entry);
        }

        public void Unchanged(string building, string field, long version)
        {
            if (!IsSubmitted(building, field, version))
                return;
            Entry entry = Find(building, field);
            _entries.Remove(entry);
        }

        public bool Refused(string building, string field, long version, string reason)
        {
            if (!IsSubmitted(building, field, version))
                return false;
            Entry entry = Find(building, field);
            entry.Status = FieldEditStatus.Refused;
            entry.Reason = reason ?? string.Empty;
            return true;
        }

        public bool CanDrop(string building, string field)
        {
            Entry entry = Find(building, field);
            return entry != null && entry.Status != FieldEditStatus.Submitted;
        }

        public bool Drop(string building, string field)
        {
            Entry entry = Find(building, field);
            if (entry == null || entry.Status == FieldEditStatus.Submitted)
                return false;
            _entries.Remove(entry);
            return true;
        }

        public void RetainUnchanged(string building, IDictionary<string, decimal> oldCurrent,
            IDictionary<string, decimal> newCurrent)
        {
            for (int i = _entries.Count - 1; i >= 0; i--)
            {
                Entry entry = _entries[i];
                if (!string.Equals(entry.Building, building, StringComparison.Ordinal))
                    continue;
                decimal oldValue = 0m;
                decimal newValue = 0m;
                bool hasOld = oldCurrent != null && oldCurrent.TryGetValue(entry.Field, out oldValue);
                bool hasNew = newCurrent != null && newCurrent.TryGetValue(entry.Field, out newValue);
                if (hasOld && hasNew && oldValue == newValue)
                    continue;
                _entries.RemoveAt(i);
            }
        }

        public void Clear()
        {
            _entries.Clear();
        }
    }
}
