using System;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace Pokemon.CardPack
{
    public sealed class CardAlbum : MonoBehaviour
    {
        [Serializable]
        private sealed class Slot
        {
            public Button button;
            public Transform art;
            public Text label;
            public Text number;
            public GameObject locked;
            [NonSerialized] public PackCardView preview;
        }

        private GameObject openingScreen;
        [SerializeField] private Button entryButton;
        [SerializeField] private GameObject panel;
        [SerializeField] private Button backButton;
        [SerializeField] private Text backLabel;
        [SerializeField] private Text progress;
        [SerializeField] private Image progressFill;
        [SerializeField] private GameObject grid;
        [SerializeField] private Slot[] slots;
        [SerializeField] private Transform detailArt;
        [SerializeField] private Text effect;
        [SerializeField] private Text pageLabel;
        [SerializeField] private Button previous;
        [SerializeField] private Button next;

        private PackCard[] catalog;
        private PackCardView cardPrefab;
        private CardAlbumSave save;
        private ILookup<string, CardAlbumSave.Copy> owned;
        private PackCardView detailView;
        private PackCard selected;
        private CardAlbumSave.Copy[] selectedCopies;
        private int page;
        private int copyIndex;
        private CanvasScaler canvasScaler;
        private Vector2 previousResolution;
        private CanvasScaler.ScreenMatchMode previousMatchMode;
        private float previousMatch;
        private Vector2 lastGridSize;

        /// <summary>读取卡册并绑定入口、卡槽和翻页操作。</summary>
        /// <param name="pack">决定本系列收集范围的卡包。</param>
        /// <param name="prefab">开包与卡册共用的卡面预制体。</param>
        /// <param name="screen">进入卡册时需要隐藏的开包界面。</param>
        /// <param name="scaler">控制开包画布显示比例的组件。</param>
        public void Initialize(CardPackDefinition pack, PackCardView prefab, GameObject screen, CanvasScaler scaler)
        {
            openingScreen = screen;
            canvasScaler = scaler;
            SetPack(pack);
            cardPrefab = prefab;
            save = CardAlbumSave.Load();
            entryButton.onClick.AddListener(OpenAlbum);
            backButton.onClick.AddListener(GoBack);
            previous.onClick.AddListener(() => ChangePage(-1));
            next.onClick.AddListener(() => ChangePage(1));
            for (int i = 0; i < slots.Length; i++)
            {
                int slotIndex = i;
                slots[i].button.onClick.AddListener(() => OpenDetail(slotIndex));
            }
        }

        /// <summary>切换卡册收集范围并返回系列的首个册页。</summary>
        /// <param name="pack">当前选中的卡包系列。</param>
        public void SetPack(CardPackDefinition pack)
        {
            catalog = pack.GetAlbumCards();
            page = 0;
        }

        /// <summary>在开包界面处于可浏览状态时显示卡册入口。</summary>
        /// <param name="available">是否允许进入卡册。</param>
        public void SetAvailable(bool available) => entryButton.gameObject.SetActive(available);

        /// <summary>封口撕开后登记整包卡牌。</summary>
        /// <param name="draw">该包一次抽取的卡牌和词条。</param>
        public void RecordPack(DrawnPackCard[] draw) => save.AddPack(draw);

        /// <summary>打开卡册，按当前卡池的不同卡面刷新收藏进度。</summary>
        private void OpenAlbum()
        {
            owned = save.IndexCopies();
            int found = catalog.Count(card => owned.Contains(card.CollectionId));
            float fraction = catalog.Length == 0 ? 0f : (float)found / catalog.Length;
            progress.text = $"已收集 {found} / {catalog.Length} 款　{Mathf.FloorToInt(100f * fraction)}%";
            progressFill.fillAmount = fraction;
            previousResolution = canvasScaler.referenceResolution;
            previousMatchMode = canvasScaler.screenMatchMode;
            previousMatch = canvasScaler.matchWidthOrHeight;
            canvasScaler.referenceResolution = new Vector2(1280f, 720f);
            canvasScaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            canvasScaler.matchWidthOrHeight = .5f;
            SetAvailable(false);
            openingScreen.SetActive(false);
            panel.SetActive(true);
            ShowGrid();
        }

        /// <summary>在画布缩放或窗口尺寸变化后，按可用空间排列卡位并等比缩放卡图。</summary>
        private void LateUpdate()
        {
            if (!panel.activeSelf) return;
            Vector2 size = ((RectTransform)grid.transform).rect.size;
            if (size == lastGridSize) return;
            lastGridSize = size;
            Rect viewport = ((RectTransform)panel.transform).rect;
            int columns = viewport.width >= viewport.height && size.x >= 760f ? slots.Length : 2;
            int rows = Mathf.CeilToInt((float)slots.Length / columns);
            Vector2 cell = new Vector2(size.x / columns - 12f, size.y / rows - 12f);
            Vector2 cardSize = cardPrefab.CardSize;
            float scale = Mathf.Min((cell.x - 24f) / cardSize.x, (cell.y - 90f) / cardSize.y);
            for (int i = 0; i < slots.Length; i++)
            {
                int col = i % columns;
                int row = i / columns;
                var pocket = (RectTransform)slots[i].button.transform;
                pocket.anchorMin = new Vector2((float)col / columns, 1f - (float)(row + 1) / rows);
                pocket.anchorMax = new Vector2((float)(col + 1) / columns, 1f - (float)row / rows);
                pocket.offsetMin = Vector2.one * 6f;
                pocket.offsetMax = -Vector2.one * 6f;
                slots[i].art.localScale = Vector3.one * scale;
                slots[i].locked.transform.localScale = Vector3.one * (2f * scale);
            }
            float detailScale = Mathf.Min((size.x - 20f) / cardSize.x, (size.y - 42f) / cardSize.y);
            detailArt.localScale = Vector3.one * detailScale;
        }

        /// <summary>展示当前册页，已获得的卡面使用实际抽到的第一张作为缩略图。</summary>
        private void ShowGrid()
        {
            selected = null;
            backLabel.text = "关闭";
            detailArt.gameObject.SetActive(false);
            grid.SetActive(true);
            for (int i = 0; i < slots.Length; i++)
            {
                var slot = slots[i];
                int index = page * slots.Length + i;
                ClearPreview(ref slot.preview);
                slot.button.gameObject.SetActive(index < catalog.Length);
                if (index >= catalog.Length) continue;
                var card = catalog[index];
                var copies = owned[card.CollectionId];
                bool found = copies.Any();
                slot.number.text = $"#{index + 1:000}";
                slot.button.interactable = found;
                slot.locked.SetActive(!found);
                slot.label.text = found ? $"{card.DisplayName} · {card.Edition}\n{card.Grade}　×{copies.Count()}" : "未收集";
                if (found)
                    slot.preview = CreatePreview(card, copies.First(), slot.art, null);
            }
            int pages = Mathf.Max(1, Mathf.CeilToInt((float)catalog.Length / slots.Length));
            SetPager(page, pages, "页");
        }

        /// <summary>打开所选卡面的收藏详情，从最近获得的一张开始查看。</summary>
        /// <param name="slotIndex">当前册页中被点击的卡槽索引。</param>
        private void OpenDetail(int slotIndex)
        {
            selected = catalog[page * slots.Length + slotIndex];
            selectedCopies = owned[selected.CollectionId].ToArray();
            copyIndex = selectedCopies.Length - 1;
            grid.SetActive(false);
            detailArt.gameObject.SetActive(true);
            backLabel.text = "返回";
            ShowCopy();
        }

        /// <summary>展示指定副本及该次抽取的词条，支持倾斜卡面和悬停查看效果。</summary>
        private void ShowCopy()
        {
            ClearPreview(ref detailView);
            effect.text = string.Empty;
            detailView = CreatePreview(selected, selectedCopies[copyIndex], detailArt, ShowEffect);
            detailView.SetDetailsVisible(!selected.IsPrint);
            SetPager(copyIndex, selectedCopies.Length, "张");
        }

        /// <summary>在详情卡下方展示当前悬停词条的完整说明。</summary>
        /// <param name="trait">当前词条，移出时为空。</param>
        private void ShowEffect(CardTrait trait) => effect.text = trait?.Description ?? string.Empty;

        /// <summary>用已保存的词条生成一张翻开的卡牌。</summary>
        /// <param name="card">卡面定义。</param>
        /// <param name="copy">本次获得的副本。</param>
        /// <param name="parent">卡牌的展示位置。</param>
        /// <param name="hover">详情词条的悬停回调。</param>
        private PackCardView CreatePreview(PackCard card, CardAlbumSave.Copy copy, Transform parent, Action<CardTrait> hover)
        {
            var view = Instantiate(cardPrefab, parent, false);
            view.Bind(new DrawnPackCard(card, copy.traits), null, hover);
            view.ShowRevealed();
            return view;
        }

        /// <summary>翻动卡册页或切换同款卡的不同副本。</summary>
        /// <param name="direction">向前为负一，向后为一。</param>
        private void ChangePage(int direction)
        {
            if (selected == null)
            {
                page += direction;
                ShowGrid();
            }
            else
            {
                copyIndex += direction;
                ShowCopy();
            }
        }

        /// <summary>刷新页码并在首尾禁用相应方向的按钮。</summary>
        /// <param name="index">从零开始的当前索引。</param>
        /// <param name="count">册页或副本总数。</param>
        /// <param name="unit">当前数量单位。</param>
        private void SetPager(int index, int count, string unit)
        {
            pageLabel.text = $"{index + 1} / {count} {unit}";
            previous.interactable = index > 0;
            next.interactable = index + 1 < count;
        }

        /// <summary>从详情返回原册页，或关闭卡册并恢复开包界面。</summary>
        private void GoBack()
        {
            if (selected != null)
            {
                ClearPreview(ref detailView);
                effect.text = string.Empty;
                ShowGrid();
                return;
            }
            foreach (var slot in slots)
                ClearPreview(ref slot.preview);
            panel.SetActive(false);
            canvasScaler.referenceResolution = previousResolution;
            canvasScaler.screenMatchMode = previousMatchMode;
            canvasScaler.matchWidthOrHeight = previousMatch;
            openingScreen.SetActive(true);
            SetAvailable(true);
        }

        /// <summary>移除上一页的临时卡面，释放其动画与材质。</summary>
        /// <param name="view">待释放的预览实例。</param>
        private void ClearPreview(ref PackCardView view)
        {
            if (view == null) return;
            view.gameObject.SetActive(false);
            Destroy(view.gameObject);
            view = null;
        }
    }
}
