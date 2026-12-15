using System;
using TMPro;
using UnityEngine;

namespace Uptime.Connections
{
    // A physical edge in the static topology. Logical connections will use a separate type.
    [ExecuteAlways]
    public sealed class PhysicalLinkView : MonoBehaviour
    {
        [SerializeField] private string linkId;
        [SerializeField] private NodeView nodeA;
        [SerializeField] private NodeView nodeB;
        [SerializeField] private RectTransform networkArea;
        [SerializeField] private RectTransform label;
        [SerializeField] private TMP_Text resourceReadout;
        [SerializeField, Min(0f)] private float labelOffset = 26f;
        [SerializeField] private Vector2[] waypoints = Array.Empty<Vector2>();
        [SerializeField] private bool authoredApproaches;
        [SerializeField] private Vector2 entryApproach = Vector2.right;
        [SerializeField] private Vector2 exitApproach = Vector2.right;
        [SerializeField] private float attachmentAtA;
        [SerializeField] private float attachmentAtB;
        [SerializeField] private PathGraphic authoredPath;

        private float? occupiedLabelOffset;
        private float renderedAtA;
        private float renderedAtB;
        private float fromAtA;
        private float fromAtB;
        private float targetAtA;
        private float targetAtB;
        private float relayoutElapsed;
        private float relayoutSeconds = 0.3f;
        private float visualWidth = 2f;

        public string LinkId => linkId;
        public NodeView NodeA => nodeA;
        public NodeView NodeB => nodeB;
        public RectTransform ResourceLabel => label;
        public bool IsBent => waypoints != null && waypoints.Length > 0;
        public int WaypointCount => waypoints?.Length ?? 0;
        public float AttachmentAtA => attachmentAtA;
        public float AttachmentAtB => attachmentAtB;
        public PhysicalEdgePath Geometry(RectTransform area) =>
            new PhysicalEdgePath(nodeA, nodeB, area != null ? area : networkArea, waypoints,
                authoredApproaches, entryApproach, exitApproach, attachmentAtA, attachmentAtB);

        public Vector2 ApproachDirection(NodeView at, RectTransform area)
        {
            PhysicalEdgePath path = Geometry(area);
            return at == nodeA ? path.EntryDirection : -path.ExitDirection;
        }

        public float AttachmentOffset(NodeView at) =>
            at == nodeA ? attachmentAtA : at == nodeB ? attachmentAtB : 0f;

        public void SetVisualWidth(float width)
        {
            visualWidth = Mathf.Max(.5f, width);
            if (!IsBent) ((RectTransform)transform).SetSizeWithCurrentAnchors(
                RectTransform.Axis.Vertical, visualWidth);
            ApplyPose();
        }

        public void SetAttachmentOffsets(float atA, float atB, float durationSeconds)
        {
            if (Mathf.Abs(targetAtA - atA) < 0.01f &&
                Mathf.Abs(targetAtB - atB) < 0.01f) return;
            fromAtA = renderedAtA;
            fromAtB = renderedAtB;
            targetAtA = atA;
            targetAtB = atB;
            relayoutElapsed = 0f;
            relayoutSeconds = Mathf.Max(0.01f, durationSeconds);
            if (!Application.isPlaying) AdvanceVisual(relayoutSeconds);
        }

        public void ClearAttachmentOffsets(float durationSeconds) =>
            SetAttachmentOffsets(0f, 0f, durationSeconds);

        public void GetTargetSpine(out Vector2 start, out Vector2 end) =>
            Spine(targetAtA, targetAtB, out start, out end);

        public void GetRenderedSpine(out Vector2 start, out Vector2 end) =>
            Spine(renderedAtA, renderedAtB, out start, out end);

        public Vector2[] GetTargetPoints() => Geometry(networkArea).Lane(targetAtA,
            targetAtB, visualWidth);

        public Vector2[] GetRenderedPoints() => Geometry(networkArea).Lane(renderedAtA,
            renderedAtB, visualWidth);

        public void GetTargetLabelPose(float requestedOffset, out Vector2 center,
            out Vector2 along)
            => GetLabelPose(targetAtA, targetAtB, requestedOffset,
                out center, out along);

        private void GetLabelPose(float atA, float atB, float requestedOffset,
            out Vector2 center, out Vector2 along)
        {
            if (IsBent)
            {
                PhysicalEdgePath geometry = Geometry(networkArea);
                Vector2[] points = geometry.Lane(atA, atB, visualWidth);
                int segment = geometry.LongestSegment();
                along = (points[segment + 1] - points[segment]).normalized;
                Vector2 bentNormal = new Vector2(-along.y, along.x);
                if (bentNormal.y < 0f) bentNormal = -bentNormal;
                center = (points[segment] + points[segment + 1]) * .5f + bentNormal *
                    Mathf.Max(labelOffset, requestedOffset);
                return;
            }
            Spine(atA, atB, out Vector2 start, out Vector2 end);
            along = (end - start).normalized;
            Vector2 normal = new Vector2(-along.y, along.x);
            if (normal.y < 0f) normal = -normal;
            center = (start + end) * 0.5f + normal *
                Mathf.Max(labelOffset, requestedOffset);
        }

        // Keep the label at the link midpoint while active paths need more side clearance.
        public void SetOccupiedLabelOffset(float minimumOffset)
        {
            float next = Mathf.Max(labelOffset, minimumOffset);
            if (occupiedLabelOffset.HasValue && Mathf.Abs(occupiedLabelOffset.Value - next) < 0.01f)
                return;
            occupiedLabelOffset = next;
            ApplyPose();
        }

