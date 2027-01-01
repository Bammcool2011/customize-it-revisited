using System;

namespace CustomizeItRevisited.Core
{
    public sealed class UnitCounts
    {
        public static readonly UnitCounts None = new UnitCounts(0, 0, 0, 0, 0);

        public UnitCounts(int home, int work, int visit, int student, int hotel)
        {
            Home = Math.Max(0, home);
            Work = Math.Max(0, work);
            Visit = Math.Max(0, visit);
            Student = Math.Max(0, student);
            Hotel = Math.Max(0, hotel);
        }

        public int Home { get; private set; }
        public int Work { get; private set; }
        public int Visit { get; private set; }
        public int Student { get; private set; }
        public int Hotel { get; private set; }

        public int Total
        {
            get { return Home + Work + Visit + Student + Hotel; }
        }
    }

    public sealed class UnitShortfallResult
    {
        internal UnitShortfallResult(UnitCounts shortfall, UnitCounts add, bool stoppedForPool,
            int remainingFreeUnits)
        {
            Shortfall = shortfall;
            Add = add;
            StoppedForPool = stoppedForPool;
            RemainingFreeUnits = remainingFreeUnits;
        }

        public UnitCounts Shortfall { get; private set; }
        public UnitCounts Add { get; private set; }
        public bool StoppedForPool { get; private set; }
        public int RemainingFreeUnits { get; private set; }
    }

    public static class UnitShortfall
    {
        public const int CityPoolCapacity = 524288;
        public const int PoolReserve = 26215;

        public static int UnitsForPeople(int people)
        {
            return people <= 0 ? 0 : (people + 4) / 5;
        }

        public static UnitShortfallResult Plan(UnitCounts needed, UnitCounts existing, int freeUnits)
        {
            return Plan(needed, existing, freeUnits, PoolReserve);
        }

        public static UnitShortfallResult Plan(UnitCounts needed, UnitCounts existing, int freeUnits,
            int reserveUnits)
        {
            if (needed == null)
                throw new ArgumentNullException("needed");
            if (existing == null)
                throw new ArgumentNullException("existing");
            if (reserveUnits < 0)
                throw new ArgumentOutOfRangeException("reserveUnits");

            var shortfall = new UnitCounts(
                Math.Max(0, needed.Home - existing.Home),
                Math.Max(0, needed.Work - existing.Work),
                Math.Max(0, needed.Visit - existing.Visit),
                Math.Max(0, needed.Student - existing.Student),
                Math.Max(0, needed.Hotel - existing.Hotel));

            int total = shortfall.Total;
            if (total == 0)
                return new UnitShortfallResult(shortfall, UnitCounts.None, false, freeUnits);

            if ((long)freeUnits - total < reserveUnits)
                return new UnitShortfallResult(shortfall, UnitCounts.None, true, freeUnits);

            return new UnitShortfallResult(shortfall, shortfall, false, freeUnits - total);
        }
    }
}
