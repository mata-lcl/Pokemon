using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace Pokemon.CardGame
{
    public sealed class CardDuelController : MonoBehaviour
    {
        [SerializeField, InspectorName("己方卡牌")] private CardFighter player;
        [SerializeField, InspectorName("敌方卡牌")] private CardFighter enemy;
        [SerializeField, InspectorName("战况文本")] private Text battleStatus;

        private int round;

        /// <summary>
        /// 初始化双方卡牌，按速度依次行动，直到一方退场。
        /// </summary>
        private IEnumerator Start()
        {
            player.BeginBattle();
            enemy.BeginBattle();
            bool playerFirst = player.Stats.Speed == enemy.Stats.Speed
                ? Random.Range(0, 2) == 0
                : player.Stats.Speed > enemy.Stats.Speed;
            CardFighter first = playerFirst ? player : enemy;
            CardFighter second = playerFirst ? enemy : player;
            round = 1;
            ShowStatus($"{first.Stats.CardName} 先手");

            while (true)
            {
                yield return Attack(first, second);
                if (second.CurrentHealth == 0)
                    break;
                yield return Attack(second, first);
                if (first.CurrentHealth == 0)
                    break;
                round++;
            }

            ShowStatus(player.CurrentHealth > 0 ? "己方胜利" : "敌方胜利");
        }

        /// <summary>
        /// 让攻击者向目标前移，在命中时扣血，随后回到原站位。
        /// </summary>
        /// <param name="attacker">执行普攻的卡牌。</param>
        /// <param name="target">承受本次伤害的卡牌。</param>
        private IEnumerator Attack(CardFighter attacker, CardFighter target)
        {
            yield return new WaitForSeconds(0.65f);
            Transform actor = attacker.transform;
            Vector3 origin = actor.position;
            Vector3 direction = (target.transform.position - origin).normalized;
            Vector3 impact = origin + direction * 0.45f;
            yield return MoveCard(actor, origin, impact);
            target.TakeDamage(attacker.Stats.Attack);
            ShowStatus($"{attacker.Stats.CardName} 攻击 {target.Stats.CardName}，造成 {attacker.Stats.Attack} 点伤害");
            yield return MoveCard(actor, impact, origin);
        }

        /// <summary>
        /// 在一次普攻动作中将卡牌从起点移动到终点。
        /// </summary>
        /// <param name="actor">正在移动的卡牌。</param>
        /// <param name="from">世界坐标起点。</param>
        /// <param name="to">世界坐标终点。</param>
        private IEnumerator MoveCard(Transform actor, Vector3 from, Vector3 to)
        {
            const float duration = 0.12f;
            for (float time = 0f; time < duration; time += Time.deltaTime)
            {
                actor.position = Vector3.Lerp(from, to, time / duration);
                yield return null;
            }
            actor.position = to;
        }

        /// <summary>
        /// 在战场上显示当前轮次、行动结果和双方剩余生命。
        /// </summary>
        /// <param name="message">本次行动或胜负结果。</param>
        private void ShowStatus(string message)
        {
            battleStatus.text = $"第 {round} 轮　{message}\n" +
                $"己方 {player.Stats.CardName}　{player.CurrentHealth}/{player.Stats.MaxHealth}　　 " +
                $"敌方 {enemy.Stats.CardName}　{enemy.CurrentHealth}/{enemy.Stats.MaxHealth}";
        }
    }
}
