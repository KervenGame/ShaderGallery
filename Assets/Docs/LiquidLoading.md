# Loading 水球 / 2D 无贴图水球（Liquid Loading）

![预览](../../Screenshots/LiquidLoading_Preview.png)

## 效果目标

经典的 **UI / Loading 液面水球**：一个圆球内液面按进度从下往上升，液面有两层叠加波浪和左右轻晃，浪尖带白色泡沫线、水里冒上升的小气泡，空着的上半球呈半透明玻璃质感，外圈有发光双环。动画为 0% → 100% 充能、满水停留片刻、归零重新充能的循环。

对应参考原文两个同类案例，一次性把名字对齐、不再与 3D 能量球混淆：
- **#12「无贴图水球效果，主要节点 UV、Ellipse、Step」**：UV 构造圆与垂直渐变、噪声 Step 裁出波浪、插值两色。
- **#26「Loading 水球效果（2022/03/25更新）」**：原文链接文章标题即为《Unity使用ShaderGraph制作一个Loading水球（能量球 | UI | 2D | 特效 | URP）》，本质是 **2D / UI 液面球**。

> 本项目早期的 `EnergyOrb`（README 曾写作“能量球 / Loading 水球”）是 **3D 双 Pass 体积发光能量球**，和原文的 2D 液面水球不是同一形态；现在由专门的 `LiquidLoading` 精确对应原文 2D / UI 水球。

- Shader：`Assets/Shaders/LiquidLoading.shader`（`Shader "ShaderGallery/LiquidLoading"`）
- 材质：
  - `Assets/Materials/LiquidLoading.mat`（给 3D Quad）
  - `Assets/Materials/LiquidLoading_UI.mat`（给 UGUI `Image`，参数由控制器保持同步）
- 场景：`Assets/Demo/Scenes/LiquidLoading.unity`（左侧 3D Quad 与右侧 UGUI Image 并排同步展示）
- 控制器：`Assets/Scripts/LiquidLoading/LiquidLoadingController.cs`
- 构建器：`Assets/Scripts/Editor/LiquidLoadingSceneBuilder.cs`

## 实现方式

手写 HLSL（URP 单 Pass，`Blend SrcAlpha OneMinusSrcAlpha` 标准 Alpha 混合，`ZWrite Off`、`Cull Off`、`ZTest LEqual`），**不使用任何纹理采样**。同一份 Shader 既能直接挂在 3D `MeshRenderer` 的 Quad 上，也能赋给 UGUI `Image.material`。

## 核心技术点

### 1. 圆遮罩（Ellipse + Step 的平滑等价）
以 `p = uv - 0.5` 计算到 UV 中心的距离 `r = length(p)`，圆外裁掉/透明：
```hlsl
float aa = max(fwidth(r) * 1.2, 0.0015);
float circle = 1.0 - smoothstep(radius - aa, radius + aa, r);
```
相比硬 `step`，这里用 `fwidth(r)` 屏幕空间导数做抗锯齿过渡带，不管球放多大或镜头拉多远，圆边都光滑无毛刺。

### 2. 双正弦叠加液面 + 摇晃倾斜（对应 UV 垂直渐变 + 波浪 Step）
- 液位基准线：`_Fill` 从 0 到 1 线性映射到球内底部 `-radius*0.94` 到顶部 `+radius*0.94`，因此 0% 真正见底、100% 真正满到口沿。
- 液面起伏：
  ```hlsl
  float phase1 = (p.x / (radius * 2.0)) * TWO_PI * (_WaveFrequency * 0.12);
  float wave = (sin(phase1 - t * _WaveSpeed) * 0.72
              + sin(phase1 * 1.63 + t * _WaveSpeed * 1.31) * 0.28) * _WaveAmplitude;
  float tilt = p.x * _WaveTilt * sin(t * 1.2);
  float surfaceY = levelY + wave + tilt;
  float liquid = (1.0 - smoothstep(surfaceY - aa, surfaceY + aa, p.y)) * circle;
  ```
  - 基波 + 1.63 倍频副波叠加出不对称的自然浪形；频率除以直径做归一化，改球大小时浪的疏密观感保持一致。
  - `tilt` 模拟球形容器轻轻左右晃动时液面整体倾斜的惯性效果。
  - `liquid` 在液面以下约为 1、液面以上约为 0（即原文 `Step` 判定液面上下），与 `circle` 相乘保证水只在球里。

