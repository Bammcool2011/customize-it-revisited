using System;
using System.Collections.Generic;
using System.Globalization;
using System.Reflection;
using ColossalFramework;
using CustomizeItRevisited.Core;

namespace CustomizeItRevisited
{
    internal static class StandingBuildingUnits
    {
        private static readonly HashSet<string> WorkOnlyTypes = new HashSet<string>(StringComparer.Ordinal)
        {
            "BankOfficeAI", "CargoStationAI", "DepotAI", "DisasterResponseBuildingAI",
            "DoomsdayVaultAI", "EarthquakeSensorAI", "FireStationAI", "FirewatchTowerAI",
            "FishFarmAI", "FishingHarborAI", "HadronColliderAI", "HeatingPlantAI",
            "HelicopterDepotAI", "LandfillSiteAI", "MaintenanceDepotAI", "PostOfficeAI",
            "PowerPlantAI", "RadioMastAI", "SnowDumpAI", "SpaceElevatorAI", "SpaceRadarAI",
            "WarehouseAI", "WeatherRadarAI",
        };

        public static UnitCounts ComputeNeeded(PlayerBuildingAI ai)
        {
            if (ai == null)
                return UnitCounts.None;

            if (IsA(ai, "SchoolAI"))
                return new UnitCounts(0, WorkUnits(ai), 0,
                    UnitShortfall.UnitsForPeople(ReadIntMember(ai, "StudentCount") * 5 / 4), 0);
            if (IsA(ai, "LibraryAI"))
                return new UnitCounts(0, WorkUnits(ai),
                    UnitShortfall.UnitsForPeople(ReadIntMember(ai, "VisitorCount") * 5 / 4), 0, 0);
            if (IsA(ai, "HotelAI"))
                return new UnitCounts(0, WorkUnits(ai),
                    UnitShortfall.UnitsForPeople(VisitSum(ai)), 0,
                    UnitShortfall.UnitsForPeople(FieldInt(ai, "m_rooms")));
            if (IsA(ai, "HospitalAI") || IsA(ai, "EldercareAI") || IsA(ai, "ChildcareAI"))
                return new UnitCounts(0, WorkUnits(ai),
                    UnitShortfall.UnitsForPeople(ReadIntMember(ai, "PatientCapacity")), 0, 0);
            if (IsA(ai, "CemeteryAI"))
                return new UnitCounts(0, WorkUnits(ai),
                    UnitShortfall.UnitsForPeople(FieldInt(ai, "m_corpseCapacity")), 0, 0);
            if (IsA(ai, "PoliceStationAI"))
                return new UnitCounts(0, WorkUnits(ai),
                    UnitShortfall.UnitsForPeople(ReadIntMember(ai, "JailCapacity")), 0, 0);
            if (IsA(ai, "ShelterAI"))
                return new UnitCounts(0, WorkUnits(ai),
                    UnitShortfall.UnitsForPeople(ShelterCapacity(ai)), 0, 0);
            if (IsA(ai, "AirportBuildingAI"))
                return new UnitCounts(0, WorkUnits(ai),
                    UnitShortfall.UnitsForPeople(VisitSum(ai) * 3 / 2), 0, 0);
            if (IsA(ai, "ParkAI") || IsA(ai, "TourBuildingAI"))
                return new UnitCounts(0, 0,
                    UnitShortfall.UnitsForPeople(VisitSum(ai) * 5 / 4), 0, 0);
            if (IsA(ai, "MonumentAI") || IsA(ai, "SaunaAI"))
                return new UnitCounts(0, WorkUnits(ai),
                    UnitShortfall.UnitsForPeople(VisitSum(ai) * 5 / 4), 0, 0);
            if (IsA(ai, "ParkBuildingAI"))
                return new UnitCounts(0, 0,
                    UnitShortfall.UnitsForPeople(VisitSum(ai) * 3 / 2), 0, 0);
            if (IsA(ai, "RaceBuildingAI"))
                return new UnitCounts(0, WorkUnits(ai),
                    UnitShortfall.UnitsForPeople(VisitSum(ai) * 3 / 2), 0, 0);
            if (IsA(ai, "MarketAI"))
                return new UnitCounts(0, WorkUnits(ai),
                    UnitShortfall.UnitsForPeople(FieldInt(ai, "m_visitPlaceCount")), 0, 0);
            if (IsA(ai, "MainCampusBuildingAI") || IsA(ai, "MainIndustryBuildingAI"))
                return new UnitCounts(0, WorkUnits(ai), UnitShortfall.UnitsForPeople(100), 0, 0);
            if (IsA(ai, "ParkGateAI"))
                return new UnitCounts(0, 0, UnitShortfall.UnitsForPeople(100), 0, 0);

            if (IsWorkOnly(ai))
                return new UnitCounts(0, WorkUnits(ai), 0, 0, 0);
            return UnitCounts.None;
        }

