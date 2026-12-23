# ShaderGallery

![Unity](https://img.shields.io/badge/Unity-6000.0.46f1-black?logo=unity&logoColor=white)
![URP](https://img.shields.io/badge/URP-17.0.1-2f6feb)
![License](https://img.shields.io/badge/License-MIT-green)

![主展厅](Screenshots/Gallery_Preview.png)

点击卡片进入对应效果，演示内按 ESC 返回展厅。

![效果演示](Screenshots/ShaderGallery_Demo.gif)

*19 个效果循环演示（48 秒 GIF，带中英文名称角标）*

| 全息投影 | 能量球 | 溶解 |
| --- | --- | --- |
| ![全息投影](Screenshots/Hologram_Preview.png) | ![能量球](Screenshots/EnergyOrb_Preview.png) | ![溶解](Screenshots/Dissolve_Preview.png) |
| **卡通水面** | **屏幕后处理** | **技能范围指示圈** |
| ![卡通水面](Screenshots/ToonWater_Preview.png) | ![屏幕后处理](Screenshots/ScreenFX_Preview.png) | ![技能范围指示圈](Screenshots/SkillRange_Preview.png) |
| **流光材质** | **传送门** | **冰冻 / 石化** |
| ![流光材质](Screenshots/FlowMap_Preview.png) | ![传送门](Screenshots/Portal_Preview.png) | ![冰冻 / 石化](Screenshots/Freeze_Preview.png) |
| **体积光** | **屏幕空间折射** | **描边 + 卡渲** |
| ![体积光](Screenshots/VolumetricLight_Preview.png) | ![屏幕空间折射](Screenshots/ScreenRefraction_Preview.png) | ![描边 + 卡渲](Screenshots/ToonCel_Preview.png) |
| **自定义光照模型** | **局部溶解** | **模型裁切** |
| ![自定义光照模型](Screenshots/CustomLighting_Preview.png) | ![局部溶解](Screenshots/ProximityDissolve_Preview.png) | ![模型裁切](Screenshots/ModelSlice_Preview.png) |
| **积雪覆盖** | **无贴图火焰** | **无贴图闪电** |
| ![积雪覆盖](Screenshots/SnowCover_Preview.png) | ![无贴图火焰](Screenshots/Fire_Preview.png) | ![无贴图闪电](Screenshots/Lightning_Preview.png) |
| **Loading 水球** | | |
| ![Loading 水球](Screenshots/LiquidLoading_Preview.png) | | |

基于 Unity URP 的手写 HLSL 特效展示库。每个效果做成独立展台，支持编辑模式与运行时实时调参，并附带实现原理文档、踩坑记录和一键重建脚本。

## 技术栈

- Unity 6000.0.46f1（Unity 6 LTS）
- Universal Render Pipeline 17.0.1
- 手写 HLSL（URP ShaderLab + HLSL，复杂效果直接写 Shader，便于阅读与调优）
- UGUI 运行时调参面板（`RuntimeParameterUI` 自动生成）

## 效果一览

| 效果 | 场景 | 核心技术 | 文档 |
| --- | --- | --- | --- |
| **主展厅 Gallery** | `Assets/Demo/Scenes/Gallery.unity` | 19 效果统一入口：卡片列表 + 大图预览 + 场景加载 + ESC 返回 | [Gallery.md](Assets/Docs/Gallery.md) |
| 全息投影 Hologram | `Assets/Demo/Scenes/Hologram.unity` | 菲涅尔边缘光 + 扫描线 + 流动噪声 + 闪烁，叠加混合 | [Hologram.md](Assets/Docs/Hologram.md) |
| 能量球 EnergyOrb | `Assets/Demo/Scenes/EnergyOrb.unity` | 双 Pass 加法混合、顶点正弦波、流动噪声、脉冲、Bloom | [EnergyOrb.md](Assets/Docs/EnergyOrb.md) |
| 溶解 Dissolve | `Assets/Demo/Scenes/Dissolve.unity` | 双 Pass 裁剪（外壁 PBR + 烧穿内壁）、3D 值噪声 + 世界高度渐变、烧灼边缘 | [Dissolve.md](Assets/Docs/Dissolve.md) |
| 卡通水面 ToonWater | `Assets/Demo/Scenes/ToonWater.unity` | 顶点波浪 + 解析法线、深度差岸线泡沫、三档卡通色阶、量化高光 | [ToonWater.md](Assets/Docs/ToonWater.md) |
| 屏幕后处理 ScreenFX | `Assets/Demo/Scenes/ScreenFX.unity` | 全屏 Quad 采样 `_CameraOpaqueTexture`：马赛克 + Posterize 色调分离、圆心扩散水波纹、9 抽头高斯模糊、噪声扭曲、热浪（均可独立调 0） | [ScreenFX.md](Assets/Docs/ScreenFX.md) |
| 技能范围指示圈 SkillRange | `Assets/Demo/Scenes/SkillRange.unity` | 极坐标 SDF 程序化绘制：径向填充、发光波前、旋转虚线环、雷达扫描、施法闪光 | [SkillRange.md](Assets/Docs/SkillRange.md) |
| 流光材质 FlowMap | `Assets/Demo/Scenes/FlowMap.unity` | 流向图 RG 编码方向 + 双相位流动采样 + ridged 噪声亮丝 + Bloom | [FlowMap.md](Assets/Docs/FlowMap.md) |
| 传送门 Portal | `Assets/Demo/Scenes/Portal.unity` | 极坐标漩涡噪声 + 螺旋臂 + 中心亮核 + 脉冲光环，环形石阵 + 紫色点光 + Bloom | [Portal.md](Assets/Docs/Portal.md) |
| 冰冻 / 石化 Freeze | `Assets/Demo/Scenes/Freeze.unity` | PBR 混合：3D 噪声 + 世界高度推进、3D Voronoi 结晶面 / 裂纹、菲涅尔边缘光、前沿发光 | [Freeze.md](Assets/Docs/Freeze.md) |
| 体积光 VolumetricLight | `Assets/Demo/Scenes/VolumetricLight.unity` | 全屏光线步进：深度重建 + 主光阴影采样、Henyey-Greenstein 相位、高通去雾 | [VolumetricLight.md](Assets/Docs/VolumetricLight.md) |
| 屏幕空间折射 ScreenRefraction | `Assets/Demo/Scenes/ScreenRefraction.unity` | 采样 `_CameraOpaqueTexture` 做折射：IOR 折射 + RGB 色散、Beer-Lambert 吸收、磨砂模糊、菲涅尔反射 | [ScreenRefraction.md](Assets/Docs/ScreenRefraction.md) |
| 描边 + 卡渲 ToonCel | `Assets/Demo/Scenes/ToonCel.unity` | 反向外扩描边（屏幕空间等宽）+ `N·L` 色阶卡渲、硬边高光、菲涅尔边缘光 | [ToonCel.md](Assets/Docs/ToonCel.md) |
| 自定义光照模型 CustomLighting | `Assets/Demo/Scenes/CustomLighting.unity` | 手写 BRDF：Lambert / Half-Lambert / Oren-Nayar / Minnaert / 次表面 / Kajiya-Kay 各向异性六种模型并排对照 | [CustomLighting.md](Assets/Docs/CustomLighting.md) |
| 局部溶解 ProximityDissolve | `Assets/Demo/Scenes/ProximityDissolve.unity` | 世界球心距离场 + 物体空间 3D 噪声局部蚀穿、右击牵引核心、四 Pass（外壁/内壁/阴影/深度）同步裁剪 | [ProximityDissolve.md](Assets/Docs/ProximityDissolve.md) |
| 模型裁切 ModelSlice | `Assets/Demo/Scenes/ModelSlice.unity` | 任意倾斜平面方程 `clip` 裁切、激光切缘、`fwidth` 抗锯齿网格断面、阴影/深度同步裁剪、激光指示框 | [ModelSlice.md](Assets/Docs/ModelSlice.md) |
| 积雪覆盖 SnowCover | `Assets/Demo/Scenes/SnowCover.unity` | `N·Up` 法线朝向阈值 + 噪声雪线 + 朝向门控、PBR 雪层参数混合、视角相关雪晶闪点、阴影投射 | [SnowCover.md](Assets/Docs/SnowCover.md) |
| 无贴图火焰 Fire | `Assets/Demo/Scenes/Fire.unity` | 双层 Voronoi 融合（特征点扭动）+ 内外距离遮罩 + 三段热色阶，3 张 60° 星形交叉 Quad + 火光闪烁 | [Fire.md](Assets/Docs/Fire.md) |
| 无贴图闪电 Lightning | `Assets/Demo/Scenes/Lightning.unity` | 32 段折线骨架点到线段 SDF + 精确连枝分叉、随机种子多重回击包络、Y 轴广告牌 + 点光同步 | [Lightning.md](Assets/Docs/Lightning.md) |
| Loading 水球 LiquidLoading | `Assets/Demo/Scenes/LiquidLoading.unity` | UV 圆遮罩 + 双正弦液面 + 双层泡沫线 + 上升气泡 + 玻璃高光，同 Shader 同步驱动 3D Quad 与 UGUI Image | [LiquidLoading.md](Assets/Docs/LiquidLoading.md) |

每个效果在 `Assets/Shaders/` 下有同名 `.shader`，在 `Assets/Materials/` 下有同名 `.mat`，实现细节与完整参数表见各自文档。

## 快速开始

1. 用 Unity Hub 打开本仓库根目录（Unity 6000.0.46f1）
2. 首次打开工程会自动进入**主展厅**；之后可通过菜单 `ShaderGallery → 打开主展厅` 进入
3. 主展厅里点击卡片或按回车进入效果演示，演示内按 **ESC** 返回展厅
4. 也可以直接用菜单 `ShaderGallery → 打开xx演示场景` 跳到某个效果
5. 点 Play：左上角自动生成调参滑条；除屏幕后处理（固定机位）外，鼠标拖拽旋转视角、滚轮缩放
   - 溶解 / 冰冻石化 / 积雪覆盖：按空格立即重播；拖进度滑条可手动接管
   - 局部溶解：按住**鼠标右键**牵引侵蚀核心靠近任意物体，按**空格**切换自动游走/悬停
   - 模型裁切：自动往返自上而下裁切，按空格重播；滑条可直接改切面倾斜角与方位角
   - 无贴图闪电：自动间隔闪击且每次换新形状；按空格立即劈一道新闪电；拖「闪击强度」滑条可定格观察
   - Loading 水球：水位循环充能，按空格从 0% 重新充能；左侧 3D Quad 与右侧 UGUI Image 参数同步
   - 技能范围指示圈：自动充能并在充满时闪光，按空格立即重新充能
   - 卡通水面 / 流光材质 / 传送门 / 无贴图火焰：动画随 `_Time` 自动流动
   - 屏幕后处理：模糊 / 马赛克与色调分离 / 水波纹 / 扭曲 / 热浪强度均可独立调 0；按住右键移动水波纹圆心，空格切换圆心自动游走
6. 不点 Play 也可以选中场景主体物体，在 `MaterialParameterPanel` 中拖动数值实时预览

## 效果清单

### 第一阶段 · 基础（已完成）
- [x] 全息投影（Hologram）
- [x] 能量球（EnergyOrb，3D 体积发光球）
- [x] 溶解效果（Dissolve）
- [x] 卡通水面（ToonWater）

### 第二阶段 · 进阶（已完成）
- [x] 屏幕后处理：模糊 / 扭曲 / 热浪（ScreenFX，第四阶段追加马赛克 / 色调分离 / 水波纹）
- [x] 技能范围指示圈（SkillRange）
- [x] 流光材质（FlowMap）
- [x] 传送门效果（Portal）
- [x] 冰冻 / 石化渐变材质（Freeze）

### 第三阶段 · 高级（已完成）
- [x] 体积光 / God Rays（VolumetricLight）
- [x] 屏幕空间折射（ScreenRefraction）
- [x] 描边 + 卡渲风格化渲染（ToonCel）
- [x] 自定义光照模型（CustomLighting）

### 第四阶段 · 第一批：参考案例补全（已完成）
- [x] 物体靠近局部溶解（ProximityDissolve，对应原文 #21）
- [x] 模型裁切（ModelSlice，对应原文 #1：Position 平面方程裁切 + 发光边缘进阶）
- [x] 积雪覆盖（SnowCover，对应原文 #6：`N·Up` + 噪声）
- [x] 无贴图火焰（Fire，对应原文 #13）与无贴图闪电（Lightning，对应原文 #15）
- [x] Loading 水球 / 2D 无贴图水球（LiquidLoading，对应原文 #12 / #26：Quad 与 UGUI Image 双载体）
- [x] 屏幕后处理扩展（ScreenFX 新增原文 #11 马赛克 / 色调分离、#17 圆心水波纹）
- [x] 主展厅扩容：19 张卡片、方向键 `↑` / `↓` 选择并自动滚动可见

## 每个效果的交付标准

1. 手写 HLSL Shader（`Properties` 中文分组，核心算法带注释）
2. 材质与演示场景，配套一键重建脚本（菜单 `ShaderGallery / 构建xx场景`，也支持 `-executeMethod` 命令行调用）
3. 可调参数暴露（Inspector 与材质资产均可调）
4. 运行时调参面板（Play 后滑条实时调节，内容超出屏幕自动滚动）
5. 原理文档（效果目标、核心技术点、参数表、踩坑记录、后续扩展）
6. 预览图（`ScenePreviewRenderer` 离线渲染到 `Screenshots/`）

## 项目结构

```
ShaderGallery/
├── Assets/
│   ├── Shaders/               # 手写 HLSL Shader（每个效果一个）
│   ├── Materials/             # 效果材质与场景配色材质
│   ├── Meshes/                # 程序化生成并缓存的网格
│   ├── Textures/              # 程序化生成的贴图（流向图）
│   ├── Resources/
│   │   └── GalleryPreviews/   # 主展厅缩略图（构建脚本自动同步）
│   ├── Demo/
│   │   └── Scenes/            # 主展厅 + 19 个效果场景
│   ├── Settings/              # URP 管线与 Volume 配置
│   ├── Scripts/
│   │   ├── CameraOrbit/       # 展台相机环绕控制
│   │   ├── ParameterPanel/    # 运行时调参 UI
│   │   ├── Gallery/           # 主展厅：目录、UI、导航、ESC 返回
│   │   ├── Hologram/          # 各效果专属脚本
│   │   ├── EnergyOrb/
│   │   ├── Dissolve/
│   │   ├── SkillRange/
│   │   ├── Freeze/
│   │   ├── ScreenRefraction/  # 折射演示动画控制
│   │   ├── ToonCel/           # 卡渲转台动画
│   │   ├── CustomLighting/    # 自定义光照的灯光环绕
│   │   ├── .../                # 第四阶段新增：ProximityDissolve / ModelSlice / SnowCover / Fire / Lightning / LiquidLoading / ScreenFX
│   │   └── Editor/            # 场景构建器、网格工厂、预览渲染、Phase4SceneBuilder 批处理、菜单
│   └── Docs/                  # 每个效果的原理文档
├── Screenshots/               # 效果预览图
├── ProjectSettings/           # Unity 项目设置
└── README.md
```

## 开发计划

- 第 1-2 周：搭项目骨架 + 完成第一阶段 4 个效果（已完成）
- 第 3-6 周：第二阶段 5 个效果（已完成）
- 第 7-10 周：第三阶段 + 主展厅整合 + README 打磨（已完成）
- 第 11 周：录 GIF（已完成）、开源发布（仓库已推送 GitHub + MIT，Release 待打 Tag）、写博客（待进行）
- 第四阶段 · 第一批：对照参考原文补齐高价值缺口（+6 个独立展台 + ScreenFX 3 种新模式 + 展厅扩容交互，已完成）
- 第四阶段 · 后续候选（第二批，尚未开始）：URP Decal / 深度重建法阵投影、粒子溶解与子弹拖尾、模型涂鸦 / 刮刮乐（RenderTexture 交互）、UI 过场与 2D 描边等（见下方原文对照表）

## 开源协议

本项目基于 [MIT License](LICENSE) 开源，可自由用于学习、修改与商业项目。

## 参考与案例对照

- [林新发：Unity ShaderGraph 使用教程与各种特效案例](https://linxinfa.blog.csdn.net/article/details/108049048)

> 说明：本仓库**参考了原文第五章「实战特效案例」的部分选题**，但**全部以手写 ShaderLab + HLSL 实现（不使用 ShaderGraph）**，并统一接入主展厅、实时调参面板与原理文档；本项目**不是**对原文 30 个案例的逐课复刻。

截至当前（19 个效果展台），原文 30 个案例中：
- **13 个已直接实现**：11 个拥有同名独立展台，另有 2 个（#11 马赛克、#17 水波纹）内置于 `ScreenFX` 展台中（`ScreenFX` 本身也是独立展台）。
- **9 个有相近 / 部分技术覆盖**：菲涅尔、水纹、UV 扭曲、3D 旋涡、屏幕高斯模糊、自发光、表面冰冻、技能指示圈等已有部分形态，但与原文具体形态不完全一致。
- **8 个尚未收录**：见下表「未收录」项。

<details>
<summary>展开查看原文 30 个案例与本仓库逐项对照表</summary>

| 原文编号 | 原文案例 | 覆盖状态 | 本仓库对应 / 说明 |
| --- | --- | --- | --- |
| 1 | 模型裁切 | 已直接实现（独立展台） | `ModelSlice`（倾斜平面裁切 + 切缘发光 + 网格断面） |
| 2 | 模型溶解 | 已直接实现（独立展台） | `Dissolve`（3D 噪声 + 高度推进 + 烧灼边缘） |
| 3 | 边缘光效果 | 相近覆盖 | Fresnel 已用于 Hologram / ToonCel 等多个 Shader；无独立展台与方向性菲涅尔 |
| 4 | 卡通阴影色块 | 已直接实现（独立展台） | `ToonCel`（`N·L` 色阶量化） |
| 5 | 表面水纹叠加 | 部分覆盖 | `ToonWater` 内有滚动水纹；未做通用主贴图水纹叠加材质 |
| 6 | 积雪效果 | 已直接实现（独立展台） | `SnowCover`（`N·Up` + 噪声雪线 + 进度推进） |
| 7 | 不锈钢效果、冰晶效果 | 未收录 | 切线空间 ViewDir 偏移 UV 假反射未做 |
| 8 | UV 抖动效果 | 相近覆盖 | `ScreenFX` 有屏幕 UV 噪声扭曲；非材质贴图 UV 抖动 |
| 9 | 水面上下波动效果 | 相近覆盖 | `ToonWater` 多层正弦顶点波浪（非 Gradient Noise 位移） |
| 10 | 红旗飘飘效果 | 未收录 | 旗根固定权重布料顶点动画未做 |
| 11 | 马赛克效果 | 已直接实现（内置 ScreenFX） | `ScreenFX` 的 `_PixelSize` 像素马赛克 + `_PosterizeSteps` 色调分离 |
| 12 | 无贴图水球效果 | 已直接实现（独立展台） | `LiquidLoading`（UV 圆遮罩 + 双波液面裁剪） |
| 13 | 无贴图火焰效果 | 已直接实现（独立展台） | `Fire`（双层 Voronoi 融合 + 内外距离遮罩） |
| 14 | 无贴图旋涡效果 | 相近覆盖 | `Portal` 极坐标漩涡与螺旋臂（非 Twirl+Voronoi 贴片） |
| 15 | 无贴图闪电效果 | 已直接实现（独立展台） | `Lightning`（折线骨架 SDF 电弧 + 分叉） |
| 16 | 全息效果 | 已直接实现（独立展台） | `Hologram`（扫描线 + Fresnel + 闪烁） |
| 17 | 水波纹效果 | 已直接实现（内置 ScreenFX） | `ScreenFX` 圆心 `sin` 扩散环径向 UV 偏移 |
| 18 | 高斯模糊 | 相近覆盖（屏幕版） | `ScreenFX` 9 抽头高斯模糊（作用于全屏不透明纹理，非 UI 图片模糊） |
| 19 | 自发光 | 部分覆盖 | 多个 Shader 有 emission 输出；无独立自发光贴图叠加展台 |
| 20 | 粒子系统溶解效果 | 未收录 | 待适配 ParticleSystem 顶点流与公告板 UV |
| 21 | 物体靠近局部溶解效果 | 已直接实现（独立展台） | `ProximityDissolve`（世界球心距离场 + 运动核心） |
| 22 | 2D 描边效果 | 未收录 | `ToonCel` 为 3D 反向外扩；Sprite 邻域 Alpha 描边未做 |
| 23 | 子弹拖尾效果 | 未收录 | TrailRenderer / 粒子拖尾未做 |
| 24 | 在模型上涂鸦 | 未收录 | RenderTexture 笔刷写入 UV 未做 |
| 25 | 刮刮乐效果 | 未收录 | RenderTexture 遮罩累积擦除未做 |
| 26 | Loading 水球效果 | 已直接实现（独立展台） | `LiquidLoading`（2D / UI 液面水球，含 UGUI Image；另有 3D `EnergyOrb`） |
| 27 | 卡通水面效果（带边缘泡沫） | 已直接实现（独立展台） | `ToonWater`（顶点波浪 + 深度差泡沫 + 卡通色阶） |
| 28 | 冰块效果（冻住的鸡） | 部分覆盖 | `Freeze` 为表面 PBR 冰冻渐变，`ScreenRefraction` 有玻璃折射；未做包裹角色的透明冰壳 |
| 29 | 技能地面贴花效果 | 相近覆盖 | `SkillRange` 为平面程序化 SDF 圈；原文为法阵贴图深度投影 / URP Decal Projector |
| 30 | UI 过场效果 | 未收录 | UGUI Image 材质过场动画未做 |

</details>













