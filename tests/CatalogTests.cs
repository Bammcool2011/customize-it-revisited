using System;
using System.Collections.Generic;
using CustomizeItRevisited.Core;
using Xunit;

namespace CustomizeItRevisited.Tests
{
    public class CatalogTests
    {
        private class AirportBuildingAI { }
        private sealed class MainCampusBuildingAI { }
        private sealed class OtherBuildingAI { }
        private sealed class AirportSubBuildingAI : AirportBuildingAI { }

        // Every building value the original mod listed, with its original label.
        private static readonly string[][] OriginalValues =
        {
            new[] { "m_academicBoostBonus", "Academic Boost Bonus" },
            new[] { "m_ambulanceCount", "Ambulance Count" },
            new[] { "m_animalCount", "Animal Count" },
            new[] { "m_attractivenessAccumulation", "Attractiveness Accumulation" },
            new[] { "m_batteryFactor", "Battery Factor" },
            new[] { "m_boatCount", "Boat Count" },
            new[] { "m_bonusEffectRadius", "Bonus Effect Radius" },
            new[] { "m_burialRate", "Burial Rate" },
            new[] { "m_campusAttractiveness", "Campus Attractiveness" },
            new[] { "m_capacity", "Capacity" },
            new[] { "m_cargoTransportAccumulation", "Cargo Transport Accumulation" },
            new[] { "m_cargoTransportRadius", "Cargo Transport Radius" },
            new[] { "m_cleaningRate", "Cleaning Rate" },
            new[] { "m_collectRadius", "Garbage Collection Radius" },
            new[] { "m_constructionCost", "Construction Cost" },
            new[] { "m_corpseCapacity", "Corpse Capacity" },
            new[] { "m_curingRate", "Curing Rate" },
            new[] { "m_deathCareAccumulation", "Deathcare Accumulation" },
            new[] { "m_deathCareRadius", "Deathcare Radius" },
            new[] { "m_detectionRange", "Detection Range" },
            new[] { "m_disasterCoverageAccumulation", "Disaster Coverage Accumulation" },
            new[] { "m_educationAccumulation", "Education Accumulation" },
            new[] { "m_educationRadius", "Education Radius" },
            new[] { "m_electricityConsumption", "Electricity Consumption" },
            new[] { "m_electricityProduction", "Electricity Production" },
            new[] { "m_electricityStockpileAmount", "Electricity Stockpile Size" },
            new[] { "m_electricityStockpileRate", "Electricity Stockpile Rate" },
            new[] { "m_entertainmentAccumulation", "Entertainment Accumulation" },
            new[] { "m_entertainmentRadius", "Entertainment Radius" },
            new[] { "m_evacuationBusCount", "Bus Count" },
            new[] { "m_evacuationRange", "Evacuation Range" },
            new[] { "m_extractRadius", "Extract Radius" },
            new[] { "m_extractRate", "Extract Rate" },
            new[] { "m_facultyBonusFactor", "Faculty Bonus Factor" },
            new[] { "m_fireDepartmentAccumulation", "Fire Department Accumulation" },
            new[] { "m_fireDepartmentRadius", "Fire Department Radius" },
            new[] { "m_fireHazard", "Fire Hazard" },
            new[] { "m_fireTolerance", "Fire Tolerance" },
            new[] { "m_fireTruckCount", "Fire Truck Count" },
            new[] { "m_firewatchRadius", "Firewatch Radius" },
            new[] { "m_garbageAccumulation", "Garbage Accumulation" },
            new[] { "m_garbageCapacity", "Garbage Capacity" },
            new[] { "m_garbageConsumption", "Garbage Consumption" },
            new[] { "m_garbageTruckCount", "Garbage Truck Count" },
            new[] { "m_goodsConsumptionRate", "Goods Consumption Rate" },
            new[] { "m_goodsStockpileAmount", "Goods Stockpile Size" },
            new[] { "m_graveCount", "Grave Count" },
            new[] { "m_healthBonus", "Health Bonus" },
            new[] { "m_healthCareAccumulation", "Healthcare Accumulation" },
            new[] { "m_healthCareRadius", "Healthcare Radius" },
            new[] { "m_hearseCount", "Hearse Count" },
            new[] { "m_heatingProduction", "Heating Production" },
            new[] { "m_helicopterCount", "Helicopter Count" },
            new[] { "m_inputRate1", "Input Rate 1" },
            new[] { "m_inputRate2", "Input Rate 2" },
            new[] { "m_inputRate3", "Input Rate 3" },
            new[] { "m_inputRate4", "Input Rate 4" },
            new[] { "m_jailCapacity", "Jail Capacity" },
            new[] { "m_landValueAccumulation", "Land Value Accumulation" },
            new[] { "m_landValueBonus", "Land Value Bonus" },
            new[] { "m_mailCapacity", "Mail Capacity" },
            new[] { "m_maintenanceCost", "Maintenance Cost" },
            new[] { "m_maintenanceRadius", "Maintenance Radius" },
            new[] { "m_maintenanceTruckCount", "Maintenance Truck Count" },
            new[] { "m_materialProduction", "Material Production" },
            new[] { "m_maxVehicleCount", "Max Vehicle Count" },
            new[] { "m_maxVehicleCount2", "Max Vehicle Count 2" },
            new[] { "m_maxWaterDistance", "Max Water Distance" },
            new[] { "m_monumentLevel", "Monument Level" },
            new[] { "m_noiseAccumulation", "Noise Accumulation" },
            new[] { "m_noiseRadius", "Noise Radius" },
            new[] { "m_outletPollution", "Outlet Pollution" },
            new[] { "m_outputRate", "Output Rate" },
            new[] { "m_outputVehicleCount", "Output Vehicle Count" },
            new[] { "m_patientCapacity", "Patient Capacity" },
            new[] { "m_policeCarCount", "Police Car Count" },
            new[] { "m_policeDepartmentAccumulation", "Police Department Accumulation" },
            new[] { "m_policeDepartmentRadius", "Police Department Radius" },
            new[] { "m_pollutionAccumulation", "Pollution Accumulation" },
            new[] { "m_pollutionRadius", "Pollution Radius" },
            new[] { "m_postTruckCount", "Post Truck Count" },
            new[] { "m_postVanCount", "Post Van Count" },
            new[] { "m_publicTransportAccumulation", "Public Transport Accumulation" },
            new[] { "m_publicTransportRadius", "Public Transport Radius" },
            new[] { "m_pumpingVehicles", "Pumping Vehicles" },
            new[] { "m_residentCapacity", "Resident Capacity" },
            new[] { "m_resourceCapacity", "Resource Capacity" },
            new[] { "m_resourceConsumption", "Resource Consumption" },
            new[] { "m_sentenceWeeks", "Sentence Weeks" },
            new[] { "m_serviceAccumulation", "Service Accumulation" },
            new[] { "m_serviceRadius", "Service Radius" },
            new[] { "m_sewageAccumulation", "Sewage Accumulation" },
            new[] { "m_sewageOutlet", "Sewage Outlet" },
            new[] { "m_sewageStorage", "Sewage Storage" },
            new[] { "m_snowCapacity", "Snow Capacity" },
            new[] { "m_snowConsumption", "Snow Consumption" },
            new[] { "m_snowTruckCount", "Snowplow Count" },
            new[] { "m_sortingRate", "Sorting Rate" },
            new[] { "m_storageBufferSize", "Storage Buffer Size" },
            new[] { "m_storageCapacity", "Storage Capacity" },
            new[] { "m_studentCount", "Student Count" },
            new[] { "m_tourismBonus", "Tourism Bonus" },
            new[] { "m_touristFactor0", "Tourist Factor 1" },
            new[] { "m_touristFactor1", "Tourist Factor 2" },
            new[] { "m_touristFactor2", "Tourist Factor 3" },
            new[] { "m_transmitterPower", "Transmitter Power" },
            new[] { "m_truckCount", "Truck Count" },
            new[] { "m_useGroundWater", "Use Ground Water" },
            new[] { "m_vehicleCount", "Vehicle Count" },
            new[] { "m_vehicleRadius", "Vehicle Radius" },
            new[] { "m_visitPlaceCount0", "Low Wealth Tourists" },
            new[] { "m_visitPlaceCount1", "Medium Wealth Tourists" },
            new[] { "m_visitPlaceCount2", "High Wealth Tourists" },
            new[] { "m_waterConsumption", "Water Consumption" },
            new[] { "m_waterIntake", "Water Intake" },
            new[] { "m_waterOutlet", "Water Outlet" },
            new[] { "m_waterStockpileAmount", "Water Stockpile Size" },
            new[] { "m_waterStockpileRate", "Water Stockpile Rate" },
            new[] { "m_waterStorage", "Water Storage" },
            new[] { "m_workPlaceCount0", "Uneducated Workers" },
            new[] { "m_workPlaceCount1", "Educated Workers" },
            new[] { "m_workPlaceCount2", "Well Educated Workers" },
            new[] { "m_workPlaceCount3", "Highly Educated Workers" },
        };