        private static bool IsWorkOnly(PlayerBuildingAI ai)
        {
            foreach (var name in WorkOnlyTypes)
            {
                if (IsA(ai, name))
                    return true;
            }
            return false;
        }

        public static void Resize(BuildingInfo prefabInfo, PlayerBuildingAI ai, ISessionLog log,
            Action<string> report, ref bool poolReported)
        {
            if (prefabInfo == null || ai == null)
                return;
            UnitCounts needed = ComputeNeeded(ai);
            if (needed.Total == 0)
                return;

            BuildingManager buildingManager = Singleton<BuildingManager>.instance;
            CitizenManager citizenManager = Singleton<CitizenManager>.instance;
            Building[] buildings = buildingManager.m_buildings.m_buffer;
            int limit = Math.Min(buildings.Length, ushort.MaxValue + 1);
            for (int i = 1; i < limit; i++)
            {
                try
                {
                    Building.Flags flags = buildings[i].m_flags;
                    if ((flags & Building.Flags.Created) == 0)
                        continue;
                    if ((flags & (Building.Flags.Deleted | Building.Flags.Demolishing |
                                 Building.Flags.Abandoned | Building.Flags.Collapsed)) != 0)
                        continue;
                    BuildingInfo info = buildings[i].Info;
                    if (info == null || !ReferenceEquals(info, prefabInfo))
                        continue;

                    CitizenUnit[] units = citizenManager.m_units.m_buffer;
                    UnitCounts existing = CountExisting(units, buildings[i].m_citizenUnits);
                    int freeUnits = UnitShortfall.CityPoolCapacity - citizenManager.m_unitCount;
                    if (freeUnits < 0)
                        freeUnits = 0;
                    UnitShortfallResult plan = UnitShortfall.Plan(needed, existing, freeUnits);
                    if (plan.StoppedForPool)
                    {
                        if (!poolReported)
                        {
                            poolReported = true;
                            string message = "Stopped adding citizen units because the city's free citizen unit pool is low.";
                            log.Log(message);
                            if (report != null)
                                report(message);
                        }
                        break;
                    }
                    if (plan.Add.Total == 0)
                        continue;

                    AddUnits(buildings, citizenManager, (ushort)i, plan.Add, log);
                }
                catch (Exception ex)
                {
                    log.Log("Skipped resizing building " + i.ToString(CultureInfo.InvariantCulture) +
                        ": " + ex.Message);
                }
            }
        }

        private static void AddUnits(Building[] buildings, CitizenManager citizenManager, ushort buildingId,
            UnitCounts add, ISessionLog log)
        {
            uint firstUnit;
            SimulationManager simulation = Singleton<SimulationManager>.instance;
            bool created = citizenManager.CreateUnits(out firstUnit, ref simulation.m_randomizer,
                buildingId, 0, add.Home, add.Work * 5, add.Visit * 5, 0, add.Student * 5, add.Hotel * 5);
            if (!created)
            {
                log.Log("Skipped adding citizen units to building " +
                    buildingId.ToString(CultureInfo.InvariantCulture) + ": the pool refused them.");
                return;
            }
            if (firstUnit == 0)
                return;

            CitizenUnit[] units = citizenManager.m_units.m_buffer;
            uint head = buildings[buildingId].m_citizenUnits;
            if (head == 0)
            {
                buildings[buildingId].m_citizenUnits = firstUnit;
                return;
            }

            uint last = head;
            int guard = 0;
            while (last < units.Length && units[last].m_nextUnit != 0 &&
                   guard++ < UnitShortfall.CityPoolCapacity)
                last = units[last].m_nextUnit;
            if (last < units.Length)
                units[last].m_nextUnit = firstUnit;
        }

