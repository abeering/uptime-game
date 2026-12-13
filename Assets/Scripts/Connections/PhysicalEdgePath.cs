using System;
using UnityEngine;

namespace Uptime.Connections
{
    // Presentation geometry for one physical edge. Waypoints are local to PhysicalTopology;
    // they never enter the simulation graph or traversal clock.
    public sealed class PhysicalEdgePath
    {
        private readonly NodeView nodeA, nodeB;
        private readonly RectTransform area;
        private readonly Vector2[] waypoints;
        private readonly Vector2[] centers;
        private readonly float[] waypointFractions;

        public int SegmentCount => waypoints.Length + 1;
        public bool IsBent => waypoints.Length > 0;
        public Vector2 EntryDirection { get; }
        public Vector2 ExitDirection { get; }

        public PhysicalEdgePath(NodeView a, NodeView b, RectTransform networkArea,
            Vector2[] authoredWaypoints)
        {
            nodeA = a;
            nodeB = b;
            area = networkArea;
            waypoints = authoredWaypoints ?? Array.Empty<Vector2>();
            centers = new Vector2[waypoints.Length + 2];
            centers[0] = area.InverseTransformPoint(a.transform.position);
            Array.Copy(waypoints, 0, centers, 1, waypoints.Length);
            centers[centers.Length - 1] = area.InverseTransformPoint(b.transform.position);
            EntryDirection = (centers[1] - centers[0]).normalized;
            ExitDirection = (centers[centers.Length - 1] - centers[centers.Length - 2]).normalized;
            waypointFractions = new float[waypoints.Length];
            float total = 0f;
            for (int i = 0; i + 1 < centers.Length; i++)
                total += Vector2.Distance(centers[i], centers[i + 1]);
            float before = 0f;
            for (int i = 0; i < waypointFractions.Length; i++)
            {
                before += Vector2.Distance(centers[i], centers[i + 1]);
                waypointFractions[i] = total > .001f ? before / total : 0f;
            }
        }

        // A-to-B offsets use the normal of each endpoint's outgoing approach.
        // For B-to-A traversal the caller reverses the returned points and signs.
        public Vector2[] Lane(float atA, float atB, float width, bool underlap = true)
        {
            var result = new Vector2[centers.Length];
            result[0] = underlap ? EdgeGeometry.CardUnderlap(nodeA, area,
                EntryDirection, atA, width) :
                EdgeGeometry.CardEdge(nodeA, area, EntryDirection, atA);
            result[result.Length - 1] = underlap ? EdgeGeometry.CardUnderlap(nodeB, area,
                -ExitDirection, -atB, width) :
                EdgeGeometry.CardEdge(nodeB, area, -ExitDirection, -atB);
            for (int i = 0; i < waypoints.Length; i++)
            {
                Vector2 incoming = (centers[i + 1] - centers[i]).normalized;
                Vector2 outgoing = (centers[i + 2] - centers[i + 1]).normalized;
                Vector2 n0 = new Vector2(-incoming.y, incoming.x);
                Vector2 n1 = new Vector2(-outgoing.y, outgoing.x);
                float denominator = 1f + Vector2.Dot(n0, n1);
                Vector2 miter = denominator > .15f ? (n0 + n1) / denominator : n0;
                float offset = Mathf.Lerp(atA, atB, waypointFractions[i]);
                result[i + 1] = waypoints[i] + miter * offset;
            }
            return result;
        }

        public Vector2[] LaneFrom(NodeView source, float startOffset, float endOffset,
            float width, bool underlap = true)
        {
            if (source == nodeA) return Lane(startOffset, endOffset, width, underlap);
            if (source != nodeB) throw new ArgumentException("Source is not an endpoint of this edge.");
            Vector2[] reversed = Lane(-endOffset, -startOffset, width, underlap);
            Array.Reverse(reversed);
            return reversed;
        }

        public int LongestSegment()
        {
            Vector2[] points = Lane(0f, 0f, 0f, false);
            float best = -1f;
            int index = 0;
            for (int i = 0; i + 1 < points.Length; i++)
            {
                float length = Vector2.Distance(points[i], points[i + 1]);
                if (length <= best) continue;
                best = length;
                index = i;
            }
            return index;
        }

        public static float Length(Vector2[] points)
        {
            float total = 0f;
            for (int i = 0; i + 1 < points.Length; i++)
                total += Vector2.Distance(points[i], points[i + 1]);
            return total;
        }

        public static Vector2 PointAt(Vector2[] points, float fraction, out Vector2 tangent)
        {
            float remaining = Mathf.Clamp01(fraction) * Length(points);
            for (int i = 0; i + 1 < points.Length; i++)
            {
                Vector2 step = points[i + 1] - points[i];
                float length = step.magnitude;
                if (remaining <= length || i == points.Length - 2)
                {
                    tangent = length > .001f ? step / length : Vector2.right;
                    return points[i] + tangent * Mathf.Min(remaining, length);
                }
                remaining -= length;
            }
            tangent = Vector2.right;
            return points.Length > 0 ? points[points.Length - 1] : Vector2.zero;
        }
    }
}
