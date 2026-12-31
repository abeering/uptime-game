using System;
using System.Collections.Generic;
using UnityEngine;

namespace Uptime.Connections
{
    // Chooses one presentation layout per physical edge. Cycling only changes the visible pills.
    public static class IdentityPacking
    {
        public enum ReadabilityStage { Centered, Staggered, Overlaid, Rotating, Unavailable }
        public enum SummaryCause { None, IdentityObstruction, RailFidelity, Both }

        public struct Lane
        {
            public string Id;
            public Vector2 Start;
            public Vector2 End;
            public float Width;

            public Lane(string id, Vector2 start, Vector2 end, float width)
            {
                Id = id;
                Start = start;
                End = end;
                Width = width;
            }
        }

        public struct PillBounds
        {
            public Vector2 Center;
            public Vector2 Along;
            public Vector2 Across;
            public Vector2 HalfSize;

            public PillBounds(Vector2 center, Vector2 direction, Vector2 size)
            {
                Center = center;
                Along = direction.normalized;
                Across = new Vector2(-Along.y, Along.x);
                HalfSize = size * 0.5f;
            }
        }

        public struct Placement
        {
            public int LaneIndex;
            public int SegmentIndex;
            public float Fraction;
            public PillBounds Bounds;

            public Placement(int laneIndex, float fraction, PillBounds bounds, int segmentIndex = 0)
            {
                LaneIndex = laneIndex;
                SegmentIndex = segmentIndex;
                Fraction = fraction;
                Bounds = bounds;
            }
        }

        public sealed class Layout
        {
            public ReadabilityStage Stage;
            public float LineWidth;
            public float LineGap;
            public Lane[] Lanes;
            public Lane[][] Segments;
            public List<List<Placement>> Schedule;
            public SummaryCause SummaryRequired;
            public bool SummaryActive;
            public float RenderLineWidth;
            public float RenderGap;

            public Layout(ReadabilityStage stage, float lineWidth, float lineGap,
                Lane[] lanes, List<List<Placement>> schedule)
            {
                Stage = stage;
                LineWidth = lineWidth;
                LineGap = lineGap;
                RenderLineWidth = lineWidth;
                RenderGap = lineGap;
                Lanes = lanes;
                Segments = new[] { lanes };
                Schedule = schedule;
            }
        }

