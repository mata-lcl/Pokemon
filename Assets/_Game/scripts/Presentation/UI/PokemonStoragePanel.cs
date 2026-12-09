using System;
using System.Collections.Generic;
using Pokemon.Application;
using Pokemon.Domain;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Pokemon.Presentation.UI
{
    public class PokemonStoragePanel : MonoBehaviour
    {
        private const int StorageColumns = 6;
        private const int StorageRows = 5;

        [Header("页面")]
        [SerializeField] private GameObject overviewPage;
        [SerializeField] private GameObject detailPage;
        [SerializeField] private GameObject storagePage;

        [Header("精灵槽位")]
        [SerializeField] private PokemonSlotView slotPrefab;
        [SerializeField] private PokemonSlotView storageSlotPrefab;
        [SerializeField] private Transform overviewPartyContent;
        [SerializeField] private Transform storagePartyContent;
        [SerializeField] private Transform storageContent;
        [SerializeField] private int partySlotCount = 6;
        [Min(1)]
        [SerializeField] private int storagePageCount = 10;

        [Header("队伍预览")]
        [SerializeField] private Image previewAvatar;
        [SerializeField] private TMP_Text previewNameText;
        [SerializeField] private TMP_Text previewLevelText;
        [SerializeField] private TMP_Text previewHintText;
        [SerializeField] private TMP_Text[] previewSkillTexts;
        [SerializeField] private TMP_Text capacityText;
        [SerializeField] private Button detailButton;
        [SerializeField] private Button openStorageButton;

        [Header("详情页")]
        [SerializeField] private PokemonDetailView detailView;
        [SerializeField] private Button detailBackButton;

        [Header("技能替换")]
        [SerializeField] private PokemonSkillReplacementPanel skillReplacementPanel;
        [SerializeField] private Button replaceSkillButton;
        [SerializeField] private Button storageReplaceSkillButton;

        [Header("等级进化")]
        [SerializeField] private PokemonEvolutionPanel evolutionPanel;
        [SerializeField] private Button evolveButton;
        [SerializeField] private TMP_Text evolutionHintText;
        [SerializeField] private Button storageEvolveButton;
        [SerializeField] private TMP_Text storageEvolutionHintText;

        [Header("仓库操作")]
        [SerializeField] private PokemonDetailView storageDetailView;
        [SerializeField] private TMP_Text storagePageText;
        [SerializeField] private Button previousStoragePageButton;
        [SerializeField] private Button nextStoragePageButton;
        [SerializeField] private TMP_Text selectionHintText;
        [SerializeField] private Button swapButton;
        [SerializeField] private Button moveToPartyButton;
        [SerializeField] private Button moveToStorageButton;
        [SerializeField] private Button storageBackButton;

        private readonly List<PokemonSlotView> _overviewPartySlots = new List<PokemonSlotView>();
        private readonly List<PokemonSlotView> _storagePartySlots = new List<PokemonSlotView>();
        private readonly List<PokemonSlotView> _storageSlots = new List<PokemonSlotView>();
        private List<MonsterRuntime> _party = new List<MonsterRuntime>();
        private List<MonsterRuntime> _storage = new List<MonsterRuntime>();
        private int _overviewSelection = -1;
        private int _partySelection = -1;
        private int _storageSelection = -1;
        private int _currentStoragePage;
        private bool _initialized;
        private readonly PokemonEvolutionService _evolutionService = new PokemonEvolutionService();

        private int StorageSlotsPerPage => StorageColumns * StorageRows;

        public event Action<int, int> SwapRequested;
        public event Action<int> MoveToPartyRequested;
        public event Action<int> MoveToStorageRequested;
        public event Action<PokemonCollectionType, MonsterRuntime, MonsterRuntime> PokemonReorderRequested;

        /// <summary>
        /// 根据面板设置的仓库页数配置玩家仓库总容量。
        /// </summary>
        public void ConfigureStorageCapacity()
        {
            PlayerParty.ConfigureStorageCapacity(storagePageCount, StorageSlotsPerPage);
        }

        private void Awake()
        {
            Initialize();
        }

        public void Show(
            IReadOnlyList<MonsterRuntime> party,
            IReadOnlyList<MonsterRuntime> storage)
        {
            Initialize();
            CopyData(party, storage);

            _overviewSelection = _party.Count > 0 ? 0 : -1;
            _partySelection = -1;
            _storageSelection = -1;
            _currentStoragePage = 0;

            SetPage(overviewPage);
            RefreshAll();
            gameObject.SetActive(true);
        }

        public void Refresh(
            IReadOnlyList<MonsterRuntime> party,
            IReadOnlyList<MonsterRuntime> storage)
        {
            Initialize();
            CopyData(party, storage);

            skillReplacementPanel.Close();

            _overviewSelection = ClampSelection(_overviewSelection, _party.Count);
            _partySelection = -1;
            _storageSelection = -1;
            if (storageDetailView != null)
                storageDetailView.Clear();
            RefreshAll();
        }

        private void Initialize()
        {
            if (_initialized)
                return;

            if (detailButton != null)
                detailButton.onClick.AddListener(OpenDetailPage);
            replaceSkillButton.onClick.AddListener(OpenDetailSkillReplacement);
            storageReplaceSkillButton.onClick.AddListener(OpenStorageSkillReplacement);
            evolveButton.onClick.AddListener(OpenDetailEvolution);
            storageEvolveButton.onClick.AddListener(OpenStorageEvolution);
            if (openStorageButton != null)
                openStorageButton.onClick.AddListener(OpenStoragePage);
            if (detailBackButton != null)
                detailBackButton.onClick.AddListener(ReturnToOverview);
            if (storageBackButton != null)
                storageBackButton.onClick.AddListener(ReturnToOverview);
            if (previousStoragePageButton != null)
                previousStoragePageButton.onClick.AddListener(ShowPreviousStoragePage);
            if (nextStoragePageButton != null)
                nextStoragePageButton.onClick.AddListener(ShowNextStoragePage);
            if (swapButton != null)
                swapButton.onClick.AddListener(RequestSwap);
            if (moveToPartyButton != null)
                moveToPartyButton.onClick.AddListener(RequestMoveToParty);
            if (moveToStorageButton != null)
                moveToStorageButton.onClick.AddListener(RequestMoveToStorage);

            CreatePartySlots(overviewPartyContent, _overviewPartySlots);
            CreatePartySlots(storagePartyContent, _storagePartySlots);
            CreateStorageSlots();
            ConfigureStorageCapacity();
            _initialized = true;
        }

        private void CopyData(
            IReadOnlyList<MonsterRuntime> party,
            IReadOnlyList<MonsterRuntime> storage)
        {
            _party = party == null
                ? new List<MonsterRuntime>()
                : new List<MonsterRuntime>(party);
            _storage = storage == null
                ? new List<MonsterRuntime>()
                : new List<MonsterRuntime>(storage);
        }

        private void CreatePartySlots(
            Transform content,
            List<PokemonSlotView> destination)
        {
            if (content == null)
                return;

            destination.AddRange(content.GetComponentsInChildren<PokemonSlotView>(true));
            if (slotPrefab == null)
                return;

            while (destination.Count < Mathf.Max(0, partySlotCount))
                destination.Add(Instantiate(slotPrefab, content));
        }

        /// <summary>
        /// 创建当前仓库页面固定需要的三十个头像槽位。
        /// </summary>
        private void CreateStorageSlots()
        {
            if (storageContent == null)
                return;

            _storageSlots.AddRange(storageContent.GetComponentsInChildren<PokemonSlotView>(true));
            if (storageSlotPrefab == null)
                return;

            while (_storageSlots.Count < StorageSlotsPerPage)
                _storageSlots.Add(Instantiate(storageSlotPrefab, storageContent));
        }

        private void RefreshAll()
        {
            RefreshOverviewSlots();
            RefreshPreview();
            RefreshStorageSlots();
            RefreshCapacity();
            RefreshStoragePageState();
            RefreshActionState();
        }

        private void RefreshOverviewSlots()
        {
            BindPartySlots(
                _overviewPartySlots,
                index =>
                {
                    _overviewSelection = index;
                    RefreshOverviewSlots();
                    RefreshPreview();
                },
                _overviewSelection);
        }

        private void BindPartySlots(
            List<PokemonSlotView> slots,
            Action<int> onSelected,
            int selectedIndex)
        {
            for (int i = 0; i < slots.Count; i++)
            {
                PokemonSlotView slot = slots[i];
                slot.gameObject.SetActive(true);

                if (i >= _party.Count || _party[i] == null)
                {
                    slot.Clear();
                    continue;
                }

                int slotIndex = i;
                MonsterRuntime pokemon = _party[i];
                slot.Bind(
                    pokemon,
                    false,
                    pokemon.IsFainted,
                    _ => onSelected(slotIndex),
                    true,
                    (draggedPokemon, targetPokemon) =>
                        RequestPokemonReorder(
                            PokemonCollectionType.Party,
                            draggedPokemon,
                            targetPokemon));
                slot.SetSelected(i == selectedIndex);
            }
        }

        private void RefreshPreview()
        {
            MonsterRuntime selected = GetAt(_party, _overviewSelection);

            if (previewAvatar != null)
            {
                previewAvatar.sprite = selected != null && selected.Species != null
                    ? selected.Species.BattleSprite
                    : null;
                previewAvatar.enabled = previewAvatar.sprite != null;
            }

            if (previewNameText != null)
                previewNameText.text = selected?.Species != null
                    ? selected.Species.DisplayName
                    : "未选择精灵";
            if (previewLevelText != null)
                previewLevelText.text = selected != null ? $"Lv.{selected.Level}" : string.Empty;
            if (previewHintText != null)
                previewHintText.text = selected != null
                    ? "可以查看详细能力，或打开仓库调整队伍。"
                    : "当前队伍中没有精灵。";
            if (detailButton != null)
                detailButton.interactable = selected != null;
            for (int i = 0; i < previewSkillTexts.Length; i++)
            {
                SkillData skill = selected != null && i < selected.EquippedSkills.Count
                    ? selected.EquippedSkills[i] : null;
                previewSkillTexts[i].text = skill != null
                    ? $"{i + 1}. {skill.DisplayName}\nPP {selected.CurrentPP[skill]}/{skill.MaxPP}"
                    : $"{i + 1}. 空槽";
            }
        }

        private void RefreshStorageSlots()
        {
            BindPartySlots(
                _storagePartySlots,
                index =>
                {
                    _partySelection = index;
                    storageDetailView.Show(_party[index]);
                    RefreshStorageSlots();
                    RefreshActionState();
                },
                _partySelection);

            for (int i = 0; i < _storageSlots.Count; i++)
            {
                PokemonSlotView slot = _storageSlots[i];
                slot.gameObject.SetActive(i < StorageSlotsPerPage);
                if (i >= StorageSlotsPerPage)
                    continue;

                int storageIndex = _currentStoragePage * StorageSlotsPerPage + i;
                MonsterRuntime pokemon = GetAt(_storage, storageIndex);
                if (pokemon == null)
                {
                    slot.Clear();
                    continue;
                }

                slot.Bind(
                    pokemon,
                    false,
                    pokemon.IsFainted,
                    _ =>
                    {
                        _storageSelection = storageIndex;
                        if (storageDetailView != null)
                            storageDetailView.Show(pokemon);
                        RefreshStorageSlots();
                        RefreshActionState();
                    },
                    true,
                    (draggedPokemon, targetPokemon) =>
                        RequestPokemonReorder(
                            PokemonCollectionType.Storage,
                            draggedPokemon,
                            targetPokemon));
                slot.SetSelected(storageIndex == _storageSelection);
            }
        }

        /// <summary>
        /// 刷新仓库页码文字和前后翻页按钮状态。
        /// </summary>
        private void RefreshStoragePageState()
        {
            _currentStoragePage = Mathf.Clamp(_currentStoragePage, 0, storagePageCount - 1);
            if (storagePageText != null)
                storagePageText.text = $"第 {_currentStoragePage + 1}/{storagePageCount} 页";
            if (previousStoragePageButton != null)
                previousStoragePageButton.interactable = _currentStoragePage > 0;
            if (nextStoragePageButton != null)
                nextStoragePageButton.interactable = _currentStoragePage < storagePageCount - 1;
        }

        /// <summary>
        /// 显示仓库上一页并清除仓库精灵选择。
        /// </summary>
        private void ShowPreviousStoragePage()
        {
            ChangeStoragePage(_currentStoragePage - 1);
        }

        /// <summary>
        /// 显示仓库下一页并清除仓库精灵选择。
        /// </summary>
        private void ShowNextStoragePage()
        {
            ChangeStoragePage(_currentStoragePage + 1);
        }

        /// <summary>
        /// 切换到指定仓库页，并清除当前仓库选择和详情。
        /// </summary>
        /// <param name="pageIndex">从零开始的目标仓库页索引。</param>
        private void ChangeStoragePage(int pageIndex)
        {
            int clampedPage = Mathf.Clamp(pageIndex, 0, storagePageCount - 1);
            if (clampedPage == _currentStoragePage)
                return;

            _currentStoragePage = clampedPage;
            _storageSelection = -1;
            if (storageDetailView != null)
                storageDetailView.Clear();
            RefreshStorageSlots();
            RefreshStoragePageState();
            RefreshActionState();
        }

        /// <summary>
        /// 将槽位发出的精灵重排请求转交给外层控制器。
        /// </summary>
        /// <param name="collectionType">需要重排的队伍或仓库集合。</param>
        /// <param name="pokemon">需要移动的精灵。</param>
        /// <param name="targetPokemon">作为目标位置的精灵。</param>
        private void RequestPokemonReorder(
            PokemonCollectionType collectionType,
            MonsterRuntime pokemon,
            MonsterRuntime targetPokemon)
        {
            if (collectionType == PokemonCollectionType.Party)
            {
                int partyIndex = _party.IndexOf(pokemon);
                int storageIndex = _storage.IndexOf(targetPokemon);
                if (partyIndex >= 0 && storageIndex >= 0)
                {
                    SwapRequested?.Invoke(partyIndex, storageIndex);
                    return;
                }
            }
            else
            {
                int partyIndex = _party.IndexOf(targetPokemon);
                int storageIndex = _storage.IndexOf(pokemon);
                if (partyIndex >= 0 && storageIndex >= 0)
                {
                    SwapRequested?.Invoke(partyIndex, storageIndex);
                    return;
                }
            }

            PokemonReorderRequested?.Invoke(collectionType, pokemon, targetPokemon);
        }

        private void RefreshCapacity()
        {
            if (capacityText != null)
                capacityText.text =
                    $"队伍 {_party.Count}/{partySlotCount}    仓库 {_storage.Count}/{PlayerParty.StorageCapacity}";
        }

        private void RefreshActionState()
        {
            RefreshEvolutionActions();
            storageReplaceSkillButton.interactable = storageDetailView.CurrentPokemon != null;
            bool hasPartySelection = GetAt(_party, _partySelection) != null;
            bool hasStorageSelection = GetAt(_storage, _storageSelection) != null;

            if (swapButton != null)
                swapButton.interactable = hasPartySelection && hasStorageSelection;
            if (moveToPartyButton != null)
                moveToPartyButton.interactable = hasStorageSelection && _party.Count < partySlotCount;
            if (moveToStorageButton != null)
                moveToStorageButton.interactable =
                    hasPartySelection && _party.Count > 1 && !PlayerParty.IsStorageFull;

            if (selectionHintText == null)
                return;

            string partyName = GetPokemonName(GetAt(_party, _partySelection));
            string storageName = GetPokemonName(GetAt(_storage, _storageSelection));
            selectionHintText.text =
                $"队伍选择：{partyName}\n仓库选择：{storageName}";
        }

        private void OpenDetailPage()
        {
            MonsterRuntime selected = GetAt(_party, _overviewSelection);
            if (selected == null)
                return;

            if (detailView != null)
                detailView.Show(selected);
            RefreshEvolutionActions();
            SetPage(detailPage);
        }

        private void OpenStoragePage()
        {
            _partySelection = -1;
            _storageSelection = -1;
            _currentStoragePage = 0;
            if (storageDetailView != null)
                storageDetailView.Clear();
            RefreshStorageSlots();
            RefreshStoragePageState();
            RefreshActionState();
            SetPage(storagePage);
        }

        private void ReturnToOverview()
        {
            RefreshOverviewSlots();
            RefreshPreview();
            SetPage(overviewPage);
        }

        private void RequestSwap()
        {
            if (GetAt(_party, _partySelection) == null ||
                GetAt(_storage, _storageSelection) == null)
                return;

            SwapRequested?.Invoke(_partySelection, _storageSelection);
        }

        private void RequestMoveToParty()
        {
            if (GetAt(_storage, _storageSelection) != null)
                MoveToPartyRequested?.Invoke(_storageSelection);
        }

        private void RequestMoveToStorage()
        {
            if (GetAt(_party, _partySelection) != null)
                MoveToStorageRequested?.Invoke(_partySelection);
        }

        private void SetPage(GameObject visiblePage)
        {
            skillReplacementPanel.Close();
            if (overviewPage != null)
                overviewPage.SetActive(visiblePage == overviewPage);
            if (detailPage != null)
                detailPage.SetActive(visiblePage == detailPage);
            if (storagePage != null)
                storagePage.SetActive(visiblePage == storagePage);
        }

        /// <summary>打开队伍详情中的精灵技能替换界面。</summary>
        private void OpenDetailSkillReplacement()
        {
            OpenSkillReplacement(detailView);
        }

        /// <summary>打开仓库当前预览精灵的技能替换界面。</summary>
        private void OpenStorageSkillReplacement()
        {
            OpenSkillReplacement(storageDetailView);
        }

        /// <summary>显示指定详情视图的技能替换界面，完成替换后更新显示。</summary>
        /// <param name="view">当前精灵的详情视图。</param>
        private void OpenSkillReplacement(PokemonDetailView view)
        {
            MonsterRuntime pokemon = view.CurrentPokemon;
            skillReplacementPanel.Show(pokemon, () => view.Show(pokemon));
        }

        /// <summary>
        /// 刷新队伍详情和仓库详情中的进化条件提示与按钮状态。
        /// </summary>
        private void RefreshEvolutionActions()
        {
            RefreshEvolutionAction(detailView.CurrentPokemon, evolveButton, evolutionHintText);
            RefreshEvolutionAction(storageDetailView.CurrentPokemon, storageEvolveButton, storageEvolutionHintText);
        }

        /// <summary>
        /// 根据当前预览精灵的等级和目标形态更新一组进化操作控件。
        /// </summary>
        /// <param name="pokemon">当前预览的精灵；未选择时为空。</param>
        /// <param name="button">当前详情区域的进化按钮。</param>
        /// <param name="hint">当前详情区域的进化条件文字。</param>
        private void RefreshEvolutionAction(MonsterRuntime pokemon, Button button, TMP_Text hint)
        {
            button.interactable = pokemon != null && _evolutionService.CanEvolve(pokemon);
            if (pokemon == null)
            {
                hint.text = "请选择精灵查看进化条件。";
                return;
            }

            PokemonEvolutionRule rule = _evolutionService.GetEvolutionRule(pokemon);
            if (rule == null || rule.TargetSpecies == null)
            {
                hint.text = "当前形态没有后续进化。";
                return;
            }

            hint.text = $"进化为 {rule.TargetSpecies.DisplayName} · 需要 Lv.{rule.RequiredLevel}";
            if (pokemon.Level >= rule.RequiredLevel && !button.interactable)
                hint.text += "\n暂时无法进化。";
        }

        /// <summary>
        /// 打开队伍详情中当前精灵的进化确认面板。
        /// </summary>
        private void OpenDetailEvolution()
        {
            OpenEvolution(detailView);
        }

        /// <summary>
        /// 打开仓库当前预览精灵的进化确认面板。
        /// </summary>
        private void OpenStorageEvolution()
        {
            OpenEvolution(storageDetailView);
        }

        /// <summary>
        /// 通过共用进化面板处理当前精灵，并在完成后刷新列表和详情。
        /// </summary>
        /// <param name="view">当前精灵所属的详情视图。</param>
        private void OpenEvolution(PokemonDetailView view)
        {
            MonsterRuntime pokemon = view.CurrentPokemon;
            if (pokemon == null || !_evolutionService.CanEvolve(pokemon))
                return;

            evolutionPanel.Show(pokemon, evolved =>
            {
                if (!evolved)
                    return;

                view.Show(pokemon);
                RefreshAll();
            });
        }

        private static int ClampSelection(int selection, int count)
        {
            if (count <= 0)
                return -1;
            return Mathf.Clamp(selection, 0, count - 1);
        }

        private static MonsterRuntime GetAt(List<MonsterRuntime> pokemon, int index)
        {
            return index >= 0 && index < pokemon.Count ? pokemon[index] : null;
        }

        private static string GetPokemonName(MonsterRuntime pokemon)
        {
            return pokemon?.Species != null ? pokemon.Species.DisplayName : "未选择";
        }
    }
}
