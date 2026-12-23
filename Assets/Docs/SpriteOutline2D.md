# 2D 描边（Sprite Outline 2D）

![预览](../../Screenshots/SpriteOutline2D_Preview.png)

## 效果目标

给带透明通道的 2D 精灵加一圈贴合轮廓的外描边，并支持原文包含的两种变体同场展示：
- **左侧**：规则等宽细白描边（基础版）。
- **中间主展台**：实时滑条可调描边宽度、描边颜色、外发光半径与强度、彩虹流光、不规则抖动参数。
- **右侧**：**彩虹流光 + 噪声宽度调制的不规则描边**预设，五颜六色沿精灵边缘流动、粗细起伏跳动。

对应参考原文案例 **#22「2D 描边效果」**（原文链接文章标题为《Unity ShaderGraph 2D描边效果、不规则描边效果》）。与 `ToonCel` 的三维网格反向外扩描边不同，这里是在屏幕 UV 上直接对贴图 **Alpha 做邻域膨胀**的纯 2D 贴图描边，适用于 UGUI Image、Sprite 精灵或 Quad。

- Shader：`Assets/Shaders/SpriteOutline2D.shader`（`Shader "ShaderGallery/SpriteOutline2D"`）
- 精灵贴图：`Assets/Textures/SlimeSprite.png`（构建器程序化 SDF 绘制的圆耳史莱姆剪影，含完整渐变身体、腮红与眼睛）
- 材质：
  - 主控：`Assets/Materials/SpriteOutline2D.mat`
  - 左侧规则白描边预设：`Assets/Materials/SpriteOutline2D_Clean.mat`
  - 右侧彩虹不规则描边预设：`Assets/Materials/SpriteOutline2D_Rainbow.mat`
- 场景：`Assets/Demo/Scenes/SpriteOutline2D.unity`
- 构建器：`Assets/Scripts/Editor/SpriteOutline2DSceneBuilder.cs`

## 实现方式

手写 HLSL（URP Transparent，`Blend SrcAlpha OneMinusSrcAlpha` 标准 Alpha 混合，`ZWrite Off`、`Cull Off`），单 Pass 在片元着色器里完成“外发光层 → 描边层 → 精灵本体”的三层合成，**不需要外扩第二个 Pass，也不会出现 3D 描边模型在凹角处的穿插问题**。

## 核心技术点

### 1. 邻域 Alpha 膨胀提取外轮廓（8 邻域采样）
对当前 UV `uv` 采样中心像素 `center`（含 `center.a`），再在 8 个方向（上下左右 + 4 个对角）偏移 `_OutlineWidth` 像素去采样贴图 Alpha，取最大值 `maxNeighborA`：
- 偏移距离用 **`_MainTex_TexelSize.xy`（像素尺寸倒数）乘以像素宽度**计算，因此“描边宽度 = 8”就是实打实的 8 个贴图纹素，不管精灵放在哪台分辨率下都清晰可预期。
- 描边层 alpha 计算为：
  ```hlsl
  outlineA = saturate(maxNeighborA * (1.0 - ca)) * step-ish
  ```
  核心思想是 **`maxNeighborA * (1 - center.a)`**：在精灵本体不透明处（`center.a = 1`）描边层权重为 0（不污染本体颜色！）；在精灵轮廓外紧贴边缘处，邻居有像素而自己没有，`maxNeighborA ≈ 1` 而 `center.a ≈ 0`，描边完全不透明；离边缘越远邻居逐渐没像素，`maxNeighborA` 下降，描边自然结束。**这就是为什么只需要一个 Pass、用邻居最大 alpha 就能画出紧贴外轮廓的壳层**。

### 2. 规则描边 vs 不规则描边（`_NoiseStrength`）
- 当 `_NoiseStrength = 0` 时 `widthMod = 1`，8 个方向的采样偏移都是精确圆对称半径 `_OutlineWidth`，得到标准等宽描边。
- 当 `_NoiseStrength > 0` 时，根据像素相对精灵中心的角度 `angle = atan2(rel.y, rel.x)` 计算角向波动：
  `wobble = sin(angle * freq + t) * 0.65 + sin(angle * freq*1.7 - t*1.4) * 0.35`，偏移半径乘 `max(1 + wobble * _NoiseStrength, 0.15)`。
  角度周期为 `2π`，因此描边粗细沿着精灵一周平滑起伏且接缝连续，效果正是原文进阶的“不规则波浪描边”。

### 3. 彩虹流光描边（`_RainbowStrength`）
用像素相对精灵中心的角度算色相 `hue = frac(angle / 2π + t * _RainbowSpeed)`，经 `Hsv2Rgb`（`frac` 三分支折叠的纯数学 HSV→RGB）转成高饱和彩虹色，再按 `_RainbowStrength` 与单色 `_OutlineColor` 插值。彩虹色相绕角度一圈形成环形色轮并随时间流转，与不规则宽度叠加时就是右侧展台的彩色花边效果。