        public static Layout Solve(Vector2 start, Vector2 end, float budget, int count,
            float maximumLineWidth, float minimumReadableLineWidth, float minimumLineGap,
            Vector2 pillSize, float pillGap,
            float staggerStep, float endInset, float lineClearance,
            IReadOnlyList<PillBounds> obstacles, Rect? sourceCard = null,
            Rect? destinationCard = null, float sourceBias = 0f,
            float destinationBias = 0f, IReadOnlyList<bool> pillEligible = null,
            Func<float, float, Lane[][]> segmentFactory = null,
            float fullFidelityWidth = 8f)
        {
            if (count <= 0 || (end - start).sqrMagnitude < 0.01f)
                return new Layout(ReadabilityStage.Unavailable, 0f, minimumLineGap,
                    new Lane[0], new List<List<Placement>>());
            var eligible = new List<int>();
            for (int i = 0; i < count; i++)
                if (pillEligible == null || i >= pillEligible.Count || pillEligible[i])
                    eligible.Add(i);
            if (eligible.Count == 0)
            {
                float thinWidth = EdgeGeometry.LineWidth(budget, count,
                    minimumLineGap, maximumLineWidth);
                Lane[][] emptySegments = Segments(start, end, count, thinWidth,
                    minimumLineGap, sourceCard, destinationCard, sourceBias,
                    destinationBias, segmentFactory);
                return MakeLayout(ReadabilityStage.Centered, thinWidth, minimumLineGap,
                    emptySegments, new List<List<Placement>> { new List<Placement>() },
                    0, fullFidelityWidth);
            }
            // Search wide rails before extra spacing. Staggering is a normal placement,
            // so a centered pill never buys its position by thinning the rail.
            float floor = Mathf.Max(minimumReadableLineWidth, fullFidelityWidth);
            for (float width = Mathf.Floor(Mathf.Min(maximumLineWidth,
                EdgeGeometry.LineWidth(budget, count, minimumLineGap, maximumLineWidth)));
                width + .001f >= floor; width -= 1f)
                for (float gap = minimumLineGap; gap <= minimumLineGap + 12f; gap += 1f)
                {
                    if (count * width + (count - 1) * gap > budget + .01f) break;
                    Lane[][] segments = Segments(start, end, count, width, gap,
                        sourceCard, destinationCard, sourceBias, destinationBias,
                        segmentFactory);
                    List<Placement> centered = Pack(segments, eligible, pillSize,
                        pillGap, staggerStep, endInset, obstacles, true,
                        lineClearance, 3);
                    if (centered.Count == eligible.Count)
                        return Single(ReadabilityStage.Centered, width, gap,
                            segments, centered, eligible.Count, fullFidelityWidth);
                    List<Placement> staggered = BestPack(segments, eligible,
                        pillSize, pillGap, staggerStep, endInset, obstacles,
                        true, lineClearance);
                    if ((staggered == null || staggered.Count != eligible.Count) &&
                        eligible.Count <= 12)
                        staggered = SearchComplete(segments, eligible, pillSize,
                            pillGap, endInset, obstacles, lineClearance);
                    if (staggered != null && staggered.Count == eligible.Count)
                    {
                        CenterStaggeredGroups(staggered, segments, pillSize, pillGap,
                            obstacles, lineClearance);
                        return Single(ReadabilityStage.Staggered, width, gap,
                            segments, staggered, eligible.Count, fullFidelityWidth);
                    }
                }

            // The fallback still diagnoses why individual presentation failed.
            float fallbackWidth = EdgeGeometry.LineWidth(budget, count,
                minimumLineGap, maximumLineWidth);
            Lane[][] compressed = Segments(start, end, count, fallbackWidth,
                minimumLineGap, sourceCard, destinationCard, sourceBias,
                destinationBias, segmentFactory);
            var compressedSearch = new PackingSearch(compressed, pillSize, pillGap, staggerStep,
                endInset, obstacles, false, 0f);
            List<Placement> overlaid = BestPack(compressed, eligible, pillSize,
                pillGap, staggerStep, endInset, obstacles, false, lineClearance, compressedSearch);
            if (overlaid != null && overlaid.Count == eligible.Count)
                return Single(ReadabilityStage.Overlaid, fallbackWidth,
                    minimumLineGap, compressed, overlaid, eligible.Count, fullFidelityWidth);
            List<List<Placement>> rotation = BuildRotation(compressed, eligible,
                pillSize, pillGap, staggerStep, endInset, obstacles, compressedSearch);
            return MakeLayout(rotation.Count > 0 ? ReadabilityStage.Rotating :
                ReadabilityStage.Unavailable, fallbackWidth, minimumLineGap,
                compressed, rotation, eligible.Count, fullFidelityWidth);
        }

        private static Layout Single(ReadabilityStage stage, float width, float gap,
            Lane[][] segments, List<Placement> placements, int eligible,
            float fullFidelityWidth)
        {
            placements.Sort((a, b) => a.LaneIndex.CompareTo(b.LaneIndex));
            return MakeLayout(stage, width, gap, segments,
                new List<List<Placement>> { placements }, eligible, fullFidelityWidth);
        }

