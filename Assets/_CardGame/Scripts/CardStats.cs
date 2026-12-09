using UnityEngine;

namespace Pokemon.CardGame
{
    [CreateAssetMenu(fileName = "CardStats", menuName = "卡牌对战/卡牌属性")]
    public sealed class CardStats : ScriptableObject
    {
        [SerializeField, InspectorName("卡牌名称")] private string cardName;
        [SerializeField, Min(1), InspectorName("最大生命")] private int maxHealth = 100;
        [SerializeField, Min(1), InspectorName("普攻伤害")] private int attack = 30;
        [SerializeField, Min(1), InspectorName("速度")] private int speed = 10;

        public string CardName => cardName;
        public int MaxHealth => maxHealth;
        public int Attack => attack;
        public int Speed => speed;
    }
}
