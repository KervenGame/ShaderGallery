# 不锈钢与冰晶（Metal & Ice Crystal）

![预览](../../Screenshots/MetalIce_Preview.png)

## 效果目标

同一份手写 HLSL 在**抛光拉丝不锈钢**与**晶莹剔透的冰晶**之间切换与连续变形：
- **左侧展台（不锈钢）**：高金属度高光滑度，带拉丝金属视差纹理、暗反射区与锐利棚灯高光带的铬钢质感。
- **右侧展台（冰晶预设）**：冰蓝色半透明观感晶体（PBR 高光模拟）、Voronoi 晶胞分面与冰蓝发光晶界棱线、菲涅尔冰棱冷光。
- 左侧整组可拖动「冰晶化比例」滑条从 `0`（不锈钢）连续滑到 `1`（冰晶），直观看到金属逐渐“冻结”成冰的过渡。整组道具缓慢自转，展示视角变化驱动表面纹理偏移的效果。

对应参考原文案例 **#7「不锈钢效果、冰晶效果，主要节点 View Direction、Tilling And Offset、Simple Noise」**。原文核心原理：**切线空间的 `View Direction` 引发纹理 UV 偏移**（视角越斜，看到的纹理偏移越多，形成视差/假折射错觉），该现象同样适用于冰晶内部纹理流动感。

- Shader：`Assets/Shaders/MetalIce.shader`（`Shader "ShaderGallery/MetalIce"`）
- 材质：`Assets/Materials/MetalIce.mat`（左侧不锈钢，面板主控，`_IceMix=0`）、`Assets/Materials/MetalIce_Crystal.mat`（右侧冰晶预设，`_IceMix=1`）
- 场景：`Assets/Demo/Scenes/MetalIce.unity`
- 控制器：`Assets/Scripts/MetalIce/MetalIceController.cs`
- 构建器：`Assets/Scripts/Editor/MetalIceSceneBuilder.cs`

## 实现方式

手写 HLSL（URP Opaque PBR，`UniversalFragmentPBR` + `ShadowCaster` + `DepthOnly` 三个不同 LightMode 的 Pass，`HLSLINCLUDE` 共享 CBUFFER 满足 SRP Batcher）。

## 核心技术点

### 1. 切线空间 `View Direction` 计算 UV 偏移（原文 #7 核心）
顶点着色器输出世界法线 `N` 与切线 `T`，片元中构建正交基 `T`（对 `N` 做 Gram-Schmidt 正交化）与副切线 `B = cross(N, T)`，把世界空间视线方向 `V` 投影到切线空间：
```hlsl
float3 viewTS = float3(dot(V, T), dot(V, B), dot(V, N));
float2 uvShift = input.uv * _Tiling + viewTS.xy * _ViewShift + float2(_Time.y * _FlowSpeed, ...);
```
- 当视线正对表面法线（`V` 平行 `N`）时 `viewTS.xy ≈ (0,0)`，UV 不偏移；当你绕着转、视线斜掠表面时 `viewTS.xy` 变大，采样坐标 `uvShift` 被推向一侧——纹理就像在材料内部有厚度一样“往里看/跟着视角滑”。
- `_ViewShift`（视角 UV 偏移强度，可为正可为负）直接控制这种视角视差强度；`_Tiling` 控制基础平铺密度；`_FlowSpeed` 叠加缓慢的自流动。

### 2. 不锈钢质感：高反差铬钢反射 + 拉丝细节
不锈钢之所以像镜子金属而不是白瓷，关键在于**明暗强反差**（一开始给均匀亮白结果像陶瓷，后来才调对）：
- **拉丝纹理**：`uvShift` 的 Y 方向施加 `_BandFrequency` 高频噪声带，形成细密拉丝金属纹理，视角转动时随 `viewTS.xy` 产生流动视差。
- **程序化棚灯环境反射**：反射方向 `R = reflect(-V, N)` 用来采样一个虚拟摄影棚环境——宽暗色天棚带 `envBands` + 两束角度很窄的明亮柔光箱高光 `pow(dot(R, boxDir), 90)`，乘 `_EnvReflectionStrength` 叠加进金属表面。这样在没有外部 HDRI 贴图、天空盒为纯色的展台里，不锈钢依然有清晰明亮的镜面柔光条与深色反射带！
- PBR 参数：`_Metallic` 默认 `0.95`、`_Smoothness` 默认 `0.92`，albedo 在深钢灰与亮铬银间随拉丝纹理摆动。