### 3. 浪尖双层泡沫线 + 水中上升气泡
- **泡沫**：主亮带 `1 - smoothstep(_FoamWidth*0.35, _FoamWidth, |p.y - surfaceY|)` 紧贴波浪表面，下方再补一条较窄较淡的二次泡沫（`surfaceY - _FoamWidth*2.6`），让液面有浪花厚度。进度为 0 或 1 时泡沫线乘门控隐藏，避免空球底部或满球顶部残留一条横亮线。
- **气泡**：`Bubbles(p, scale, speed, t, seed)` 把平面分成网格，每格按哈希随机偏移一颗小气泡，沿 `-time * speed` 在格内循环上升；用 `1 - smoothstep(radius*0.65, radius, d)` 与内圈淡出去掉实心圆心，画成**空心小圆环气泡**（比实心白点更像水里气泡），并在格子上下边缘 `wrapFade` 渐隐，循环回绕时不会闪现。气泡最后乘 `liquid`，**只在水里冒泡，不会冒到空气里**。

### 4. 玻璃质感与 Porter-Duff `over` 合成
先画玻璃空腔底色（`_GlassColor` × `_GlassAlpha`），再把水体以 `waterA = liquid * 0.96` 标准 alpha-over 叠上去：
```
outColor = waterColor * waterA + glassColor * (1 - waterA)
outAlpha = waterA + glassAlpha * (1 - waterA)
```
最后在**最上层**叠加左上方椭圆柔光 `spec`（模拟玻璃球外壳的镜面反光），即使隔着水体也能看到玻璃反光，立体感立刻出来。外圈双环（外主环 + 内细环）用 HDR 颜色乘以 `_Intensity`，由 Bloom 拉出柔光。

### 5. 为什么用 `ZTest LEqual` 而不是 UGUI 常见的 `unity_GUIZTestMode`
为了让同一个材质/Shader 同时用于 3D Quad 和 UGUI `Image`，写固定 `ZTest LEqual`（配合 Transparent 队列与 `ZWrite Off`）：
- 3D 场景里 Quad 会被前面的不透明道具正常遮挡（符合物理遮挡）。
- World Space Canvas 的 UGUI Image 同样按 Z 深度与场景正常排序。
- 若改回 Screen Space Overlay 界面 Canvas，Overlay Canvas 不参与深度测试，也能正常绘制在最上层。

### 6. Quad 材质与 UGUI 材质保持完全同步
`MaterialParameterPanel` 只能绑定一个 `targetMaterial`（这里绑 `quadMaterial`）。如果不额外处理，玩家在面板里拖动“波浪幅度”就只有左边的 3D Quad 在变，右边的 UGUI Image 不变。
`LiquidLoadingController` 在每次 `Apply()` 时，把共享的 **10 个 Float 参数与 5 个 Color 参数**以及 `_Fill` 从 `quadMaterial` 镜像复制到 `uiMaterial`（两个参数名数组集中定义在控制器顶部）。因此两个展台在任何参数调节下都保持像素级一致。

## 参数暴露（Inspector / 运行时可调）

