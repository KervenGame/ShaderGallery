# 无贴图火焰（Procedural Fire）

![预览](../../Screenshots/Fire_Preview.png)

## 效果目标

**不使用任何贴图**，只用程序化噪声在 Shader 中生成跳动的火焰与明亮焰心，并搭建一个有石圈、锥形柴堆、余烬红光、闪烁点光与 Bloom 的营火场景，支持从任意角度环绕观察。

对应参考原文案例 **#13「无贴图火焰效果，主要节点 Voronoi、Tiling And Offset、Blend」**（原文思路：两个 Voronoi 融合得到火焰形状 + UV 与 Vector2 的 Distance 制造内焰与外焰圆形区域 → 相乘叠加颜色）。

- Shader：`Assets/Shaders/Fire.shader`（`Shader "ShaderGallery/Fire"`）
- 材质：`Assets/Materials/Fire.mat`
- 场景：`Assets/Demo/Scenes/Fire.unity`
- 控制器：`Assets/Scripts/Fire/FireController.cs`
- 构建器：`Assets/Scripts/Editor/FireSceneBuilder.cs`

## 实现方式

手写 HLSL（URP Transparent，`Blend SrcAlpha One` 预乘式加法混合，`ZWrite Off`、`Cull Off`），挂在 **3 片相互呈 60° 夹角的交叉 Quad** 上，配合营火场景点光源闪烁。

## 核心技术点

### 1. 双层 Voronoi 融合 + 特征点摆动（火舌会翻卷而不只是平移）
普通滚动贴图或简单滚动噪声容易像一条“传送带”匀速上移。这里的 2D Voronoi（`VoronoiF1`）做了两件事：
1. 采样 UV 向上滚动：`vUV = uv * scale + float2(0, -t * speed)`，使整体图案持续向 `+y`（上方）流动，模拟热空气上升。
2. **每个 Voronoi 细胞的特征点在自身网格内随时间按正弦摆动**：
   ```hlsl
   float2 o = hash22(n + g);
   o = 0.5 + 0.36 * sin(time + 6.2831853 * o);
   ```
   这让火舌在上升途中还会**扭动、分裂、拉长**，而不是僵硬的斑点上移。

然后按 `_VoronoiBlend`（默认 0.45）融合两个不同缩放（`1x` 与 `1.73x`）、不同流速（`1x` 与 `1.48x`）的 Voronoi 结果（对应原文 `Blend` 两个 Voronoi 节点），得到细节丰富的主噪声 `v`。

### 2. 外轮廓 + 内外距离场遮罩（对应原文 Distance 区域）
- **外焰轮廓**：火苗横截面做成随高度收窄的水滴形（底部半宽 `_BaseWidth/2`，向顶部按 `pow(1 - h, 0.85)` 收尖），局部归一化轴距离 `axisDist = |cx - 0.5| / halfWidth`。
- **Voronoi 侵蚀火舌**：`shapeVal = (1 - axisDist) + (v - 0.45) * _Erosion * (0.55 + 0.85 * h)`——越靠近顶部侵蚀权重越大，把火焰尖端咬成一条条分离的火舌；`smoothstep(0, _Softness, shapeVal)` 控制火舌边缘柔和度。
- **火柱摆动**：低频值噪声驱动整根火柱横坐标随高度偏移 `sway ∝ uv.y`，根部固定在柴堆中心不动。
- **内焰核心**：到核心点 `(coreCenterX, 0.22)` 的椭圆距离（对应原文 `Distance` 节点）构造 `_CoreRadius` 范围的亮核 `coreMask`，核心同样被 Voronoi 噪声调制，不会是一个死圆斑。

### 3. 三段热力学色阶
按热度 `heat` 在三种颜色间平滑过渡：
- 低温外缘：`_ColorOuter` 深红橙 `(1, 0.14, 0.015)`
- 中部主体：`_ColorMid` 橙 `(1, 0.45, 0.04)`
- 高温焰心：`_ColorCore` 亮黄白 `(1, 0.92, 0.55)`

颜色乘 `_Intensity` 与火焰闪烁系数后乘以 `alpha` 输出（`Blend SrcAlpha One` 且输出 alpha 通道设为 `1.0`，即预乘式加法），这样交叉面片重叠处是**自然变亮**而不是黑框叠加。

### 4. 为什么用 3 片 60° 交叉 Quad 而不是单片面片或面片朝相机
- 单平面 Quad 一旦转动视角就会变成一条细线；
- 始终正对相机的 Billboard 虽然正面好看，但无法表现火焰空间体积，且与环绕 3D 道具比例不一致。
- 3 片相隔 60° 的交叉 Quad（正三角对称）从水平 360° 任意方向看都至少有面片与视线呈 30°~90° 夹角；加法混合 + 左右 UV 软边淡出（`smoothstep` 边缘遮罩）让三张面片之间没有任何可见接缝。