        private static Layout MakeLayout(ReadabilityStage stage, float width, float gap,
            Lane[][] segments, List<List<Placement>> schedule, int eligible,
            float fullFidelityWidth)
        {
            Lane[] representative = new Lane[segments[0].Length];
            for (int lane = 0; lane < representative.Length; lane++)
            {
                representative[lane] = segments[0][lane];
                for (int section = 1; section < segments.Length; section++)
                    if ((segments[section][lane].End - segments[section][lane].Start).sqrMagnitude >
                        (representative[lane].End - representative[lane].Start).sqrMagnitude)
                        representative[lane] = segments[section][lane];
            }
            var layout = new Layout(stage, width, gap, representative, schedule);
            layout.Segments = segments;
            bool rail = width + .01f < fullFidelityWidth;
            bool identity = eligible > 0 && (schedule.Count != 1 ||
                schedule[0].Count != eligible || stage == ReadabilityStage.Overlaid);
            layout.SummaryRequired = rail && identity ? SummaryCause.Both :
                rail ? SummaryCause.RailFidelity : identity ?
                SummaryCause.IdentityObstruction : SummaryCause.None;
            return layout;
        }

        private static Lane[][] Segments(Vector2 start, Vector2 end, int count,
            float width, float gap, Rect? sourceCard, Rect? destinationCard,
            float sourceBias, float destinationBias,
            Func<float, float, Lane[][]> segmentFactory)
            => segmentFactory != null ? segmentFactory(width, gap) :
                new[] { MakeLanes(start, end, count, width, gap, sourceCard,
                    destinationCard, sourceBias, destinationBias) };

        private static Lane[] MakeLanes(Vector2 start, Vector2 end, int count, float width,
            float gap, Rect? sourceCard, Rect? destinationCard,
            float sourceBias, float destinationBias)
        {
            var lanes = new Lane[count];
            Vector2 direction = (end - start).normalized;
            Vector2 normal = new Vector2(-direction.y, direction.x);
            for (int i = 0; i < count; i++)
            {
                float offset = EdgeGeometry.Offset(i, count, width, gap);
                // Plan against the same covered endpoints drawn by LogicalPathView.
                Vector2 laneStart = sourceCard.HasValue ?
                    EdgeGeometry.CardUnderlap(sourceCard.Value, direction,
                        offset + sourceBias, width) :
                    start + normal * (offset + sourceBias);
                Vector2 laneEnd = destinationCard.HasValue ?
                    EdgeGeometry.CardUnderlap(destinationCard.Value, -direction,
                        -offset - destinationBias, width) :
                    end + normal * (offset + destinationBias);
                lanes[i] = new Lane("c" + (i + 1), laneStart, laneEnd, width);
            }
            return lanes;
        }

        private static List<List<Placement>> BuildRotation(Lane[][] lanes, List<int> eligible,
            Vector2 size,
            float pillGap, float step, float inset, IReadOnlyList<PillBounds> obstacles, PackingSearch search)
        {
            var schedule = new List<List<Placement>>();
            var remaining = new List<int>(eligible);
            List<Placement> fullest = BestPack(lanes, remaining, size, pillGap, step,
                inset, obstacles, false, 0f, search);
            if (fullest == null || fullest.Count == 0)
                return schedule;
            int phases = Mathf.CeilToInt((float)eligible.Count / fullest.Count);
            for (int phase = 0; phase < phases; phase++)
            {
                var priority = new List<int>();
                for (int i = phase; i < eligible.Count; i += phases)
                    priority.Add(eligible[i]);
                List<Placement> cycle = BestPackWithPriority(lanes, priority, size,
                    pillGap, step, inset, obstacles, eligible, search);
                if (cycle == null || cycle.Count == 0)
                    continue;
                schedule.Add(cycle);
                foreach (Placement placement in cycle)
                    remaining.Remove(placement.LaneIndex);
            }
            while (remaining.Count > 0)
            {
                List<Placement> cycle = BestPackWithPriority(lanes, remaining, size,
                    pillGap, step, inset, obstacles, eligible, search);
                if (cycle == null || cycle.Count == 0)
                    return new List<List<Placement>>();
                int before = remaining.Count;
                schedule.Add(cycle);
                foreach (Placement placement in cycle)
                    remaining.Remove(placement.LaneIndex);
                // A fallback cycle can contain only lanes already scheduled. That
                // cannot cover the pending IDs, so report Unavailable instead of
                // looping forever or presenting an incomplete rotation schedule.
                if (remaining.Count == before)
                    return new List<List<Placement>>();
            }
            foreach (List<Placement> cycle in schedule)
                cycle.Sort((a, b) => a.LaneIndex.CompareTo(b.LaneIndex));
            return schedule;
        }

