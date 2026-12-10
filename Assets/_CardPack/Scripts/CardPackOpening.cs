using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace Pokemon.CardPack
{
    public sealed class CardPackOpening : MonoBehaviour
    {
        [SerializeField] private CardPackDefinition pack;
        [SerializeField] private CardPackDefinition otherPack;
        [SerializeField] private Button seriesButton;
        [SerializeField] private Text seriesButtonLabel;
        [SerializeField] private Text seriesTitle;
        [SerializeField] private MeshRenderer wrapperRenderer;
        [SerializeField] private PackCardView cardPrefab;
        private CardAlbum album;
        [SerializeField] private Transform cardRow;
        [SerializeField] private GameObject wrapper;
        [SerializeField] private GameObject seriesHeading;
        [SerializeField] private GameObject tearHint;
        [SerializeField] private MeshRenderer packGlow;
        [SerializeField] private HorizontalLayoutGroup cardLayout;
        [SerializeField] private CanvasGroup cardInteraction;
        [SerializeField] private Button openButton;
        [SerializeField] private Button nextButton;
        [SerializeField] private Text openLabel;
        [SerializeField] private CanvasScaler canvasScaler;
        [SerializeField] private Image background;
        [SerializeField] private GameObject traitEffectBar;
        [SerializeField] private Text traitEffectText;
        private Vector2 packResolution;
        private DrawnPackCard[] draw;
        private PackCardView currentCard;
        private int cardIndex;
        private int lastRevealedIndex;
        private bool canBrowse;
        private FoilPackView packView;
        private MaterialPropertyBlock mouthLight;

        /// <summary>
        /// 将开包和全部翻开的操作绑定到场景按钮。
        /// </summary>
        private void Awake()
        {
            packView = wrapper.GetComponent<FoilPackView>();
            album = Instantiate(pack.AlbumPrefab, canvasScaler.transform, false);
            album.Initialize(pack, cardPrefab, openButton.transform.parent.gameObject, canvasScaler);
            packResolution = canvasScaler.referenceResolution;
            mouthLight = new MaterialPropertyBlock();
            openButton.onClick.AddListener(OpenPack);
            nextButton.onClick.AddListener(ShowNextCard);
            seriesButton.onClick.AddListener(SwitchSeries);
            ShowSeries();
        }

        /// <summary>切换至另一系列，并在开新包之前更新卡册与包装。</summary>
        private void SwitchSeries()
        {
            (pack, otherPack) = (otherPack, pack);
            album.SetPack(pack);
            if (currentCard != null)
                RemoveCurrentCard();
            canBrowse = false;
            ShowTraitEffect(null);
            canvasScaler.referenceResolution = packResolution;
            wrapper.SetActive(true);
            seriesHeading.SetActive(true);
            openLabel.text = "开启卡包";
            ShowSeries();
        }

        /// <summary>将当前系列的名称和封面应用到展示中的卡包。</summary>
        private void ShowSeries()
        {
            seriesTitle.text = pack.SeriesName;
            seriesButtonLabel.text = "切换至" + otherPack.SeriesName;
            var cover = new MaterialPropertyBlock();
            cover.SetTexture("_MainTex", pack.Cover);
            wrapperRenderer.SetPropertyBlock(cover, 0);
        }

        /// <summary>
        /// 抽取一包新卡并将卡背依次摆入展示区。
        /// </summary>
        private void OpenPack()
        {
            canBrowse = false;
            lastRevealedIndex = -1;
            album.SetAvailable(false);
            seriesButton.gameObject.SetActive(false);
            openButton.gameObject.SetActive(false);
            canvasScaler.referenceResolution = packResolution;
            if (background != null)
                background.enabled = false;
            if (currentCard != null)
                RemoveCurrentCard();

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
            draw = pack.Draw(out CardGrade highestGrade);
            mouthLight.SetColor("_GradeColor", PackRarityGlow.Tint(highestGrade));
            mouthLight.SetFloat("_GradeStrength", Mathf.Clamp01((int)highestGrade / 4f));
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
            album.RecordPack(draw);
            tearHint.SetActive(false);
            StartCoroutine(ReleaseMouthLight());
            yield return tear;
            cardIndex = 0;
            cardInteraction.interactable = false;
            cardInteraction.blocksRaycasts = false;

            CreateCurrentCard();
            yield return DealCards();
            wrapper.SetActive(false);
            if (background != null)
                background.enabled = true;
            canvasScaler.referenceResolution = new Vector2(cardPrefab.CardSize.x + 40f, 600f);
            cardInteraction.interactable = true;
            cardInteraction.blocksRaycasts = true;
            currentCard.Reveal();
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
            Transform card = currentCard.transform;
            Vector3 target = card.localPosition;
            cardLayout.enabled = false;
            Vector3 origin = cardRow.InverseTransformPoint(wrapper.transform.position) + Vector3.up * 95f;
            const float travel = 0.48f;
            for (float time = 0f; time < travel; time += Time.unscaledDeltaTime)
            {
                float t = Mathf.SmoothStep(0f, 1f, time / travel);
                packView.DropWrapper(t);
                card.localPosition = Vector3.Lerp(origin, target, t) + Vector3.up * (52f * Mathf.Sin(t * Mathf.PI));
                card.localScale = Vector3.one * t;
                yield return null;
            }
            card.localPosition = target;
            card.localScale = Vector3.one;
            cardLayout.enabled = true;
        }

        /// <summary>
        /// 生成当前序号的卡牌，并绑定本次抽取的卡面与展示数据。
        /// </summary>
        private void CreateCurrentCard()
        {
            currentCard = Instantiate(cardPrefab, cardRow, false);
            currentCard.Bind(draw[cardIndex], OnCardRevealed, ShowTraitEffect);
            currentCard.PageRequested += BrowseCard;
            currentCard.SetSequence(cardIndex + 1, draw.Length);
            LayoutRebuilder.ForceRebuildLayoutImmediate((RectTransform)cardRow);
        }

        /// <summary>在卡牌与翻页按钮之间显示当前悬停词条的效果。</summary>
        /// <param name="trait">指针下方的词条，空值表示隐藏效果栏。</param>
        private void ShowTraitEffect(CardTrait trait)
        {
            traitEffectBar.SetActive(trait != null);
            traitEffectText.text = trait?.Description ?? string.Empty;
        }

        /// <summary>
        /// 移走已读的卡面，释放它的插画和展示组件。
        /// </summary>
        private void RemoveCurrentCard()
        {
            currentCard.gameObject.SetActive(false);
            Destroy(currentCard.gameObject);
        }

        /// <summary>
        /// 玩家确认后翻开本包的下一张卡。
        /// </summary>
        private void ShowNextCard()
        {
            BrowseCard(1);
        }

        /// <summary>在本包抽取结果中按方向切换卡牌，仅对首次查看的卡播放翻牌动画。</summary>
        /// <param name="direction">向后翻页为一，向前翻页为负一。</param>
        private void BrowseCard(int direction)
        {
            int targetIndex = cardIndex + direction;
            if (!canBrowse || targetIndex < 0 || targetIndex >= draw.Length)
                return;
            canBrowse = false;
            nextButton.gameObject.SetActive(false);
            seriesButton.gameObject.SetActive(false);
            album.SetAvailable(false);
            openButton.gameObject.SetActive(false);
            RemoveCurrentCard();
            cardIndex = targetIndex;
            CreateCurrentCard();
            if (cardIndex <= lastRevealedIndex)
                currentCard.ShowRevealed();
            else
                currentCard.Reveal();
        }

        /// <summary>
        /// 最后一张卡翻开后允许继续开包。
        /// </summary>
        private void OnCardRevealed()
        {
            canBrowse = true;
            album.SetAvailable(true);
            lastRevealedIndex = Mathf.Max(lastRevealedIndex, cardIndex);
            if (cardIndex == draw.Length - 1)
            {
                seriesButton.gameObject.SetActive(true);
                openLabel.text = "再开一包";
                openButton.gameObject.SetActive(true);
            }
            else
                nextButton.gameObject.SetActive(true);
        }
    }
}
