using UnityEngine;
using UnityEngine.UI;

namespace LinceMultipleLovers
{
    public sealed class ReferenceRoundedGraphic : MaskableGraphic
    {
        public float Radius = 18f;

        protected override void OnPopulateMesh(VertexHelper vertexHelper)
        {
            vertexHelper.Clear();
            var rect = rectTransform.rect;
            float radius = Mathf.Min(Radius, Mathf.Min(rect.width, rect.height) * .25f);
            var points = new Vector2[8]
            {
                new Vector2(rect.xMin + radius, rect.yMin),
                new Vector2(rect.xMax - radius, rect.yMin),
                new Vector2(rect.xMax, rect.yMin + radius),
                new Vector2(rect.xMax, rect.yMax - radius),
                new Vector2(rect.xMax - radius, rect.yMax),
                new Vector2(rect.xMin + radius, rect.yMax),
                new Vector2(rect.xMin, rect.yMax - radius),
                new Vector2(rect.xMin, rect.yMin + radius)
            };

            var center = UIVertex.simpleVert;
            center.position = rect.center;
            center.color = color;
            vertexHelper.AddVert(center);
            for (int i = 0; i < points.Length; i++)
            {
                var vertex = UIVertex.simpleVert;
                vertex.position = points[i];
                vertex.color = color;
                vertexHelper.AddVert(vertex);
            }

            for (int i = 0; i < points.Length; i++)
                vertexHelper.AddTriangle(0, i + 1, (i + 1) % points.Length + 1);
        }
    }
}