        private static List<Placement> BestPackWithPriority(Lane[][] lanes, List<int> priority,
            Vector2 size, float gap, float step, float inset, IReadOnlyList<PillBounds> obstacles,
            List<int> eligible, PackingSearch search)
        {
            var others = new List<int>(eligible);
            foreach (int index in priority)
                others.Remove(index);
            List<Placement> best = null;
            foreach (int anchor in priority)
            {
                List<int> order = SpreadOrder(priority, anchor, lanes[0].Length);
                if (others.Count > 0)
                    order.AddRange(SpreadOrder(others, others[0], lanes[0].Length));
                for (int style = 0; style < 3; style++)
                {
                    List<Placement> trial = Pack(lanes, order, size, gap, step, inset,
                        obstacles, false, 0f, style, search);
                    if (best == null || trial.Count > best.Count)
                        best = trial;
                }
            }
            return best;
        }

        private static List<Placement> BestPack(Lane[][] lanes, List<int> eligible,
            Vector2 size, float gap, float step, float inset, IReadOnlyList<PillBounds> obstacles,
            bool avoidOtherLines, float lineClearance, PackingSearch search = null)
        {
            List<Placement> best = null;
            search = search ?? new PackingSearch(lanes, size, gap, step, inset, obstacles, avoidOtherLines, lineClearance);
            int stride = Mathf.Max(1, Mathf.CeilToInt(eligible.Count / 8f));
            for (int anchorIndex = 0; anchorIndex < eligible.Count; anchorIndex += stride)
            {
                List<int> order = SpreadOrder(eligible, eligible[anchorIndex], lanes[0].Length);
                for (int style = 0; style < 3; style++)
                {
                    List<Placement> trial = Pack(lanes, order, size, gap, step, inset,
                        obstacles, avoidOtherLines, lineClearance, style, search);
                    if (best == null || trial.Count > best.Count)
                        best = trial;
                    if (best.Count == eligible.Count)
                        return best;
                }
            }
            return best;
        }

        // A bounded complete-placement pass resolves the six-lane case where a
        // center-first greedy pill blocks both side positions for its neighbors.
        private static List<Placement> SearchComplete(Lane[][] sections,
            List<int> eligible, Vector2 size, float gap, float inset,
            IReadOnlyList<PillBounds> obstacles, float lineClearance)
        {
            var options = new Dictionary<int, List<Placement>>();
            foreach (int lane in eligible)
            {
                var candidates = new List<Placement>();
                for (int section = 0; section < sections.Length; section++)
                {
                    Lane rail = sections[section][lane];
                    float length = Vector2.Distance(rail.Start, rail.End);
                    if (length < size.x + inset * 2f) continue;
                    float margin = (size.x * .5f + inset) / length;
                    int steps = Mathf.CeilToInt((1f - 2f * margin) * length / 4f);
                    for (int step = 0; step <= steps; step++)
                    {
                        float fraction = Mathf.Lerp(margin, 1f - margin,
                            steps > 0 ? (float)step / steps : .5f);
                        PillBounds bounds = Bounds(rail, fraction, size);
                        if (CanShowSegmented(bounds, lane, section, sections, null,
                            obstacles, gap, true, lineClearance))
                            candidates.Add(new Placement(lane, fraction, bounds, section));
                    }
                }
                if (candidates.Count == 0) return null;
                candidates.Sort((a, b) =>
                {
                    int length = (sections[b.SegmentIndex][lane].End -
                        sections[b.SegmentIndex][lane].Start).sqrMagnitude.CompareTo(
                        (sections[a.SegmentIndex][lane].End -
                        sections[a.SegmentIndex][lane].Start).sqrMagnitude);
                    return length != 0 ? length :
                        Mathf.Abs(a.Fraction - .5f).CompareTo(Mathf.Abs(b.Fraction - .5f));
                });
                options.Add(lane, candidates);
            }
            var order = new List<int>(eligible);
            order.Sort((a, b) => options[a].Count.CompareTo(options[b].Count));
            var placed = new List<Placement>();
            int attempts = 0;
            return Complete(0, order, options, placed, gap, ref attempts) ? placed : null;
        }