        private static readonly string[] NursingHomeModFields =
        {
            "numEducatedWorkers", "numHighlyEducatedWorkers", "numRooms", "capacityModifier",
            "numUneducatedWorkers", "numWellEducatedWorkers", "operationRadius", "quality",
        };

        private static readonly string[] NewerValues =
        {
            "m_attractivenessRadius",
            "m_workEfficiencyDelta", "m_storageDelta",
            "m_collectingVanCount", "m_cashCollectingAccumulation", "m_cashCollectingRadius",
            "m_cargoPlaneLoadingTime",
            "m_productionCycleDuration", "m_productionRate",
            "m_boatSpawnInterval",
            "m_rooms", "m_minRoomCost", "m_maxRoomCost", "m_maxNewGuestsPerDay",
            "m_reduceLeaveCityProbability", "m_sightseeingAttractiveness",
            "m_shoppingAttractiveness", "m_businessAttractiveness", "m_natureAttractiveness",
            "m_taxBonusRadius",
            "m_visitorCount", "m_libraryAccumulation", "m_libraryRadius",
            "m_percentageChanceElementaryEducation", "m_percentageChanceHighschoolEducation",
            "m_percentageChanceUniversityEducation",
            "m_visitPlaceCount", "m_goodsCapacity", "m_productionCapacity", "m_goodsSellPrice",
            "m_additionalEffectFactor",
            "m_maximumVisitors",
            "m_cargoTrafficLimit", "m_garbageTrafficLimit",
            "m_taxBonus", "m_earnForUpgrade", "m_upgradePrice",
        };

