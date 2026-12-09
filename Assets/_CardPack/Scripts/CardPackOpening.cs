using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace Pokemon.CardPack
{
    public sealed class CardPackOpening : MonoBehaviour
    {
        [SerializeField] private CardPackDefinition pack;
        [SerializeField] private PackCardView cardPrefab;
        [SerializeField] private Transform cardRow;
        [SerializeField] private GameObject wrapper;
        [SerializeField] private GameObject seriesHeading;
        [SerializeField] private GameObject tearHint;
        [SerializeField] private MeshRenderer packGlow;
        [SerializeField] private HorizontalLayoutGroup cardLayout;
        [SerializeField] private CanvasGroup cardInteraction;
        [SerializeField] private Button openButton;
        [SerializeField] private Button revealAllButton;
        [SerializeField] private Text openLabel;
        private PackCardView[] cards = new PackCardView[0];
        private int remaining;
        private FoilPackView packView;
        private MaterialPropertyBlock mouthLight;

        /// <summary>
        /// 将开包和全部翻开的操作绑定到场景按钮。
        /// </summary>
        private void Awake()
        {
            packView = wrapper.GetComponent<FoilPackView>();
            mouthLight = new MaterialPropertyBlock();
            openButton.onClick.AddListener(OpenPack);
            revealAllButton.onClick.AddListener(RevealAll);
        }

        /// <summary>
        /// 抽取一包新卡并将卡背依次摆入展示区。
        /// </summary>
        private void OpenPack()
        {
            openButton.gameObject.SetActive(false);
            foreach (PackCardView card in cards)
            {
                card.gameObject.SetActive(false);
                Destroy(card.gameObject);
            }

            wrapper.SetActive(true);
            seriesHeading.SetActive(false);
            tearHint.SetActive(true);
            StartCoroutine(PlayOpening());
        }

        /// <summary>
        /// 撕开卡包后抽卡，待所有卡背就位后再允许翻牌。
        /// </summary>
        private IEnumerator PlayOpening()
        {
            PackCard[] draw = pack.Draw(out bool special);
            string highestGrade = special ? PackRarityGlow.Collector : PackRarityGlow.Rare;
            mouthLight.SetFloat("_Collector", special ? 1f : 0f);
            mouthLight.SetFloat("_Release", 0f);
            Coroutine tear = StartCoroutine(packView.TearOpen());
            float lastProgress = -1f;
            float lastDirection = 0f;
            while (!packView.IsOpen)
            {
                float p = packView.TearProgress;
                float direction = packView.TearDirection;
                if (p != lastProgress || direction != lastDirection)
                {
                    mouthLight.SetFloat("_Open", p);
                    mouthLight.SetFloat("_Direction", direction);
                    packGlow.SetPropertyBlock(mouthLight);
                    packGlow.enabled = p > 0f;
                    lastProgress = p;
                    lastDirection = direction;
                }
                yield return null;
            }
            tearHint.SetActive(false);
            StartCoroutine(ReleaseMouthLight());
            yield return tear;
            cards = new PackCardView[draw.Length];
            remaining = cards.Length;
            cardInteraction.interactable = false;
            cardInteraction.blocksRaycasts = false;

            for (int i = 0; i < cards.Length; i++)
            {
                string grade = i < 2 ? PackRarityGlow.Common : highestGrade;
                cards[i] = Instantiate(cardPrefab, cardRow, false);
                cards[i].Bind(draw[i], grade, OnCardRevealed);
            }

            yield return DealCards();
            wrapper.SetActive(false);
            seriesHeading.SetActive(true);
            cardInteraction.interactable = true;
            cardInteraction.blocksRaycasts = true;
            revealAllButton.gameObject.SetActive(true);
        }

        /// <summary>
        /// 封口完全打开时让袋中透出的光升高，再随空袋退场渐隐。
        /// </summary>
        private IEnumerator ReleaseMouthLight()
        {
            mouthLight.SetFloat("_Open", 1f);
            packGlow.enabled = true;
            const float duration = 0.67f;
            for (float elapsed = 0f; elapsed < duration; elapsed += Time.unscaledDeltaTime)
            {
                mouthLight.SetFloat("_Release", elapsed / duration);
                packGlow.SetPropertyBlock(mouthLight);
                yield return null;
            }
            packGlow.enabled = false;
        }

        /// <summary>
        /// 从袋口依次弹出卡背，并将它们展开到布局组件指定的位置。
        /// </summary>
        private IEnumerator DealCards()
        {
            LayoutRebuilder.ForceRebuildLayoutImmediate((RectTransform)cardRow);
            Vector3[] slots = new Vector3[cards.Length];
            for (int i = 0; i < cards.Length; i++)
                slots[i] = cards[i].transform.localPosition;

            cardLayout.enabled = false;
            Vector3 origin = cardRow.InverseTransformPoint(wrapper.transform.position) + Vector3.up * 95f;
            const float travel = 0.48f;
            const float stagger = 0.10f;
            float duration = travel + stagger * (cards.Length - 1);
            for (float time = 0f; time < duration; time += Time.unscaledDeltaTime)
            {
                packView.DropWrapper(Mathf.SmoothStep(0f, 1f, time / travel));
                for (int i = 0; i < cards.Length; i++)
                {
                    float t = Mathf.SmoothStep(0f, 1f, (time - stagger * i) / travel);
                    Transform card = cards[i].transform;
                    card.localPosition = Vector3.Lerp(origin, slots[i], t) + Vector3.up * (52f * Mathf.Sin(t * Mathf.PI));
                    card.localScale = Vector3.one * t;
                    card.localRotation = Quaternion.AngleAxis((i - (cards.Length - 1) * 0.5f) * 12f * (1f - t), Vector3.forward);
                }
                yield return null;
            }
            for (int i = 0; i < cards.Length; i++)
            {
                cards[i].transform.SetLocalPositionAndRotation(slots[i], Quaternion.identity);
                cards[i].transform.localScale = Vector3.one;
            }
            cardLayout.enabled = true;
        }

        /// <summary>
        /// 翻开本包尚未展示的全部卡牌。
        /// </summary>
        private void RevealAll()
        {
            revealAllButton.gameObject.SetActive(false);
            StartCoroutine(RevealInOrder());
        }

        /// <summary>
        /// 依次触发剩余卡牌的翻转，让每张卡的亮相略微错开。
        /// </summary>
        private IEnumerator RevealInOrder()
        {
            foreach (PackCardView card in cards)
            {
                if (!card.IsSealed)
                    continue;
                card.Reveal();
                yield return new WaitForSecondsRealtime(0.16f);
            }
        }

        /// <summary>
        /// 最后一张卡翻开后允许继续开包。
        /// </summary>
        private void OnCardRevealed()
        {
            remaining--;
            if (remaining == 0)
            {
                revealAllButton.gameObject.SetActive(false);
                openLabel.text = "再开一包";
                openButton.gameObject.SetActive(true);
            }
        }
    }
}