        private static bool Complete(int position, List<int> order,
            Dictionary<int, List<Placement>> options, List<Placement> placed,
            float gap, ref int attempts)
        {
            if (position == order.Count) return true;
            foreach (Placement candidate in options[order[position]])
            {
                if (++attempts > 8000) return false;
                bool clear = true;
                foreach (Placement other in placed)
                    if (Intersects(candidate.Bounds, other.Bounds, gap))
                    { clear = false; break; }
                if (!clear) continue;
                placed.Add(candidate);
                if (Complete(position + 1, order, options, placed, gap,
                    ref attempts)) return true;
                placed.RemoveAt(placed.Count - 1);
            }
            return false;
        }

        private static List<Placement> Pack(Lane[][] lanes, List<int> order, Vector2 size,
            float gap, float step, float inset, IReadOnlyList<PillBounds> obstacles,
            bool avoidOtherLines, float lineClearance, int style, PackingSearch search = null)
        {
            search = search ?? new PackingSearch(lanes, size, gap, step, inset, obstacles, avoidOtherLines, lineClearance);
            var placed = new List<Placement>();
            foreach (int index in order)
                search.TryPlace(index, placed, style);
            return placed;
        }

        // Solve-local memoization, never a cross-frame/global placement cache. A candidate's
        // node/rail clearance is independent of greedy priority and previously placed pills.
        // Generate lazily in the original order so easy layouts do not pay for unused options.
        private sealed class PackingSearch
        {
            private sealed class Candidates
            {
                public readonly List<Placement> Tested = new List<Placement>();
                public IEnumerator<Placement> Remaining;
            }
            private readonly Lane[][] lanes;
            private readonly Vector2 size;
            private readonly float gap, step, inset, lineClearance;
            private readonly IReadOnlyList<PillBounds> obstacles;
            private readonly bool avoidOtherLines;
            private readonly Candidates[] candidates;
            private Separation[] intersections;
            private bool[] intersectionReady;
            private readonly int orientations;
            // For fixed lane/section orientations, pill size and gap, only center delta
            // changes between collision tests. These are the original four SAT axes and
            // original float limits, not an axis-aligned approximation or relaxed test.
            private struct Separation
            {
                public Vector2 A, B, C, D;
                public float LimitA, LimitB, LimitC, LimitD;
                private static float Limit(PillBounds a, PillBounds b, Vector2 axis, float growth)
                {
                    float reachA = Mathf.Abs(Vector2.Dot(axis, a.Along)) * (a.HalfSize.x + growth) +
                        Mathf.Abs(Vector2.Dot(axis, a.Across)) * (a.HalfSize.y + growth);
                    float reachB = Mathf.Abs(Vector2.Dot(axis, b.Along)) * (b.HalfSize.x + growth) +
                        Mathf.Abs(Vector2.Dot(axis, b.Across)) * (b.HalfSize.y + growth);
                    return reachA + reachB - .0001f;
                }
                public Separation(PillBounds a, PillBounds b, float gap)
                {
                    A = a.Along; B = a.Across; C = b.Along; D = b.Across;
                    float growth = gap * .5f;
                    LimitA = Limit(a, b, A, growth); LimitB = Limit(a, b, B, growth);
                    LimitC = Limit(a, b, C, growth); LimitD = Limit(a, b, D, growth);
                }
                public bool Intersects(Vector2 delta) =>
                    !(Mathf.Abs(Vector2.Dot(delta, A)) >= LimitA) &&
                    !(Mathf.Abs(Vector2.Dot(delta, B)) >= LimitB) &&
                    !(Mathf.Abs(Vector2.Dot(delta, C)) >= LimitC) &&
                    !(Mathf.Abs(Vector2.Dot(delta, D)) >= LimitD);
            }
            private bool PillIntersects(Placement a, Placement b)
            {
                if (intersections == null)
                { intersections = new Separation[orientations * orientations]; intersectionReady = new bool[intersections.Length]; }
                int first = a.SegmentIndex * lanes[0].Length + a.LaneIndex;
                int second = b.SegmentIndex * lanes[0].Length + b.LaneIndex;
                int key = first * orientations + second;
                if (!intersectionReady[key])
                { intersections[key] = new Separation(a.Bounds, b.Bounds, gap); intersectionReady[key] = true; }
                return intersections[key].Intersects(b.Bounds.Center - a.Bounds.Center);
            }
            public PackingSearch(Lane[][] lanes, Vector2 size, float gap, float step,
                float inset, IReadOnlyList<PillBounds> obstacles, bool avoidOtherLines, float lineClearance)
            {
                this.lanes = lanes; this.size = size; this.gap = gap; this.step = step;
                this.inset = inset; this.obstacles = obstacles; this.avoidOtherLines = avoidOtherLines;
                this.lineClearance = lineClearance; candidates = new Candidates[4 * lanes[0].Length];
                orientations = lanes.Length * lanes[0].Length;
            }
            public bool TryPlace(int lane, List<Placement> placed, int style)
            {
                int key = style * lanes[0].Length + lane;
                var options = candidates[key];
                if (options == null)
                    candidates[key] = options = new Candidates { Remaining = Enumerate(lane, style).GetEnumerator() };
                for (int index = 0; ; index++)
                {
                    if (index == options.Tested.Count)
                    {
                        if (options.Remaining == null) return false;
                        if (!options.Remaining.MoveNext())
                        { options.Remaining.Dispose(); options.Remaining = null; return false; }
                        options.Tested.Add(options.Remaining.Current);
                    }
                    Placement candidate = options.Tested[index];
                    bool clear = true;
                    for (int other = 0; other < placed.Count; other++)
                        if (PillIntersects(candidate, placed[other]))
                        { clear = false; break; }
                    if (!clear) continue;
                    placed.Add(candidate); return true;
                }
            }
            private IEnumerable<Placement> Enumerate(int index, int style)
            {
                // Long sections first, then physical order for deterministic ties.
                var sectionOrder = new List<int>();
                for (int section = 0; section < lanes.Length; section++) sectionOrder.Add(section);
                sectionOrder.Sort((a, b) => (lanes[b][index].End - lanes[b][index].Start)
                    .sqrMagnitude.CompareTo((lanes[a][index].End - lanes[a][index].Start).sqrMagnitude));
                foreach (int section in sectionOrder)
                {
                    Lane lane = lanes[section][index];
                    float length = Vector2.Distance(lane.Start, lane.End);
                    if (length < 0.01f) continue;
                    float margin = (size.x * 0.5f + inset) / length;
                    if (margin > .5f) continue;
                    float fine = 4f / length;
                    float coarse = Mathf.Max(4f, step) / length;
                    int passes = style == 0 ? 2 : 1;
                    for (int pass = 0; pass < passes; pass++)
                    {
                        float increment = pass == 0 && style == 0 ? coarse : fine;
                        int steps = style == 3 ? 0 : Mathf.CeilToInt(1f / increment);
                        for (int i = 0; i <= steps; i++)
                        {
                            int sides = style == 0 && i > 0 ? 2 : 1;
                            for (int side = 0; side < sides; side++)
                            {
                                float fraction = style == 3 ? .5f : style == 1 ? margin + i * increment
                                    : style == 2 ? 1f - margin - i * increment
                                    : .5f + (side == 0 ? 1f : -1f) * i * increment;
                                if (fraction < margin - .0001f || fraction > 1f - margin + .0001f)
                                    continue;
                                PillBounds bounds = Bounds(lane, fraction, size);
                                if (!CanShowSegmented(bounds, index, section, lanes, null,
                                    obstacles, gap, avoidOtherLines, lineClearance))
                                    continue;
                                yield return new Placement(index, fraction, bounds, section);
                            }
                        }
                    }
                }
            }
        }

