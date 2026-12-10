using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace Pokemon.CardPack
{
    public sealed class PackRarityGlow : MaskableGraphic
    {
        private int rayCount;
        private float phase;

        /// <summary>
        /// 按实际抽出的品质播放一次由中心向外扩散的光晕和光束。
        /// </summary>
        /// <param name="grade">本次抽取的品质名称。</param>
        public IEnumerator Flash(CardGrade grade)
        {
            SetGrade(grade);
            enabled = true;
            const float duration = 0.65f;
            for (float time = 0f; time < duration; time += Time.unscaledDeltaTime)
            {
                phase = Mathf.Clamp01(time / duration);
                SetVerticesDirty();
                yield return null;
            }
            enabled = false;
        }

        /// <summary>
        /// 在拖动的裂口处绘制随撕开进度增强的光。
        /// </summary>
        /// <param name="progress">当前撕开比例。</param>
        /// <param name="grade">决定裂口颜色的品质。</param>
        public void ShowSeam(float progress, CardGrade grade)
        {
            SetGrade(grade);
            phase = progress * 0.42f;
            enabled = progress > 0f;
            SetVerticesDirty();
        }

        /// <summary>
        /// 使用卡牌品质选择光色和光束数量。
        /// </summary>
        /// <param name="grade">卡牌品质。</param>
        private void SetGrade(CardGrade grade)
        {
            rayCount = 6 + 3 * (int)grade;
            color = Tint(grade);
        }

        /// <summary>
        /// 读取袋口、卡牌标识和翻面光效共用的品质颜色。
        /// </summary>
        /// <param name="grade">本次展示的品质。</param>
        public static Color Tint(CardGrade grade)
        {
            switch (grade)
            {
                case CardGrade.N: return new Color(0.66f, 0.67f, 0.68f);
                case CardGrade.R: return new Color(0.83f, 0.9f, 0.94f);
                case CardGrade.RR: return new Color(0.30f, 0.84f, 0.65f);
                case CardGrade.SR: return new Color(0.29f, 0.72f, 1f);
                case CardGrade.SSR: return new Color(0.77f, 0.50f, 1f);
                case CardGrade.UR: return new Color(1f, 0.67f, 0.19f);
                default: throw new System.ArgumentOutOfRangeException(nameof(grade));
            }
        }

        /// <summary>
        /// 将渐隐的光晕与放射状光束绘制在当前 UI 矩形内。
        /// </summary>
        /// <param name="mesh">接收光效顶点和三角形的 UI 网格。</param>
        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            Rect rect = rectTransform.rect;
            Vector2 radius = rect.size * (0.30f + 0.20f * Mathf.Sin(phase * Mathf.PI * 0.5f));
            float alpha = Mathf.Min(1f, phase * 10f) * (1f - phase * phase);
            Color core = Color.Lerp(color, Color.white, 0.65f);
            core.a = alpha;
            Color middle = color;
            middle.a = alpha * 0.65f;
            Color edge = color;
            edge.a = 0f;
            mesh.AddVert(rect.center, core, Vector2.zero);
            const int segments = 64;
            for (int i = 0; i <= segments; i++)
            {
                float angle = i * 2f * Mathf.PI / segments;
                Vector2 spoke = Vector2.Scale(radius, new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)));
                int inner = mesh.currentVertCount;
                mesh.AddVert(rect.center + spoke * 0.32f, middle, Vector2.zero);
                mesh.AddVert(rect.center + spoke * 0.82f, edge, Vector2.zero);
                if (i == 0)
                    continue;
                mesh.AddTriangle(0, inner - 2, inner);
                mesh.AddTriangle(inner - 2, inner - 1, inner);
                mesh.AddTriangle(inner, inner - 1, inner + 1);
            }
            for (int i = 0; i < rayCount; i++)
            {
                float angle = i * 2f * Mathf.PI / rayCount + phase * 0.18f;
                Vector2 dir = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                Vector2 side = new Vector2(-dir.y, dir.x) * 0.055f;
                Vector2 tip = dir * (i % 2 == 0 ? 1f : 0.76f);
                int start = mesh.currentVertCount;
                mesh.AddVert(rect.center + Vector2.Scale(radius, dir * 0.18f + side), middle, Vector2.zero);
                mesh.AddVert(rect.center + Vector2.Scale(radius, tip), edge, Vector2.zero);
                mesh.AddVert(rect.center + Vector2.Scale(radius, dir * 0.18f - side), middle, Vector2.zero);
                mesh.AddTriangle(start, start + 1, start + 2);
            }
        }
    }
}
