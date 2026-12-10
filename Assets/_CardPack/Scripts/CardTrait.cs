using System;
using Pokemon.CardGame;
using UnityEngine;

namespace Pokemon.CardPack
{
    public enum CardGrade { N = -1, R = 0, RR = 1, SR = 2, SSR = 3, UR = 4 }

    [Serializable]
    public sealed class CardTrait
    {
        [SerializeField, InspectorName("词条名称")] private string title;
        [SerializeField, InspectorName("词条品质")] private CardGrade grade;
        [SerializeField, InspectorName("加成属性")] private CardAttribute attribute;
        [SerializeField, Min(0), InspectorName("百分比加成")] private int percent;

        public CardAttribute Attribute => attribute;
        public CardGrade Grade => grade;
        public string Title => title;
        public int Percent => percent;
        public string Description => $"[{grade}]  {title}　{CardStats.AttributeName(attribute)} +{percent}%";
    }
}