        public void ClearOccupiedLabelOffset()
        {
            if (!occupiedLabelOffset.HasValue) return;
            occupiedLabelOffset = null;
            ApplyPose();
        }

        // Rebind an authored link copy in the opt-in stress scene.
        public void ConfigureStressLink(string id, NodeView a, NodeView b,
            RectTransform area, RectTransform newLabel, TMP_Text newReadout)
        {
            linkId = id;
            nodeA = a;
            nodeB = b;
            networkArea = area;
            label = newLabel;
            resourceReadout = newReadout;
            RenderLink();
        }

        public void ConfigureSnapshotLink(string id, NodeView a, NodeView b,
            RectTransform area, RectTransform newLabel, TMP_Text newReadout,
            Vector2[] points)
        {
            if (points == null || points.Length < 2)
                throw new ArgumentException("Snapshot link needs its authored border path.");
            waypoints = new Vector2[points.Length - 2];
            Array.Copy(points, 1, waypoints, 0, waypoints.Length);
            authoredApproaches = true;
            entryApproach = (points[1] - points[0]).normalized;
            exitApproach = (points[points.Length - 1] - points[points.Length - 2]).normalized;
            Vector2 centerA = area.InverseTransformPoint(a.transform.position);
            Vector2 centerB = area.InverseTransformPoint(b.transform.position);
            Vector2 normalA = new Vector2(-entryApproach.y, entryApproach.x);
            Vector2 towardB = -exitApproach;
            Vector2 normalB = new Vector2(-towardB.y, towardB.x);
            attachmentAtA = Vector2.Dot(points[0] - centerA, normalA);
            attachmentAtB = Vector2.Dot(points[points.Length - 1] - centerB, normalB);
            ConfigureStressLink(id, a, b, area, newLabel, newReadout);
            AdvanceVisual(0f);
        }

        public float BundleWidth(RectTransform area)
        {
            PhysicalEdgePath path = Geometry(area);
            return Mathf.Min(nodeA.BundleWidthToward(path.EntryDirection),
                nodeB.BundleWidthToward(-path.ExitDirection));
        }

        public void RenderLink()
        {
            if (resourceReadout == null)
                return;

            string value = linkId;
            if (resourceReadout.text != value)
                resourceReadout.text = value;
        }

        private void LateUpdate() => AdvanceVisual(Time.deltaTime);

        public void AdvanceVisual(float deltaSeconds)
        {
            if (Application.isPlaying)
            {
                relayoutElapsed += Mathf.Max(0f, deltaSeconds);
                float t = Mathf.SmoothStep(0f, 1f,
                    Mathf.Clamp01(relayoutElapsed / relayoutSeconds));
                renderedAtA = Mathf.Lerp(fromAtA, targetAtA, t);
                renderedAtB = Mathf.Lerp(fromAtB, targetAtB, t);
            }
            else
            {
                renderedAtA = targetAtA;
                renderedAtB = targetAtB;
            }
            ApplyPose();
        }

        private void Spine(float atA, float atB, out Vector2 start, out Vector2 end)
        {
            if (nodeA == null || nodeB == null || networkArea == null)
            {
                start = end = Vector2.zero;
                return;
            }

            Vector2[] points = Geometry(networkArea).Lane(atA, atB, visualWidth);
            start = points[0];
            end = points[points.Length - 1];
        }

        private void ApplyPose()
        {
            if (nodeA == null || nodeB == null || networkArea == null)
                return;

            RectTransform line = (RectTransform)transform;
            Spine(renderedAtA, renderedAtB, out Vector2 start, out Vector2 end);
            if (IsBent && authoredPath != null)
            {
                Vector2[] points = GetRenderedPoints();
                var starts = new Vector2[points.Length - 1];
                var ends = new Vector2[starts.Length];
                var widths = new float[starts.Length];
                for (int i = 0; i < starts.Length; i++)
                { starts[i] = points[i]; ends[i] = points[i + 1]; widths[i] = visualWidth; }
                authoredPath.SetPath(starts, ends, widths, 1f);
                GetLabelPose(renderedAtA, renderedAtB,
                    occupiedLabelOffset ?? labelOffset,
                    out Vector2 labelCenter, out Vector2 labelAlong);
                if (label != null)
                {
                    label.anchoredPosition = labelCenter;
                    float labelAngle = Mathf.Atan2(labelAlong.y, labelAlong.x) * Mathf.Rad2Deg;
                    if (labelAngle > 90f) labelAngle -= 180f;
                    else if (labelAngle < -90f) labelAngle += 180f;
                    label.localRotation = Quaternion.Euler(0f, 0f, labelAngle);
                }
                return;
            }
            Vector2 direction = end - start;
            Vector2 middle = (start + end) * 0.5f;

            line.anchoredPosition = middle;
            line.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, direction.magnitude);
            line.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg);

            if (label != null)
            {
                Vector2 normal = new Vector2(-direction.y, direction.x).normalized;
                if (normal.y < 0f)
                    normal = -normal;

                label.anchoredPosition = middle + normal *
                    (occupiedLabelOffset ?? labelOffset);
                float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
                if (angle > 90f)
                    angle -= 180f;
                else if (angle < -90f)
                    angle += 180f;
                label.localRotation = Quaternion.Euler(0f, 0f, angle);
            }
        }
    }
}
