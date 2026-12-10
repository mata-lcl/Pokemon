using UnityEngine;
using UnityEngine.UI;

namespace Pokemon.CardPack
{
    public sealed class CardEdgeGraphic : MaskableGraphic
    {
        [SerializeField, Min(0.5f), InspectorName("卡牌厚度")] private float thickness = 9f;
        public float HalfThickness => thickness * 0.5f;

        /// <summary>沿卡面圆角轮廓连接前后两层顶点，绘制带亮边的纸芯侧面。</summary>
        /// <param name="mesh">接收卡牌侧边顶点与三角形的网格。</param>
        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            Rect rect = rectTransform.rect;
            const int steps = 8;
            float radius = Mathf.Min(13f, Mathf.Min(rect.width, rect.height) * 0.5f);
            float half = HalfThickness;
            float bevel = Mathf.Min(1.2f, half * 0.4f);
            for (int corner = 0; corner < 4; corner++)
            {
                Vector2 center = new Vector2(corner == 0 || corner == 3 ? rect.xMax - radius : rect.xMin + radius,
                    corner < 2 ? rect.yMax - radius : rect.yMin + radius);
                for (int step = 0; step <= steps; step++)
                {
                    float angle = (corner + step / (float)steps) * Mathf.PI * 0.5f;
                    Vector2 normal = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                    Vector2 outer = center + normal * radius;
                    Vector2 inset = outer - normal * bevel;
                    float light = 0.5f + 0.5f * Vector2.Dot(normal, new Vector2(-0.6f, 0.8f));
                    Color side = Color.Lerp(new Color(.28f, .26f, .34f), new Color(.73f, .70f, .77f), light);
                    Color lip = Color.Lerp(side, Color.white, .65f);
                    mesh.AddVert(new Vector3(inset.x, inset.y, -half), lip, Vector2.zero);
                    mesh.AddVert(new Vector3(outer.x, outer.y, -half + bevel), side, Vector2.zero);
                    mesh.AddVert(new Vector3(outer.x, outer.y, half - bevel), side, Vector2.zero);
                    mesh.AddVert(new Vector3(inset.x, inset.y, half), lip, Vector2.zero);
                }
            }
            for (int start = 0; start < mesh.currentVertCount; start += 4)
            {
                int next = (start + 4) % mesh.currentVertCount;
                for (int band = 0; band < 3; band++)
                {
                    mesh.AddTriangle(start + band, next + band, next + band + 1);
                    mesh.AddTriangle(start + band, next + band + 1, start + band + 1);
                }
            }
        }
    }
}
