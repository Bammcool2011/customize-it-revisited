using System;

namespace CustomizeItRevisited.Core
{
    public sealed class ListRange
    {
        internal ListRange(int firstIndex, int count, float maxScroll)
        {
            FirstIndex = firstIndex;
            Count = count;
            MaxScroll = maxScroll;
        }

        public int FirstIndex { get; private set; }
        public int Count { get; private set; }
        public float MaxScroll { get; private set; }
    }

    public static class VirtualList
    {
        public static float ClampScroll(float scrollOffset, float contentHeight, float viewportHeight)
        {
            float max = contentHeight - viewportHeight;
            if (max < 0f)
                max = 0f;
            if (scrollOffset < 0f)
                return 0f;
            if (scrollOffset > max)
                return max;
            return scrollOffset;
        }

        public static int PoolSize(float itemHeight, float viewportHeight)
        {
            if (itemHeight <= 0f || viewportHeight <= 0f)
                return 0;
            return (int)Math.Ceiling(viewportHeight / itemHeight) + 1;
        }

        public static ListRange Compute(int itemCount, float itemHeight, float viewportHeight, float scrollOffset)
        {
            if (itemCount <= 0 || itemHeight <= 0f || viewportHeight <= 0f)
                return new ListRange(0, 0, 0f);
            float contentHeight = itemCount * itemHeight;
            float maxScroll = contentHeight - viewportHeight;
            if (maxScroll < 0f)
                maxScroll = 0f;
            float top = ClampScroll(scrollOffset, contentHeight, viewportHeight);
            int first = (int)Math.Floor(top / itemHeight);
            if (first < 0)
                first = 0;
            if (first > itemCount)
                first = itemCount;
            int lastExclusive = (int)Math.Ceiling((top + viewportHeight) / itemHeight);
            if (lastExclusive > itemCount)
                lastExclusive = itemCount;
            int count = lastExclusive - first;
            if (count < 0)
                count = 0;
            return new ListRange(first, count, maxScroll);
        }
    }
}
