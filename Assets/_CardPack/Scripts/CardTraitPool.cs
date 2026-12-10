using System.Collections.Generic;
using UnityEngine;

namespace Pokemon.CardPack
{
    [CreateAssetMenu(menuName = "卡包/词条池")]
    public sealed class CardTraitPool : ScriptableObject
    {
        [SerializeField, InspectorName("可抽取词条")] private CardTrait[] traits;
        public const int MaxCount = 4;

        /// <summary>读取指定卡牌品质的保底词条数。</summary>
        /// <param name="grade">此次获得的卡牌品质。</param>
        public static int MinimumCount(CardGrade grade)
        {
            switch (grade)
            {
                case CardGrade.N: return 0;
                case CardGrade.R:
                case CardGrade.RR: return 1;
                case CardGrade.SR: return 2;
                case CardGrade.SSR: return 3;
                case CardGrade.UR: return 4;
                default: throw new System.ArgumentOutOfRangeException(nameof(grade));
            }
        }

        /// <summary>为一张新获得的卡牌抽取保底词条，并从剩余词条中无放回补足数量。</summary>
        /// <param name="grade">决定保底数量和保底词条品质的卡牌品质。</param>
        public CardTrait[] Roll(CardGrade grade)
        {
            if (traits == null || traits.Length < MaxCount)
                throw new System.InvalidOperationException($"{name} 词条池至少需要配置四个词条。");

            int minimum = MinimumCount(grade);
            var result = new CardTrait[Random.Range(minimum, MaxCount + 1)];
            var remaining = new List<CardTrait>(traits);
            for (int i = 0; i < result.Length; i++)
            {
                List<CardTrait> candidates = remaining;
                if (i == 0 && minimum > 0)
                {
                    candidates = remaining.FindAll(trait => trait.Grade == grade);
                    if (candidates.Count == 0)
                        throw new System.InvalidOperationException($"{name} 词条池缺少 {grade} 保底词条。");
                }
                result[i] = candidates[Random.Range(0, candidates.Count)];
                remaining.Remove(result[i]);
            }
            return result;
        }
    }
}
