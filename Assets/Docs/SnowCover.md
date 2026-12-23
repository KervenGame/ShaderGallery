# 积雪覆盖（Snow Cover）

![预览](../../Screenshots/SnowCover_Preview.png)

## 效果目标

让一组不同朝向的石柱、石门横梁、圆石、斜圆柱、圆环在**顶面和缓坡逐渐积雪变白**，而**陡峭侧壁、朝下面保持深色玄武岩**，雪线边界自然不规则，镜头环绕时雪面还有细碎的冰晶闪光；支持进度自动推进落雪与融雪，地面和道具同步覆盖。

对应参考原文案例 **#6「积雪效果，主要节点 Normal Vector、Dot Product」**（核心原理 `N · Up` 点积 + `Step` + 噪声），并将其升级为可调进度、噪声权重、朝向门控、视角闪点的完整 PBR 材质。

- Shader：`Assets/Shaders/SnowCover.shader`（`Shader "ShaderGallery/SnowCover"`）
- 材质：`Assets/Materials/SnowCover.mat`（地面与全部道具共享一份材质）
- 场景：`Assets/Demo/Scenes/SnowCover.unity`
- 控制器：`Assets/Scripts/SnowCover/SnowCoverController.cs`
- 构建器：`Assets/Scripts/Editor/SnowCoverSceneBuilder.cs`

## 实现方式

手写 HLSL（URP Opaque，单前向 Pass + 阴影 + 深度）：

| Pass | LightMode | 说明 |
| --- | --- | --- |
| `SnowCoverForward` | `UniversalForward` | `UniversalFragmentPBR` 完整 PBR：雪层与基底按遮罩混合 albedo / metallic / smoothness + 视角相关雪晶闪点 |
| `ShadowCaster` | `ShadowCaster` | 岩石道具向雪地投射软阴影（比 `Freeze` 多了一个标准 ShadowCaster，立体感更扎实） |
| `DepthOnly` | `DepthOnly` | 写入深度纹理 |

## 核心技术点

### 1. `N · Up` 法线朝向是积雪的第一性原理
雪花落在表面能否停留，取决于表面有多“平”：表面法线与世界正上方 `(0, 1, 0)` 的点积 `up = dot(N, float3(0,1,0))`：
- `up ≈ 1`：水平顶面 → 最容易积雪
- `up ≈ 0`：竖直侧壁 → 挂不住厚雪
- `up < 0`：屋檐/球底朝下面 → 不应有雪

为了让遮罩场严格落在 `[0,1]` 内，先把 `up` 从 `[-1,1]` 映射到 `up01 = saturate(up * 0.5 + 0.5)`，再与 3D 噪声按 `_NoiseWeight` 混合：
```hlsl
float field = saturate(lerp(up01, n, _NoiseWeight));
float threshold = lerp(1.06, -0.06, _Progress);
float cover = smoothstep(threshold - soft, threshold + soft, field);
float normalGate = smoothstep(_SnowNormalMin - 0.08, _SnowNormalMin + 0.08, up);
float snowMask = cover * normalGate;
```
- 因为 `field` 严格在 `[0,1]` 内，当 `_Progress = 0` 时 `threshold = 1.06 > 1`，`cover` 恒为 0（**一滴雪都没有**）；当 `_Progress = 1` 时 `threshold = -0.06 < 0`（阈值低于场最小值），平顶区域 `cover` 恒为 1。
- `_NoiseWeight` 控制雪线的随机破碎程度：0 = 完全按高度角整齐分界，越大雪线越犬牙交错（默认 0.36）。
- `_SnowNormalMin`（默认 0.18）是额外的**朝向门控**：即使 `_Progress` 拉满，低于该朝向分量的陡壁和朝下面也不会被厚雪盖住（被 `normalGate` 平滑压回 0），保证物理可信度。

### 2. 为什么雪线和融化方向是反过来的（平顶先积、斜坡后积）
`field` 越大代表表面越朝上。阈值 `t` 从高往低扫时，最先满足 `field >= t` 的是 `field` 最大的平顶，然后逐渐扩展到 `field` 较小的斜坡——这和真实落雪“先白屋顶和平地，最后才盖满斜坡”的过程完全一致。

### 3. 雪层 PBR 外观与基底切换
雪和岩石的光学差异主要靠材质通道而非单纯换颜色：
- **Albedo**：`_BaseColor` 混合到 `_SnowColor`（微乘一层 42 倍频的细颗粒噪声 `0.94 + 0.1 * grain`，避免大片死白像塑料）。
- **Metallic**：无论基底金属度多少，雪层 metallic 一律混向 `0`。
- **Smoothness**：混向低 `_SnowSmoothness`（默认 0.16，干雪接近漫反射；调大则像湿雪/冰壳反光）。