        [Fact]
        public void Every_original_building_value_has_a_row_with_its_original_label()
        {
            foreach (var pair in OriginalValues)
            {
                var definition = Catalog.Find(pair[0]);
                Assert.True(definition != null, "Missing catalog row: " + pair[0]);
                Assert.Equal(pair[1], definition.Label);
            }
        }

        [Fact]
        public void Nursing_home_mod_values_are_left_out()
        {
            foreach (var field in NursingHomeModFields)
                Assert.Null(Catalog.Find(field));
        }

        [Fact]
        public void Every_newer_value_in_the_spec_has_a_row()
        {
            foreach (var field in NewerValues)
            {
                var definition = Catalog.Find(field);
                Assert.True(definition != null, "Missing catalog row: " + field);
                Assert.False(string.IsNullOrEmpty(definition.Label));
            }
        }

        [Fact]
        public void Catalog_rows_are_unique_and_have_valid_ranges()
        {
            var seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (var row in Catalog.All)
            {
                Assert.True(seen.Add(row.Field), "Duplicate field: " + row.Field);
                Assert.False(string.IsNullOrEmpty(row.Label));
                Assert.True(row.Min <= row.Max, "Range reversed: " + row.Field);
            }
        }

        [Fact]
        public void Categories_are_the_five_agreed_ones_and_all_used()
        {
            var categories = new HashSet<ValueCategory>();
            foreach (var row in Catalog.All)
                categories.Add(row.Category);

            Assert.Equal(5, categories.Count);
            Assert.Contains(ValueCategory.Service, categories);
            Assert.Contains(ValueCategory.Workers, categories);
            Assert.Contains(ValueCategory.Costs, categories);
            Assert.Contains(ValueCategory.Utilities, categories);
            Assert.Contains(ValueCategory.AreaEffects, categories);
            Assert.Equal(Catalog.All.Count, Catalog.InCategory(ValueCategory.Service).Count +
                Catalog.InCategory(ValueCategory.Workers).Count +
                Catalog.InCategory(ValueCategory.Costs).Count +
                Catalog.InCategory(ValueCategory.Utilities).Count +
                Catalog.InCategory(ValueCategory.AreaEffects).Count);
        }

