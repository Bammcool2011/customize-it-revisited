using System.Collections.Generic;
using CustomizeItRevisited.Core;
using Xunit;

namespace CustomizeItRevisited.Tests
{
    public class PanelPlacementsTests
    {
        [Fact]
        public void lists_exactly_the_ten_info_panels()
        {
            IList<PanelPlacement> all = PanelPlacements.All;
            Assert.Equal(10, all.Count);
            var expected = new[]
            {
                "CityServiceWorldInfoPanel", "WarehouseWorldInfoPanel", "UniqueFactoryWorldInfoPanel",
                "ShelterWorldInfoPanel", "HotelWorldInfoPanel", "StockExchangeWorldInfoPanel",
                "ChirpXPanel", "FestivalPanel", "FootballPanel", "VarsitySportsArenaPanel"
            };
            Assert.Equal(expected, Names(all));
        }

        [Fact]
        public void entries_are_unique_and_carry_building_member_and_placement()
        {
            var seen = new HashSet<string>();
            foreach (PanelPlacement placement in PanelPlacements.All)
            {
                Assert.True(seen.Add(placement.PanelName));
                Assert.Equal("m_InstanceID", placement.BuildingField);
                Assert.Equal("Building", placement.BuildingProperty);
                Assert.Equal(ButtonAnchor.BottomLeft, placement.Anchor);
                Assert.True(placement.OffsetX >= 0f);
                Assert.True(placement.OffsetY >= 0f);
                Assert.Equal("CustomizeItRevisitedButton", placement.ButtonName);
                Assert.Equal("Customize It", placement.ButtonText);
            }
            Assert.NotNull(PanelPlacements.Find("ChirpXPanel"));
            Assert.Null(PanelPlacements.Find("ZonedBuildingWorldInfoPanel"));
        }

        private static string[] Names(IList<PanelPlacement> placements)
        {
            var names = new string[placements.Count];
            for (int i = 0; i < placements.Count; i++)
                names[i] = placements[i].PanelName;
            return names;
        }
    }
}
