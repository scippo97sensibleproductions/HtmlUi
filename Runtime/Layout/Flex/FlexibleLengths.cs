#nullable enable
using System;
using System.Collections.Generic;

namespace HtmlUi.Layout;

/// <summary>Grows or shrinks the items of a line to fill the main size (CSS Flexbox 9.7).</summary>
internal static class FlexibleLengths
{
    /// <summary>Sets Main of every item; a NaN mainSize leaves the items at their hypothetical size.</summary>
    public static void Resolve(List<FlexItem> items, float mainSize, float gap)
    {
        float available = mainSize - gap * (items.Count - 1), hypothetical = 0f;
        foreach (var item in items)
        {
            item.Main = item.Hypothetical;
            hypothetical += item.Main;
            available -= item.MainMargins.Sum;
        }
        if (!float.IsNaN(mainSize)) new Line(items, available, hypothetical < available).Fill();
    }

    /// <summary>One line on its way to its final sizes. An item is open until its size is settled.</summary>
    private sealed class Line
    {
        /// <summary>Sums of violations below this are rounding noise.</summary>
        private const float Noise = 0.0001f;

        private readonly List<FlexItem> open;
        private readonly bool growing;

        /// <summary>Room for the open items.</summary>
        private float room;

        /// <summary>Starts with zero-factor and already-out-of-limits items settled at their hypothetical size.</summary>
        public Line(List<FlexItem> items, float available, bool growing)
        {
            this.growing = growing;
            room = available;
            open = new(items.Count);
            foreach (var item in items)
            {
                if (FactorOf(item) == 0f || (growing ? item.Base > item.Main : item.Base < item.Main)) room -= item.Main;
                else open.Add(item);
            }
        }

        /// <summary>Distributes and settles rounds until every open item is within its limits.</summary>
        public void Fill()
        {
            float initialFree = FreeSpace();
            while (open.Count > 0)
            {
                float free = FreeSpace(), factors = 0f;
                foreach (var item in open) factors += FactorOf(item);
                // Factors that sum up to less than 1 ask for only that part of the space.
                if (factors < 1f && Math.Abs(initialFree * factors) < Math.Abs(free)) free = initialFree * factors;
                Settle(Distribute(free));
            }
        }

        /// <summary>Room left after settled items and open items' base sizes.</summary>
        private float FreeSpace()
        {
            float free = room;
            foreach (var item in open) free -= item.Base;
            return free;
        }

        /// <summary>Gives every open item its share and returns by how much their limits changed the total.</summary>
        private float Distribute(float free)
        {
            float weights = 0f, violation = 0f;
            foreach (var item in open) weights += WeightOf(item);
            foreach (var item in open)
            {
                float target = TargetOf(item, weights > 0f ? free / weights : 0f);
                item.Main = item.Clamp(target);
                item.Violation = item.Main - target;
                violation += item.Violation;
            }
            return violation;
        }

        /// <summary>Closes the items whose limits pushed in the direction of the total; without a violation all are done.</summary>
        private void Settle(float violation)
        {
            int kept = 0;
            for (int i = 0; i < open.Count; i++)
            {
                var item = open[i];
                bool done = Math.Abs(violation) < Noise || (violation > 0f ? item.Violation > 0f : item.Violation < 0f);
                if (done) room -= item.Main;
                else open[kept++] = item;
            }
            open.RemoveRange(kept, open.Count - kept);
        }

        private float FactorOf(FlexItem item) => growing ? item.Grow : item.Shrink;

        /// <summary>Large items give more when shrinking, so that all reach zero together.</summary>
        private float WeightOf(FlexItem item) => growing ? item.Grow : item.Shrink * (item.Base - item.MainEdges);

        /// <summary>This item's offered size at the current per-weight share.</summary>
        private float TargetOf(FlexItem item, float perWeight) => item.Base + perWeight * WeightOf(item);
    }
}