        [Fact]
        public void Range_rules_protect_the_game()
        {
            Assert.Equal(50000m, Catalog.Find("m_fireDepartmentRadius").Max);
            Assert.Equal(50000m, Catalog.Find("m_serviceRadius").Max);
            Assert.Equal(6553500m, Catalog.Find("m_storageCapacity").Max);
            Assert.True(Catalog.Find("m_workPlaceCount0").Max >= 100m);
            Assert.True(Catalog.Find("m_workPlaceCount0").Min == 0m);

            foreach (var field in new[]
            {
                "m_capacity", "m_corpseCapacity", "m_jailCapacity", "m_residentCapacity",
                "m_patientCapacity", "m_rooms", "m_garbageCapacity", "m_snowCapacity",
                "m_storageCapacity", "m_storageBufferSize", "m_resourceCapacity", "m_waterStorage",
                "m_sewageStorage", "m_mailCapacity", "m_goodsCapacity", "m_productionCapacity",
                "m_electricityStockpileAmount", "m_waterStockpileAmount", "m_goodsStockpileAmount",
                "m_visitorCount",
            })
            {
                Assert.True(Catalog.Find(field).Min >= 1m, field + " Min");
            }

            foreach (var field in new[]
            {
                "m_workPlaceCount0", "m_fireTruckCount", "m_ambulanceCount", "m_garbageTruckCount",
                "m_boatCount", "m_animalCount", "m_visitPlaceCount0", "m_maximumVisitors",
            })
            {
                Assert.True(Catalog.Find(field).Min >= 0m, field + " Min");
            }

            foreach (var field in new[]
            {
                "m_goodsCapacity", "m_goodsConsumptionRate", "m_maxNewGuestsPerDay",
                "m_minRoomCost", "m_maxRoomCost",
            })
            {
                Assert.True(Catalog.Find(field).Max <= ushort.MaxValue, field + " Max");
            }

            foreach (var field in new[]
            {
                "m_garbageAccumulation", "m_electricityStockpileAmount", "m_waterStockpileAmount",
                "m_goodsStockpileAmount", "m_mailCapacity", "m_resourceCapacity",
            })
            {
                Assert.True(Catalog.Find(field).Max <= int.MaxValue, field + " Max");
            }

            Assert.Equal(ValueKind.YesNo, Catalog.Find("m_useGroundWater").Kind);
            Assert.Equal(ValueKind.Decimal, Catalog.Find("m_batteryFactor").Kind);
            Assert.Equal(ValueKind.Decimal, Catalog.Find("m_fireDepartmentRadius").Kind);
            Assert.Equal(ValueKind.Decimal, Catalog.Find("m_percentageChanceElementaryEducation").Kind);
            Assert.Equal(ValueKind.Whole, Catalog.Find("m_rooms").Kind);
        }

        [Fact]
        public void Operator_values_of_radius_50000_and_100_staff_are_allowed()
        {
            decimal value;
            ParseError error;
            Assert.True(Catalog.Find("m_fireDepartmentRadius").TryParse("50000", out value, out error));
            Assert.Equal(50000m, value);
            Assert.True(Catalog.Find("m_workPlaceCount0").TryParse("100", out value, out error));
            Assert.Equal(100m, value);
            Assert.True(Catalog.Find("m_workPlaceCount3").TryParse("100", out value, out error));
        }