### 4. 视角相关雪晶闪点（Sparkle）
雪在阳光下特有的“一闪一闪”来自无数随机朝向的小冰晶镜面反射。做法是对世界坐标按 85 格/米划分小格子，每格用 `hash33` 生成随机微法线偏移，对视线与主光方向的半角向量 `H` 取 36 次幂，并加 `step(0.78, rnd.x)` 稀疏化：
```hlsl
float glint = pow(saturate(dot(glintN, H)), 36.0) * step(0.78, rnd.x);
color.rgb += mainLight.color * ... * glint * _SparkleIntensity * snowMask;
```
**关键**：闪点加在 `UniversalFragmentPBR` 结果之后并乘以主光颜色与阴影衰减，而不是塞进 `emission`——这样阴影里的雪不会发光闪点，闪点也会随镜头转动自然跳动。

### 5. 控制器与滑条协同
`SnowCoverController` 负责自动落雪/融雪往返；当用户拖动左上 `积雪进度` 滑条时，控制器通过比较材质当前 `_Progress` 与内部记录值（差值 > 0.01）检测到外部改动，采纳滑条位置继续推进，不会把滑条拽回去。按空格立即回到 0% 重新落雪。

## 参数暴露（Inspector / 运行时可调）

| 参数 | 说明 | 默认值 |
| --- | --- | --- |
| `_Progress` | 积雪进度（0 = 无雪，1 = 最大覆盖） | 0.58 |
| `_NoiseScale` | 雪线 3D 噪声空间频率 | 4.5 |
| `_NoiseWeight` | 噪声相对法线朝向的混合权重（0~0.65） | 0.36 |
| `_SnowNormalMin` | 最小朝上分量阈值 `N·Up`（低于此角的陡壁/朝下面不积雪） | 0.18 |
| `_EdgeSoftness` | 雪线过渡柔和宽度 | 0.055 |
| `_SnowColor` | 雪颜色 | (0.93, 0.96, 1) |
| `_SnowSmoothness` | 雪光滑度 | 0.16 |
| `_SparkleIntensity` | 视角雪晶闪点强度（0 = 关闭） | 0.85 |
| `_RimColor` / `_RimPower` / `_RimIntensity` | 雪面边缘冷色菲涅尔光（仅作用雪层） | 淡蓝 / 3.5 / 0.2 |
| `_BaseColor` / `_Metallic` / `_Smoothness` | 未积雪时的基底 PBR 属性 | 深灰岩 / 0.06 / 0.3 |

## 场景与交互

- **共享材质**：地面和所有道具共用 `SnowCover.mat`，因此进度变化时地面与屋顶同步积雪/融雪。
- **坡度对比道具**：石门（顶梁水平、柱子竖直）、圆石（法线平滑过渡）、38° 倾斜圆柱（上侧面与下侧面差）、斜靠圆环、小立方体，专门用于看清 `N·Up` 的效果。
- **空格**：从无雪状态重新自动落雪；拖动滑条可停留在任意进度细看雪线。

## 一键重建

菜单 `ShaderGallery / 构建积雪覆盖场景`，或：

```powershell
Unity.exe -batchmode -quit -projectPath <项目路径> `
  -executeMethod ShaderGallery.EditorTools.SnowCoverSceneBuilder.BuildAll
```

预览图：`ScenePreviewRenderer.RenderSnowCover`（停在 62% 进度）。

## 踩过的坑

1. **只靠 `lerp(noise, up01, ...)` 归一化顺序写反导致 progress=0 残留雪点** — 初版直接对 `up`（范围 -1~1）和噪声 `lerp` 后套固定阈值，0 进度时仍有局部 `up` 高的点超过阈值。统一把场约束在 `[0,1]` 并把阈值设为 `lerp(1.06, -0.06, _Progress)`，留出端点余量后 0% 与 100% 都是严格干净的。
2. **雪面闪点放进 emission 导致阴影里也在闪** — 自发光不吃阴影，树/柱子影子下的雪也跟着闪很违和。改为在主光 PBR 计算后按 `shadowAttenuation` 叠加，阴影里的雪恢复安静。
3. **初版雪线太像几何切割线** — `_NoiseWeight` 只有 0.26 时，方块顶边的雪线几乎是笔直的一条线，像贴上去的白边。调到 0.36 并减小 `_EdgeSoftness` 到 0.055 后，边缘有细碎缺口但过渡依然利落。

## 注意事项

- 积雪效果基于**世界空间法线** `N`，物体旋转或倾斜时雪面会自动跟着世界水平重新分布（即旋转一个戴雪的球，雪始终朝“天”的那一面，而不是粘在局部球顶）。
- 依赖主光方向计算闪点：如果场景没有方向光（只有点光），PBR 雪面正常显示，但 `_SparkleIntensity` 闪点会减弱，属预期表现。

## 后续可扩展

- 法线贴图凹凸雪粒：给雪层叠一层细法线噪声，让近看雪面有颗粒起伏
- 雪层厚度顶点外扩：顶点沿法线偏移 `positionOS + normalOS * snowMask * thickness`（需中高精度网格），做出雪盖住棱角、变圆润的“胖一圈”效果
- 配合飘落雪粒 `ParticleSystem`（`Universal Render Pipeline/Particles/Unlit`）与融雪湿滑地面参数联动
