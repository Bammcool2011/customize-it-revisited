using System;
using System.Collections.Generic;

namespace CustomizeItRevisited.Core
{
    public sealed class PanelPlacement
    {
        public PanelPlacement(string panelName, string buildingField, float offsetX, float offsetY)
        {
            PanelName = panelName;
            BuildingField = buildingField;
            OffsetX = offsetX;
            OffsetY = offsetY;
        }

        public string PanelName { get; private set; }
        public string BuildingField { get; private set; }
        public float OffsetX { get; private set; }
        public float OffsetY { get; private set; }
        public string ButtonName { get { return PanelPlacements.ButtonName; } }
        public string ButtonText { get { return PanelPlacements.ButtonText; } }
    }

    public static class PanelPlacements
    {
        public const string ButtonName = "CustomizeItRevisitedButton";
        public const string ButtonText = "Customize It";
        private const string Field = "m_InstanceID";

        private static readonly PanelPlacement[] Placements =
        {
            P("CityServiceWorldInfoPanel", 10f, 8f),
            P("WarehouseWorldInfoPanel", 10f, 8f),
            P("UniqueFactoryWorldInfoPanel", 10f, 8f),
            P("ShelterWorldInfoPanel", 10f, 8f),
            P("HotelWorldInfoPanel", 10f, 8f),
            P("StockExchangeWorldInfoPanel", 10f, 8f),
            P("ChirpXPanel", 10f, 8f),
            P("FestivalPanel", 10f, 8f),
            P("FootballPanel", 10f, 8f),
            P("VarsitySportsArenaPanel", 10f, 8f)
        };

        private static PanelPlacement P(string panelName, float offsetX, float offsetY)
        {
            return new PanelPlacement(panelName, Field, offsetX, offsetY);
        }

        public static IList<PanelPlacement> All
        {
            get { return new List<PanelPlacement>(Placements); }
        }
    }
}
