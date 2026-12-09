using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Pokemon.Domain
{
    [Serializable]
    public sealed class EvolutionAbilityMapping
    {
        [InspectorName("原特性")]
        [SerializeField] private AbilityData originalAbility;
        [InspectorName("目标特性")]
        [SerializeField] private AbilityData evolvedAbility;

        public AbilityData OriginalAbility => originalAbility;
        public AbilityData EvolvedAbility => evolvedAbility;
    }

    [Serializable]
    public sealed class PokemonEvolutionRule
    {
        [InspectorName("进化目标")]
        [SerializeField] private PokemonSpeciesData targetSpecies;
        [InspectorName("所需等级"), Range(1, 100)]
        [SerializeField] private int requiredLevel = 16;
        [InspectorName("特性变化映射")]
        [Tooltip("目标种族包含当前特性时直接继承；特性不同时配置对应关系。原本没有特性时，原特性留空。")]
        [SerializeField] private List<EvolutionAbilityMapping> abilityMappings =
            new List<EvolutionAbilityMapping>();

        public PokemonSpeciesData TargetSpecies => targetSpecies;
        public int RequiredLevel => requiredLevel;

        /// <summary>
        /// 判断精灵是否满足本条等级进化规则及特性继承要求。
        /// </summary>
        /// <param name="pokemon">需要检查的精灵。</param>
        public bool CanEvolve(MonsterRuntime pokemon)
        {
            return targetSpecies != null &&
                targetSpecies != pokemon.Species &&
                pokemon.Species.EvolutionRules.Contains(this) &&
                pokemon.Level >= requiredLevel &&
                TryResolveAbility(pokemon.ActiveAbility, out _);
        }

        /// <summary>
        /// 根据目标种族和配置映射确定进化后的特性，不进行随机选择。
        /// </summary>
        /// <param name="currentAbility">进化前的当前特性。</param>
        /// <param name="evolvedAbility">解析得到的目标特性；目标种族没有特性时为空。</param>
        public bool TryResolveAbility(AbilityData currentAbility, out AbilityData evolvedAbility)
        {
            evolvedAbility = null;
            if (targetSpecies.Abilities.Count == 0)
                return true;

            if (targetSpecies.Abilities.Contains(currentAbility))
            {
                evolvedAbility = currentAbility;
                return true;
            }

            foreach (EvolutionAbilityMapping mapping in abilityMappings)
            {
                if (mapping.OriginalAbility == currentAbility &&
                    targetSpecies.Abilities.Contains(mapping.EvolvedAbility))
                {
                    evolvedAbility = mapping.EvolvedAbility;
                    return true;
                }
            }

            return false;
        }
    }
}
