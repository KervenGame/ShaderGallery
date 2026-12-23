# ShaderGallery

![Unity](https://img.shields.io/badge/Unity-6000.0.46f1-black?logo=unity&logoColor=white)
![URP](https://img.shields.io/badge/URP-17.0.1-2f6feb)
![License](https://img.shields.io/badge/License-MIT-green)

![主展厅](Screenshots/Gallery_Preview.png)

点击卡片进入对应效果，演示内按 ESC 返回展厅。

![效果演示](Screenshots/ShaderGallery_Demo.gif)

*13 个效果循环演示（32 秒 GIF）*

| 全息投影 | 能量球 | 溶解 |
| --- | --- | --- |
| ![全息投影](Screenshots/Hologram_Preview.png) | ![能量球](Screenshots/EnergyOrb_Preview.png) | ![溶解](Screenshots/Dissolve_Preview.png) |
| **卡通水面** | **屏幕后处理** | **技能范围指示圈** |
| ![卡通水面](Screenshots/ToonWater_Preview.png) | ![屏幕后处理](Screenshots/ScreenFX_Preview.png) | ![技能范围指示圈](Screenshots/SkillRange_Preview.png) |
| **流光材质** | **传送门** | **冰冻 / 石化** |
| ![流光材质](Screenshots/FlowMap_Preview.png) | ![传送门](Screenshots/Portal_Preview.png) | ![冰冻 / 石化](Screenshots/Freeze_Preview.png) |
| **体积光** | **屏幕空间折射** | **描边 + 卡渲** |
| ![体积光](Screenshots/VolumetricLight_Preview.png) | ![屏幕空间折射](Screenshots/ScreenRefraction_Preview.png) | ![描边 + 卡渲](Screenshots/ToonCel_Preview.png) |
| **自定义光照模型** | | |
| ![自定义光照模型](Screenshots/CustomLighting_Preview.png) | | |

基于 Unity URP 的手写 HLSL 特效展示库。每个效果做成独立展台，支持编辑模式与运行时实时调参，并附带实现原理文档、踩坑记录和一键重建脚本。

## 技术栈

- Unity 6000.0.46f1（Unity 6 LTS）
- Universal Render Pipeline 17.0.1
- 手写 HLSL（URP ShaderLab + HLSL，复杂效果直接写 Shader，便于阅读与调优）
- UGUI 运行时调参面板（`RuntimeParameterUI` 自动生成）

## 效果一览

| 效果 | 场景 | 核心技术 | 文档 |
| --- | --- | --- | --- |
| **主展厅 Gallery** | `Assets/Demo/Scenes/Gallery.unity` | 13 效果统一入口：卡片列表 + 大图预览 + 场景加载 + ESC 返回 | [Gallery.md](Assets/Docs/Gallery.md) |
| 全息投影 Hologram | `Assets/Demo/Scenes/Hologram.unity` | 菲涅尔边缘光 + 扫描线 + 流动噪声 + 闪烁，叠加混合 | [Hologram.md](Assets/Docs/Hologram.md) |
| 能量球 EnergyOrb | `Assets/Demo/Scenes/EnergyOrb.unity` | 双 Pass 加法混合、顶点正弦波、流动噪声、脉冲、Bloom | [EnergyOrb.md](Assets/Docs/EnergyOrb.md) |
| 溶解 Dissolve | `Assets/Demo/Scenes/Dissolve.unity` | 双 Pass 裁剪（外壁 PBR + 烧穿内壁）、3D 值噪声 + 世界高度渐变、烧灼边缘 | [Dissolve.md](Assets/Docs/Dissolve.md) |
| 卡通水面 ToonWater | `Assets/Demo/Scenes/ToonWater.unity` | 顶点波浪 + 解析法线、深度差岸线泡沫、三档卡通色阶、量化高光 | [ToonWater.md](Assets/Docs/ToonWater.md) |
| 屏幕后处理 ScreenFX | `Assets/Demo/Scenes/ScreenFX.unity` | 全屏 Quad 采样 `_CameraOpaqueTexture`：9 抽头高斯模糊、噪声 UV 扭曲、自下而上热浪 | [ScreenFX.md](Assets/Docs/ScreenFX.md) |
| 技能范围指示圈 SkillRange | `Assets/Demo/Scenes/SkillRange.unity` | 极坐标 SDF 程序化绘制：径向填充、发光波前、旋转虚线环、雷达扫描、施法闪光 | [SkillRange.md](Assets/Docs/SkillRange.md) |
| 流光材质 FlowMap | `Assets/Demo/Scenes/FlowMap.unity` | 流向图 RG 编码方向 + 双相位流动采样 + ridged 噪声亮丝 + Bloom | [FlowMap.md](Assets/Docs/FlowMap.md) |
| 传送门 Portal | `Assets/Demo/Scenes/Portal.unity` | 极坐标漩涡噪声 + 螺旋臂 + 中心亮核 + 脉冲光环，环形石阵 + 紫色点光 + Bloom | [Portal.md](Assets/Docs/Portal.md) |
| 冰冻 / 石化 Freeze | `Assets/Demo/Scenes/Freeze.unity` | PBR 混合：3D 噪声 + 世界高度推进、3D Voronoi 结晶面 / 裂纹、菲涅尔边缘光、前沿发光 | [Freeze.md](Assets/Docs/Freeze.md) |
| 体积光 VolumetricLight | `Assets/Demo/Scenes/VolumetricLight.unity` | 全屏光线步进：深度重建 + 主光阴影采样、Henyey-Greenstein 相位、高通去雾 | [VolumetricLight.md](Assets/Docs/VolumetricLight.md) |
| 屏幕空间折射 ScreenRefraction | `Assets/Demo/Scenes/ScreenRefraction.unity` | 采样 `_CameraOpaqueTexture` 做折射：IOR 折射 + RGB 色散、Beer-Lambert 吸收、磨砂模糊、菲涅尔反射 | [ScreenRefraction.md](Assets/Docs/ScreenRefraction.md) |
| 描边 + 卡渲 ToonCel | `Assets/Demo/Scenes/ToonCel.unity` | 反向外扩描边（屏幕空间等宽）+ `N·L` 色阶卡渲、硬边高光、菲涅尔边缘光 | [ToonCel.md](Assets/Docs/ToonCel.md) |
| 自定义光照模型 CustomLighting | `Assets/Demo/Scenes/CustomLighting.unity` | 手写 BRDF：Lambert / Half-Lambert / Oren-Nayar / Minnaert / 次表面 / Kajiya-Kay 各向异性六种模型并排对照 | [CustomLighting.md](Assets/Docs/CustomLighting.md) |

每个效果在 `Assets/Shaders/` 下有同名 `.shader`，在 `Assets/Materials/` 下有同名 `.mat`，实现细节与完整参数表见各自文档。

## 快速开始

1. 用 Unity Hub 打开本仓库根目录（Unity 6000.0.46f1）
2. 首次打开工程会自动进入**主展厅**；之后可通过菜单 `ShaderGallery → 打开主展厅` 进入
3. 主展厅里点击卡片或按回车进入效果演示，演示内按 **ESC** 返回展厅
4. 也可以直接用菜单 `ShaderGallery → 打开xx演示场景` 跳到某个效果
5. 点 Play：左上角自动生成调参滑条；除屏幕后处理（固定机位）外，鼠标拖拽旋转视角、滚轮缩放
   - 溶解 / 冰冻石化：按空格立即重播；取消控制器 `autoPlay` 后可手动拖进度
   - 技能范围指示圈：自动充能并在充满时闪光，按空格立即重新充能
   - 卡通水面 / 流光材质 / 传送门：动画随 `_Time` 自动流动
   - 屏幕后处理：三种效果强度可独立调 0，组合观察
6. 不点 Play 也可以选中场景主体物体，在 `MaterialParameterPanel` 中拖动数值实时预览

## 效果清单

### 第一阶段 · 基础（已完成）
- [x] 全息投影（Hologram）
- [x] 能量球 / Loading 水球（EnergyOrb）
- [x] 溶解效果（Dissolve）
- [x] 卡通水面（ToonWater）

### 第二阶段 · 进阶（已完成）
- [x] 屏幕后处理：模糊 / 扭曲 / 热浪（ScreenFX）
- [x] 技能范围指示圈（SkillRange）
- [x] 流光材质（FlowMap）
- [x] 传送门效果（Portal）
- [x] 冰冻 / 石化渐变材质（Freeze）

### 第三阶段 · 高级
- [x] 体积光 / God Rays（VolumetricLight）
- [x] 屏幕空间折射（ScreenRefraction）
- [x] 描边 + 卡渲风格化渲染（ToonCel）
- [x] 自定义光照模型（CustomLighting）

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
│   │   └── Scenes/            # 主展厅 + 13 个效果场景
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
│   │   └── Editor/            # 场景构建器、网格工厂、预览渲染、菜单
│   └── Docs/                  # 每个效果的原理文档
├── Screenshots/               # 效果预览图
├── ProjectSettings/           # Unity 项目设置
└── README.md
```

## 开发计划

- 第 1-2 周：搭项目骨架 + 完成第一阶段 4 个效果（已完成）
- 第 3-6 周：第二阶段 5 个效果（已完成）
- 第 7-10 周：第三阶段 + 主展厅整合 + README 打磨（已完成）
- 第 11 周：录 GIF（已完成）、写博客、开源发布

## 开源协议

本项目基于 [MIT License](LICENSE) 开源，可自由用于学习、修改与商业项目。

## 参考

- [林新发：Unity ShaderGraph 使用教程与各种特效案例](https://linxinfa.blog.csdn.net/article/details/108049048)