### 3. 冰晶质感：两遍 Voronoi 晶界距离 + 晶格分面发光
`Voronoi2(uvShift * scale)` 计算 2D Voronoi：
- 第一遍 3×3 邻域找出最近特征点 `mr`（同时记录该晶胞的随机亮度 `cellRand`），第二遍再用邻域特征点与 `mr` 的中垂线距离求出到**晶胞边界的精确距离 `edgeDist`**（比单纯 `F2 - F1` 更平直准确的晶界直线感）。
- `seam = 1 - smoothstep(0, 0.045, edgeDist)` 画出发光的冰晶棱线，叠加 `_CrystalGlow * _EdgeColor` 自发光；晶胞内部不同 `cellRand` 产生晶面明暗差，像一块块切面冰块折射光。
- 因 `uvShift` 含切线空间 `View Direction` 偏移，当你转动视角时晶格图案相对表面移动，模拟冰层内部深度的视差感。
- 冰层加菲涅尔冷光 `pow(1 - saturate(dot(N,V)), 3) * _EdgeRim`，与不锈钢按 `_IceMix` 平滑混合 albedo / metallic（混向 0.06）/ smoothness（混向 0.82）。

### 4. 切线缺失兜底（防止程序化网格 NaN）
本项目 `MeshFactory` 程序生成的 `HighPolySphere`、`Torus` **没有写入 Tangent 顶点流**，直接 `normalize(TransformObjectToWorldDir(input.tangentOS.xyz))` 会得到 `normalize(0)` 产生 **NaN**，让整个模型变黑或消失！
构建顶点数据时做了长度检测：当转换后的切线长度 `< 0.001` 时，自动用 `cross(参考上方向或右方向, N)` 构造一个与法线正交的标准备用切线。因此内置模型与程序化网格都能稳定工作。

## 参数暴露（Inspector / 运行时可调，作用于左侧不锈钢组）

| 参数 | 说明 | 默认值 |
| --- | --- | --- |
| `_IceMix` | 冰晶化比例（0 = 纯不锈钢，1 = 纯冰晶） | 0 |
| `_ViewShift` | 切线空间视角 UV 偏移强度（核心参数） | 0.35 |
| `_Tiling` | 纹理平铺缩放 | 2 |
| `_BandFrequency` | 拉丝纹理 / 冰晶晶格密度 | 22 |
| `_FlowSpeed` | UV 自流动速度 | 0.15 |
| `_EnvReflectionStrength` | 不锈钢棚灯环境反射强度 | 0.7 |
| `_CrystalGlow` | 冰晶晶格棱线发光强度（`_IceMix > 0` 时可见） | 0.85 |
| `_Metallic` | 不锈钢金属度 | 0.95 |
| `_Smoothness` | 不锈钢光滑度 | 0.92 |
| `_EdgeColor`（面板颜色选择器） | 冰晶棱线与边缘光颜色 | 冰蓝 |

## 交互与场景结构

- **左上滑条**：把「冰晶化比例」从 0 慢慢拉到 1，左组三件雕塑（球、斜立环、倾斜胶囊）会同步由铬钢渐变为蓝冰；调大「视角 UV 偏移强度」后转动相机，能更明显看到拉丝纹和晶格的视差滑动。
- **左键拖拽 / 滚轮**：环绕观察两组雕塑，雕塑在控制器驱动下保持缓慢自转（只改 Transform，与面板互不干扰）。

## 一键重建

菜单 `ShaderGallery / 构建不锈钢冰晶场景`，或命令行 `-executeMethod ShaderGallery.EditorTools.MetalIceSceneBuilder.BuildAll`。

## 踩过的坑

1. **C# 的 `f` 后缀混进 HLSL 导致整个 Shader 编译失败** — 写 `float3(0.32f, 0.34f, ...)` 时把 C# 浮点后缀习惯带进了 `.shader`（HLSL 浮点字面量不接受 `f` 后缀，`unexpected token 'f'`）。那次构建虽然退出码是 0、场景校验也过了，但 Shader 编译报错使材质退回粉红/灰白色兜底，预览才显得像陶瓷！修复所有 `f` 后缀并在后续批处理脚本里专门 `grep "Shader error"` 检查，才暴露并恢复了真正的铬钢 Shader。**教训：批处理不能只看 Unity 退出码和 C# 报错，必须同时检查日志里的 `Shader error`。**
2. **`OrbOuter` 同类问题：背面法线点积为负导致菲涅尔恒 1 / 切线为 0 导致 NaN** — 程序化网格没 Tangent 数据时 `normalize(0)` 产生 NaN；本 Shader 在顶点里做切线长度兜底并在片元正交化后计算 `viewTS`，在球体与圆环上都稳定无黑斑。
3. **左组三件雕塑互相穿插重叠** — 初版球与环心距只有 1.1m 而半径之和近 1.8m，圆环直接横穿球体。把三者拉开（左球、右环、后胶囊三角错位排布）并加宽底座后，每件独立完整展示各自的纹理视差。

## 后续可扩展

- 冰晶真透明折射：冰模式开启 `_CameraOpaqueTexture` 采样，在冰模式下用晶格法线偏移做真实屏幕折射（可结合 `ScreenRefraction` 的思路做分支）
- 贴图版金属/冰晶环境图：把程序化棚灯条纹替换为一张可导入的 HDRI 环境立方体贴图采样，镜面金属反射细节更写实
