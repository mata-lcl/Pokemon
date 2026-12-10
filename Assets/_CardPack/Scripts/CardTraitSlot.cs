using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Pokemon.CardPack
{
    public sealed class CardTraitSlot : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        [SerializeField] private Image chip;
        [SerializeField] private Text label;
        [SerializeField] private Image gradeBadge;
        [SerializeField] private Text gradeLabel;
        private CardTrait trait;
        private Action<CardTrait> showEffect;
        private bool hovered;

        /// <summary>设置格子名称、品质颜色和悬停时使用的场景效果栏。</summary>
        /// <param name="value">当前格子的词条，空值表示空格。</param>
        /// <param name="prism">UR 天赋使用的渐变底图。</param>
        /// <param name="display">接收要展示的词条，空值表示收起效果栏。</param>
        public void Bind(CardTrait value, Sprite prism, Action<CardTrait> display)
        {
            ClearHover();
            trait = value;
            showEffect = display;
            label.text = value?.Title ?? string.Empty;
            gradeBadge.gameObject.SetActive(value != null);
            if (value != null)
            {
                gradeLabel.text = value.Grade.ToString();
                gradeBadge.color = Color.Lerp(new Color(.13f, .10f, .19f), PackRarityGlow.Tint(value.Grade), .38f);
            }
            chip.raycastTarget = value != null && display != null;
            bool rainbow = value?.Grade == CardGrade.UR;
            chip.overrideSprite = rainbow ? prism : null;
            chip.color = value == null ? new Color(.86f, .83f, .86f, .35f) :
                rainbow ? Color.white : Color.Lerp(Color.white, PackRarityGlow.Tint(value.Grade), .4f);
            label.color = rainbow ? Color.white : new Color(.22f, .18f, .27f);
        }

        /// <summary>指针进入有词条的格子时显示对应效果。</summary>
        /// <param name="eventData">本次进入格子的指针事件。</param>
        public void OnPointerEnter(PointerEventData eventData)
        {
            if (!chip.raycastTarget) return;
            hovered = true;
            chip.CrossFadeColor(new Color(.88f, .85f, .93f), .08f, true, false);
            showEffect(trait);
        }

        /// <summary>指针离开格子时隐藏对应效果。</summary>
        /// <param name="eventData">本次离开格子的指针事件。</param>
        public void OnPointerExit(PointerEventData eventData) => ClearHover();

        /// <summary>换卡或隐藏卡面时清理仍在显示的词条效果。</summary>
        private void OnDisable() => ClearHover();

        /// <summary>清除悬停颜色并通知场景收起效果栏。</summary>
        private void ClearHover()
        {
            if (!hovered) return;
            hovered = false;
            chip.CrossFadeColor(Color.white, 0f, true, false);
            showEffect(null);
        }
    }
}
