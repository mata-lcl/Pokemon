using UnityEngine;

namespace Pokemon.CardGame
{
    public enum CardAttribute
    {
        [InspectorName("生命")] Health, [InspectorName("攻击力")] Attack,
        [InspectorName("防御")] Defense, [InspectorName("速度")] Speed,
        [InspectorName("特防")] SpecialDefense, [InspectorName("特攻")] SpecialAttack
    }

    [CreateAssetMenu(fileName = "CardStats", menuName = "卡牌对战/卡牌属性")]
    public sealed class CardStats : ScriptableObject
    {
        [SerializeField, InspectorName("卡牌名称")] private string cardName;
        [SerializeField, Min(1), InspectorName("最大生命")] private int maxHealth = 100;
        [SerializeField, Min(1), InspectorName("普攻伤害")] private int attack = 30;
        [SerializeField, Min(1), InspectorName("速度")] private int speed = 10;
        [SerializeField, Min(1), InspectorName("防御")] private int defense = 30;
        [SerializeField, Min(1), InspectorName("特攻")] private int specialAttack = 30;
        [SerializeField, Min(1), InspectorName("特防")] private int specialDefense = 30;

        public string CardName => cardName;
        public int MaxHealth => maxHealth;
        public int Attack => attack;
        public int Speed => speed;
        public int Defense => defense;
        public int SpecialAttack => specialAttack;
        public int SpecialDefense => specialDefense;

        /// <summary>
        /// 读取指定属性未经词条修正的基础值。
        /// </summary>
        /// <param name="attribute">要读取的属性。</param>
        public int BaseValue(CardAttribute attribute)
        {
            switch (attribute)
            {
                case CardAttribute.Health: return maxHealth;
                case CardAttribute.Attack: return attack;
                case CardAttribute.Defense: return defense;
                case CardAttribute.Speed: return speed;
                case CardAttribute.SpecialDefense: return specialDefense;
                case CardAttribute.SpecialAttack: return specialAttack;
                default: throw new System.ArgumentOutOfRangeException(nameof(attribute));
            }
        }

        /// <summary>
        /// 返回词条说明使用的属性名称。
        /// </summary>
        /// <param name="attribute">要显示的属性。</param>
        public static string AttributeName(CardAttribute attribute)
        {
            switch (attribute)
            {
                case CardAttribute.Health: return "生命";
                case CardAttribute.Attack: return "攻击力";
                case CardAttribute.Defense: return "防御";
                case CardAttribute.Speed: return "速度";
                case CardAttribute.SpecialDefense: return "特防";
                case CardAttribute.SpecialAttack: return "特攻";
                default: throw new System.ArgumentOutOfRangeException(nameof(attribute));
            }
        }
    }
}
