using CustomizeItRevisited.Core;
using Xunit;

namespace CustomizeItRevisited.Tests
{
    public class WindowLayoutTests
    {
        [Theory]
        [InlineData(1440f, 860f)]
        [InlineData(1280f, 720f)]
        [InlineData(1024f, 768f)]
        [InlineData(640f, 360f)]
        [InlineData(400f, 300f)]
        public void both_windows_stay_inside_screen(float width, float height)
        {
            WindowLayoutResult layout = WindowLayout.Compute(width, height);
            Assert.True(layout.Editor.Width > 0f);
            Assert.True(layout.Editor.Height > 0f);
            Assert.True(layout.Manage.Width > 0f);
            Assert.True(layout.Manage.Height > 0f);
            Assert.True(layout.Editor.IsInside(width, height),
                "editor " + layout.Editor.X + "," + layout.Editor.Y + " " + layout.Editor.Width + "x" + layout.Editor.Height);
            Assert.True(layout.Manage.IsInside(width, height),
                "manage " + layout.Manage.X + "," + layout.Manage.Y + " " + layout.Manage.Width + "x" + layout.Manage.Height);
        }

        [Fact]
        public void wide_screen_matches_mock_placement()
        {
            WindowLayoutResult layout = WindowLayout.Compute(1440f, 860f);
            Assert.Equal(352f, layout.Editor.X);
            Assert.Equal(56f, layout.Editor.Y);
            Assert.Equal(470f, layout.Editor.Width);
            Assert.Equal(690f, layout.Editor.Height);
            Assert.Equal(844f, layout.Manage.X);
            Assert.Equal(540f, layout.Manage.Width);
        }

        [Fact]
        public void narrower_screens_place_side_by_side_without_overlap()
        {
            WindowLayoutResult layout = WindowLayout.Compute(1280f, 720f);
            Assert.True(layout.Editor.X + layout.Editor.Width <= layout.Manage.X);
            Assert.True(layout.Editor.Width >= 360f);
            Assert.True(layout.Manage.Width >= 360f);
        }

        [Fact]
        public void very_narrow_screens_stack_windows()
        {
            WindowLayoutResult layout = WindowLayout.Compute(640f, 360f);
            Assert.True(layout.Editor.Y + layout.Editor.Height <= layout.Manage.Y);
            Assert.Equal(624f, layout.Editor.Width);
        }
    }
}
