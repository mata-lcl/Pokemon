using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using Pokemon.Application;
using Pokemon.Domain;
using Pokemon.Presentation.UI;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace Pokemon.Tests
{
    public sealed class PokemonEvolutionTests
    {
        private readonly List<Object> _objects = new List<Object>();
        private readonly PokemonEvolutionService _service = new PokemonEvolutionService();

        /// <summary>
        /// 清空玩家和任务状态，隔离每项进化测试。
        /// </summary>
        [SetUp]
        public void SetUp()
        {
            PlayerParty.ResetState();
            QuestService.RegisterDefinitions(new List<QuestDefinition>());
            QuestService.ResetState();
        }

        /// <summary>
        /// 清理测试精灵、界面和配置资源以及全局运行状态。
        /// </summary>
        [TearDown]
        public void TearDown()
        {
            PlayerParty.ResetState();
            QuestService.ResetState();
            for (int i = _objects.Count - 1; i >= 0; i--)
                Object.DestroyImmediate(_objects[i]);
            _objects.Clear();
        }

        /// <summary>
        /// 界面测试断言失败时仍退出临时进入的运行模式。
        /// </summary>
        [UnityTearDown]
        public IEnumerator LeavePlayModeAfterTest()
        {
            if (UnityEngine.Application.isPlaying)
                yield return new ExitPlayMode();
        }

        /// <summary>
        /// 验证不足等级不能进化，达到等级后可以进化，最终形态不再提供进化。
        /// </summary>
        [Test]
        public void LevelRequirementAndFinalFormAreRespected()
        {
            PokemonSpeciesData source = CreateSpecies("初始形态", 1);
            PokemonSpeciesData target = CreateSpecies("进化形态", 2);
            PokemonEvolutionRule rule = AddRule(source, target, 16);
            var pokemon = new MonsterRuntime(source, 15);

            Assert.That(_service.CanEvolve(pokemon), Is.False);
            Assert.That(_service.TryEvolve(pokemon, rule), Is.False);
            Assert.That(pokemon.Species, Is.SameAs(source));

            pokemon.AddExp(16 * 16 * 16 - pokemon.CurrentExp);
            Assert.That(_service.CanEvolve(pokemon), Is.True);
            Assert.That(_service.TryEvolve(pokemon, rule), Is.True);
            Assert.That(pokemon.Species, Is.SameAs(target));
            Assert.That(_service.CanEvolve(pokemon), Is.False);
            Assert.That(_service.TryEvolve(pokemon, rule), Is.False);
        }

        /// <summary>
        /// 验证一次经验跨过多个进化等级时不提前变更种族，每次确认只进化一个阶段。
        /// </summary>
        [Test]
        public void VictoryCrossingMultipleLevelsWaitsForEachEvolutionConfirmation()
        {
            PokemonSpeciesData first = CreateSpecies("一阶", 1);
            PokemonSpeciesData second = CreateSpecies("二阶", 2);
            PokemonSpeciesData third = CreateSpecies("三阶", 3);
            PokemonSpeciesData enemySpecies = CreateSpecies("敌方", 4);
            AddRule(first, second, 16);
            AddRule(second, third, 36);
            enemySpecies.BaseExpYield = 7 * (40 * 40 * 40 - 15 * 15 * 15);
            var pokemon = new MonsterRuntime(first, 15);
            var enemy = new MonsterRuntime(enemySpecies, 1);

            BattleOutcome outcome = new BattleOutcomeService().ResolveVictory(pokemon, enemy);

            Assert.That(outcome.LeveledUp, Is.True);
            Assert.That(pokemon.Level, Is.EqualTo(40));
            Assert.That(pokemon.Species, Is.SameAs(first));
            Assert.That(_service.CanEvolve(pokemon), Is.True);
            Assert.That(_service.TryEvolve(pokemon, _service.GetEvolutionRule(pokemon)), Is.True);
            Assert.That(pokemon.Species, Is.SameAs(second));
            Assert.That(_service.CanEvolve(pokemon), Is.True);
            Assert.That(_service.TryEvolve(pokemon, _service.GetEvolutionRule(pokemon)), Is.True);
            Assert.That(pokemon.Species, Is.SameAs(third));
        }

        /// <summary>
        /// 验证进化保留实例引用、六项个体值与努力值、经验、技能、PP、道具和异常状态。
        /// </summary>
        [Test]
        public void EvolutionPreservesIndividualStateAndPartyReferences()
        {
            PokemonSpeciesData source = CreateSpecies("原形态", 1);
            PokemonSpeciesData target = CreateSpecies("新形态", 2);
            AbilityData ability = CreateAsset<TypeDamageBoostAbility>();
            SkillData oldSkill = CreateAsset<SkillData>();
            SkillData targetSkill = CreateAsset<SkillData>();
            ItemData heldItem = CreateAsset<SaveTestItemData>();
            oldSkill.MaxPP = 12;
            source.InitialSkills.Add(oldSkill);
            source.Abilities.Add(ability);
            target.InitialSkills.Add(targetSkill);
            target.Abilities.Add(ability);
            target.BaseHP = source.BaseHP + 40;
            target.BaseAttack = source.BaseAttack + 40;
            target.PrimaryType = PokemonType.Fire;
            PokemonEvolutionRule rule = AddRule(source, target, 16);
            var pokemon = new MonsterRuntime(source, 20);
            pokemon.AddExp(3);
            pokemon.AddEVs(1, 2, 3, 4, 5, 6);
            pokemon.ApplyDamage(7);
            pokemon.TryApplyStatus(StatusCondition.Poison);
            pokemon.TryConsumePP(oldSkill);
            pokemon.HeldItem = heldItem;
            PlayerParty.TryAddMonster(pokemon);
            PlayerParty.ActivePokemon = pokemon;
            int previousAttack = pokemon.Attack;
            int previousExp = pokemon.CurrentExp;
            int missingHP = pokemon.MaxHP - pokemon.CurrentHP;
            int[] ivs = GetIVs(pokemon);
            int[] evs = GetEVs(pokemon);

            Assert.That(_service.TryEvolve(pokemon, rule), Is.True);

            Assert.That(PlayerParty.GetPartySnapshot()[0], Is.SameAs(pokemon));
            Assert.That(PlayerParty.ActivePokemon, Is.SameAs(pokemon));
            Assert.That(pokemon.Level, Is.EqualTo(20));
            Assert.That(pokemon.CurrentExp, Is.EqualTo(previousExp));
            Assert.That(GetIVs(pokemon), Is.EqualTo(ivs));
            Assert.That(GetEVs(pokemon), Is.EqualTo(evs));
            Assert.That(pokemon.MaxHP - pokemon.CurrentHP, Is.EqualTo(missingHP));
            Assert.That(pokemon.Attack, Is.GreaterThan(previousAttack));
            Assert.That(pokemon.ActiveAbility, Is.SameAs(ability));
            Assert.That(pokemon.HeldItem, Is.SameAs(heldItem));
            Assert.That(pokemon.CurrentStatus, Is.EqualTo(StatusCondition.Poison));
            Assert.That(pokemon.EquippedSkills, Is.EqualTo(new[] { oldSkill }));
            Assert.That(pokemon.CurrentPP[oldSkill], Is.EqualTo(11));
            Assert.That(pokemon.IsSkillEquipped(targetSkill), Is.False);
        }

        /// <summary>
        /// 验证进化不会复活濒死精灵，HP 上限降低时存活精灵至少保留一点生命值。
        /// </summary>
        [Test]
        public void EvolutionPreservesFaintingAndClampsReducedMaximumHP()
        {
            PokemonSpeciesData source = CreateSpecies("高血量", 1);
            PokemonSpeciesData target = CreateSpecies("低血量", 2);
            source.BaseHP = 200;
            target.BaseHP = 1;
            PokemonEvolutionRule rule = AddRule(source, target, 1);
            var fainted = new MonsterRuntime(source, 50);
            var living = new MonsterRuntime(source, 50);
            fainted.ApplyDamage(fainted.MaxHP);
            living.ApplyDamage(living.MaxHP - 1);

            Assert.That(_service.TryEvolve(fainted, rule), Is.True);
            Assert.That(fainted.CurrentHP, Is.Zero);
            Assert.That(fainted.IsFainted, Is.True);
            Assert.That(_service.TryEvolve(living, rule), Is.True);
            Assert.That(living.CurrentHP, Is.EqualTo(1));
        }

        /// <summary>
        /// 验证特性不同时需要有效映射，进化成功后使用明确配置的目标特性。
        /// </summary>
        [Test]
        public void DifferentAbilitiesRequireExplicitMapping()
        {
            PokemonSpeciesData source = CreateSpecies("原形态", 1);
            PokemonSpeciesData target = CreateSpecies("新形态", 2);
            AbilityData oldAbility = CreateAsset<TypeDamageBoostAbility>();
            AbilityData newAbility = CreateAsset<TypeDamageBoostAbility>();
            source.Abilities.Add(oldAbility);
            target.Abilities.Add(newAbility);
            PokemonEvolutionRule rule = AddRule(source, target, 1);
            var pokemon = new MonsterRuntime(source, 30);

            Assert.That(_service.TryEvolve(pokemon, rule), Is.False);
            Assert.That(pokemon.Species, Is.SameAs(source));
            Assert.That(pokemon.ActiveAbility, Is.SameAs(oldAbility));

            var mapping = new EvolutionAbilityMapping();
            SetField(mapping, "originalAbility", oldAbility);
            SetField(mapping, "evolvedAbility", newAbility);
            SetField(rule, "abilityMappings", new List<EvolutionAbilityMapping> { mapping });

            Assert.That(_service.TryEvolve(pokemon, rule), Is.True);
            Assert.That(pokemon.ActiveAbility, Is.SameAs(newAbility));
        }

        /// <summary>
        /// 验证不属于当前种族的规则与指向自身的规则均不能改变精灵。
        /// </summary>
        [Test]
        public void ForeignAndSelfTargetingRulesCannotEvolvePokemon()
        {
            PokemonSpeciesData source = CreateSpecies("原形态", 1);
            PokemonSpeciesData other = CreateSpecies("其他种族", 2);
            PokemonEvolutionRule foreignRule = AddRule(other, source, 1);
            PokemonEvolutionRule selfRule = AddRule(source, source, 1);
            var pokemon = new MonsterRuntime(source, 100);

            Assert.That(_service.TryEvolve(pokemon, foreignRule), Is.False);
            Assert.That(_service.TryEvolve(pokemon, selfRule), Is.False);
            Assert.That(pokemon.Species, Is.SameAs(source));
        }

        /// <summary>
        /// 验证取消确认面板不修改精灵，并允许满级精灵再次手动发起进化。
        /// </summary>
        [Test]
        public void CancellingPanelKeepsStateAndAllowsRetryAtMaximumLevel()
        {
            PokemonSpeciesData source = CreateSpecies("原形态", 1);
            PokemonSpeciesData target = CreateSpecies("新形态", 2);
            AddRule(source, target, 16);
            var pokemon = new MonsterRuntime(source, 100);
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(
                "Assets/_Game/Prefabs/UI/Pokemon/PokemonEvolutionPanel.prefab");
            Assert.That(prefab, Is.Not.Null);
            GameObject panelObject = Object.Instantiate(prefab);
            _objects.Add(panelObject);
            PokemonEvolutionPanel panel = panelObject.GetComponent<PokemonEvolutionPanel>();
            bool? evolved = null;
            int previousExp = pokemon.CurrentExp;

            panel.Show(pokemon, result => evolved = result);
            Assert.That(panel.IsOpen, Is.True);
            panel.Close();

            Assert.That(panel.IsOpen, Is.False);
            Assert.That(evolved, Is.False);
            Assert.That(pokemon.Species, Is.SameAs(source));
            Assert.That(pokemon.CurrentExp, Is.EqualTo(previousExp));
            Assert.That(_service.CanEvolve(pokemon), Is.True);
            panel.Show(pokemon, result => evolved = result);
            Assert.That(panel.IsOpen, Is.True);
            panel.Close();
        }

        /// <summary>
        /// 验证确认进化后只改变一次种族，成功结果必须等待玩家点击继续才关闭。
        /// </summary>
        [UnityTest]
        public IEnumerator ConfirmedPanelEvolvesOnceAndWaitsForContinue()
        {
            yield return new EnterPlayMode();

            PokemonSpeciesData first = CreateSpecies("一阶", 1);
            PokemonSpeciesData second = CreateSpecies("二阶", 2);
            PokemonSpeciesData third = CreateSpecies("三阶", 3);
            AddRule(first, second, 16);
            AddRule(second, third, 36);
            var pokemon = new MonsterRuntime(first, 40);
            PokemonEvolutionPanel panel = CreatePanel();
            bool? evolved = null;
            panel.Show(pokemon, result => evolved = result);
            Button confirm = GetConfirmButton(panel);

            confirm.onClick.Invoke();
            yield return new WaitForSecondsRealtime(1f);

            Assert.That(pokemon.Species, Is.SameAs(second));
            Assert.That(panel.IsOpen, Is.True);
            Assert.That(evolved, Is.Null);
            Assert.That(confirm.interactable, Is.True);
            confirm.onClick.Invoke();
            Assert.That(panel.IsOpen, Is.False);
            Assert.That(evolved, Is.True);
            Assert.That(pokemon.Species, Is.SameAs(second));
            yield return new ExitPlayMode();
        }

        /// <summary>
        /// 验证进化表现提交前关闭父界面会停止协程，不会在关闭后悄悄改变精灵。
        /// </summary>
        [UnityTest]
        public IEnumerator ClosingPanelBeforeCommitStopsEvolution()
        {
            yield return new EnterPlayMode();

            PokemonSpeciesData source = CreateSpecies("原形态", 1);
            PokemonSpeciesData target = CreateSpecies("新形态", 2);
            AddRule(source, target, 16);
            var pokemon = new MonsterRuntime(source, 30);
            PokemonEvolutionPanel panel = CreatePanel();
            bool? evolved = null;
            panel.Show(pokemon, result => evolved = result);

            GetConfirmButton(panel).onClick.Invoke();
            panel.Close();
            yield return new WaitForSecondsRealtime(1f);

            Assert.That(pokemon.Species, Is.SameAs(source));
            Assert.That(evolved, Is.False);
            Assert.That(_service.CanEvolve(pokemon), Is.True);
            yield return new ExitPlayMode();
        }

        /// <summary>
        /// 验证进化后的种族、特性、个体状态和旧形态技能可通过现有 JSON 存档结构恢复。
        /// </summary>
        [Test]
        public void ExistingSaveFormatRestoresEvolvedStateAndInheritedSkills()
        {
            PokemonSpeciesData source = CreateSpecies("原形态", 1);
            PokemonSpeciesData target = CreateSpecies("新形态", 2);
            SkillData oldSkill = CreateAsset<SkillData>();
            AbilityData ability = CreateAsset<TypeDamageBoostAbility>();
            oldSkill.Id = "old-skill";
            oldSkill.name = "old-skill-asset";
            oldSkill.MaxPP = 10;
            ability.Id = 12;
            ability.name = "evolution-ability";
            source.InitialSkills.Add(oldSkill);
            source.Abilities.Add(ability);
            target.Abilities.Add(ability);
            AddRule(source, target, 16);
            var pokemon = new MonsterRuntime(source, 30);
            pokemon.TryConsumePP(oldSkill);
            pokemon.ApplyDamage(4);
            pokemon.AddEVs(1, 2, 3, 4, 5, 6);
            pokemon.TryApplyStatus(StatusCondition.Poison);
            _service.TryEvolve(pokemon, _service.GetEvolutionRule(pokemon));
            PlayerParty.TryAddMonster(pokemon);
            PlayerParty.ActivePokemon = pokemon;
            int expectedHP = pokemon.CurrentHP;
            int[] expectedIVs = GetIVs(pokemon);

            var catalogObject = new GameObject("EvolutionSaveCatalog");
            _objects.Add(catalogObject);
            SaveAssetCatalog catalog = catalogObject.AddComponent<SaveAssetCatalog>();
            SetField(catalog, "species", new[] { source, target });
            SetField(catalog, "skills", new[] { oldSkill });
            SetField(catalog, "abilities", new[] { ability });
            SetField(catalog, "items", new ItemData[0]);
            var mapper = new SaveGameMapper();
            SaveGameData saved = mapper.CreateSaveData(0, "test", "World", Vector3.zero);
            SaveGameData loaded = JsonUtility.FromJson<SaveGameData>(JsonUtility.ToJson(saved));
            PlayerParty.ResetState();
            mapper.RestoreState(loaded, catalog);

            MonsterRuntime restored = PlayerParty.ActivePokemon;
            Assert.That(restored.Species, Is.SameAs(target));
            Assert.That(restored.Level, Is.EqualTo(30));
            Assert.That(restored.CurrentExp, Is.EqualTo(pokemon.CurrentExp));
            Assert.That(restored.CurrentHP, Is.EqualTo(expectedHP));
            Assert.That(GetIVs(restored), Is.EqualTo(expectedIVs));
            Assert.That(GetEVs(restored), Is.EqualTo(GetEVs(pokemon)));
            Assert.That(restored.ActiveAbility, Is.SameAs(ability));
            Assert.That(restored.CurrentStatus, Is.EqualTo(StatusCondition.Poison));
            Assert.That(restored.EquippedSkills, Is.EqualTo(new[] { oldSkill }));
            Assert.That(restored.CurrentPP[oldSkill], Is.EqualTo(9));
            Assert.That(saved.version, Is.EqualTo(2));
        }

        /// <summary>
        /// 从已绑定引用的预制体创建测试进化面板。
        /// </summary>
        private PokemonEvolutionPanel CreatePanel()
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(
                "Assets/_Game/Prefabs/UI/Pokemon/PokemonEvolutionPanel.prefab");
            GameObject instance = Object.Instantiate(prefab);
            _objects.Add(instance);
            return instance.GetComponent<PokemonEvolutionPanel>();
        }

        /// <summary>
        /// 读取进化面板中通过 Inspector 绑定的确认按钮，模拟真实按钮事件。
        /// </summary>
        /// <param name="panel">需要读取按钮的进化面板。</param>
        private static Button GetConfirmButton(PokemonEvolutionPanel panel)
        {
            return (Button)new SerializedObject(panel).FindProperty("confirmButton").objectReferenceValue;
        }

        /// <summary>
        /// 创建并登记测试结束后需要销毁的配置资源。
        /// </summary>
        /// <typeparam name="T">需要创建的配置资源类型。</typeparam>
        private T CreateAsset<T>() where T : ScriptableObject
        {
            T asset = ScriptableObject.CreateInstance<T>();
            _objects.Add(asset);
            return asset;
        }

        /// <summary>
        /// 创建具有唯一标识的测试精灵种族。
        /// </summary>
        /// <param name="displayName">精灵显示名称。</param>
        /// <param name="id">精灵种族编号。</param>
        private PokemonSpeciesData CreateSpecies(string displayName, int id)
        {
            PokemonSpeciesData species = CreateAsset<PokemonSpeciesData>();
            species.ID = id;
            species.name = $"evolution-species-{id}";
            species.DisplayName = displayName;
            return species;
        }

        /// <summary>
        /// 为测试种族配置一条等级进化规则。
        /// </summary>
        /// <param name="source">进化前种族。</param>
        /// <param name="target">进化后种族。</param>
        /// <param name="level">允许进化的最低等级。</param>
        private static PokemonEvolutionRule AddRule(PokemonSpeciesData source, PokemonSpeciesData target, int level)
        {
            var rule = new PokemonEvolutionRule();
            SetField(rule, "targetSpecies", target);
            SetField(rule, "requiredLevel", level);
            SetField(source, "evolutionRules", new List<PokemonEvolutionRule> { rule });
            return rule;
        }

        /// <summary>
        /// 按固定顺序读取六项个体值，验证进化和存读档不会重新生成个体天赋。
        /// </summary>
        /// <param name="pokemon">需要读取个体值的精灵。</param>
        private static int[] GetIVs(MonsterRuntime pokemon)
        {
            return new[] { pokemon.IvHP, pokemon.IvAttack, pokemon.IvDefense,
                pokemon.IvSpeed, pokemon.IvSpecialAttack, pokemon.IvSpecialDefense };
        }

        /// <summary>
        /// 按固定顺序读取六项努力值，验证进化和存读档完整保留成长状态。
        /// </summary>
        /// <param name="pokemon">需要读取努力值的精灵。</param>
        private static int[] GetEVs(MonsterRuntime pokemon)
        {
            return new[] { pokemon.EvHP, pokemon.EvAttack, pokemon.EvDefense,
                pokemon.EvSpeed, pokemon.EvSpecialAttack, pokemon.EvSpecialDefense };
        }

        /// <summary>
        /// 为测试对象写入 Inspector 对应的私有序列化字段。
        /// </summary>
        /// <param name="target">需要设置字段的对象。</param>
        /// <param name="name">私有字段名称。</param>
        /// <param name="value">需要写入的字段值。</param>
        private static void SetField(object target, string name, object value)
        {
            target.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic).SetValue(target, value);
        }
    }
}