        [Theory]
        [InlineData("m_workPlaceCount0", 1000)]
        [InlineData("m_workPlaceCount1", 1000)]
        [InlineData("m_workPlaceCount2", 1000)]
        [InlineData("m_workPlaceCount3", 1000)]
        [InlineData("m_visitorCount", 5000)]
        [InlineData("m_patientCapacity", 5000)]
        [InlineData("m_rooms", 2000)]
        [InlineData("m_studentCount", 10000)]
        [InlineData("m_visitPlaceCount", 10000)]
        [InlineData("m_visitPlaceCount0", 10000)]
        [InlineData("m_visitPlaceCount1", 10000)]
        [InlineData("m_visitPlaceCount2", 10000)]
        [InlineData("m_corpseCapacity", 10000)]
        [InlineData("m_jailCapacity", 10000)]
        [InlineData("m_capacity", 10000)]
        [InlineData("m_residentCapacity", 10000)]
        public void Citizen_unit_reserving_fields_are_capped_at_the_agreed_limit(string field, int max)
        {
            var definition = Catalog.Find(field);
            Assert.True(definition != null, "Missing catalog row: " + field);
            Assert.Equal((decimal)max, definition.Max);
            Assert.True(definition.Max <= 10000m, field + " can exhaust the city's citizen unit pool");
        }

        [Theory]
        [InlineData("m_fireDepartmentRadius")]
        [InlineData("m_firewatchRadius")]
        [InlineData("m_healthCareRadius")]
        [InlineData("m_deathCareRadius")]
        [InlineData("m_educationRadius")]
        [InlineData("m_libraryRadius")]
        [InlineData("m_policeDepartmentRadius")]
        [InlineData("m_collectRadius")]
        [InlineData("m_maintenanceRadius")]
        [InlineData("m_publicTransportRadius")]
        [InlineData("m_cargoTransportRadius")]
        [InlineData("m_cashCollectingRadius")]
        [InlineData("m_serviceRadius")]
        [InlineData("m_vehicleRadius")]
        [InlineData("m_evacuationRange")]
        [InlineData("m_detectionRange")]
        public void Service_radii_and_ranges_are_service_values(string field)
        {
            var definition = Catalog.Find(field);
            Assert.True(definition != null, "Missing catalog row: " + field);
            Assert.Equal(ValueCategory.Service, definition.Category);
        }

        [Theory]
        [InlineData("m_sightseeingAttractiveness")]
        [InlineData("m_shoppingAttractiveness")]
        [InlineData("m_businessAttractiveness")]
        [InlineData("m_natureAttractiveness")]
        public void Hotel_attractiveness_values_are_limited_to_the_games_range(string field)
        {
            Assert.Equal(0m, Catalog.Find(field).Min);
            Assert.Equal(100m, Catalog.Find(field).Max);
        }

        [Fact]
        public void Noise_radius_is_excluded_on_airports_and_main_campus_only()
        {
            Assert.True(Catalog.IsExcludedForClass("m_noiseRadius", typeof(AirportBuildingAI)));
            Assert.True(Catalog.IsExcludedForClass("m_noiseRadius", typeof(AirportSubBuildingAI)));
            Assert.True(Catalog.IsExcludedForClass("m_noiseRadius", typeof(MainCampusBuildingAI)));
            Assert.False(Catalog.IsExcludedForClass("m_noiseRadius", typeof(OtherBuildingAI)));
            Assert.False(Catalog.IsExcludedForClass("m_noiseAccumulation", typeof(AirportBuildingAI)));
        }

        [Theory]
        [InlineData("m_pollutionRadius")]
        [InlineData("m_noiseRadius")]
        [InlineData("m_entertainmentRadius")]
        [InlineData("m_attractivenessRadius")]
        [InlineData("m_taxBonusRadius")]
        [InlineData("m_bonusEffectRadius")]
        public void Pollution_noise_entertainment_attractiveness_tax_and_bonus_radii_stay_area_effects(string field)
        {
            var definition = Catalog.Find(field);
            Assert.True(definition != null, "Missing catalog row: " + field);
            Assert.Equal(ValueCategory.AreaEffects, definition.Category);
        }
    }
}