### 5. 火光与火焰同步
`FireController` 只控制场景点光源 `FireLight`（不改变材质面板参数）：
- 用三个非整数频率比正弦（`1 : 1.73 : 2.61`）叠加成非周期光强起伏，模拟柴火爆裂燃烧的呼吸感。
- 光源位置围绕基准点做小幅度晃动。
- `ApplyPose(seconds)` 公开确定性接口，离线预览与 GIF 逐帧渲染直接调用同一公式，不需要 Play 模式也能得到正确的火光闪烁状态。

## 参数暴露（Inspector / 运行时可调）

| 参数 | 说明 | 默认值 |
| --- | --- | --- |
| `_Intensity` | 发光强度（配合 Bloom，过大会白成一团） | 1.4 |
| `_Alpha` | 整体透明度 | 1 |
| `_BaseWidth` | 火焰底部宽度 | 0.68 |
| `_FlameHeight` | 火焰高度（UV 顶端位置） | 0.88 |
| `_Sway` | 火柱左右摆动幅度 | 0.11 |
| `_NoiseScale` | Voronoi 缩放（越大火舌越细碎） | 6.5 |
| `_FlowSpeed` | 向上流动速度 | 2.8 |
| `_VoronoiBlend` | 第二层 Voronoi 融合权重（0~1） | 0.45 |
| `_Erosion` | 火舌侵蚀强度（越大顶端越破碎分离） | 1.05 |
| `_Softness` | 火舌边缘柔和度（越小边缘越锐利） | 0.12 |
| `_CoreRadius` | 内焰亮核半径 | 0.22 |
| `_ColorOuter` / `_ColorMid` / `_ColorCore` | 外焰 / 中焰 / 焰心三段颜色（面板颜色选择器绑 `_ColorMid`） | 红橙 / 橙 / 黄白 |

## 场景结构

```
Fire.unity
├── Moon Light               (微弱冷蓝月光，勾勒未燃烧时的石头轮廓)
├── Ground                   (深色地面)
├── Campfire                 (挂 FireController)
│   ├── EmberBed             (自发光橙红余烬盘)
│   ├── Stone0..13           (14 块不规则石块围成火塘)
│   ├── Log0..6              (7 根精确首尾对齐的锥形柴堆)
│   ├── FireLight            (闪烁暖色点光源)
│   └── Flames               (挂 MaterialParameterPanel，3 张交叉火焰 Quad)
├── CameraFocus / Main Camera (带 CameraOrbitController + 后处理 Bloom)
└── PostProcessVolume        (Bloom：intensity 0.85, threshold 0.88)
```

## 一键重建

菜单 `ShaderGallery / 构建无贴图火焰场景`，或：

```powershell
Unity.exe -batchmode -quit -projectPath <项目路径> `
  -executeMethod ShaderGallery.EditorTools.FireSceneBuilder.BuildAll
```

预览图：`ScenePreviewRenderer.RenderFire`；GIF 帧：`GifFrameRenderer` 中 `FirePose`。

## 踩过的坑

1. **三张交叉面片加法叠加导致中心严重过曝发白** — 初版按单层亮度习惯把 `_Intensity` 设为 2.6，结果焰心三层相加亮度接近 12，把红橙黄全部推成纯白，看不出火焰层次。降到 `_Intensity = 1.4` 并把 `_Erosion` 提到 1.05 后，焰心是金黄白、外层是分明橙红火舌。
2. **Voronoi 特征点固定不动像传送带** — 只滚动 UV 时火舌形状全程不变只是平移。给特征点加正弦扰动后火焰有了翻卷生命力。
3. **离线批处理不执行 `Awake` 导致灯光基准位置变 `(0,0,0)`** — `FireController` 原本在 `Awake` 里缓存 `fireLight.transform.localPosition`，批处理预览直接调 `ApplyPose` 时缓存是零向量，把灯拉到地面以下。改成惰性缓存 `_homeCached` 后首次调用即正确取到场景初始位置。

## 后续可扩展

- 上升火星粒子：用纯 Shader 在 UV 上半部画稀疏上升光点（随机相位 `frac` 上升），或挂轻量 `ParticleSystem`
- 烟雾：在火焰上方叠一层低透明度、向上翻滚的深灰 Voronoi 噪声层（与火焰分开材质控制不透明度）
- 软粒子交界：开启 `_CameraDepthTexture`，用 `LinearEyeDepth` 做深度相交淡出，让火与石头交界更柔和