        public static PillBounds Bounds(Lane lane, float fraction, Vector2 size) =>
            new PillBounds(Vector2.Lerp(lane.Start, lane.End, fraction), lane.End - lane.Start, size);

        private static void CenterStaggeredGroups(List<Placement> placements,
            Lane[][] sections, Vector2 pillSize, float gap,
            IReadOnlyList<PillBounds> obstacles, float clearance)
        {
            for (int section = 0; section < sections.Length; section++)
            {
                float sum = 0f;
                int count = 0;
                foreach (Placement placement in placements)
                    if (placement.SegmentIndex == section)
                    { sum += placement.Fraction; count++; }
                if (count == 0) continue;
                float shift = .5f - sum / count;
                if (Mathf.Abs(shift) < .001f) continue;
                float[] fractions = { 1f, .75f, .5f, .25f };
                foreach (float amount in fractions)
                {
                    var moved = new List<Placement>(placements.Count);
                    bool valid = true;
                    foreach (Placement placement in placements)
                    {
                        if (placement.SegmentIndex != section)
                            moved.Add(placement);
                    }
                    foreach (Placement placement in placements)
                    {
                        if (placement.SegmentIndex != section) continue;
                        Lane lane = sections[section][placement.LaneIndex];
                        float next = placement.Fraction + shift * amount;
                        float inset = (pillSize.x * .5f + 1f) /
                            Mathf.Max(.001f, Vector2.Distance(lane.Start, lane.End));
                        if (next < inset || next > 1f - inset)
                        { valid = false; break; }
                        PillBounds bounds = Bounds(lane, next, pillSize);
                        if (!CanShowSegmented(bounds, placement.LaneIndex, section,
                            sections, moved, obstacles, gap, true, clearance))
                        { valid = false; break; }
                        moved.Add(new Placement(placement.LaneIndex, next, bounds, section));
                    }
                    if (!valid) continue;
                    placements.Clear();
                    placements.AddRange(moved);
                    break;
                }
            }
        }