| 参数 | 说明 | 默认值 |
| --- | --- | --- |
| `_Fill` | 水位进度（0~1） | 0.62 |
| `_Radius` | 球体半径（UV 单位，Quad/方形 Image 建议配正方形尺寸） | 0.44 |
| `_WaveAmplitude` | 波浪幅度 | 0.022 |
| `_WaveFrequency` | 波浪频率（波数疏密） | 16 |
| `_WaveSpeed` | 波浪速度（负值反向） | 2.6 |
| `_WaveTilt` | 液面左右摇晃倾斜幅度 | 0.05 |
| `_LiquidColorDeep` / `_LiquidColorTop` | 深水颜色 / 浅水颜色（面板颜色选择器绑 `_LiquidColorTop`） | 深蓝 / 亮青 |
| `_FoamColor` / `_FoamWidth` | 泡沫颜色 / 泡沫宽度 | 白青 / 0.011 |
| `_BubbleStrength` | 气泡强度（0 = 关闭气泡） | 0.7 |
| `_RimColor` / `_RimWidth` | 外圈光环颜色 / 宽度 | 冰蓝 / 0.014 |
| `_GlassColor` / `_GlassAlpha` | 空腔玻璃颜色 / 不透明度 | 深蓝玻璃 / 0.32 |
| `_Intensity` | 整体发光强度 | 1.15 |

## 在 UGUI 项目里如何复用

1. 选中你的 `Image`（建议 RectTransform 设成正方形，例如 200×200），材质赋上 `LiquidLoading.mat` 或自建 `ShaderGallery/LiquidLoading` 材质。
2. `Image.sprite` 保持 `None` 即可（无 Sprite 时 UGUI 绘制 UV 0~1 的完整矩形）；若用了非完整 UV 的 Sprite 图集，记得关闭 Packing Tag 或使用独立纹理，保证 UV 仍是 0~1。
3. 在脚本里 `image.material.SetFloat("_Fill", progress)` 即可驱动加载水位（动态生成实例请用 `image.material` 实例材质，或配合 `MaterialPropertyBlock` / 自定义脚本）。`_Fill` 为 `1` 时也可以把 GameObject 隐藏或切到完成态图标。

## 场景与交互

- 左侧 `LiquidQuad`（3D Quad）与右侧 `LiquidImage`（World Space Canvas 上的 UGUI `Image`）大小均为 2.4m×2.4m，下方各有一行中英文载体标签。
- **空格**：从 0% 立即重新充能一次。
- **滑条**：拖动 `_Fill` 水位滑条时，控制器检测外部修改后从当前水位继续充能；其他所有滑条参数实时同步左右两侧。

## 一键重建

菜单 `ShaderGallery / 构建Loading水球场景`，或：

```powershell
Unity.exe -batchmode -quit -projectPath <项目路径> `
  -executeMethod ShaderGallery.EditorTools.LiquidLoadingSceneBuilder.BuildAll
```

预览图：`ScenePreviewRenderer.RenderLiquidLoading`；GIF 帧：`LiquidPose`。

## 踩过的坑

1. **README 与原文“Loading 水球”同名不同物** — 第一阶段把 3D 发光球叫成“能量球 / Loading 水球”，对照原文才发现原文 #26（及 #12）指的是 UV 液面裁剪的 2D/UI 水球。这次专门实现 `LiquidLoading` 并把 README 里 `EnergyOrb` 的名称收敛回“能量球”，消除歧义。
2. **共享一个材质还是两个独立材质？** — 如果把 `LiquidLoading.mat` 同时赋给场景里的 3D Quad 和运行时新建的 UI Image，在编辑模式下会出现 Unity 提示“Instantiating material due to calling renderer.material during edit mode”或资产被意外修改。用两个独立 `.mat` 资产 + 控制器参数镜像既干净，又允许用户单独改某一侧做对比实验。
3. **气泡在格边界突然出现/消失** — 气泡循环上升用 `frac` 回绕时，如果直接算圆和圆环，会在网格边界瞬间蹦出一颗完整气泡。乘上基于局部 `f.y` 的 `wrapFade` 包络，气泡进入格子时淡入、离开时淡出，肉眼完全看不出循环接缝。

## 后续可扩展

- 弧形进度文字（在球中央叠一个 TMP 文本显示百分比 `Mathf.RoundToInt(_Fill * 100) + "%"`）
- 多个水球并排做“血条/蓝条/经验条”三种配色预设
- 支持任意容器形状遮罩贴图（把圆方程换成可选 `_ShapeMask` 贴图采样即可把水灌进烧杯、爱心、药瓶里）
