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
        private static readonly object Gate = new object();
        private static readonly Dictionary<Type, FieldInfo[]> WorkFields =
            new Dictionary<Type, FieldInfo[]>();
        private static readonly string[] WorkFieldNames =
        {
            "m_workPlaceCount0", "m_workPlaceCount1", "m_workPlaceCount2", "m_workPlaceCount3"
        };

        public static UnitCounts ComputeNeeded(PlayerBuildingAI ai, ISessionLog log)
        {
            if (ai == null)
                return UnitCounts.None;

            int work;
            if (!TryWorkUnits(ai, log, out work))
                return UnitCounts.None;

            if (ai is SchoolAI)
            {
                var school = (SchoolAI)ai;
                return new UnitCounts(0, work, 0,
                    UnitShortfall.UnitsForPeople(school.StudentCount * 5 / 4), 0);
            }
            if (ai is LibraryAI)
            {
                var library = (LibraryAI)ai;
                return new UnitCounts(0, work,
                    UnitShortfall.UnitsForPeople(library.VisitorCount * 5 / 4), 0, 0);
            }
            if (ai is HotelAI)
            {
                var hotel = (HotelAI)ai;
                return new UnitCounts(0, work,
                    UnitShortfall.UnitsForPeople(VisitPeople(hotel.m_visitPlaceCount0,
                        hotel.m_visitPlaceCount1, hotel.m_visitPlaceCount2)), 0,
                    UnitShortfall.UnitsForPeople(hotel.m_rooms));
            }
            if (ai is HospitalAI)
            {
                var hospital = (HospitalAI)ai;
                return new UnitCounts(0, work, UnitShortfall.UnitsForPeople(hospital.PatientCapacity), 0, 0);
            }
            if (ai is EldercareAI)
            {
                var eldercare = (EldercareAI)ai;
                return new UnitCounts(0, work, UnitShortfall.UnitsForPeople(eldercare.PatientCapacity), 0, 0);
            }
            if (ai is ChildcareAI)
            {
                var childcare = (ChildcareAI)ai;
                return new UnitCounts(0, work, UnitShortfall.UnitsForPeople(childcare.PatientCapacity), 0, 0);
            }
            if (ai is CemeteryAI)
            {
                var cemetery = (CemeteryAI)ai;
                return new UnitCounts(0, work, UnitShortfall.UnitsForPeople(cemetery.m_corpseCapacity), 0, 0);
            }
            if (ai is PoliceStationAI)
            {
                var police = (PoliceStationAI)ai;
                return new UnitCounts(0, work, UnitShortfall.UnitsForPeople(police.JailCapacity), 0, 0);
            }
            if (ai is ShelterAI)
            {
                var shelter = (ShelterAI)ai;
                return new UnitCounts(0, work, UnitShortfall.UnitsForPeople(ShelterCapacity(shelter, log)), 0, 0);
            }
            if (ai is AirportBuildingAI)
            {
                var airport = (AirportBuildingAI)ai;
                int visit = VisitPeople(airport.m_visitPlaceCount0, airport.m_visitPlaceCount1,
                    airport.m_visitPlaceCount2);
                return new UnitCounts(0, work, UnitShortfall.UnitsForPeople(visit * 3 / 2), 0, 0);
            }
            if (ai is ParkAI)
            {
                var park = (ParkAI)ai;
                int visit = VisitPeople(park.m_visitPlaceCount0, park.m_visitPlaceCount1,
                    park.m_visitPlaceCount2);
                return new UnitCounts(0, 0, UnitShortfall.UnitsForPeople(visit * 5 / 4), 0, 0);
            }
            if (ai is TourBuildingAI)
            {
                var tour = (TourBuildingAI)ai;
                int visit = VisitPeople(tour.m_visitPlaceCount0, tour.m_visitPlaceCount1,
                    tour.m_visitPlaceCount2);
                return new UnitCounts(0, 0, UnitShortfall.UnitsForPeople(visit * 5 / 4), 0, 0);
            }
            if (ai is MonumentAI)
            {
                var monument = (MonumentAI)ai;
                int visit = VisitPeople(monument.m_visitPlaceCount0, monument.m_visitPlaceCount1,
                    monument.m_visitPlaceCount2);
                return new UnitCounts(0, work, UnitShortfall.UnitsForPeople(visit * 5 / 4), 0, 0);
            }
            if (ai is SaunaAI)
            {
                var sauna = (SaunaAI)ai;
                int visit = VisitPeople(sauna.m_visitPlaceCount0, sauna.m_visitPlaceCount1,
                    sauna.m_visitPlaceCount2);
                return new UnitCounts(0, work, UnitShortfall.UnitsForPeople(visit * 5 / 4), 0, 0);
            }
            if (ai is ParkBuildingAI)
            {
                var building = (ParkBuildingAI)ai;
                int visit = VisitPeople(building.m_visitPlaceCount0, building.m_visitPlaceCount1,
                    building.m_visitPlaceCount2);
                return new UnitCounts(0, 0, UnitShortfall.UnitsForPeople(visit * 3 / 2), 0, 0);
            }
            if (ai is RaceBuildingAI)
            {
                var race = (RaceBuildingAI)ai;
                int visit = VisitPeople(race.m_visitPlaceCount0, race.m_visitPlaceCount1,
                    race.m_visitPlaceCount2);
                return new UnitCounts(0, work, UnitShortfall.UnitsForPeople(visit * 3 / 2), 0, 0);
            }
            if (ai is MarketAI)
            {
                var market = (MarketAI)ai;
                return new UnitCounts(0, work,
                    UnitShortfall.UnitsForPeople(market.m_visitPlaceCount), 0, 0);
            }
            if (ai is MainCampusBuildingAI || ai is MainIndustryBuildingAI)
                return new UnitCounts(0, work, UnitShortfall.UnitsForPeople(100), 0, 0);
            if (ai is ParkGateAI)
                return new UnitCounts(0, 0, UnitShortfall.UnitsForPeople(100), 0, 0);

            return work > 0 ? new UnitCounts(0, work, 0, 0, 0) : UnitCounts.None;
        }

        public static void Resize(BuildingInfo prefabInfo, PlayerBuildingAI ai, ISessionLog log,
            Action<string> report, ref bool poolReported)
        {
            if (prefabInfo == null || ai == null)
                return;
            UnitCounts needed = ComputeNeeded(ai, log);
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
                    int pool = units.Length;
                    int freeUnits = pool - citizenManager.m_unitCount;
                    if (freeUnits < 0)
                        freeUnits = 0;
                    int reserve = (pool + 19) / 20;
                    UnitShortfallResult plan = UnitShortfall.Plan(needed, existing, freeUnits, reserve);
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
            while (last < units.Length && units[last].m_nextUnit != 0 && guard++ < units.Length)
                last = units[last].m_nextUnit;
            if (last < units.Length)
                units[last].m_nextUnit = firstUnit;
        }

        private static UnitCounts CountExisting(CitizenUnit[] units, uint firstUnit)
        {
            int home = 0, work = 0, visit = 0, student = 0, hotel = 0;
            uint id = firstUnit;
            int guard = 0;
            while (id != 0 && id < units.Length && guard++ < units.Length)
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

        private static int VisitPeople(int low, int medium, int high)
        {
            return low + medium + high;
        }

        private static int ShelterCapacity(ShelterAI shelter, ISessionLog log)
        {
            int capacity = shelter.m_capacity;
            if (HasDoomsdayVault(shelter, log))
                capacity = capacity * 13 / 10;
            return capacity;
        }

        private static bool HasDoomsdayVault(PlayerBuildingAI ai, ISessionLog log)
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
                        info.m_buildingAI is DoomsdayVaultAI)
                        return true;
                }
            }
            catch (Exception ex)
            {
                log.Log("Could not check for a Doomsday Vault: " + ex.Message);
                return false;
            }
            return false;
        }

        private static FieldInfo[] GetWorkFields(Type type)
        {
            lock (Gate)
            {
                FieldInfo[] cached;
                if (WorkFields.TryGetValue(type, out cached))
                    return cached;
            }

            FieldInfo[] fields = null;
            var found = new FieldInfo[WorkFieldNames.Length];
            bool all = true;
            for (int i = 0; i < WorkFieldNames.Length; i++)
            {
                FieldInfo field = type.GetField(WorkFieldNames[i],
                    BindingFlags.Public | BindingFlags.Instance);
                if (field == null || field.FieldType != typeof(int) || field.IsInitOnly || field.IsLiteral)
                {
                    all = false;
                    break;
                }
                found[i] = field;
            }
            if (all)
                fields = found;

            lock (Gate)
            {
                FieldInfo[] existing;
                if (WorkFields.TryGetValue(type, out existing))
                    return existing;
                WorkFields[type] = fields;
                return fields;
            }
        }

        private static bool TryWorkUnits(PlayerBuildingAI ai, ISessionLog log, out int units)
        {
            units = 0;
            FieldInfo[] fields = GetWorkFields(ai.GetType());
            if (fields == null)
                return true;

            int people = 0;
            foreach (var field in fields)
            {
                try
                {
                    object raw = field.GetValue(ai);
                    if (raw == null)
                    {
                        log.Log("Could not read " + field.Name + " on " + ai.GetType().Name + ".");
                        return false;
                    }
                    people += Convert.ToInt32(raw, CultureInfo.InvariantCulture);
                }
                catch (Exception ex)
                {
                    log.Log("Could not read " + field.Name + " on " + ai.GetType().Name + ": " + ex.Message);
                    return false;
                }
            }
            units = UnitShortfall.UnitsForPeople(people);
            return true;
        }
    }
}
