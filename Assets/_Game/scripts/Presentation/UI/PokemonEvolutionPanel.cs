using System;
using System.Collections;
using Pokemon.Application;
using Pokemon.Domain;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Pokemon.Presentation.UI
{
    public sealed class PokemonEvolutionPanel : MonoBehaviour
    {
        [SerializeField] private TMP_Text messageText;
        [SerializeField] private TMP_Text confirmButtonText;
        [SerializeField] private Button confirmButton;
        [SerializeField] private Button cancelButton;
        [SerializeField] private CanvasGroup messageGroup;

        private readonly PokemonEvolutionService _evolutionService = new PokemonEvolutionService();
        private MonsterRuntime _pokemon;
        private PokemonEvolutionRule _rule;
        private Action<bool> _onCompleted;
        private bool _finished;
        private bool _evolved;

        public bool IsOpen { get; private set; }

        /// <summary>
        /// 绑定进化确认、继续和暂不进化按钮。
        /// </summary>
        private void Awake()
        {
            confirmButton.onClick.AddListener(ConfirmEvolution);
            cancelButton.onClick.AddListener(Close);
        }

        /// <summary>
        /// 展示当前精灵的目标形态，等待玩家确认或取消本次进化。
        /// </summary>
        /// <param name="pokemon">已满足等级进化条件的精灵。</param>
        /// <param name="onCompleted">面板关闭后接收是否已经完成进化的回调。</param>
        public void Show(MonsterRuntime pokemon, Action<bool> onCompleted)
        {
            _pokemon = pokemon;
            _rule = _evolutionService.GetEvolutionRule(pokemon);
            _onCompleted = onCompleted;
            _finished = false;
            _evolved = false;
            IsOpen = true;
            messageGroup.alpha = 1f;
            messageText.text = $"{pokemon.Species.DisplayName} 可以进化了！\n\n" +
                $"目标：{_rule.TargetSpecies.DisplayName}\n所需等级：Lv.{_rule.RequiredLevel}\n\n是否现在进化？";
            confirmButtonText.text = "进化";
            confirmButton.interactable = true;
            cancelButton.interactable = true;
            cancelButton.gameObject.SetActive(true);
            transform.SetAsLastSibling();
            gameObject.SetActive(true);
        }

        /// <summary>
        /// 确认进化时启动表现流程，结果展示完成后再次点击则关闭面板。
        /// </summary>
        private void ConfirmEvolution()
        {
            if (_finished)
            {
                Close();
                return;
            }

            confirmButton.interactable = false;
            cancelButton.interactable = false;
            StartCoroutine(EvolveRoutine());
        }

        /// <summary>
        /// 播放进化文字淡出淡入，在切换点执行一次种族变化并展示结果。
        /// </summary>
        private IEnumerator EvolveRoutine()
        {
            string originalName = _pokemon.Species.DisplayName;
            messageText.text = $"{originalName} 正在进化……";
            yield return FadeMessage(0f);

            _evolved = _evolutionService.TryEvolve(_pokemon, _rule);
            _finished = true;
            messageText.text = _evolved
                ? $"恭喜！\n\n{originalName} 进化成了 {_pokemon.Species.DisplayName}！"
                : "当前进化条件已发生变化，请重新查看精灵详情。";
            confirmButtonText.text = "继续";
            cancelButton.gameObject.SetActive(false);
            yield return FadeMessage(1f);
            confirmButton.interactable = true;
        }

        /// <summary>
        /// 使用不受游戏时间缩放影响的计时平滑调整进化文字透明度。
        /// </summary>
        /// <param name="targetAlpha">本次淡入淡出结束时的透明度。</param>
        private IEnumerator FadeMessage(float targetAlpha)
        {
            const float Duration = 0.4f;
            float startAlpha = messageGroup.alpha;
            float elapsed = 0f;
            while (elapsed < Duration)
            {
                elapsed += Time.unscaledDeltaTime;
                messageGroup.alpha = Mathf.Lerp(startAlpha, targetAlpha, elapsed / Duration);
                yield return null;
            }
            messageGroup.alpha = targetAlpha;
        }

        /// <summary>
        /// 关闭本次进化面板，不设置永久取消进化标记。
        /// </summary>
        public void Close()
        {
            gameObject.SetActive(false);
        }

        /// <summary>
        /// 面板或父界面关闭时停止未完成表现，并通知调用方实际进化结果。
        /// </summary>
        private void OnDisable()
        {
            StopAllCoroutines();
            IsOpen = false;
            Action<bool> onCompleted = _onCompleted;
            _onCompleted = null;
            _pokemon = null;
            _rule = null;
            onCompleted?.Invoke(_evolved);
        }
    }
}
