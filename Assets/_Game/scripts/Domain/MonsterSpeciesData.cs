using System.Collections;
using System.Collections.Generic;
using UnityEngine;


namespace Pokemon.Domain
{
    [CreateAssetMenu(fileName = "精灵_", menuName = "宝可梦/配置/精灵配置")]

    public class PokemonSpeciesData : ScriptableObject
    {
        [Header("身份信息")]
        public int ID;
        public string DisplayName;

        [Header("类型")]
        public PokemonType PrimaryType = PokemonType.Normal;        //主属性
        public PokemonType SecondaryType = PokemonType.None;        //副属性
        [SerializeField] private Sprite primaryTypeIcon;
        [SerializeField] private Sprite secondaryTypeIcon;

        public Sprite PrimaryTypeIcon => primaryTypeIcon;
        public Sprite SecondaryTypeIcon => secondaryTypeIcon;

        [Header("种族值 (不可更改)")]
        public int BaseStatTotal;
        [Tooltip("血量")] public int BaseHP = 50;
        [Tooltip("攻击")] public int BaseAttack = 10;
        [Tooltip("防御")] public int BaseDefense = 10;
        [Tooltip("速度")] public int BaseSpeed = 10;
        [Tooltip("特攻")] public int BaseSpAttack = 50;  
        [Tooltip("特防")] public int BaseSpDefense = 50; 

        // --- V0.1新增：战斗结算奖励 ---
        [Header("击败该宝可梦提供的奖励")]
        [Tooltip("基础经验产出")]
        public int BaseExpYield = 50;

        [Tooltip("击败后给胜利方加的各项学习力(EVs)")]
        public int EvYieldHP = 0;
        public int EvYieldAttack = 0;
        public int EvYieldDefense = 0;
        public int EvYieldSpeed = 0;
        public int EvYieldSpAttack = 0;  
        public int EvYieldSpDefense = 0; 
        // -------------------------

        [Header("特性列表")]
        public List<AbilityData> Abilities = new List<AbilityData>();

        [Header("学习技能")]
        public List<SkillData> InitialSkills = new List<SkillData>();

        [Header("等级进化")]
        [Tooltip("第一版每种精灵配置一条规则；目标形态使用独立的精灵配置资源。")]
        [SerializeField] private List<PokemonEvolutionRule> evolutionRules =
            new List<PokemonEvolutionRule>();

        public IReadOnlyList<PokemonEvolutionRule> EvolutionRules => evolutionRules;

        //新增
        [Header("精灵图片")]
        public Sprite BattleSprite;

        [Header("捕捉")]
        [Tooltip("基础捕获率（0-255，越高越容易抓）")]
        public int CatchRate = 45;
    }
}