        public static bool CanShow(PillBounds bounds, int laneIndex, IReadOnlyList<Lane> lanes,
            IReadOnlyList<Placement> placed, IReadOnlyList<PillBounds> obstacles, float gap,
            bool avoidOtherLines, float lineClearance)
        {
            if (obstacles != null)
                for (int i = 0; i < obstacles.Count; i++)
                    if (Intersects(bounds, obstacles[i], gap))
                        return false;
            if (placed != null)
                for (int i = 0; i < placed.Count; i++)
                    if (Intersects(bounds, placed[i].Bounds, gap))
                        return false;
            if (avoidOtherLines)
                for (int i = 0; i < lanes.Count; i++)
                    if (i != laneIndex && SegmentIntersects(bounds, lanes[i].Start,
                        lanes[i].End, lanes[i].Width * 0.5f + lineClearance))
                        return false;
            return true;
        }

        public static bool CanShowSegmented(PillBounds bounds, int laneIndex,
            int segmentIndex, IReadOnlyList<Lane[]> sections,
            IReadOnlyList<Placement> placed, IReadOnlyList<PillBounds> obstacles,
            float gap, bool avoidOtherLines, float lineClearance)
        {
            if (obstacles != null)
                for (int i = 0; i < obstacles.Count; i++)
                    if (Intersects(bounds, obstacles[i], gap)) return false;
            if (placed != null)
                for (int i = 0; i < placed.Count; i++)
                    if (Intersects(bounds, placed[i].Bounds, gap)) return false;
            if (avoidOtherLines)
                for (int section = 0; section < sections.Count; section++)
                    for (int lane = 0; lane < sections[section].Length; lane++)
                        if ((section != segmentIndex || lane != laneIndex) &&
                            SegmentIntersects(bounds, sections[section][lane].Start,
                                sections[section][lane].End,
                                sections[section][lane].Width * .5f + lineClearance))
                            return false;
            return true;
        }

