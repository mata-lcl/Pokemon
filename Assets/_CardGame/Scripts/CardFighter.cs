using UnityEngine;

namespace Pokemon.CardGame
{
    public sealed class CardFighter : MonoBehaviour
    {
        [SerializeField, InspectorName("卡牌属性")] private CardStats stats;

        public CardStats Stats => stats;
        public int CurrentHealth { get; private set; }

        /// <summary>
        /// 按当前卡牌的最大生命初始化本场战斗的生命值。
        /// </summary>
        public void BeginBattle()
        {
            CurrentHealth = stats.MaxHealth;
        }

        /// <summary>
        /// 结算一次普通攻击的伤害，并让生命耗尽的卡牌退场。
        /// </summary>
        /// <param name="damage">本次普通攻击造成的伤害。</param>
        public void TakeDamage(int damage)
        {
            CurrentHealth = Mathf.Max(0, CurrentHealth - damage);
            if (CurrentHealth == 0)
                gameObject.SetActive(false);
        }
    }
}
