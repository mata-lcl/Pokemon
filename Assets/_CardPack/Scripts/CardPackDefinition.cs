using UnityEngine;

namespace Pokemon.CardPack
{
    [CreateAssetMenu(menuName = "卡包/卡包配置")]
    public sealed class CardPackDefinition : ScriptableObject
    {
        [SerializeField, InspectorName("普通卡池（至少两张不同卡面）")] private PackCard[] commonCards;
        [SerializeField, InspectorName("稀有卡池")] private PackCard[] rareCards;
        [SerializeField, InspectorName("典藏卡池")] private PackCard[] specialCards;
        [SerializeField, Range(0, 100), InspectorName("典藏概率（%）")] private int specialChance = 20;

        /// <summary>
        /// 抽出两张不同的普通卡，再抽一张稀有或典藏卡。
        /// </summary>
        /// <param name="special">第三张是否为典藏卡。</param>
        public PackCard[] Draw(out bool special)
        {
            int first = Random.Range(0, commonCards.Length);
            int second = (first + Random.Range(1, commonCards.Length)) % commonCards.Length;
            special = Random.Range(0, 100) < specialChance;
            PackCard[] pool = special ? specialCards : rareCards;
            return new[] { commonCards[first], commonCards[second], pool[Random.Range(0, pool.Length)] };
        }
    }
}
