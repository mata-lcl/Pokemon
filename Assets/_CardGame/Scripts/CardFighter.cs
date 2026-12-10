using UnityEngine;
using Pokemon.CardPack;

namespace Pokemon.CardGame
{
    public sealed class CardFighter : MonoBehaviour
    {
        [SerializeField, InspectorName("卡牌属性")] private CardStats stats;

        [SerializeField, InspectorName("参战卡面")] private PackCard edition;
        private DrawnPackCard drawnCard;
        public CardStats Stats => edition != null ? edition.Stats : stats;
        public int CurrentHealth { get; private set; }
        public int MaxHealth => Value(CardAttribute.Health);
        public int Attack => Value(CardAttribute.Attack);
        public int Speed => Value(CardAttribute.Speed);

        /// <summary>
        /// 读取参战卡面的最终属性；基础卡使用自身配置。
        /// </summary>
        /// <param name="attribute">战斗所需的属性。</param>
        private int Value(CardAttribute attribute)
        {
            return drawnCard != null ? drawnCard.EffectiveValue(attribute) : Stats.BaseValue(attribute);
        }

        /// <summary>为参战角色绑定已获得的卡牌，沿用该次抽取的词条。</summary>
        /// <param name="card">包含卡面和实得词条的卡牌。</param>
        public void Bind(DrawnPackCard card)
        {
            edition = card.Definition;
            drawnCard = card;
        }

        /// <summary>
        /// 按当前卡牌的最大生命初始化本场战斗的生命值。
        /// </summary>
        public void BeginBattle()
        {
            CurrentHealth = MaxHealth;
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
