# Customize It Revisited

## What a player can do

1. Click a placed building, press the Customize It button in its info panel, and edit its values. A change applies to every building of that type in this city, those already built included, at once.
2. See the original value beside the current one. Changed values stand out and can be reset one by one or all together.
3. Type decimals. A value outside the allowed range is refused with the range shown, and nothing changes.
4. Search values by name, grouped by category.
5. Copy the changed values of one building and paste them on another. Values the other building does not have are skipped and counted.
6. Open Manage buildings: list every editable building type, filter by category or changed only, open one for editing, tick several and multiply one category of values.
7. Undo the last changes of this session.

## Rules

- Values are saved inside the city's save game. A new city starts from the game's own values. There are no presets, no global settings file and no reading of old Customize It files.
- Only the values a player changed are stored, as building name, field name and value.
- For a hotel whose type has changed values, each hotel's room price is saved beside the changes as a hotel price record with its building id, building name and price. It is put back on load only if that building is still a hotel of that type.
- "Original" is the value the building had when the city was loaded, before this mod touched it.
- Leaving a city puts every original value back before another city loads.
- A scenario carries the changes of the city it was made from, as its author made it.
- A save made with the mod still loads without it.
- A stored building or value that is missing now (an asset not loaded, a DLC switched off) is kept in the save, not dropped.
- Saved data that cannot be read is never overwritten: the mod keeps the stored bytes, changes nothing and tells the player.
- A value equal to the original is not a change.
- The button is there after every way of loading a city: first load, load from inside a city, back to the main menu and load again. One missing game panel never hides the others.
- Info panels with a button: city service, warehouse, unique factory, shelter, hotel, stock exchange, ChirpX, festival, football, varsity sports.
- Out of scope: growable buildings, vehicles, citizens, building names, single buildings of a type.

## Values

Every value the original mod lists for buildings, with its label, and these newer ones:

| Building class | Fields |
|---|---|
| AirportBuildingAI, RaceBuildingAI | m_attractivenessRadius |
| AuxiliaryBuildingAI | m_workEfficiencyDelta, m_storageDelta |
| BankOfficeAI | m_collectingVanCount, m_cashCollectingAccumulation, m_cashCollectingRadius |
| CargoStationAI | m_cargoPlaneLoadingTime |
| FishFarmAI | m_productionCycleDuration, m_productionRate |
| FishingHarborAI | m_boatSpawnInterval |
| HotelAI | m_rooms, m_minRoomCost, m_maxRoomCost, m_maxNewGuestsPerDay, m_reduceLeaveCityProbability, m_sightseeingAttractiveness, m_shoppingAttractiveness, m_businessAttractiveness, m_natureAttractiveness |
| InternationalTradeBuildingAI | m_taxBonusRadius |
| LibraryAI | m_visitorCount, m_libraryAccumulation, m_libraryRadius, m_percentageChanceElementaryEducation, m_percentageChanceHighschoolEducation, m_percentageChanceUniversityEducation |
| MarketAI | m_visitPlaceCount, m_goodsCapacity, m_productionCapacity, m_goodsSellPrice |
| MonumentAI | m_additionalEffectFactor |
| RaceStartBuildingAI | m_maximumVisitors |
| ServicePointAI | m_cargoTrafficLimit, m_garbageTrafficLimit |
| StockExchangeAI | m_taxBonusRadius, m_taxBonus, m_earnForUpgrade, m_upgradePrice |

Left out on purpose: fields that describe how a building is wired together (m_mainGate, m_canInvertTarget, m_variationGroupID and the like), m_campusAttractiveness, which the game keeps in a running campus total in the save, and m_noiseRadius on AirportBuildingAI and MainCampusBuildingAI, which the game never reads.
