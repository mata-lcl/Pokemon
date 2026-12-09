using Pokemon.CardGame;
using UnityEngine;

namespace Pokemon.CardPack
{
    [CreateAssetMenu(menuName = "卡包/卡面")]
    public sealed class PackCard : ScriptableObject
    {
        [SerializeField, InspectorName("对战卡牌")] private CardStats stats;
        [SerializeField, InspectorName("卡面标题")] private string edition;
        [SerializeField, InspectorName("插画预制体")] private RectTransform artwork;

        public CardStats Stats => stats;
        public string Edition => edition;
        public RectTransform Artwork => artwork;
    }
}