### 4. 外发光层（`_GlowRadius` / `_GlowIntensity`）
在更大的半径 `_GlowRadius` 上做同样的 8 邻域 Alpha 采样，但取**平均值** `(sumA / 8)` 而不是最大值，得到一圈比描边更宽、更柔和半透明的外晕。`_GlowRadius = 0` 时直接跳过外发光采样省掉 8 次纹理读取。

### 5. 三层标准 Alpha-Over 合成（避免黑边与颜色互染）
许多单 Pass 描边 Shader 简单 `col = lerp(outlineColor, mainTex.rgb, mainTex.a)` 写错 premultiplied 关系，导致半透明边缘变黑或本体被描边色冲淡。这里显式按非预乘 Porter-Duff `over` 公式后往前叠：
1. 底层外发光 `(outlineRGB, glowA)` 与中层描边 `(outlineRGB, outlineA)` 先合成中层 `mid = outline over glow`；
2. 顶层精灵 `(center.rgb, center.a)` 再覆盖到 `mid` 上：`outRGB = (bodyRGB*ca + midRGB*midA*(1-ca)) / outA`，`outA = ca + midA*(1-ca)`。
精灵内部 `ca = 1` 时公式严格输出 `center.rgb`，本体颜色分毫不差。

### 6. 精灵贴图的 Alpha 设置
`SlimeSprite.png` 由构建器用平滑并集 SDF（圆身体 + 双耳）逐像素计算抗锯齿 alpha 保存，导入时设置 `TextureImporter.alphaIsTransparency = true`，Unity 会把边缘颜色向透明像素扩散填充，防止双线性采样把透明黑边混进来。

## 参数暴露（Inspector / 运行时可调，作用于中间主展台）

| 参数 | 说明 | 默认值 |
| --- | --- | --- |
| `_OutlineWidth` | 描边宽度（贴图像素） | 9 |
| `_OutlineColor`（面板颜色选择器） | 描边颜色 | 青色 |
| `_GlowRadius` | 外发光半径（像素，0 关闭） | 22 |
| `_GlowIntensity` | 外发光强度 | 0.65 |
| `_RainbowStrength` | 彩虹流光描边混合强度（0 = 纯色，1 = 全彩虹） | 0 |
| `_RainbowSpeed` | 彩虹流动速度 | 0.6 |
| `_NoiseStrength` | 不规则宽度抖动强度（0 = 规则等宽） | 0 |
| `_NoiseFreq` | 不规则波动的角向频率 | 8 |

## 交互与场景说明

- 中间主精灵挂 `MaterialParameterPanel`（主控材质 `SpriteOutline2D.mat`），滑条与颜色选择器实时生效；左右两只史莱姆用独立预设材质，方便对照“调完之后的效果”。
- 把滑条 `彩虹流光强度` 拉到 `1`、`不规则描边强度` 拉到 `0.6`，就能在中间主精灵复现右侧彩虹不规则描边；`不规则` 归零、`描边宽度` 改 `4` 则复现左侧规则白边。
- 三个精灵由 `SpriteOutline2DController` 做轻微上下漂浮（只改 Transform，不写材质），观察描边在移动精灵边缘的平滑跟随。
- 鼠标左键拖拽 / 滚轮可环绕观察。

## 一键重建

菜单 `ShaderGallery / 构建2D描边场景`，或命令行 `-executeMethod ShaderGallery.EditorTools.SpriteOutline2DSceneBuilder.BuildAll`。

## 踩过的坑

1. **用 `lerp(outlineColor, tex.rgb, tex.a)` 合成导致描边在精灵实心区域内部透出** — 只拿 `center.a` 插值时，当中心 `ca=1` 虽然输出本体，但若 `center.a` 为抗锯齿半透明（0.5）就会混进描边色，或者反过来描边色覆盖本体。改为先算 `outlineA = maxNeighborA * (1 - ca)` 再做三层 alpha-over 后，本体与描边各归其位。
2. **自定义 `_MainTex_TexelSize` 忘声明 / 外发光除以零** — 自定义纹理必须在 HLSL 里声明 `float4 _MainTex_TexelSize;`（CBUFFER 外）才有像素步长；`_GlowRadius` 允许调 0，采样偏移为 0 虽然安全，但直接跳过整个 if 分支能省 8 次纹理读取。
3. **底部文字标签与展台圆柱重叠** — 初版把 World Space 文字标签放在圆柱后方 `z > 0`，字被底座挡住一半；把标签放到展台前侧（负 Z 朝向相机一侧）后三行标签都完整清晰可读。

## 后续可扩展

- 支持 UGUI Image 直接把此材质赋给 `Image.material`（UV 为 0~1 即可；若 Sprite 打在图集里，需改用非图集贴图或基于 `textureRect` 限制采样偏移不越界）
- 加粗外发光层：用 16 方向双圈采样代替 8 方向单圈，让较大 `_GlowRadius` 下外光晕更圆润无八芒星感
