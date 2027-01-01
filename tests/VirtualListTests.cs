using CustomizeItRevisited.Core;
using Xunit;

namespace CustomizeItRevisited.Tests
{
    public class VirtualListTests
    {
        [Fact]
        public void empty_list_has_no_rows()
        {
            ListRange range = VirtualList.Compute(0, 40f, 400f, 0f);
            Assert.Equal(0, range.FirstIndex);
            Assert.Equal(0, range.Count);
            Assert.Equal(0f, range.MaxScroll);
            Assert.Equal(0, VirtualList.PoolSize(40f, 0f));
        }

        [Fact]
        public void computes_only_screen_rows_for_thousand_types()
        {
            ListRange top = VirtualList.Compute(1200, 40f, 400f, 0f);
            Assert.Equal(0, top.FirstIndex);
            Assert.Equal(10, top.Count);
            Assert.Equal(47600f, top.MaxScroll);
            Assert.Equal(11, VirtualList.PoolSize(40f, 400f));

            ListRange scrolled = VirtualList.Compute(1200, 40f, 400f, 405f);
            Assert.Equal(10, scrolled.FirstIndex);
            Assert.Equal(11, scrolled.Count);

            ListRange bottom = VirtualList.Compute(1200, 40f, 400f, 999999f);
            Assert.Equal(1190, bottom.FirstIndex);
            Assert.Equal(10, bottom.Count);
        }

        [Fact]
        public void clamps_scroll_to_bounds()
        {
            Assert.Equal(0f, VirtualList.ClampScroll(-50f, 1000f, 400f));
            Assert.Equal(600f, VirtualList.ClampScroll(900f, 1000f, 400f));
            Assert.Equal(0f, VirtualList.ClampScroll(50f, 100f, 400f));
        }
    }
}
