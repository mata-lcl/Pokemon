using Pokemon.CardGame;
using Spine.Unity;
using UnityEngine;

namespace Pokemon.CardPack
{
    public enum CardStock { [InspectorName("纸质")] Paper, [InspectorName("透明")] Transparent }
    public enum GemPrintProcess { Plain, Energy, PokeBall, Star, Facet, MasterBall, Stamp, Illustration }
    public enum GemEnergy
    {
        [InspectorName("雷")] Lightning, [InspectorName("斗")] Fighting, [InspectorName("无色")] Colorless,
        [InspectorName("水")] Water, [InspectorName("草")] Grass, [InspectorName("钢")] Metal,
        [InspectorName("火")] Fire, [InspectorName("超能")] Psychic
    }
    public enum CardFinish
    {
        [InspectorName("按品质")] ByGrade,
        [InspectorName("无")] None,
        [InspectorName("金箔 · 蚀刻")] Gold,
        [InspectorName("彩虹镭射 · 蚀刻")] Rainbow,
        [InspectorName("插画闪 · 星点")] Holo,
        [InspectorName("反向闪 · 精灵球纹")] PokeBall,
        [InspectorName("反向闪 · 大师球纹")] MasterBall
    }
    public enum CardArtLayout { [InspectorName("上方画框")] Framed, [InspectorName("全幅插图")] Full }
    public enum CardIllustrationSource
    {
        [InspectorName("图片 / 插画预制体")] ImageOrPrefab,
        [InspectorName("Spine 动画")] Spine,
        [InspectorName("使用预制体主体")] Template
    }

    [CreateAssetMenu(menuName = "卡包/卡面")]
    public sealed class PackCard : ScriptableObject
    {
        [SerializeField, HideInInspector] private string collectionId;
        public string CollectionId => collectionId;
        [SerializeField, InspectorName("对战卡牌")] private CardStats stats;
        [SerializeField, InspectorName("卡面标题")] private string edition;
        [SerializeField, InspectorName("印刷卡名称")] private string printName;
        [SerializeField, InspectorName("共享基础卡面")] private Sprite printFace;
        [SerializeField, InspectorName("印刷工艺材质")] private Material printMaterial;
        [SerializeField, InspectorName("纹章属性")] private GemEnergy printEnergy;
        [SerializeField, InspectorName("印章放在左侧")] private bool stampOnLeft;
        [SerializeField, InspectorName("宝石包印刷编号（0 保留底图编号）")] private int printNumber;
        [SerializeField, InspectorName("插画预制体")] private RectTransform artwork;
        [SerializeField, InspectorName("卡牌品质")] private CardGrade grade;
        [SerializeField, InspectorName("卡体样式")] private CardStock stock;
        [SerializeField, InspectorName("箔光效果")] private CardFinish finish;
        [SerializeField, InspectorName("SSR 插图布局")] private CardArtLayout ssrLayout;
        [SerializeField, InspectorName("背景 Sprite")] private Sprite backgroundSprite;
        [SerializeField, InspectorName("插图 Sprite（优先显示）")] private Sprite illustration;
        [SerializeField, InspectorName("插图来源")] private CardIllustrationSource illustrationSource;
        [SerializeField, InspectorName("Spine 骨骼数据")] private SkeletonDataAsset spineData;
        [SerializeField, SpineAnimation(dataField: "spineData")] private string spineAnimation;
        [SerializeField, Range(0.1f, 4f), InspectorName("插图缩放")] private float illustrationScale = 1f;
        [SerializeField, InspectorName("插图偏移")] private Vector2 illustrationOffset;

        public CardStats Stats => stats;
        public string DisplayName => IsPrint ? printName : stats.CardName;
        public bool IsPrint => printFace != null;
        public Sprite PrintFace => printFace;
        public Material PrintMaterial => printMaterial;
        public GemEnergy PrintEnergy => printEnergy;
        public bool StampOnLeft => stampOnLeft;
        public int PrintNumber => printNumber;
        public string Edition => edition;
        public RectTransform Artwork => artwork;
        public Sprite BackgroundSprite => backgroundSprite;
        public CardGrade Grade => grade;
        public Sprite Illustration => illustration;
        public float IllustrationScale => illustrationScale;
        public Vector2 IllustrationOffset => illustrationOffset;
        public CardIllustrationSource IllustrationSource => illustrationSource;
        public SkeletonDataAsset SpineData => spineData;
        public Spine.Animation SpineClip
        {
            get
            {
                var data = spineData == null ? null : spineData.GetSkeletonData(true);
                if (data == null || data.Animations.Count == 0)
                    return null;
                if (!string.IsNullOrEmpty(spineAnimation))
                    return data.FindAnimation(spineAnimation);
                return data.FindAnimation("standby_loop") ?? data.Animations.Items[0];
            }
        }
        public CardStock Stock => stock;
        public CardArtLayout ArtLayout => IsPrint || grade == CardGrade.UR ? CardArtLayout.Full :
            grade == CardGrade.SSR ? ssrLayout : CardArtLayout.Framed;
        public CardFinish Finish => grade < CardGrade.SSR ? CardFinish.None : finish != CardFinish.ByGrade ? finish :
            grade == CardGrade.UR ? CardFinish.Rainbow : grade == CardGrade.SSR ? CardFinish.Gold : CardFinish.None;
    }

    public sealed class DrawnPackCard
    {
        private readonly CardTrait[] traits;
        public PackCard Definition { get; }
        public System.Collections.Generic.IReadOnlyList<CardTrait> Effects => traits;
        public string TagLine => string.Join("\n", System.Array.ConvertAll(traits, trait => trait.Description));

        /// <summary>将一份卡面和本次获得的词条记录为独立卡牌。</summary>
        /// <param name="definition">共享的卡面配置。</param>
        /// <param name="traits">本次抽取的词条。</param>
        public DrawnPackCard(PackCard definition, CardTrait[] traits)
        {
            Definition = definition;
            this.traits = traits;
        }

        /// <summary>
        /// 累加同属性词条的百分比，并将最终属性四舍五入为整数。
        /// </summary>
        /// <param name="attribute">需要结算的属性。</param>
        public int EffectiveValue(CardAttribute attribute)
        {
            int bonus = 0;
            foreach (CardTrait trait in traits)
                if (trait.Attribute == attribute)
                    bonus += trait.Percent;
            return (int)((Definition.Stats.BaseValue(attribute) * (100L + bonus) + 50) / 100);
        }
    }
}
