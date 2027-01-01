using System;
using System.Collections.Generic;
using System.Globalization;

namespace CustomizeItRevisited.Core
{
    public enum ValueKind
    {
        Whole,
        Decimal,
        YesNo
    }

    public enum ValueCategory
    {
        Service,
        Workers,
        Costs,
        Utilities,
        AreaEffects
    }

    public enum ParseError
    {
        None,
        InvalidNumber,
        NotWhole,
        OutOfRange,
        InvalidBoolean
    }

    public sealed class ValueDefinition
    {
        internal ValueDefinition(string field, string label, ValueCategory category, ValueKind kind,
            decimal min, decimal max, string unitHint)
        {
            Field = field;
            Label = label;
            Category = category;
            Kind = kind;
            Min = min;
            Max = max;
            UnitHint = unitHint;
        }

        public string Field { get; private set; }
        public string Label { get; private set; }
        public ValueCategory Category { get; private set; }
        public ValueKind Kind { get; private set; }
        public decimal Min { get; private set; }
        public decimal Max { get; private set; }
        public string UnitHint { get; private set; }

        public bool IsWhole { get { return Kind == ValueKind.Whole; } }
        public bool IsBool { get { return Kind == ValueKind.YesNo; } }

        public bool TryParse(string text, out decimal value, out ParseError error)
        {
            if (!TryParseUnchecked(text, out value, out error))
                return false;
            return Validate(value, out value, out error);
        }

        public bool TryParseUnchecked(string text, out decimal value, out ParseError error)
        {
            value = 0;
            error = ParseError.None;

            if (Kind == ValueKind.YesNo)
                return TryParseBoolean(text, out value, out error);

            if (!Numbers.TryParse(text, out value))
            {
                error = ParseError.InvalidNumber;
                return false;
            }

            if (Kind == ValueKind.Whole)
            {
                if (value != decimal.Truncate(value))
                {
                    error = ParseError.NotWhole;
                    return false;
                }
                value = decimal.Truncate(value);
            }

            return true;
        }

        public bool TryNormalize(decimal input, out decimal normalized, out ParseError error)
        {
            return Validate(input, out normalized, out error);
        }

        public string Format(decimal value)
        {
            if (Kind == ValueKind.YesNo)
                return value == 0m ? "false" : "true";

            return value.ToString("0.############################", CultureInfo.InvariantCulture);
        }

