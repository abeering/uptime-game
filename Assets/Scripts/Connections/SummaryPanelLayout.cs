using System.Collections.Generic;
using UnityEngine;

namespace Uptime.Connections
{
    // Small deterministic search in network-area coordinates. No topology changes.
    public static class SummaryPanelLayout
    {
        private static readonly float[] AlongShifts = { 0f, 28f, -28f, 56f, -56f };
        public struct Plan
        {
            public Vector2 Center;
            public Vector2 Size;
            public int Columns;
            public int Rows;
            public int Capacity;
            public float Penalty;
            public Rect Bounds => new Rect(Center - Size * .5f, Size);
        }

        public static Plan Choose(Vector2 anchor, Vector2 along, bool bent,
            int eligibleCount, Vector2 pill, Rect viewport,
            IReadOnlyList<Rect> nodes, IReadOnlyList<Rect> panels,
            IReadOnlyList<Rect> otherCorridors, Rect? edgeLabel,
            int previousColumns = 0)
        {
            Plan fallback = default;
            fallback.Penalty = float.PositiveInfinity;
            along = along.sqrMagnitude > .01f ? along.normalized : Vector2.right;
            Vector2 across = new Vector2(-along.y, along.x);
            bool horizontal = Mathf.Abs(along.x) >= Mathf.Abs(along.y);
            int preferred = bent ? Mathf.Max(2, Mathf.RoundToInt(
                Mathf.Sqrt(eligibleCount * pill.y / Mathf.Max(1f, pill.x)))) :
                horizontal ? 2 : 4;
            for (int capacity = eligibleCount; capacity >= 1; capacity--)
            {
                Plan best = default;
                best.Penalty = float.PositiveInfinity;
                int maxColumns = Mathf.Min(6, capacity);
                for (int columns = 1; columns <= maxColumns; columns++)
                {
                    int rows = Mathf.CeilToInt((float)capacity / columns);
                    Vector2 size = new Vector2(12f + columns * pill.x +
                        (columns - 1) * 4f, 38f + rows * pill.y +
                        (rows - 1) * 3f);
                    // A giant full-count panel can make neighboring corridors
                    // unusable even when it technically fits inside the viewport.
                    if (Mathf.Max(size.x, size.y) > 320f) continue;
                    float side = Mathf.Max(size.x, size.y) * .5f + 12f;
                    // The first candidate keeps the panel on the edge. Subsequent
                    // candidates recover space without moving any node or corridor.
                    for (int shift = 0; shift < 5; shift++)
                        foreach (float lengthShift in AlongShifts)
                        {
                            float normalShift = shift == 0 ? 0f :
                                (shift == 1 ? side : shift == 2 ? -side :
                                    shift == 3 ? side * 1.5f : -side * 1.5f);
                            Vector2 center = anchor + across * normalShift +
                                along * lengthShift;
                            var candidate = new Plan {
                                Center = center, Size = size, Columns = columns,
                                Rows = rows, Capacity = capacity };
                            Rect bounds = candidate.Bounds;
                            if (bounds.xMin < viewport.xMin + 3f ||
                                bounds.xMax > viewport.xMax - 3f ||
                                bounds.yMin < viewport.yMin + 3f ||
                                bounds.yMax > viewport.yMax - 3f)
                                continue;
                            if (OverlapsAny(bounds, nodes, 3f) ||
                                OverlapsAny(bounds, panels, 3f))
                                continue;
                            float corridorCost = 0f;
                            if (otherCorridors != null)
                                foreach (Rect corridor in otherCorridors)
                                    corridorCost += IntersectionArea(bounds, corridor);
                            float labelCost = edgeLabel.HasValue ?
                                IntersectionArea(bounds, edgeLabel.Value) : 0f;
                            float growthPreference = Mathf.Abs(columns - preferred) *
                                (bent ? 12f : 35f);
                            float aspectPreference = bent ?
                                Mathf.Abs(size.x - size.y) * .65f : 0f;
                            float stability = previousColumns > 0 &&
                                previousColumns != columns ? 12f : 0f;
                            float area = Mathf.Max(1f, size.x * size.y);
                            candidate.Penalty = corridorCost / area * 200f +
                                labelCost / area * 500f + growthPreference + aspectPreference +
                                stability + Mathf.Abs(normalShift) * .25f +
                                Mathf.Abs(lengthShift) * .5f;
                            if (candidate.Penalty < best.Penalty)
                                best = candidate;
                        }
                }
                if (best.Penalty < float.PositiveInfinity)
                    return best;
                if (fallback.Penalty == float.PositiveInfinity)
                    fallback = new Plan { Center = anchor,
                        Size = new Vector2(pill.x + 12f, pill.y + 38f),
                        Columns = 1, Rows = 1, Capacity = 1,
                        Penalty = float.MaxValue };
            }
            return fallback;
        }

        public static Vector2 Slot(int index, Plan plan, Vector2 pill)
        {
            int column = index % plan.Columns;
            int row = index / plan.Columns;
            float width = plan.Size.x - 12f;
            float height = plan.Size.y - 38f;
            return new Vector2(-width * .5f + pill.x * .5f +
                column * (pill.x + 4f), height * .5f - pill.y * .5f -
                row * (pill.y + 3f));
        }

        private static bool OverlapsAny(Rect rect, IReadOnlyList<Rect> obstacles,
            float margin)
        {
            if (obstacles == null) return false;
            foreach (Rect item in obstacles)
                if (rect.Overlaps(new Rect(item.xMin - margin, item.yMin - margin,
                    item.width + margin * 2f, item.height + margin * 2f)))
                    return true;
            return false;
        }

        private static float IntersectionArea(Rect a, Rect b)
        {
            float width = Mathf.Min(a.xMax, b.xMax) - Mathf.Max(a.xMin, b.xMin);
            float height = Mathf.Min(a.yMax, b.yMax) - Mathf.Max(a.yMin, b.yMin);
            return Mathf.Max(0f, width) * Mathf.Max(0f, height);
        }
    }
}
