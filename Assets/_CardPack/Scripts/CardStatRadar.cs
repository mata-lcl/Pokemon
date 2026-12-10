using Pokemon.CardGame;
using UnityEngine;
using UnityEngine.UI;

namespace Pokemon.CardPack
{
    public sealed class CardStatRadar : MaskableGraphic
    {
        [SerializeField] private Text[] labels;
        private static readonly string[] Names = { "生命", "攻击", "防御", "速度", "特防", "特攻" };
        private readonly float[] levels = new float[6];
        private readonly Vector2[] axes = new Vector2[6];
        public int Total { get; private set; }

        /// <summary>
        /// 将六项卡牌属性同步到雷达图顶点和对应的数值标签。
        /// </summary>
        /// <param name="card">带有基础属性和词条的当前卡面。</param>
        public void Bind(DrawnPackCard card)
        {
            int[] values = new int[levels.Length];
            Total = 0;
            for (int i = 0; i < values.Length; i++)
                values[i] = card.EffectiveValue((CardAttribute)i);
            float scale = Mathf.Max(100, Mathf.Ceil(Mathf.Max(values) / 50f) * 50f);
            for (int i = 0; i < values.Length; i++)
            {
                levels[i] = values[i] / scale;
                labels[i].text = $"{Names[i]} {values[i]}";
                Total += values[i];
            }
            SetVerticesDirty();
        }

        /// <summary>
        /// 绘制六边形刻度、坐标轴和卡牌属性色块。
        /// </summary>
        /// <param name="mesh">当前 UI 的绘制网格。</param>
        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            Rect rect = rectTransform.rect;
            float radius = Mathf.Min(rect.width, rect.height) * 0.48f;
            for (int i = 0; i < axes.Length; i++)
            {
                float angle = i * Mathf.PI / 3f;
                axes[i] = new Vector2(Mathf.Sin(angle), Mathf.Cos(angle)) * radius;
            }
            Color32 grid = new Color32(149, 119, 163, 145);
            Color32 edge = new Color32(202, 69, 131, 255);
            Color32 fill = new Color32(249, 117, 175, 115);
            for (int i = 0; i < axes.Length; i++)
            {
                int j = (i + 1) % axes.Length;
                for (int ring = 1; ring <= 3; ring++)
                    Line(mesh, rect.center + axes[i] * (ring / 3f), rect.center + axes[j] * (ring / 3f), 1f, grid);
                Line(mesh, rect.center, rect.center + axes[i], 0.8f, grid);
            }
            for (int i = 0; i < axes.Length; i++)
            {
                int j = (i + 1) % axes.Length;
                Vector2 a = rect.center + axes[i] * levels[i];
                Vector2 b = rect.center + axes[j] * levels[j];
                int start = mesh.currentVertCount;
                mesh.AddVert(rect.center, fill, Vector2.zero);
                mesh.AddVert(a, fill, Vector2.zero);
                mesh.AddVert(b, fill, Vector2.zero);
                mesh.AddTriangle(start, start + 1, start + 2);
                Line(mesh, a, b, 1.8f, edge);
            }
        }

        /// <summary>
        /// 用矩形绘制一段定宽的线。
        /// </summary>
        /// <param name="mesh">接收线段顶点的网格。</param>
        /// <param name="a">起点。</param>
        /// <param name="b">终点。</param>
        /// <param name="width">线宽。</param>
        /// <param name="tint">线段颜色。</param>
        private static void Line(VertexHelper mesh, Vector2 a, Vector2 b, float width, Color32 tint)
        {
            Vector2 offset = Vector2.Perpendicular(b - a).normalized * (width * 0.5f);
            int start = mesh.currentVertCount;
            mesh.AddVert(a + offset, tint, Vector2.zero);
            mesh.AddVert(b + offset, tint, Vector2.zero);
            mesh.AddVert(b - offset, tint, Vector2.zero);
            mesh.AddVert(a - offset, tint, Vector2.zero);
            mesh.AddTriangle(start, start + 1, start + 2);
            mesh.AddTriangle(start, start + 2, start + 3);
        }
    }
}
