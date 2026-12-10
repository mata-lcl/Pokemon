using UnityEngine;
using System.Linq;

namespace Pokemon.CardPack
{
    [CreateAssetMenu(menuName = "卡包/卡包配置")]
    public sealed class CardPackDefinition : ScriptableObject
    {
        [SerializeField, InspectorName("系列名称")] private string seriesName;
        [SerializeField, InspectorName("包装正面")] private Texture2D cover;
        public string SeriesName => seriesName;
        public Texture2D Cover => cover;
        [SerializeField, InspectorName("基础卡池（至少两张不同卡面）")] private PackCard[] commonCards;
        [SerializeField, InspectorName("进阶卡池")] private PackCard[] rareCards;
        [SerializeField, InspectorName("高阶卡池")] private PackCard[] specialCards;
        [SerializeField, Range(0, 100), InspectorName("进入高阶槽概率（%）")] private int specialChance = 20;
        [SerializeField, InspectorName("UR 卡池")] private PackCard[] ultraCards;
        [SerializeField, Range(0, 100), InspectorName("高阶槽中 UR 占比（%）")] private int ultraShare;
        [SerializeField, InspectorName("共享词条池")] private CardTraitPool traitPool;
        [SerializeField, InspectorName("卡册预制体")] private CardAlbum albumPrefab;
        public CardAlbum AlbumPrefab => albumPrefab;

        /// <summary>按卡池顺序列出本系列的不同卡面，同一资源只占一个图鉴位置。</summary>
        public PackCard[] GetAlbumCards()
        {
            var cards = commonCards.Concat(rareCards).Concat(specialCards).Concat(ultraCards)
                .Where(card => card != null).Distinct();
            return cards.All(card => card.IsPrint) ? cards.OrderBy(card => card.name, System.StringComparer.Ordinal).ToArray() : cards.ToArray();
        }

        /// <summary>
        /// 抽出两张不同的基础卡和一张进阶或高阶卡，统计本包最高品质。
        /// </summary>
        /// <param name="highestGrade">本包实际抽到的最高品质。</param>
        public DrawnPackCard[] Draw(out CardGrade highestGrade)
        {
            int first = Random.Range(0, commonCards.Length);
            int second = (first + Random.Range(1, commonCards.Length)) % commonCards.Length;
            PackCard[] pool = rareCards;
            if (Random.Range(0, 100) < specialChance)
                pool = Random.Range(0, 100) < ultraShare ? ultraCards : specialCards;
            PackCard[] cards = { commonCards[first], commonCards[second], pool[Random.Range(0, pool.Length)] };
            highestGrade = CardGrade.N;
            var results = new DrawnPackCard[cards.Length];
            for (int i = 0; i < cards.Length; i++)
            {
                var card = cards[i];
                results[i] = new DrawnPackCard(card, traitPool.Roll(card.Grade));
                if (card.Grade > highestGrade)
                    highestGrade = card.Grade;
            }
            return results;
        }
    }
}
