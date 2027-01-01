using System;
using System.Collections.Generic;
using System.Globalization;
using ColossalFramework;
using CustomizeItRevisited.Core;

namespace CustomizeItRevisited
{
    internal sealed class HotelPriceTargets : IHotelPriceTargets
    {
        private readonly ISessionLog _log;

        public HotelPriceTargets(ISessionLog log)
        {
            _log = log;
        }

        public bool TryGetHotelType(int buildingId, out string building)
        {
            building = null;
            try
            {
                BuildingInfo info;
                if (!TryGetHotelInfo(buildingId, out info))
                    return false;
                building = info.name;
                return !string.IsNullOrEmpty(building);
            }
            catch (Exception ex)
            {
                _log.Log("Skipped hotel price check for building " +
                    buildingId.ToString(CultureInfo.InvariantCulture) + ": " + ex.Message);
                return false;
            }
        }

        public void SetRoomCostTarget(int buildingId, int price)
        {
            try
            {
                if (price < 0 || price > ushort.MaxValue)
                    return;
                BuildingInfo info;
                if (!TryGetHotelInfo(buildingId, out info))
                    return;
                Building[] buffer = Singleton<BuildingManager>.instance.m_buildings.m_buffer;
                buffer[buildingId].m_roomCostTarget = (ushort)price;
            }
            catch (Exception ex)
            {
                _log.Log("Skipped restoring hotel price for building " +
                    buildingId.ToString(CultureInfo.InvariantCulture) + ": " + ex.Message);
            }
        }

        public static IList<HotelRoomPrice> Collect(GameSession session, ISessionLog log)
        {
            var result = new List<HotelRoomPrice>();
            var changed = new HashSet<string>(StringComparer.Ordinal);
            session.Read(delegate(CityChanges changes)
            {
                foreach (var name in changes.ChangedBuildings)
                    changed.Add(name);
            });
            if (changed.Count == 0)
                return result;

            BuildingManager manager = Singleton<BuildingManager>.instance;
            Building[] buffer = manager.m_buildings.m_buffer;
            int limit = Math.Min(buffer.Length, ushort.MaxValue + 1);
            for (int i = 1; i < limit; i++)
            {
                try
                {
                    Building.Flags flags = buffer[i].m_flags;
                    if ((flags & Building.Flags.Created) == 0)
                        continue;
                    if ((flags & (Building.Flags.Deleted | Building.Flags.Demolishing)) != 0)
                        continue;
                    BuildingInfo info = buffer[i].Info;
                    if (info == null || info.m_buildingAI == null || !IsHotelAI(info.m_buildingAI))
                        continue;
                    string name = info.name;
                    if (!changed.Contains(name))
                        continue;
                    result.Add(new HotelRoomPrice(i, name, buffer[i].m_roomCostTarget));
                }
                catch (Exception ex)
                {
                    log.Log("Skipped hotel price for building " +
                        i.ToString(CultureInfo.InvariantCulture) + ": " + ex.Message);
                }
            }
            return result;
        }

        private static bool TryGetHotelInfo(int buildingId, out BuildingInfo info)
        {
            info = null;
            if (buildingId <= 0 || buildingId > ushort.MaxValue)
                return false;
            BuildingManager manager = Singleton<BuildingManager>.instance;
            Building[] buffer = manager.m_buildings.m_buffer;
            if (buildingId >= buffer.Length)
                return false;
            Building.Flags flags = buffer[buildingId].m_flags;
            if ((flags & Building.Flags.Created) == 0)
                return false;
            if ((flags & (Building.Flags.Deleted | Building.Flags.Demolishing)) != 0)
                return false;
            info = buffer[buildingId].Info;
            if (info == null || info.m_buildingAI == null || !IsHotelAI(info.m_buildingAI))
            {
                info = null;
                return false;
            }
            return true;
        }

        private static bool IsHotelAI(BuildingAI ai)
        {
            for (Type type = ai.GetType(); type != null && type != typeof(object); type = type.BaseType)
            {
                if (type.Name == "HotelAI")
                    return true;
            }
            return false;
        }
    }
}