        private static UnitCounts CountExisting(CitizenUnit[] units, uint firstUnit)
        {
            int home = 0, work = 0, visit = 0, student = 0, hotel = 0;
            uint id = firstUnit;
            int guard = 0;
            while (id != 0 && id < units.Length && guard++ < UnitShortfall.CityPoolCapacity)
            {
                CitizenUnit.Flags flags = units[id].m_flags;
                if ((flags & CitizenUnit.Flags.Home) != 0) home++;
                if ((flags & CitizenUnit.Flags.Work) != 0) work++;
                if ((flags & CitizenUnit.Flags.Visit) != 0) visit++;
                if ((flags & CitizenUnit.Flags.Student) != 0) student++;
                if ((flags & CitizenUnit.Flags.Hotel) != 0) hotel++;
                id = units[id].m_nextUnit;
            }
            return new UnitCounts(home, work, visit, student, hotel);
        }

        private static int WorkUnits(PlayerBuildingAI ai)
        {
            int people = FieldInt(ai, "m_workPlaceCount0") + FieldInt(ai, "m_workPlaceCount1") +
                FieldInt(ai, "m_workPlaceCount2") + FieldInt(ai, "m_workPlaceCount3");
            return UnitShortfall.UnitsForPeople(people);
        }

        private static int VisitSum(PlayerBuildingAI ai)
        {
            return FieldInt(ai, "m_visitPlaceCount0") + FieldInt(ai, "m_visitPlaceCount1") +
                FieldInt(ai, "m_visitPlaceCount2");
        }

        private static int ShelterCapacity(PlayerBuildingAI ai)
        {
            int capacity = FieldInt(ai, "m_capacity");
            if (HasDoomsdayVault(ai))
                capacity = capacity * 13 / 10;
            return capacity;
        }

        private static bool HasDoomsdayVault(PlayerBuildingAI ai)
        {
            try
            {
                if (ai.m_info == null || ai.m_info.m_class == null)
                    return false;
                BuildingManager manager = Singleton<BuildingManager>.instance;
                var serviceBuildings = manager.GetServiceBuildings(ai.m_info.m_class.m_service);
                for (int i = 0; i < serviceBuildings.m_size; i++)
                {
                    ushort id = serviceBuildings.m_buffer[i];
                    if (id == 0)
                        continue;
                    BuildingInfo info = manager.m_buildings.m_buffer[id].Info;
                    if (info != null && info.m_class != null &&
                        info.m_class.m_level == ai.m_info.m_class.m_level &&
                        info.m_buildingAI != null &&
                        info.m_buildingAI.GetType().Name == "DoomsdayVaultAI")
                        return true;
                }
            }
            catch (Exception)
            {
                return false;
            }
            return false;
        }

        private static bool IsA(PlayerBuildingAI ai, string typeName)
        {
            for (Type type = ai.GetType(); type != null && type != typeof(object); type = type.BaseType)
            {
                if (type.Name == typeName)
                    return true;
            }
            return false;
        }

        private static int FieldInt(object target, string name)
        {
            try
            {
                FieldInfo field = target.GetType().GetField(name,
                    BindingFlags.Public | BindingFlags.Instance);
                if (field == null)
                    return 0;
                object value = field.GetValue(target);
                return value == null ? 0 : Convert.ToInt32(value, CultureInfo.InvariantCulture);
            }
            catch (Exception)
            {
                return 0;
            }
        }

        private static int ReadIntMember(object target, string name)
        {
            try
            {
                Type type = target.GetType();
                PropertyInfo property = type.GetProperty(name,
                    BindingFlags.Public | BindingFlags.Instance);
                if (property != null && property.CanRead)
                {
                    object value = property.GetValue(target, null);
                    return value == null ? 0 : Convert.ToInt32(value, CultureInfo.InvariantCulture);
                }
                return FieldInt(target, name);
            }
            catch (Exception)
            {
                return 0;
            }
        }
    }
}
