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
                Tags = "高斯模糊 · 噪声扭曲 · 热浪",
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
            }
        };
    }
}




