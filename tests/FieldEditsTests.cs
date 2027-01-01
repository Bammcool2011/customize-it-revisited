using System.Collections.Generic;
using CustomizeItRevisited.Core;
using Xunit;

namespace CustomizeItRevisited.Tests
{
    public class FieldEditsTests
    {
        [Fact]
        public void draft_belongs_to_building_and_field_pair()
        {
            var edits = new FieldEdits();
            edits.Set("fire", "m_fireTruckCount", "12");
            edits.Set("police", "m_fireTruckCount", "7");
            FieldEditInfo fire;
            FieldEditInfo police;
            Assert.True(edits.TryGet("fire", "m_fireTruckCount", out fire));
            Assert.True(edits.TryGet("police", "m_fireTruckCount", out police));
            Assert.Equal("12", fire.Text);
            Assert.Equal("7", police.Text);
            Assert.Equal(FieldEditStatus.Draft, fire.Status);
            Assert.Equal(2, edits.Count);
        }

        [Fact]
        public void begin_commit_submits_a_draft_once()
        {
            var edits = new FieldEdits();
            edits.Set("fire", "m_fireTruckCount", "12");
            PendingEditToken first = edits.BeginCommit("fire", "m_fireTruckCount");
            Assert.NotNull(first);
            Assert.Equal("12", first.Text);
            Assert.Null(edits.BeginCommit("fire", "m_fireTruckCount"));
            FieldEditInfo info;
            Assert.True(edits.TryGet("fire", "m_fireTruckCount", out info));
            Assert.Equal(FieldEditStatus.Submitted, info.Status);
        }

        [Fact]
        public void applied_and_unchanged_resolve_only_the_matching_version()
        {
            var edits = new FieldEdits();
            edits.Set("fire", "m_fireTruckCount", "12");
            PendingEditToken token = edits.BeginCommit("fire", "m_fireTruckCount");
            edits.Set("fire", "m_fireTruckCount", "13");
            edits.Applied("fire", "m_fireTruckCount", token.Version);
            FieldEditInfo info;
            Assert.True(edits.TryGet("fire", "m_fireTruckCount", out info));
            Assert.Equal("13", info.Text);
            Assert.Equal(FieldEditStatus.Draft, info.Status);

            PendingEditToken newer = edits.BeginCommit("fire", "m_fireTruckCount");
            edits.Unchanged("fire", "m_fireTruckCount", newer.Version);
            Assert.False(edits.TryGet("fire", "m_fireTruckCount", out info));
        }

        [Fact]
        public void refusal_keeps_text_and_reason_until_edited_or_dropped()
        {
            var edits = new FieldEdits();
            edits.Set("fire", "m_fireTruckCount", "99999");
            PendingEditToken token = edits.BeginCommit("fire", "m_fireTruckCount");
            Assert.True(edits.Refused("fire", "m_fireTruckCount", token.Version, "Enter a number from 0 to 100"));
            FieldEditInfo info;
            Assert.True(edits.TryGet("fire", "m_fireTruckCount", out info));
            Assert.Equal(FieldEditStatus.Refused, info.Status);
            Assert.Equal("99999", info.Text);
            Assert.Equal("Enter a number from 0 to 100", info.Reason);
            Assert.True(edits.CanDrop("fire", "m_fireTruckCount"));
            Assert.True(edits.Drop("fire", "m_fireTruckCount"));
            Assert.Equal(0, edits.Count);

            edits.Set("fire", "m_fireTruckCount", "99999");
            token = edits.BeginCommit("fire", "m_fireTruckCount");
            edits.Refused("fire", "m_fireTruckCount", token.Version, "bad");
            edits.Set("fire", "m_fireTruckCount", "5");
            Assert.True(edits.TryGet("fire", "m_fireTruckCount", out info));
            Assert.Equal(FieldEditStatus.Draft, info.Status);
            Assert.Equal("5", info.Text);
            Assert.Null(info.Reason);
        }

        [Fact]
        public void begin_commit_building_and_all_take_each_draft_once()
        {
            var edits = new FieldEdits();
            edits.Set("fire", "a", "1");
            edits.Set("fire", "b", "2");
            edits.Set("hospital", "a", "3");
            Assert.Equal(2, edits.BeginCommitBuilding("fire").Count);
            Assert.Empty(edits.BeginCommitBuilding("fire"));
            Assert.Single(edits.BeginCommitAll());
            Assert.Empty(edits.BeginCommitAll());
        }

        [Fact]
        public void refresh_keeps_drafts_whose_current_value_did_not_change()
        {
            var edits = new FieldEdits();
            edits.Set("fire", "a", "10");
            edits.Set("fire", "b", "20");
            edits.Set("police", "a", "30");
            var oldCurrent = new Dictionary<string, decimal> { { "a", 1m }, { "b", 2m } };
            var newCurrent = new Dictionary<string, decimal> { { "a", 1m }, { "b", 5m } };
            edits.RetainUnchanged("fire", oldCurrent, newCurrent);
            FieldEditInfo info;
            Assert.True(edits.TryGet("fire", "a", out info));
            Assert.Equal("10", info.Text);
            Assert.False(edits.TryGet("fire", "b", out info));
            Assert.True(edits.TryGet("police", "a", out info));
        }

        [Fact]
        public void clear_drops_everything_and_drop_ignores_submitted()
        {
            var edits = new FieldEdits();
            edits.Set("fire", "a", "1");
            PendingEditToken token = edits.BeginCommit("fire", "a");
            Assert.NotNull(token);
            Assert.False(edits.Drop("fire", "a"));
            edits.Clear();
            Assert.Equal(0, edits.Count);
            FieldEditInfo info;
            Assert.False(edits.TryGet("fire", "a", out info));
        }
    }
}