        public static bool Intersects(PillBounds a, PillBounds b, float gap)
        {
            Vector2 delta = b.Center - a.Center;
            float growth = gap * 0.5f;
            return !Separated(a, b, delta, a.Along, growth) &&
                !Separated(a, b, delta, a.Across, growth) &&
                !Separated(a, b, delta, b.Along, growth) &&
                !Separated(a, b, delta, b.Across, growth);
        }

        private static bool Separated(PillBounds a, PillBounds b, Vector2 delta,
            Vector2 axis, float growth)
        {
            float reachA = Mathf.Abs(Vector2.Dot(axis, a.Along)) * (a.HalfSize.x + growth) +
                Mathf.Abs(Vector2.Dot(axis, a.Across)) * (a.HalfSize.y + growth);
            float reachB = Mathf.Abs(Vector2.Dot(axis, b.Along)) * (b.HalfSize.x + growth) +
                Mathf.Abs(Vector2.Dot(axis, b.Across)) * (b.HalfSize.y + growth);
            return Mathf.Abs(Vector2.Dot(delta, axis)) >= reachA + reachB - 0.0001f;
        }

        public static bool SegmentIntersects(PillBounds pill, Vector2 start, Vector2 end, float radius)
        {
            Vector2 from = start - pill.Center;
            Vector2 to = end - pill.Center;
            Vector2 localStart = new Vector2(Vector2.Dot(from, pill.Along), Vector2.Dot(from, pill.Across));
            Vector2 localEnd = new Vector2(Vector2.Dot(to, pill.Along), Vector2.Dot(to, pill.Across));
            float low = 0f;
            float high = 1f;
            return Clip(localStart.x, localEnd.x, pill.HalfSize.x + radius, ref low, ref high) &&
                Clip(localStart.y, localEnd.y, pill.HalfSize.y + radius, ref low, ref high);
        }

        private static bool Clip(float start, float end, float halfExtent, ref float low, ref float high)
        {
            float delta = end - start;
            if (Mathf.Abs(delta) < 0.0001f)
                return Mathf.Abs(start) < halfExtent;
            float first = (-halfExtent - start) / delta;
            float last = (halfExtent - start) / delta;
            if (first > last)
            {
                float swap = first;
                first = last;
                last = swap;
            }
            low = Mathf.Max(low, first);
            high = Mathf.Min(high, last);
            return low < high;
        }

        private static List<int> Sequential(int count)
        {
            var order = new List<int>(count);
            for (int i = 0; i < count; i++)
                order.Add(i);
            return order;
        }

        private static List<int> SpreadOrder(IReadOnlyList<int> eligible, int anchor, int total)
        {
            var order = new List<int> { anchor };
            while (order.Count < eligible.Count)
            {
                int choice = -1;
                int bestDistance = -1;
                for (int candidateIndex = 0; candidateIndex < eligible.Count; candidateIndex++)
                {
                    int candidate = eligible[candidateIndex];
                    if (order.Contains(candidate))
                        continue;
                    int nearest = total;
                    foreach (int selected in order)
                    {
                        int distance = Mathf.Abs(candidate - selected);
                        nearest = Mathf.Min(nearest, Mathf.Min(distance, total - distance));
                    }
                    if (nearest > bestDistance || (nearest == bestDistance && candidate < choice))
                    {
                        bestDistance = nearest;
                        choice = candidate;
                    }
                }
                order.Add(choice);
            }
            return order;
        }
    }
}
