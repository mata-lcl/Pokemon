using System;
using System.Collections;
using Spine.Unity;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Pokemon.CardPack
{
    public sealed class PackCardView : MonoBehaviour, IPointerClickHandler, IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        [SerializeField] private Button flipButton;
        [SerializeField] private CardEdgeGraphic edge;
        [SerializeField] private GameObject back;
        [SerializeField] private GameObject face;
        [SerializeField] private Image faceImage;
        [SerializeField] private Material rainbowFoil;
        [SerializeField] private Material goldFoil;
        [SerializeField] private RawImage foilSurface;
        [SerializeField] private Material foilSurfaceTemplate;
        private Material foilInstance;
        private static readonly int FoilTilt = Shader.PropertyToID("_Tilt");
        [SerializeField] private RectTransform portrait;
        [SerializeField] private RectTransform subjectLayer;
        [SerializeField] private Material spineMaterial;
        [SerializeField] private SkeletonGraphic spineGraphic;
        [SerializeField] private Image backgroundImage;
        [SerializeField] private RectTransform artWindow;
        [SerializeField] private CanvasGroup artOpacity;
        [SerializeField] private Image illustrationImage;
        [SerializeField] private RawImage fullArtScenery;
        [SerializeField] private Sprite fullArtFrame;
        [SerializeField] private GameObject details;
        [SerializeField] private GameObject fullArtCaption;
        [SerializeField] private Text captionName;
        [SerializeField] private Text captionGrade;
        [SerializeField] private Text rarity;
        [SerializeField] private Text title;
        [SerializeField] private Text editionLabel;
        [SerializeField] private Text totalLabel;
        [SerializeField] private GameObject totalCaption;
        [SerializeField] private Text attributes;
        [SerializeField] private CardTraitSlot[] traitSlots;
        [SerializeField] private CanvasGroup traitInteraction;
        [SerializeField] private Sprite rainbowTalentChip;
        [SerializeField] private PackRarityGlow revealGlow;
        [SerializeField] private CardStatRadar radar;
        [SerializeField] private Text sequenceLabel;
        private Action onRevealed;
        public event Action<int> PageRequested;
        private int? dragPointer;
        private Vector2 dragStart;
        private Vector2 startAngles;
        private Vector2 viewAngles;
        private float dragStartedAt;
        private float furthestDrag;
        private CardGrade grade;
        private bool fullArt;
        private bool printed;
        private static readonly Vector2 FrontAngles = new Vector2(7f, 195f);
        public bool IsSealed => flipButton.interactable && back.activeSelf;
        public Vector2 CardSize => ((RectTransform)transform).rect.size;
        public bool HasTemplateArtwork => illustrationImage.sprite != null || spineGraphic.skeletonDataAsset != null || portrait.childCount > 0;

        /// <summary>轻点已揭示的全幅卡正面时展开或收起详情。</summary>
        /// <param name="eventData">提供点击位置、按键和事件相机。</param>
        public void OnPointerClick(PointerEventData eventData)
        {
            if (eventData.button == PointerEventData.InputButton.Left && !eventData.dragging &&
                traitInteraction.blocksRaycasts && fullArt && ContainsFacePoint(eventData.position, eventData.pressEventCamera))
                SetDetailsVisible(!details.activeSelf);
        }

        /// <summary>判断屏幕坐标是否落在当前可见的卡牌正面。</summary>
        /// <param name="point">相对于渲染目标的屏幕坐标。</param>
        /// <param name="camera">用于投影的相机，覆盖模式画布传空值。</param>
        public bool ContainsFacePoint(Vector2 point, Camera camera)
        {
            return face.activeSelf && RectTransformUtility.RectangleContainsScreenPoint((RectTransform)face.transform, point, camera);
        }

        /// <summary>切换全幅插画的详情底板、信息层和简洁铭牌。</summary>
        /// <param name="visible">是否显示完整详情。</param>
        public void SetDetailsVisible(bool visible)
        {
            bool show = !fullArt || visible;
            faceImage.enabled = show;
            details.SetActive(show);
            fullArtCaption.SetActive(!show && !printed);
            if (printed)
            {
                var layer = foilSurface.rectTransform;
                layer.localScale = Vector3.one * (show ? artWindow.rect.height / CardSize.y : 1f);
                layer.anchoredPosition = show ? artWindow.anchoredPosition : Vector2.zero;
            }
        }

        /// <summary>记录开始查看卡面时的指针和画布坐标。</summary>
        /// <param name="eventData">触摸或鼠标拖动事件。</param>
        public void OnBeginDrag(PointerEventData eventData)
        {
            if (!traitInteraction.blocksRaycasts || dragPointer.HasValue ||
                eventData.button != PointerEventData.InputButton.Left)
                return;
            if (RectTransformUtility.ScreenPointToLocalPointInRectangle((RectTransform)transform.parent,
                eventData.pressPosition, eventData.pressEventCamera, out dragStart))
            {
                dragPointer = eventData.pointerId;
                eventData.eligibleForClick = false;
                startAngles = viewAngles;
                dragStartedAt = Time.unscaledTime;
                furthestDrag = 0f;
            }
        }

        /// <summary>根据拖动距离倾斜卡面，方便查看厚度和插画。</summary>
        /// <param name="eventData">当前指针位置。</param>
        public void OnDrag(PointerEventData eventData)
        {
            if (dragPointer != eventData.pointerId) return;
            UpdateInspection(DragOffset(eventData));
        }

        /// <summary>松手后保留查看角度，仅将快速短横滑用于翻页。</summary>
        /// <param name="eventData">松开手指或鼠标时的事件。</param>
        public void OnEndDrag(PointerEventData eventData)
        {
            if (dragPointer != eventData.pointerId) return;
            dragPointer = null;
            Vector2 delta = DragOffset(eventData);
            UpdateInspection(delta);
            float width = edge.rectTransform.rect.width;
            if (Time.unscaledTime - dragStartedAt <= .25f && furthestDrag <= width * .32f &&
                Mathf.Abs(delta.x) >= width * .18f && Mathf.Abs(delta.x) > 2f * Mathf.Abs(delta.y))
            {
                SetViewAngles(startAngles);
                PageRequested?.Invoke(delta.x < 0f ? 1 : -1);
            }
        }

        /// <summary>将相对于按下点的拖动换算为连续的水平旋转和俯仰。</summary>
        /// <param name="delta">从本次起点移动的画布距离。</param>
        private void UpdateInspection(Vector2 delta)
        {
            Rect bounds = edge.rectTransform.rect;
            furthestDrag = Mathf.Max(furthestDrag, delta.magnitude);
            SetViewAngles(new Vector2(Mathf.Clamp(startAngles.x - delta.y * 180f / bounds.height, -75f, 75f),
                Mathf.Repeat(startAngles.y + delta.x * 360f / bounds.width, 360f)));
        }

        /// <summary>转动带厚度的卡体，显示朝向玩家的一面。</summary>
        /// <param name="angles">卡体的俯仰角和水平角，单位为度。</param>
        private void SetViewAngles(Vector2 angles)
        {
            viewAngles = angles;
            Quaternion rotation = Quaternion.Euler(angles.x, angles.y, 0f);
            RotateBody(rotation);
            bool showFace = (rotation * Vector3.forward).z < 0f;
            face.SetActive(showFace);
            back.SetActive(!showFace);
        }

        /// <summary>旋转卡体，并把观察方向换算到卡面坐标供箔层计算反射。</summary>
        /// <param name="rotation">卡体相对画布的旋转。</param>
        private void RotateBody(Quaternion rotation)
        {
            edge.rectTransform.localRotation = rotation;
            if (foilInstance != null)
            {
                Vector3 view = Quaternion.Inverse(rotation * face.transform.localRotation) * Vector3.back;
                foilInstance.SetVector(FoilTilt, new Vector4(view.x, view.y, 0f, 0f));
            }
        }

        /// <summary>在固定的父画布平面上计算拖动距离，避免卡面倾斜影响手势。</summary>
        /// <param name="eventData">提供屏幕位置和输入相机的事件。</param>
        private Vector2 DragOffset(PointerEventData eventData)
        {
            return RectTransformUtility.ScreenPointToLocalPointInRectangle((RectTransform)transform.parent,
                eventData.position, eventData.pressEventCamera, out Vector2 point) ? point - dragStart : Vector2.zero;
        }

        /// <summary>
        /// 填入本次抽中的卡面并等待玩家翻牌。
        /// </summary>
        /// <param name="card">抽中的卡面。</param>
        /// <param name="callback">首次翻开时通知开包界面。</param>
        /// <param name="showEffect">接收鼠标悬停词条的卡外效果栏回调。</param>
        public void Bind(DrawnPackCard card, Action callback, Action<CardTrait> showEffect = null)
        {
            PopulateFace(card, showEffect);
            traitInteraction.blocksRaycasts = false;
            RotateBody(Quaternion.identity);
            onRevealed = callback;
            face.SetActive(false);
            back.SetActive(true);
            flipButton.onClick.AddListener(Reveal);
        }

        /// <summary>
        /// 在制作工具中展示配置对应的卡面。
        /// </summary>
        /// <param name="card">需要预览的卡牌配置。</param>
        public void ShowPreview(PackCard card)
        {
            PopulateFace(new DrawnPackCard(card, Array.Empty<CardTrait>()), null);
            attributes.text = "获得时随机抽取";
            SetViewAngles(FrontAngles);
        }

        /// <summary>在制作工具中转动已生成的卡面，直接预览不同角度的反光。</summary>
        /// <param name="yaw">相对于默认正面的水平角度。</param>
        public void SetPreviewTilt(float yaw) => SetViewAngles(FrontAngles + Vector2.up * yaw);

        /// <summary>
        /// 为当前卡牌设置纸张、箔光、插画和属性信息。
        /// </summary>
        /// <param name="card">决定外观和属性的卡牌配置。</param>
        /// <param name="showEffect">用于显示词条效果的场景回调。</param>
        private void PopulateFace(DrawnPackCard card, Action<CardTrait> showEffect)
        {
            PackCard definition = card.Definition;
            grade = definition.Grade;
            printed = definition.IsPrint;
            fullArt = definition.ArtLayout == CardArtLayout.Full;
            if (!printed && definition.Finish == CardFinish.Rainbow)
                faceImage.material = rainbowFoil;
            else if (!printed && definition.Finish == CardFinish.Gold)
                faceImage.material = goldFoil;
            else
                faceImage.material = null;
            if (printed)
            {
                artWindow.gameObject.SetActive(false);
                foilInstance = new Material(definition.PrintMaterial) { hideFlags = HideFlags.HideAndDontSave };
                foilInstance.SetFloat("_Energy", (float)definition.PrintEnergy);
                foilInstance.SetFloat("_StampLeft", definition.StampOnLeft ? 1f : 0f);
                foilInstance.SetFloat("_PrintNumber", definition.PrintNumber);
                foilSurface.texture = definition.PrintFace.texture;
                foilSurface.material = foilInstance;
                foilSurface.color = Color.white;
                foilSurface.enabled = true;
            }
            else
            {
                SetIllustration(definition);
                SetFoilSurface(definition);
            }
            rarity.text = grade.ToString();
            rarity.color = grade >= CardGrade.SSR ? Color.white : Color.Lerp(Color.white, PackRarityGlow.Tint(grade), 0.45f);
            title.text = definition.DisplayName;
            if (fullArt)
            {
                captionName.text = title.text;
                captionGrade.text = rarity.text;
                captionGrade.color = Color.Lerp(Color.white, PackRarityGlow.Tint(grade), .5f);
            }
            SetDetailsVisible(false);
            editionLabel.text = definition.Edition;
            face.transform.localPosition = Vector3.forward * edge.HalfThickness;
            back.transform.localPosition = Vector3.back * edge.HalfThickness;
            attributes.text = card.Effects.Count == 0 ? "无天赋" : string.Empty;
            for (int i = 0; i < traitSlots.Length; i++)
                traitSlots[i].Bind(i < card.Effects.Count ? card.Effects[i] : null, rainbowTalentChip, showEffect);
            bool hasStats = definition.Stats != null;
            radar.gameObject.SetActive(hasStats);
            totalLabel.gameObject.SetActive(hasStats);
            totalCaption.SetActive(hasStats);
            if (hasStats)
            {
                radar.Bind(card);
                totalLabel.text = radar.Total.ToString();
            }
        }

        /// <summary>为有箔光的卡面配置独立反射层，复用插图窗口的真实尺寸。</summary>
        /// <param name="card">提供工艺、布局和卡体透明度的卡牌。</param>
        private void SetFoilSurface(PackCard card)
        {
            foilSurface.enabled = card.Finish != CardFinish.None;
            if (!foilSurface.enabled) return;
            if (foilInstance == null)
                foilInstance = new Material(foilSurfaceTemplate) { hideFlags = HideFlags.HideAndDontSave };
            foilInstance.SetFloat("_Finish", (float)card.Finish);
            foilInstance.SetVector("_CardSize", CardSize);
            foilInstance.SetFloat("_FullArt", card.ArtLayout == CardArtLayout.Full ? 1f : 0f);
            foilInstance.SetVector("_ArtRect", new Vector4(artWindow.anchoredPosition.x, artWindow.anchoredPosition.y,
                artWindow.rect.width * .5f, artWindow.rect.height * .5f));
            foilSurface.material = foilInstance;
            foilSurface.color = new Color(1f, 1f, 1f, card.Stock == CardStock.Transparent ? .68f : 1f);
        }

        /// <summary>释放本张卡在开包或编辑器预览中创建的材质。</summary>
        private void OnDestroy()
        {
            if (foilInstance == null) return;
            if (UnityEngine.Application.isPlaying) Destroy(foilInstance);
            else DestroyImmediate(foilInstance);
        }

        /// <summary>
        /// 将静态或动态插画排入画框，或铺在整张卡牌的信息层下方。
        /// </summary>
        /// <param name="card">提供布局、插图和卡体透明度的配置。</param>
        private void SetIllustration(PackCard card)
        {
            bool full = card.ArtLayout == CardArtLayout.Full;
            if (full)
            {
                artWindow.SetAsFirstSibling();
                artWindow.anchoredPosition = Vector2.zero;
                artWindow.sizeDelta = faceImage.rectTransform.rect.size;
                faceImage.sprite = fullArtFrame;
            }

            bool transparent = card.Stock == CardStock.Transparent;
            float paperAlpha = full ? 0.84f : 0.48f;
            faceImage.color = new Color(1f, 1f, 1f, transparent ? paperAlpha : 1f);
            artOpacity.alpha = transparent && full ? 0.75f : 1f;
            bool useSpine = card.IllustrationSource == CardIllustrationSource.Spine;
            if (card.BackgroundSprite != null)
                backgroundImage.sprite = card.BackgroundSprite;
            backgroundImage.enabled = backgroundImage.sprite != null;
            if (backgroundImage.enabled)
                FitArtSprite(backgroundImage, 1f);
            bool template = card.IllustrationSource == CardIllustrationSource.Template;
            bool hasSprite = template ? illustrationImage.sprite != null : !useSpine && card.Illustration != null;
            fullArtScenery.enabled = !backgroundImage.enabled && full && !hasSprite;
            fullArtScenery.color = new Color(1f, 1f, 1f, transparent ? 0.43f : 1f);
            if (template)
            {
                illustrationImage.gameObject.SetActive(hasSprite);
                illustrationImage.enabled = hasSprite;
                spineGraphic.gameObject.SetActive(spineGraphic.skeletonDataAsset != null);
                subjectLayer.localScale *= card.IllustrationScale;
                subjectLayer.anchoredPosition += card.IllustrationOffset;
                return;
            }
            spineGraphic.gameObject.SetActive(useSpine);
            illustrationImage.gameObject.SetActive(hasSprite);
            portrait.gameObject.SetActive(!useSpine && !hasSprite);
            if (useSpine)
                CreateSpineIllustration(card, full);
            else if (hasSprite)
            {
                illustrationImage.enabled = true;
                illustrationImage.sprite = card.Illustration;
                FitArtSprite(illustrationImage, card.IllustrationScale);
                illustrationImage.rectTransform.anchoredPosition = card.IllustrationOffset;
            }
            else
            {
                foreach (Transform templateArt in portrait)
                    templateArt.gameObject.SetActive(false);
                RectTransform art = Instantiate(card.Artwork, portrait, false);
                if (full)
                {
                    float scale = Mathf.Min(artWindow.rect.width * 1.45f / art.rect.width,
                        artWindow.rect.height / art.rect.height);
                    portrait.localScale = Vector3.one * scale;
                    float space = Mathf.Max(0f, artWindow.rect.height - art.rect.height * scale);
                    portrait.anchoredPosition = Vector2.up * (space * 0.46f);
                }
                portrait.localScale *= card.IllustrationScale;
                portrait.anchoredPosition += card.IllustrationOffset;
            }
        }

        /// <summary>按图片原始比例铺满插图窗口，并应用卡牌配置的缩放。</summary>
        /// <param name="image">已绑定 Sprite 的背景或主体图片。</param>
        /// <param name="scale">相对于铺满窗口尺寸的缩放倍率。</param>
        private void FitArtSprite(Image image, float scale)
        {
            Vector2 size = image.sprite.rect.size;
            Vector2 window = artWindow.rect.size;
            image.rectTransform.sizeDelta = size * Mathf.Max(window.x / size.x, window.y / size.y) * scale;
        }

        /// <summary>创建循环播放的 UI 骨骼动画，并按首帧可见范围将角色排入插图区域。</summary>
        /// <param name="card">提供骨骼数据和动作的卡牌。</param>
        /// <param name="full">是否使用全幅布局并在下方预留属性信息区。</param>
        private void CreateSpineIllustration(PackCard card, bool full)
        {
            var graphic = spineGraphic;
            graphic.material = spineMaterial;
            graphic.skeletonDataAsset = card.SpineData;
            graphic.allowMultipleCanvasRenderers = card.SpineData.atlasAssets.Length > 1 ||
                card.SpineData.atlasAssets[0].MaterialCount > 1;
            graphic.Initialize(true);
            graphic.AnimationState.SetAnimation(0, card.SpineClip, true);
            graphic.Update(0f);
            float[] vertices = null;
            graphic.Skeleton.GetBounds(out float x, out float y, out float width, out float height, ref vertices);
            graphic.rectTransform.localScale = Vector3.one * card.IllustrationScale;
            graphic.rectTransform.anchoredPosition = card.IllustrationOffset;
            if (width > 0 && height > 0 && !float.IsInfinity(width) && !float.IsInfinity(height))
            {
                Vector2 window = artWindow.rect.size;
                float pixels = Mathf.Min(window.x * 0.88f / width, window.y * (full ? 0.48f : 0.86f) / height) * card.IllustrationScale;
                float unit = artWindow.GetComponentInParent<Canvas>(true).referencePixelsPerUnit;
                graphic.rectTransform.localScale = Vector3.one * (pixels / unit);
                graphic.rectTransform.anchoredPosition += Vector2.up * (full ? window.y * 0.24f : 0f) -
                    new Vector2(x + width * 0.5f, y + height * 0.5f) * pixels;
                graphic.rectTransform.sizeDelta = new Vector2(width, height) * unit;
                graphic.rectTransform.pivot = new Vector2(-x / width, -y / height);
            }
        }

        /// <summary>
        /// 显示当前卡牌在本包中的顺序。
        /// </summary>
        /// <param name="number">当前张数，从一开始。</param>
        /// <param name="total">本包卡牌总数。</param>
        public void SetSequence(int number, int total)
        {
            sequenceLabel.text = $"{number} / {total}";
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

        /// <summary>直接展示已经翻开的卡牌及其已抽取的词条。</summary>
        public void ShowRevealed()
        {
            flipButton.interactable = false;
            SetViewAngles(FrontAngles);
            traitInteraction.blocksRaycasts = true;
            onRevealed?.Invoke();
        }

        /// <summary>
        /// 按品质播放卡牌抬升和翻面，完成后结算本张卡的展示。
        /// </summary>
        private IEnumerator PlayReveal()
        {
            bool collector = grade >= CardGrade.SSR;
            float tier = Mathf.Clamp01((int)grade / 4f);
            float duration = Mathf.Lerp(0.48f, 1.22f, tier);
            float travel = collector ? 540f : 180f;
            float lift = Mathf.Lerp(9f, 34f, tier);
            Vector3 rest = transform.localPosition;
            bool flashed = false;
            for (float time = 0f; time < duration; time += Time.unscaledDeltaTime)
            {
                float t = Mathf.Clamp01(time / duration);
                float turn = Mathf.SmoothStep(0f, 1f, t);
                float angle = (travel + 15f) * turn;
                bool showFace = Mathf.Cos(angle * Mathf.Deg2Rad) < 0f;
                if (face.activeSelf != showFace)
                {
                    face.SetActive(showFace);
                    back.SetActive(!showFace);
                }
                float arc = Mathf.Sin(t * Mathf.PI);
                transform.localPosition = rest + Vector3.up * (lift * arc);
                transform.localScale = Vector3.one * (1f + arc * (collector ? 0.13f : 0.06f));
                RotateBody(Quaternion.Euler(7f * (turn - arc), angle, 0f));
                if (!flashed && angle >= travel - 90f)
                {
                    flashed = true;
                    StartCoroutine(revealGlow.Flash(grade));
                }
                yield return null;
            }
            if (!flashed)
                StartCoroutine(revealGlow.Flash(grade));
            transform.localPosition = rest;
            transform.localScale = Vector3.one;
            ShowRevealed();
        }
    }
}
