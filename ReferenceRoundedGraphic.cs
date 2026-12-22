using UnityEngine;
using UnityEngine.UI;

namespace LinceMultipleLovers
{
    /// <summary>
    /// 平滑圆角矩形 Graphic（四角采用多段圆弧插值，替代生硬的八边形斜切角）。
    /// </summary>
    public sealed class ReferenceRoundedGraphic : MaskableGraphic
    {
        public float Radius = 16f;
        public int CornerSegments = 6;

        protected override void OnPopulateMesh(VertexHelper vertexHelper)
        {
            vertexHelper.Clear();
            var rect = rectTransform.rect;
            if (rect.width <= 0.01f || rect.height <= 0.01f)
                return;

            float radius = Mathf.Clamp(Radius, 0f, Mathf.Min(rect.width, rect.height) * 0.5f);
            int segments = Mathf.Max(2, CornerSegments);

            var center = UIVertex.simpleVert;
            center.position = rect.center;
            center.color = color;
            vertexHelper.AddVert(center);

            if (radius <= 0.5f)
            {
                AddCornerVert(vertexHelper, new Vector2(rect.xMin, rect.yMin));
                AddCornerVert(vertexHelper, new Vector2(rect.xMax, rect.yMin));
                AddCornerVert(vertexHelper, new Vector2(rect.xMax, rect.yMax));
                AddCornerVert(vertexHelper, new Vector2(rect.xMin, rect.yMax));
                for (int i = 0; i < 4; i++)
                    vertexHelper.AddTriangle(0, i + 1, (i + 1) % 4 + 1);
                return;
            }

            // 按逆时针方向生成四个圆角圆弧顶点：右下 -> 右上 -> 左上 -> 左下
            var cornerCenters = new Vector2[4]
            {
                new Vector2(rect.xMax - radius, rect.yMin + radius),
                new Vector2(rect.xMax - radius, rect.yMax - radius),
                new Vector2(rect.xMin + radius, rect.yMax - radius),
                new Vector2(rect.xMin + radius, rect.yMin + radius)
            };
            var startAngles = new float[4] { -90f, 0f, 90f, 180f };

            int totalPerimeter = 0;
            for (int c = 0; c < 4; c++)
            {
                Vector2 cc = cornerCenters[c];
                float startDeg = startAngles[c];
                for (int s = 0; s <= segments; s++)
                {
                    float rad = (startDeg + 90f * s / segments) * Mathf.Deg2Rad;
                    Vector2 pos = new Vector2(cc.x + Mathf.Cos(rad) * radius, cc.y + Mathf.Sin(rad) * radius);
                    AddCornerVert(vertexHelper, pos);
                    totalPerimeter++;
                }
            }

            for (int i = 0; i < totalPerimeter; i++)
                vertexHelper.AddTriangle(0, i + 1, (i + 1) % totalPerimeter + 1);
        }

        private void AddCornerVert(VertexHelper vertexHelper, Vector2 pos)
        {
            var vertex = UIVertex.simpleVert;
            vertex.position = pos;
            vertex.color = color;
            vertexHelper.AddVert(vertex);
        }
    }
}
