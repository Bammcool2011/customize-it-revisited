using System;
using System.Collections.Generic;
using System.Globalization;
using ColossalFramework;
using CustomizeItRevisited.Core;

namespace CustomizeItRevisited
{
    internal static class StandingCampus
    {
        public static void Adjust(BuildingInfo prefabInfo, CampusBuildingAI ai, long oldValue,
            long newValue, ISessionLog log)
        {
            if (prefabInfo == null || ai == null || oldValue == newValue)
                return;
            try
            {
                BuildingManager buildingManager = Singleton<BuildingManager>.instance;
                Building[] buildings = buildingManager.m_buildings.m_buffer;
                var counts = new Dictionary<byte, int>();
                int limit = Math.Min(buildings.Length, ushort.MaxValue + 1);
                for (int i = 1; i < limit; i++)
                {
                    try
                    {
                        Building.Flags flags = buildings[i].m_flags;
                        if ((flags & Building.Flags.Active) == 0)
                            continue;
                        if ((flags & Building.Flags.Collapsed) != 0)
                            continue;
                        if (!ReferenceEquals(buildings[i].Info, prefabInfo))
                            continue;
                        byte area = ai.GetArea((ushort)i, ref buildings[i]);
                        if (area == 0)
                            continue;
                        int count;
                        counts.TryGetValue(area, out count);
                        counts[area] = count + 1;
                    }
                    catch (Exception ex)
                    {
                        log.Log("Skipped campus building " + i.ToString(CultureInfo.InvariantCulture) +
                            ": " + ex.Message);
                    }
                }
                if (counts.Count == 0)
                    return;

                DistrictManager districtManager = Singleton<DistrictManager>.instance;
                DistrictPark[] parks = districtManager.m_parks.m_buffer;
                foreach (var pair in counts)
                {
                    try
                    {
                        if (pair.Key >= parks.Length)
                            continue;
                        var total = new CampusAttractivenessTotal(parks[pair.Key].m_campusBuildingAttractiveness);
                        total.Edit(pair.Value, oldValue, newValue);
                        long updated = total.Value;
                        if (updated > uint.MaxValue)
                            updated = uint.MaxValue;
                        parks[pair.Key].m_campusBuildingAttractiveness = (uint)updated;
                    }
                    catch (Exception ex)
                    {
                        log.Log("Skipped campus attractiveness for area " +
                            pair.Key.ToString(CultureInfo.InvariantCulture) + ": " + ex.Message);
                    }
                }
            }
            catch (Exception ex)
            {
                log.Log("Could not update campus attractiveness: " + ex.Message);
            }
        }
    }
}
