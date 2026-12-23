namespace ShaderGallery.Gallery
{
    /// <summary>
    /// 展厅目录：13 个效果的元数据（名称、场景、缩略图、标签）。
    /// 新增效果时在这里加一项即可，Hub UI 会自动多出一张卡片。
    /// </summary>
    public static class GalleryCatalog
    {
        /// <summary>主展厅场景名（同时需要是 Build Settings 的第一项）。</summary>
        public const string HubScene = "Gallery";

        public sealed class Entry
        {
            public string DisplayName;
            public string EnglishName;
            public string SceneName;
            public string Thumbnail;   // Resources 下的相对路径（不含扩展名）
            public string Tags;
            public string Description;
        }

        public static readonly Entry[] Entries =
        {
            new Entry
            {
                DisplayName = "全息投影",
                EnglishName = "Hologram",
                SceneName = "Hologram",
                Thumbnail = "GalleryPreviews/Hologram_Preview",
                Tags = "菲涅尔 · 扫描线 · 信号闪烁",
                Description = "半透明全息质感，带扫描线与不稳定信号抖动，用于通讯投影、角色出场。"
            },
            new Entry
            {
                DisplayName = "能量球",
                EnglishName = "Energy Orb",
                SceneName = "EnergyOrb",
                Thumbnail = "GalleryPreviews/EnergyOrb_Preview",
                Tags = "双 Pass · 顶点波动 · Bloom",
                Description = "内外双 Pass 加法混合形成体积发光，适合 Loading 充能、能量核心。"
            },
            new Entry
            {
                DisplayName = "溶解",
                EnglishName = "Dissolve",
                SceneName = "Dissolve",
                Thumbnail = "GalleryPreviews/Dissolve_Preview",
                Tags = "噪声裁剪 · 高度推进 · 烧灼边缘",
                Description = "沿世界高度自下而上烧穿，边缘发光，用于怪物死亡、传送消失。"
            },
            new Entry
            {
                DisplayName = "卡通水面",
                EnglishName = "Toon Water",
                SceneName = "ToonWater",
                Thumbnail = "GalleryPreviews/ToonWater_Preview",
                Tags = "顶点波浪 · 深度泡沫 · 三档色阶",
                Description = "风格化水面：解析法线、岸边泡沫与量化高光，适配卡通渲染。"
            },
            new Entry
            {
                DisplayName = "屏幕后处理",
                EnglishName = "Screen FX",
                SceneName = "ScreenFX",
                Thumbnail = "GalleryPreviews/ScreenFX_Preview",
                Tags = "马赛克色阶 · 水波纹 · 模糊扭曲热浪",
                Description = "采样不透明纹理做全屏效果，三种强度可独立调节。"
            },
            new Entry
            {
                DisplayName = "技能范围指示圈",
                EnglishName = "Skill Range",
                SceneName = "SkillRange",
                Thumbnail = "GalleryPreviews/SkillRange_Preview",
                Tags = "极坐标 SDF · 波前 · 雷达扫描",
                Description = "程序化绘制范围圈：径向填充、发光波前、旋转虚线环与施法闪光。"
            },
            new Entry
            {
                DisplayName = "流光材质",
                EnglishName = "Flow Map",
                SceneName = "FlowMap",
                Thumbnail = "GalleryPreviews/FlowMap_Preview",
                Tags = "流向图 · 双相位流动 · 亮丝",
                Description = "RG 编码方向 + 双相位采样，能量沿表面流动，用于武器、装备强化。"
            },
            new Entry
            {
                DisplayName = "传送门",
                EnglishName = "Portal",
                SceneName = "Portal",
                Thumbnail = "GalleryPreviews/Portal_Preview",
                Tags = "极坐标漩涡 · 螺旋臂 · 辉光",
                Description = "极坐标噪声漩涡与中心亮核，配合环形石阵与点光源。"
            },
            new Entry
            {
                DisplayName = "冰冻 / 石化",
                EnglishName = "Freeze",
                SceneName = "Freeze",
                Thumbnail = "GalleryPreviews/Freeze_Preview",
                Tags = "3D 噪声 · Voronoi 结晶 · 前沿发光",
                Description = "PBR 材质混合：结晶面 / 裂纹纹理从下往上推进，前沿发光。"
            },
            new Entry
            {
                DisplayName = "体积光",
                EnglishName = "Volumetric Light",
                SceneName = "VolumetricLight",
                Thumbnail = "GalleryPreviews/VolumetricLight_Preview",
                Tags = "光线步进 · 阴影采样 · 前向散射",
                Description = "沿视线步进采样主光阴影，配合 Henyey-Greenstein 相位函数，形成体积光柱。"
            },
            new Entry
            {
                DisplayName = "屏幕空间折射",
                EnglishName = "Screen Space Refraction",
                SceneName = "ScreenRefraction",
                Thumbnail = "GalleryPreviews/ScreenRefraction_Preview",
                Tags = "不透明纹理 · 色散 · 菲涅尔",
                Description = "玻璃球 / 方块 / 圆环采样屏幕不透明纹理做折射，叠加色散、吸收、磨砂与菲涅尔反射。"
            },
            new Entry
            {
                DisplayName = "描边 + 卡渲",
                EnglishName = "Toon Cel",
                SceneName = "ToonCel",
                Thumbnail = "GalleryPreviews/ToonCel_Preview",
                Tags = "反向外扩描边 · 色阶量化 · 硬边高光",
                Description = "反向外扩描边 + N·L 色阶卡渲：可调色阶数量、硬边高光与边缘光，另带像素级描边宽度。"
            },
            new Entry
            {
                DisplayName = "自定义光照模型",
                EnglishName = "Custom Lighting",
                SceneName = "CustomLighting",
                Thumbnail = "GalleryPreviews/CustomLighting_Preview",
                Tags = "Oren-Nayar · Minnaert · 各向异性",
                Description = "自己实现 BRDF：Lambert / Half-Lambert / Oren-Nayar / Minnaert / 次表面 / 各向异性六种模型并排对照。"
            },
            new Entry
            {
                DisplayName = "局部溶解",
                EnglishName = "Proximity Dissolve",
                SceneName = "ProximityDissolve",
                Thumbnail = "GalleryPreviews/ProximityDissolve_Preview",
                Tags = "球心距离场 · 侵蚀核心 · 右键牵引",
                Description = "以运动核心的世界坐标计算球形距离场并叠加 3D 噪声，核心靠近哪里就局部蚀穿哪里并留下等离子发光边；按住右键可用鼠标牵引核心。"
            },
            new Entry
            {
                DisplayName = "模型裁切",
                EnglishName = "Model Slice",
                SceneName = "ModelSlice",
                Thumbnail = "GalleryPreviews/ModelSlice_Preview",
                Tags = "平面方程 · 倾斜裁切 · 截面网格",
                Description = "沿任意倾斜平面裁切物体，激光切缘 + 抗锯齿技术网格断面，阴影与深度同步裁剪；带跟随切面的激光指示框。"
            },
            new Entry
            {
                DisplayName = "积雪覆盖",
                EnglishName = "Snow Cover",
                SceneName = "SnowCover",
                Thumbnail = "GalleryPreviews/SnowCover_Preview",
                Tags = "N·Up 阈值 · 噪声雪线 · 雪晶闪点",
                Description = "用法线与正上方点积叠加噪声控制积雪，平顶先积、竖壁不积；支持进度落雪/融雪、视角相关雪晶闪点与阴影投射。"
            },
            new Entry
            {
                DisplayName = "无贴图火焰",
                EnglishName = "Procedural Fire",
                SceneName = "Fire",
                Thumbnail = "GalleryPreviews/Fire_Preview",
                Tags = "双层 Voronoi · 无贴图 · 火光闪烁",
                Description = "双层 Voronoi 融合 + 内外距离场遮罩程序化生成火舌，不依赖任何贴图；星形交叉面片立体燃烧，配柴堆石圈与同步闪烁火光。"
            },
            new Entry
            {
                DisplayName = "无贴图闪电",
                EnglishName = "Procedural Lightning",
                SceneName = "Lightning",
                Thumbnail = "GalleryPreviews/Lightning_Preview",
                Tags = "噪声折线 · 自动分叉 · 多重回击",
                Description = "多倍频噪声折线主干 + 垂直投影距离分支，每次闪击换随机种子生成新形状；多重回击频闪联动点光，面片自动朝向相机。"
            },
            new Entry
            {
                DisplayName = "Loading 水球",
                EnglishName = "Liquid Loading",
                SceneName = "LiquidLoading",
                Thumbnail = "GalleryPreviews/LiquidLoading_Preview",
                Tags = "UV 液面 · 双波叠加 · Quad/UI 通用",
                Description = "纯 UV 圆遮罩 + 双正弦液面 + 上升气泡的 2D 水球，同一份手写 HLSL 同时驱动 3D Quad 和 UGUI Image，水位循环充能。"
            },
            new Entry
            {
                DisplayName = "Decal 法阵投影",
                EnglishName = "Decal Magic Circle",
                SceneName = "DecalMagicCircle",
                Thumbnail = "GalleryPreviews/DecalMagicCircle_Preview",
                Tags = "DecalProjector · 符文法阵 · 凹凸贴合",
                Description = "URP Decal Projector 把程序化符文法阵投到高低错落石块、斜面与地面之上，法阵原地旋转呼吸，外圈配手写能量光环。"
            },
            new Entry
            {
                DisplayName = "模型涂鸦",
                EnglishName = "Model Graffiti",
                SceneName = "ModelGraffiti",
                Thumbnail = "GalleryPreviews/ModelGraffiti_Preview",
                Tags = "UV 画笔 · 像素涂抹 · 右键涂鸦",
                Description = "可读写画布贴图 + 软圆笔刷把霓虹色彩直接喷到 UV 上；按住右键在模型表面涂鸦，空格重播，数字键 1-6 换画笔色。"
            },
            new Entry
            {
                DisplayName = "刮刮乐",
                EnglishName = "Scratch Card",
                SceneName = "ScratchCard",
                Thumbnail = "GalleryPreviews/ScratchCard_Preview",
                Tags = "遮罩擦除 · 金属涂层 · 刮痕亮边",
                Description = "UGUI 奖品卡覆盖金属扭索纹涂层，左键刮动实时擦除遮罩露出大奖；刮痕边缘带金属剥光亮边并统计刮开百分比。"
            },
            new Entry
            {
                DisplayName = "子弹拖尾",
                EnglishName = "Bullet Trail",
                SceneName = "BulletTrail",
                Thumbnail = "GalleryPreviews/BulletTrail_Preview",
                Tags = "TrailRenderer · 能量流光 · 头尾渐变",
                Description = "三枚彩色发光弹丸穿梭霓虹靶环，TrailRenderer 拖尾叠加横向羽化、中心亮核与滚动流光丝，头部炽亮尾端消散。"
            },
            new Entry
            {
                DisplayName = "粒子溶解",
                EnglishName = "Particle Dissolve",
                SceneName = "ParticleDissolve",
                Thumbnail = "GalleryPreviews/ParticleDissolve_Preview",
                Tags = "ParticleSystem · 粒子噪声 · 烧灼边",
                Description = "ParticleSystem 粒子群用顶点色 Alpha 作稳定随机种子驱动独特噪声图案，在喷涌上升中被波浪式灼烧出洞并消散。"
            },
            new Entry
            {
                DisplayName = "2D 描边",
                EnglishName = "2D Sprite Outline",
                SceneName = "SpriteOutline2D",
                Thumbnail = "GalleryPreviews/SpriteOutline2D_Preview",
                Tags = "邻域 Alpha · 彩虹流光 · 不规则描边",
                Description = "对精灵 Alpha 做邻域膨胀提取外轮廓：支持等宽规则描边、彩虹流光描边、噪声宽度调制的不规则描边与柔和外发光。"
            },
            new Entry
            {
                DisplayName = "UI 过场",
                EnglishName = "UI Transition",
                SceneName = "UITransition",
                Thumbnail = "GalleryPreviews/UITransition_Preview",
                Tags = "四模式转场 · 亮边扫描 · 进度可调",
                Description = "两套 UI 面板间的手写过场：噪声溶解、斜切扫场、圆形扩散、百叶窗格四种模式，带发光过渡前沿与进度/模式滑条。"
            },
            new Entry
            {
                DisplayName = "不锈钢与冰晶",
                EnglishName = "Metal & Ice",
                SceneName = "MetalIce",
                Thumbnail = "GalleryPreviews/MetalIce_Preview",
                Tags = "视角UV偏移 · 拉丝金属 · 冰晶晶格",
                Description = "切线空间 View Direction 驱动 UV 偏移模拟视差纹，左侧不锈钢拉丝棚灯反射与右侧 Voronoi 冰晶晶格并排，可连续互化。"
            },
            new Entry
            {
                DisplayName = "红旗飘飘",
                EnglishName = "Flag Wave",
                SceneName = "FlagWave",
                Thumbnail = "GalleryPreviews/FlagWave_Preview",
                Tags = "UV.x 旗根固定 · 顶点波场 · 动态旗影",
                Description = "UV.x 权重锁定旗杆根部，叠加正弦与噪声顶点位移并有限差分重算法线；带五角徽章，ShadowCaster 同步投出飘动旗影。"
            }
        };
    }
}