        private bool TryParseBoolean(string text, out decimal value, out ParseError error)
        {
            value = 0;
            error = ParseError.InvalidBoolean;
            if (text == null)
                return false;

            string trimmed = text.Trim();
            if (trimmed.Length == 0)
                return false;

            if (string.Equals(trimmed, "true", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(trimmed, "yes", StringComparison.OrdinalIgnoreCase) ||
                trimmed == "1")
            {
                value = 1m;
                error = ParseError.None;
                return true;
            }

            if (string.Equals(trimmed, "false", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(trimmed, "no", StringComparison.OrdinalIgnoreCase) ||
                trimmed == "0")
            {
                value = 0m;
                error = ParseError.None;
                return true;
            }

            return false;
        }

        private bool Validate(decimal input, out decimal normalized, out ParseError error)
        {
            normalized = input;
            error = ParseError.None;

            if (Kind == ValueKind.Whole)
            {
                if (input != decimal.Truncate(input))
                {
                    error = ParseError.NotWhole;
                    return false;
                }
                normalized = decimal.Truncate(input);
            }
            else if (Kind == ValueKind.YesNo)
            {
                if (input != 0m && input != 1m)
                {
                    error = ParseError.InvalidBoolean;
                    return false;
                }
                normalized = input == 0m ? 0m : 1m;
            }

            if (input < Min || input > Max)
            {
                error = ParseError.OutOfRange;
                return false;
            }

            decimal stored;
            if (!FieldValues.TryNormalize(Kind, normalized, out stored))
            {
                error = ParseError.InvalidNumber;
                return false;
            }
            normalized = stored;

            if (normalized < Min || normalized > Max)
            {
                error = ParseError.OutOfRange;
                return false;
            }

            return true;
        }
    }

    public static class Catalog
    {
        private static readonly ValueDefinition[] Rows =
        {
            D("m_academicBoostBonus", "Academic Boost Bonus", ValueCategory.AreaEffects, ValueKind.Whole, 0m, 1000000m, null),
            D("m_additionalEffectFactor", "Additional Effect Factor", ValueCategory.AreaEffects, ValueKind.Whole, 0m, 1000000m, null),
            D("m_ambulanceCount", "Ambulance Count", ValueCategory.Service, ValueKind.Whole, 0m, 200m, null),
            D("m_animalCount", "Animal Count", ValueCategory.Service, ValueKind.Whole, 0m, 1000m, null),
            D("m_attractivenessAccumulation", "Attractiveness Accumulation", ValueCategory.AreaEffects, ValueKind.Whole, 0m, 1000000m, null),
            D("m_attractivenessRadius", "Attractiveness Radius", ValueCategory.AreaEffects, ValueKind.Decimal, 0m, 50000m, "m"),
            D("m_batteryFactor", "Battery Factor", ValueCategory.Utilities, ValueKind.Decimal, 0m, 1m, null),
            D("m_boatCount", "Boat Count", ValueCategory.Service, ValueKind.Whole, 0m, 1000m, null),
            D("m_boatSpawnInterval", "Boat Spawn Interval", ValueCategory.Service, ValueKind.Whole, 1m, 1000000m, null),
            D("m_bonusEffectRadius", "Bonus Effect Radius", ValueCategory.AreaEffects, ValueKind.Decimal, 0m, 50000m, "m"),
            D("m_burialRate", "Burial Rate", ValueCategory.Service, ValueKind.Whole, 0m, 100000m, null),
            D("m_businessAttractiveness", "Business Attractiveness", ValueCategory.Service, ValueKind.Whole, 0m, 100m, null),
            D("m_campusAttractiveness", "Campus Attractiveness", ValueCategory.AreaEffects, ValueKind.Whole, 0m, 1000000m, null),
            D("m_capacity", "Capacity", ValueCategory.Service, ValueKind.Whole, 1m, 10000m, null),
            D("m_cargoPlaneLoadingTime", "Cargo Plane Loading Time", ValueCategory.Service, ValueKind.Whole, 0m, 1000000m, null),
            D("m_cargoTrafficLimit", "Cargo Traffic Limit", ValueCategory.Service, ValueKind.Whole, 0m, 1000000m, null),
            D("m_cargoTransportAccumulation", "Cargo Transport Accumulation", ValueCategory.Service, ValueKind.Whole, 0m, 1000000m, null),
            D("m_cargoTransportRadius", "Cargo Transport Radius", ValueCategory.Service, ValueKind.Decimal, 0m, 50000m, "m"),
            D("m_cashCollectingAccumulation", "Cash Collecting Accumulation", ValueCategory.Service, ValueKind.Whole, 0m, 1000000m, null),
            D("m_cashCollectingRadius", "Cash Collecting Radius", ValueCategory.Service, ValueKind.Decimal, 0m, 50000m, "m"),
            D("m_cleaningRate", "Cleaning Rate", ValueCategory.Utilities, ValueKind.Whole, 1m, 100000m, null),
            D("m_collectingVanCount", "Collecting Van Count", ValueCategory.Service, ValueKind.Whole, 0m, 1000m, null),
            D("m_collectRadius", "Garbage Collection Radius", ValueCategory.Service, ValueKind.Decimal, 0m, 50000m, "m"),
            D("m_constructionCost", "Construction Cost", ValueCategory.Costs, ValueKind.Whole, 0m, 10000000m, null),
            D("m_corpseCapacity", "Corpse Capacity", ValueCategory.Service, ValueKind.Whole, 1m, 10000m, null),
            D("m_curingRate", "Curing Rate", ValueCategory.Service, ValueKind.Whole, 0m, 1000000m, null),
            D("m_deathCareAccumulation", "Deathcare Accumulation", ValueCategory.Service, ValueKind.Whole, 0m, 1000000m, null),
            D("m_deathCareRadius", "Deathcare Radius", ValueCategory.Service, ValueKind.Decimal, 0m, 50000m, "m"),
            D("m_detectionRange", "Detection Range", ValueCategory.Service, ValueKind.Decimal, 0m, 50000m, "m"),
            D("m_disasterCoverageAccumulation", "Disaster Coverage Accumulation", ValueCategory.Service, ValueKind.Whole, 0m, 1000000m, null),
            D("m_earnForUpgrade", "Earn For Upgrade", ValueCategory.Costs, ValueKind.Whole, 0m, 1000000000m, null),
            D("m_educationAccumulation", "Education Accumulation", ValueCategory.Service, ValueKind.Whole, 0m, 1000000m, null),
            D("m_educationRadius", "Education Radius", ValueCategory.Service, ValueKind.Decimal, 0m, 50000m, "m"),
            D("m_electricityConsumption", "Electricity Consumption", ValueCategory.Utilities, ValueKind.Whole, 0m, 1000000m, null),
            D("m_electricityProduction", "Electricity Production", ValueCategory.Utilities, ValueKind.Whole, 0m, 1000000m, null),
            D("m_electricityStockpileAmount", "Electricity Stockpile Size", ValueCategory.Utilities, ValueKind.Whole, 1m, 218450m, null),
            D("m_electricityStockpileRate", "Electricity Stockpile Rate", ValueCategory.Utilities, ValueKind.Whole, 0m, 1000000m, null),
            D("m_entertainmentAccumulation", "Entertainment Accumulation", ValueCategory.AreaEffects, ValueKind.Whole, 0m, 1000000m, null),
            D("m_entertainmentRadius", "Entertainment Radius", ValueCategory.AreaEffects, ValueKind.Decimal, 0m, 50000m, "m"),
            D("m_evacuationBusCount", "Bus Count", ValueCategory.Service, ValueKind.Whole, 0m, 1000m, null),
            D("m_evacuationRange", "Evacuation Range", ValueCategory.Service, ValueKind.Decimal, 0m, 50000m, "m"),
            D("m_extractRadius", "Extract Radius", ValueCategory.AreaEffects, ValueKind.Decimal, 0m, 50000m, "m"),
            D("m_extractRate", "Extract Rate", ValueCategory.Service, ValueKind.Whole, 1m, 100000m, null),
            D("m_facultyBonusFactor", "Faculty Bonus Factor", ValueCategory.AreaEffects, ValueKind.Whole, 0m, 1000000m, null),
            D("m_fireDepartmentAccumulation", "Fire Department Accumulation", ValueCategory.Service, ValueKind.Whole, 0m, 1000000m, null),
            D("m_fireDepartmentRadius", "Fire Department Radius", ValueCategory.Service, ValueKind.Decimal, 0m, 50000m, "m"),
            D("m_fireHazard", "Fire Hazard", ValueCategory.Service, ValueKind.Whole, 0m, 2m, null),
            D("m_fireTolerance", "Fire Tolerance", ValueCategory.Service, ValueKind.Whole, 0m, 1000m, null),
            D("m_fireTruckCount", "Fire Truck Count", ValueCategory.Service, ValueKind.Whole, 0m, 200m, null),
            D("m_firewatchRadius", "Firewatch Radius", ValueCategory.Service, ValueKind.Decimal, 0m, 50000m, "m"),
            D("m_garbageAccumulation", "Garbage Accumulation", ValueCategory.Utilities, ValueKind.Whole, 0m, 1000000m, null),
            D("m_garbageCapacity", "Garbage Capacity", ValueCategory.Service, ValueKind.Whole, 200m, 1000000000m, null),
            D("m_garbageConsumption", "Garbage Consumption", ValueCategory.Utilities, ValueKind.Whole, 0m, 1000000m, null),
            D("m_garbageTrafficLimit", "Garbage Traffic Limit", ValueCategory.Service, ValueKind.Whole, 0m, 1000000m, null),
            D("m_garbageTruckCount", "Garbage Truck Count", ValueCategory.Service, ValueKind.Whole, 0m, 1000m, null),
            D("m_goodsCapacity", "Goods Capacity", ValueCategory.Service, ValueKind.Whole, 1m, 65535m, null),
            D("m_goodsConsumptionRate", "Goods Consumption Rate", ValueCategory.Utilities, ValueKind.Whole, 1m, 65535m, null),
            D("m_goodsSellPrice", "Goods Sell Price", ValueCategory.Costs, ValueKind.Whole, 0m, 30000m, null),
            D("m_goodsStockpileAmount", "Goods Stockpile Size", ValueCategory.Utilities, ValueKind.Whole, 1m, 218450m, null),
            D("m_graveCount", "Grave Count", ValueCategory.Service, ValueKind.Whole, 0m, 1000000m, null),
            D("m_healthBonus", "Health Bonus", ValueCategory.AreaEffects, ValueKind.Whole, 0m, 1000000m, null),
            D("m_healthCareAccumulation", "Healthcare Accumulation", ValueCategory.Service, ValueKind.Whole, 0m, 1000000m, null),
            D("m_healthCareRadius", "Healthcare Radius", ValueCategory.Service, ValueKind.Decimal, 0m, 50000m, "m"),
            D("m_hearseCount", "Hearse Count", ValueCategory.Service, ValueKind.Whole, 0m, 1000m, null),
            D("m_heatingProduction", "Heating Production", ValueCategory.Utilities, ValueKind.Whole, 0m, 1000000m, null),
            D("m_helicopterCount", "Helicopter Count", ValueCategory.Service, ValueKind.Whole, 0m, 1000m, null),
            D("m_inputRate1", "Input Rate 1", ValueCategory.Service, ValueKind.Whole, 1m, 100000m, null),
            D("m_inputRate2", "Input Rate 2", ValueCategory.Service, ValueKind.Whole, 1m, 100000m, null),
            D("m_inputRate3", "Input Rate 3", ValueCategory.Service, ValueKind.Whole, 1m, 100000m, null),
            D("m_inputRate4", "Input Rate 4", ValueCategory.Service, ValueKind.Whole, 1m, 100000m, null),
            D("m_jailCapacity", "Jail Capacity", ValueCategory.Service, ValueKind.Whole, 1m, 10000m, null),
            D("m_landValueAccumulation", "Land Value Accumulation", ValueCategory.AreaEffects, ValueKind.Whole, 0m, 1000000m, null),
            D("m_landValueBonus", "Land Value Bonus", ValueCategory.AreaEffects, ValueKind.Whole, 0m, 1000000m, null),
            D("m_libraryAccumulation", "Library Accumulation", ValueCategory.Service, ValueKind.Whole, 0m, 1000000m, null),
            D("m_libraryRadius", "Library Radius", ValueCategory.Service, ValueKind.Decimal, 0m, 50000m, "m"),
            D("m_mailCapacity", "Mail Capacity", ValueCategory.Service, ValueKind.Whole, 1m, 131070000m, null),
            D("m_maintenanceCost", "Maintenance Cost", ValueCategory.Costs, ValueKind.Whole, 0m, 10000000m, null),
            D("m_maintenanceRadius", "Maintenance Radius", ValueCategory.Service, ValueKind.Decimal, 0m, 50000m, "m"),
            D("m_maintenanceTruckCount", "Maintenance Truck Count", ValueCategory.Service, ValueKind.Whole, 0m, 1000m, null),
            D("m_materialProduction", "Material Production", ValueCategory.Service, ValueKind.Whole, 0m, 1000000m, null),
            D("m_maximumVisitors", "Maximum Visitors", ValueCategory.Service, ValueKind.Whole, 0m, 1000000m, null),
            D("m_maxNewGuestsPerDay", "Max New Guests Per Day", ValueCategory.Service, ValueKind.Whole, 0m, 65535m, null),
            D("m_maxRoomCost", "Max Room Cost", ValueCategory.Service, ValueKind.Whole, 0m, 65535m, null),
            D("m_maxVehicleCount", "Max Vehicle Count", ValueCategory.Service, ValueKind.Whole, 0m, 1000000m, null),
            D("m_maxVehicleCount2", "Max Vehicle Count 2", ValueCategory.Service, ValueKind.Whole, 0m, 1000000m, null),
            D("m_maxWaterDistance", "Max Water Distance", ValueCategory.AreaEffects, ValueKind.Decimal, 0m, 50000m, "m"),
            D("m_minRoomCost", "Min Room Cost", ValueCategory.Service, ValueKind.Whole, 0m, 65535m, null),
            D("m_monumentLevel", "Monument Level", ValueCategory.Service, ValueKind.Whole, 1m, 6m, null),
            D("m_natureAttractiveness", "Nature Attractiveness", ValueCategory.Service, ValueKind.Whole, 0m, 100m, null),
            D("m_noiseAccumulation", "Noise Accumulation", ValueCategory.AreaEffects, ValueKind.Whole, 0m, 1000000m, null),
            D("m_noiseRadius", "Noise Radius", ValueCategory.AreaEffects, ValueKind.Decimal, 0m, 50000m, "m"),
            D("m_outletPollution", "Outlet Pollution", ValueCategory.Utilities, ValueKind.Whole, 0m, 100m, null),
            D("m_outputRate", "Output Rate", ValueCategory.Service, ValueKind.Whole, 1m, 100000m, null),
            D("m_outputVehicleCount", "Output Vehicle Count", ValueCategory.Service, ValueKind.Whole, 0m, 1000m, null),
            D("m_patientCapacity", "Patient Capacity", ValueCategory.Service, ValueKind.Whole, 1m, 5000m, null),
            D("m_percentageChanceElementaryEducation", "Elementary Education Chance", ValueCategory.Service, ValueKind.Decimal, 0m, 100m, "%"),
            D("m_percentageChanceHighschoolEducation", "High School Education Chance", ValueCategory.Service, ValueKind.Decimal, 0m, 100m, "%"),
            D("m_percentageChanceUniversityEducation", "University Education Chance", ValueCategory.Service, ValueKind.Decimal, 0m, 100m, "%"),
            D("m_policeCarCount", "Police Car Count", ValueCategory.Service, ValueKind.Whole, 0m, 1000m, null),
            D("m_policeDepartmentAccumulation", "Police Department Accumulation", ValueCategory.Service, ValueKind.Whole, 0m, 1000000m, null),
            D("m_policeDepartmentRadius", "Police Department Radius", ValueCategory.Service, ValueKind.Decimal, 0m, 50000m, "m"),
            D("m_pollutionAccumulation", "Pollution Accumulation", ValueCategory.AreaEffects, ValueKind.Whole, 0m, 1000000m, null),
            D("m_pollutionRadius", "Pollution Radius", ValueCategory.AreaEffects, ValueKind.Decimal, 0m, 50000m, "m"),
            D("m_postTruckCount", "Post Truck Count", ValueCategory.Service, ValueKind.Whole, 0m, 1000m, null),
            D("m_postVanCount", "Post Van Count", ValueCategory.Service, ValueKind.Whole, 0m, 1000m, null),
            D("m_productionCapacity", "Production Capacity", ValueCategory.Service, ValueKind.Whole, 1m, 1000000m, null),
            D("m_productionCycleDuration", "Production Cycle Duration", ValueCategory.Service, ValueKind.Whole, 1m, 10000m, null),
            D("m_productionRate", "Production Rate", ValueCategory.Service, ValueKind.Whole, 0m, 100000m, null),
            D("m_publicTransportAccumulation", "Public Transport Accumulation", ValueCategory.Service, ValueKind.Whole, 0m, 1000000m, null),
            D("m_publicTransportRadius", "Public Transport Radius", ValueCategory.Service, ValueKind.Decimal, 0m, 50000m, "m"),
            D("m_pumpingVehicles", "Pumping Vehicles", ValueCategory.Utilities, ValueKind.Whole, 0m, 1000m, null),
            D("m_reduceLeaveCityProbability", "Reduce Leave City Probability", ValueCategory.Service, ValueKind.Decimal, 0.01m, 1000m, "times"),
            D("m_residentCapacity", "Resident Capacity", ValueCategory.Service, ValueKind.Whole, 1m, 10000m, null),
            D("m_resourceCapacity", "Resource Capacity", ValueCategory.Utilities, ValueKind.Whole, 400m, 131070m, null),
            D("m_resourceConsumption", "Resource Consumption", ValueCategory.Utilities, ValueKind.Whole, 0m, 1000000m, null),
            D("m_rooms", "Rooms", ValueCategory.Service, ValueKind.Whole, 1m, 2000m, null),
            D("m_sentenceWeeks", "Sentence Weeks", ValueCategory.Service, ValueKind.Whole, 0m, 1000m, null),
            D("m_serviceAccumulation", "Service Accumulation", ValueCategory.Service, ValueKind.Whole, 0m, 1000000m, null),
            D("m_serviceRadius", "Service Radius", ValueCategory.Service, ValueKind.Decimal, 0m, 50000m, "m"),
            D("m_sewageAccumulation", "Sewage Accumulation", ValueCategory.Utilities, ValueKind.Whole, 0m, 1000000m, null),
            D("m_sewageOutlet", "Sewage Outlet", ValueCategory.Utilities, ValueKind.Whole, 0m, 1000000m, null),
            D("m_sewageStorage", "Sewage Storage", ValueCategory.Utilities, ValueKind.Whole, 1m, 1000000000m, null),
            D("m_shoppingAttractiveness", "Shopping Attractiveness", ValueCategory.Service, ValueKind.Whole, 0m, 100m, null),
            D("m_sightseeingAttractiveness", "Sightseeing Attractiveness", ValueCategory.Service, ValueKind.Whole, 0m, 100m, null),
            D("m_snowCapacity", "Snow Capacity", ValueCategory.Service, ValueKind.Whole, 1m, 1000000000m, null),
            D("m_snowConsumption", "Snow Consumption", ValueCategory.Utilities, ValueKind.Whole, 0m, 1000000m, null),
            D("m_snowTruckCount", "Snowplow Count", ValueCategory.Service, ValueKind.Whole, 0m, 1000m, null),
            D("m_sortingRate", "Sorting Rate", ValueCategory.Service, ValueKind.Whole, 0m, 1000000m, null),
            D("m_storageBufferSize", "Storage Buffer Size", ValueCategory.Service, ValueKind.Whole, 100m, 10000000m, null),
            D("m_storageCapacity", "Storage Capacity", ValueCategory.Service, ValueKind.Whole, 1m, 6553500m, null),
            D("m_storageDelta", "Storage Delta", ValueCategory.AreaEffects, ValueKind.Whole, -100m, 100m, null),
            D("m_studentCount", "Student Count", ValueCategory.Service, ValueKind.Whole, 0m, 10000m, null),
            D("m_taxBonus", "Tax Bonus", ValueCategory.AreaEffects, ValueKind.Whole, 0m, 1000m, null),
            D("m_taxBonusRadius", "Tax Bonus Radius", ValueCategory.AreaEffects, ValueKind.Decimal, 0m, 50000m, "m"),
            D("m_tourismBonus", "Tourism Bonus", ValueCategory.AreaEffects, ValueKind.Whole, 0m, 1000000m, null),
            D("m_touristFactor0", "Tourist Factor 1", ValueCategory.Service, ValueKind.Whole, 0m, 1000000m, null),
            D("m_touristFactor1", "Tourist Factor 2", ValueCategory.Service, ValueKind.Whole, 0m, 1000000m, null),
            D("m_touristFactor2", "Tourist Factor 3", ValueCategory.Service, ValueKind.Whole, 0m, 1000000m, null),
            D("m_transmitterPower", "Transmitter Power", ValueCategory.Service, ValueKind.Whole, 0m, 1000000m, null),
            D("m_truckCount", "Truck Count", ValueCategory.Service, ValueKind.Whole, 0m, 1000m, null),
            D("m_upgradePrice", "Upgrade Price", ValueCategory.Costs, ValueKind.Whole, 0m, 20000000m, null),
            D("m_useGroundWater", "Use Ground Water", ValueCategory.Utilities, ValueKind.YesNo, 0m, 1m, null),
            D("m_vehicleCount", "Vehicle Count", ValueCategory.Service, ValueKind.Whole, 0m, 1000m, null),
            D("m_vehicleRadius", "Vehicle Radius", ValueCategory.Service, ValueKind.Decimal, 0m, 50000m, "m"),
            D("m_visitorCount", "Visitor Count", ValueCategory.Service, ValueKind.Whole, 1m, 5000m, null),
            D("m_visitPlaceCount", "Visit Place Count", ValueCategory.Service, ValueKind.Whole, 0m, 10000m, null),
            D("m_visitPlaceCount0", "Low Wealth Tourists", ValueCategory.Service, ValueKind.Whole, 0m, 10000m, null),
            D("m_visitPlaceCount1", "Medium Wealth Tourists", ValueCategory.Service, ValueKind.Whole, 0m, 10000m, null),
            D("m_visitPlaceCount2", "High Wealth Tourists", ValueCategory.Service, ValueKind.Whole, 0m, 10000m, null),
            D("m_waterConsumption", "Water Consumption", ValueCategory.Utilities, ValueKind.Whole, 0m, 1000000m, null),
            D("m_waterIntake", "Water Intake", ValueCategory.Utilities, ValueKind.Whole, 0m, 1000000m, null),
            D("m_waterOutlet", "Water Outlet", ValueCategory.Utilities, ValueKind.Whole, 0m, 1000000m, null),
            D("m_waterStockpileAmount", "Water Stockpile Size", ValueCategory.Utilities, ValueKind.Whole, 1m, 218450m, null),
            D("m_waterStockpileRate", "Water Stockpile Rate", ValueCategory.Utilities, ValueKind.Whole, 0m, 1000000m, null),
            D("m_waterStorage", "Water Storage", ValueCategory.Utilities, ValueKind.Whole, 1m, 1000000000m, null),
            D("m_workEfficiencyDelta", "Work Efficiency Delta", ValueCategory.AreaEffects, ValueKind.Whole, -100m, 100m, null),
            D("m_workPlaceCount0", "Uneducated Workers", ValueCategory.Workers, ValueKind.Whole, 0m, 1000m, null),
            D("m_workPlaceCount1", "Educated Workers", ValueCategory.Workers, ValueKind.Whole, 0m, 1000m, null),
            D("m_workPlaceCount2", "Well Educated Workers", ValueCategory.Workers, ValueKind.Whole, 0m, 1000m, null),
            D("m_workPlaceCount3", "Highly Educated Workers", ValueCategory.Workers, ValueKind.Whole, 0m, 1000m, null),
        };

        private static readonly Dictionary<string, ValueDefinition> ByField = BuildIndex();
        private static readonly IList<ValueDefinition> ReadOnlyRows = Array.AsReadOnly(Rows);
        private static readonly Dictionary<string, string[]> ExcludedClasses =
            new Dictionary<string, string[]>(StringComparer.Ordinal)
            {
                { "m_noiseRadius", new[] { "AirportBuildingAI", "MainCampusBuildingAI" } },
            };

        private static Dictionary<string, ValueDefinition> BuildIndex()
        {
            var index = new Dictionary<string, ValueDefinition>(StringComparer.Ordinal);
            foreach (var row in Rows)
                index.Add(row.Field, row);
            return index;
        }

        public static IList<ValueDefinition> All { get { return ReadOnlyRows; } }

        public static ValueDefinition Find(string field)
        {
            ValueDefinition definition;
            return field != null && ByField.TryGetValue(field, out definition) ? definition : null;
        }

        public static bool TryFind(string field, out ValueDefinition definition)
        {
            definition = null;
            return field != null && ByField.TryGetValue(field, out definition);
        }

        public static IList<ValueDefinition> InCategory(ValueCategory category)
        {
            var list = new List<ValueDefinition>();
            foreach (var row in Rows)
                if (row.Category == category)
                    list.Add(row);
            return list;
        }

        public static bool IsExcludedForClass(string field, Type aiType)
        {
            if (field == null || aiType == null)
                return false;
            for (Type type = aiType; type != null && type != typeof(object); type = type.BaseType)
            {
                if (IsExcludedForClassName(field, type.Name))
                    return true;
            }
            return false;
        }

        public static bool IsExcludedForClassName(string field, string className)
        {
            string[] names;
            if (field == null || className == null || !ExcludedClasses.TryGetValue(field, out names))
                return false;
            foreach (var name in names)
            {
                if (name == className)
                    return true;
            }
            return false;
        }

        private static ValueDefinition D(string field, string label, ValueCategory category, ValueKind kind,
            decimal min, decimal max, string unitHint)
        {
            return new ValueDefinition(field, label, category, kind, min, max, unitHint);
        }
    }
}
