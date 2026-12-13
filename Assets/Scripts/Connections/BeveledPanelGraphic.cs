using UnityEngine;
using UnityEngine.UI;

namespace Uptime.Connections
{
    // Reusable sprite-free hardware silhouette for authored node prefabs.
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class BeveledPanelGraphic : MaskableGraphic
    {
        [SerializeField, Min(0f)] private float bevel = 8f;

        protected override void OnPopulateMesh(VertexHelper helper)
        {
            helper.Clear();
            Rect r = rectTransform.rect;
            float cut = Mathf.Min(bevel, r.width * .5f, r.height * .5f);
            Vector2[] points = {
                new Vector2(r.xMin + cut, r.yMax), new Vector2(r.xMax - cut, r.yMax),
                new Vector2(r.xMax, r.yMax - cut), new Vector2(r.xMax, r.yMin + cut),
                new Vector2(r.xMax - cut, r.yMin), new Vector2(r.xMin + cut, r.yMin),
                new Vector2(r.xMin, r.yMin + cut), new Vector2(r.xMin, r.yMax - cut)
            };
            for (int i = 0; i < points.Length; i++)
            {
                var vertex = UIVertex.simpleVert;
                vertex.color = color;
                vertex.position = points[i];
                helper.AddVert(vertex);
            }
            for (int i = 1; i < points.Length - 1; i++) helper.AddTriangle(0, i, i + 1);
        }
    }
}
