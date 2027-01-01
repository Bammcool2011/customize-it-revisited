using CustomizeItRevisited.Core;
using Xunit;

namespace CustomizeItRevisited.Tests
{
    public class CampusAttractivenessTests
    {
        [Fact]
        public void Campus_total_follows_edits_and_resets()
        {
            var total = new CampusAttractivenessTotal(100);

            total.Edit(2, 25, 50);
            Assert.Equal(150, total.Value);

            total.Reset(2, 50, 25);
            Assert.Equal(100, total.Value);
        }

        [Fact]
        public void Campus_total_loaded_from_a_save_is_not_moved_again()
        {
            var edited = new CampusAttractivenessTotal(100);
            edited.Edit(3, 25, 75);
            Assert.Equal(250, edited.Value);

            var loaded = new CampusAttractivenessTotal(edited.Value);
            Assert.Equal(250, loaded.Value);
        }

        [Fact]
        public void Campus_total_never_goes_below_zero()
        {
            var total = new CampusAttractivenessTotal(10);

            total.Reset(3, 100, 0);
            Assert.Equal(0, total.Value);

            total.Edit(1, 0, 50);
            Assert.Equal(50, total.Value);
        }
    }
}
