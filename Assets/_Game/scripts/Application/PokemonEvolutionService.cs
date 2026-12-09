using Pokemon.Domain;

namespace Pokemon.Application
{
    public sealed class PokemonEvolutionService
    {
        /// <summary>
        /// 获取当前种族配置的第一条进化规则，供首版单分支进化展示和执行。
        /// </summary>
        /// <param name="pokemon">需要查询进化配置的精灵。</param>
        /// <returns>当前形态的进化规则；没有后续形态时为空。</returns>
        public PokemonEvolutionRule GetEvolutionRule(MonsterRuntime pokemon)
        {
            return pokemon.Species.EvolutionRules.Count > 0
                ? pokemon.Species.EvolutionRules[0]
                : null;
        }

        /// <summary>
        /// 判断当前精灵能否执行首版等级进化。
        /// </summary>
        /// <param name="pokemon">需要检查的精灵。</param>
        public bool CanEvolve(MonsterRuntime pokemon)
        {
            PokemonEvolutionRule rule = GetEvolutionRule(pokemon);
            return rule != null && rule.CanEvolve(pokemon);
        }

        /// <summary>
        /// 重新检查展示时选定的规则，并在原精灵实例上执行一次进化。
        /// </summary>
        /// <param name="pokemon">需要进化的精灵。</param>
        /// <param name="rule">玩家确认的进化规则。</param>
        public bool TryEvolve(MonsterRuntime pokemon, PokemonEvolutionRule rule)
        {
            return pokemon.TryEvolve(rule);
        }
    }
}
