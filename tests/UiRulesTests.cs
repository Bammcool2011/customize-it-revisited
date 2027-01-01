using CustomizeItRevisited.Core;
using Xunit;

namespace CustomizeItRevisited.Tests
{
    public class UiRulesTests
    {
        [Fact]
        public void focus_returns_to_root_when_nothing_ours_or_a_game_text_field_holds_it()
        {
            Assert.False(FocusRules.ShouldRefocusRoot(false, FocusOwner.None));
            Assert.True(FocusRules.ShouldRefocusRoot(true, FocusOwner.None));
            Assert.False(FocusRules.ShouldRefocusRoot(true, FocusOwner.OurOpenWindow));
            Assert.True(FocusRules.ShouldRefocusRoot(true, FocusOwner.OurHiddenWindow));
            Assert.True(FocusRules.ShouldRefocusRoot(true, FocusOwner.GameControl));
            Assert.False(FocusRules.ShouldRefocusRoot(true, FocusOwner.GameTextField));
            Assert.False(FocusRules.ShouldRefocusRoot(true, FocusOwner.GameDropDown));
            Assert.False(FocusRules.ShouldRefocusRoot(true, FocusOwner.GameModal));
        }

        [Fact]
        public void escape_closes_editor_first_then_manage()
        {
            Assert.Equal(EscapeAction.CloseEditor,
                EscapeRules.Decide(true, true, false, EscapeFocus.OurControl));
            Assert.Equal(EscapeAction.CloseManage,
                EscapeRules.Decide(false, true, false, EscapeFocus.OurControl));
            Assert.Equal(EscapeAction.Pass,
                EscapeRules.Decide(false, false, false, EscapeFocus.OurControl));
        }

        [Fact]
        public void escape_drops_text_in_our_field_before_closing()
        {
            Assert.Equal(EscapeAction.DropText,
                EscapeRules.Decide(true, true, true, EscapeFocus.OurTextField));
            Assert.Equal(EscapeAction.CloseEditor,
                EscapeRules.Decide(true, true, false, EscapeFocus.OurTextField));
        }

        [Fact]
        public void escape_stays_with_game_text_field_dropdown_and_modal()
        {
            Assert.Equal(EscapeAction.Pass,
                EscapeRules.Decide(true, true, true, EscapeFocus.GameTextField));
            Assert.Equal(EscapeAction.Pass,
                EscapeRules.Decide(true, true, true, EscapeFocus.GameDropDown));
            Assert.Equal(EscapeAction.Pass,
                EscapeRules.Decide(true, true, true, EscapeFocus.GameModal));
        }

        [Fact]
        public void building_list_loads_when_city_finishes_and_when_window_opens()
        {
            Assert.True(ListLoadRules.ShouldLoadBuildings(true, false));
            Assert.True(ListLoadRules.ShouldLoadBuildings(false, true));
            Assert.False(ListLoadRules.ShouldLoadBuildings(false, false));
        }

        [Fact]
        public void text_fit_shortens_with_ellipsis_and_keeps_short_text()
        {
            Assert.Equal("Radius", TextFit.Shorten("Radius", 10));
            string shortened = TextFit.Shorten("Enter a number from 0 to 100,000,000", 20);
            Assert.True(shortened.Length <= 20);
            Assert.EndsWith("...", shortened);
            Assert.Equal(string.Empty, TextFit.Shorten("anything", 0));
            Assert.Equal("ab", TextFit.Shorten("abcdef", 2));
        }
    }
}
