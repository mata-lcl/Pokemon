using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace Pokemon.CardPack
{
    public sealed class PackCardView : MonoBehaviour
    {
        [SerializeField] private Button flipButton;
        [SerializeField] private GameObject back;
        [SerializeField] private GameObject face;
        [SerializeField] private RectTransform portrait;
        [SerializeField] private Text rarity;
        [SerializeField] private Text title;
        [SerializeField] private Text attributes;
        [SerializeField] private PackRarityGlow revealGlow;
        private Action onRevealed;
        public bool IsSealed => flipButton.interactable && back.activeSelf;

        /// <summary>
        /// 填入本次抽中的卡面并等待玩家翻牌。
        /// </summary>
        /// <param name="card">抽中的卡面。</param>
        /// <param name="grade">展示的稀有度。</param>
        /// <param name="callback">首次翻开时通知开包界面。</param>
        public void Bind(PackCard card, string grade, Action callback)
        {
            Instantiate(card.Artwork, portrait, false);
            rarity.text = grade;
            title.text = card.Stats.CardName + " · " + card.Edition;
            attributes.text = $"生命 {card.Stats.MaxHealth}   攻击 {card.Stats.Attack}   速度 {card.Stats.Speed}";
            onRevealed = callback;
            face.SetActive(false);
            back.SetActive(true);
            flipButton.onClick.AddListener(Reveal);
        }

        /// <summary>
        /// 展示卡面，同一张卡只结算一次翻牌。
        /// </summary>
        public void Reveal()
        {
            if (!IsSealed)
                return;

            flipButton.interactable = false;
            StartCoroutine(PlayReveal());
        }

        /// <summary>
        /// 按品质播放卡牌抬升和翻面，完成后结算本张卡的展示。
        /// </summary>
        private IEnumerator PlayReveal()
        {
            bool collector = rarity.text == PackRarityGlow.Collector;
            bool common = rarity.text == PackRarityGlow.Common;
            float duration = common ? 0.48f : collector ? 1.22f : 0.82f;
            float travel = collector ? 540f : 180f;
            float lift = common ? 9f : collector ? 34f : 21f;
            Vector3 rest = transform.localPosition;
            bool flashed = false;
            for (float time = 0f; time < duration; time += Time.unscaledDeltaTime)
            {
                float t = Mathf.Clamp01(time / duration);
                float turn = Mathf.SmoothStep(0f, 1f, t);
                float angle = travel * turn;
                bool showFace = Mathf.Cos(angle * Mathf.Deg2Rad) < 0f;
                if (face.activeSelf != showFace)
                {
                    face.SetActive(showFace);
                    back.SetActive(!showFace);
                }
                float arc = Mathf.Sin(t * Mathf.PI);
                transform.localPosition = rest + Vector3.up * (lift * arc);
                transform.localScale = Vector3.one * (1f + arc * (collector ? 0.13f : 0.06f));
                transform.localRotation = Quaternion.Euler(-7f * arc, angle - (showFace ? 180f : 0f), 0f);
                if (!flashed && angle >= travel - 90f)
                {
                    flashed = true;
                    StartCoroutine(revealGlow.Flash(rarity.text));
                }
                yield return null;
            }
            face.SetActive(true);
            back.SetActive(false);
            if (!flashed)
                StartCoroutine(revealGlow.Flash(rarity.text));
            transform.SetLocalPositionAndRotation(rest, Quaternion.identity);
            transform.localScale = Vector3.one;
            onRevealed();
        }
    }
}
