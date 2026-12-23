# 无贴图闪电（Procedural Lightning）

![预览](../../Screenshots/Lightning_Preview.png)

## 效果目标

**无贴图程序化闪电**：一条从夜空劈向方尖碑顶端的蓝白色电弧，主干呈锐利亮核与宽蓝晕，岔出多条倾斜分支；现实中每次闪电形状都不同，闪击时带真实“主回击 + 二次回击 + 余闪”的快速频闪，并同步照亮周围石柱与地面。环绕视角时闪电面片自动水平朝向相机。

对应参考原文案例 **#15「无贴图闪电效果，主要节点 Simple Noise、Rectangle」**（原文思路：噪声经过 `Rectangle` 形成闪电形状，双向噪声叠加形成动态闪电），采用更稳的**折线骨架 + 线段距离场（SDF）**手写实现，避免噪声曲线拟合在陡坡处的几何畸变。

- Shader：`Assets/Shaders/Lightning.shader`（`Shader "ShaderGallery/Lightning"`）
- 材质：`Assets/Materials/Lightning.mat`
- 场景：`Assets/Demo/Scenes/Lightning.unity`
- 控制器：`Assets/Scripts/Lightning/LightningController.cs`
- 构建器：`Assets/Scripts/Editor/LightningSceneBuilder.cs`

## 实现方式

手写 HLSL（URP 加法混合 `Blend One One`、`ZWrite Off`、`Cull Off`），把闪电折线的**点到线段距离场**直接画在一张竖直 Quad 上；C# 控制器负责闪击节奏、随机种子、灯光包络与 Y 轴广告牌朝向。

## 核心技术点

### 1. 折线骨架：32 段随机顶点折线（中点位移思想的离散版）
不用连续函数 `x = f(y)` 去拟合闪电，而是直接把主干看成 **32 条首尾相接的线段、33 个随机顶点**：
```hlsl
float2 TrunkVertex(int k)
{
    float y = (float)k / 32.0;
    float env = sin(saturate(y) * PI);          // 两端包络为 0
    float r = Hash11((float)k * 1.37 + 11.3);  // 每个顶点独立随机
    float x = 0.5 + (r - 0.5) * _JaggedAmp * 2.4 * env * saturate(_JaggedFreq);
    return float2(x, y);
}
```
- `env = sin(y·π)` 保证第 0 个顶点在 `(0.5, 0)`（方尖碑顶中心）、第 32 个顶点在 `(0.5, 1)`（云端起点），闪电**两端永远钉死在落雷点与云心**，不会劈偏。
- 每个整数 `k` 用哈希独立取一个随机横坐标偏移，相邻顶点连线自然形成闪电特有的**尖锐折角**。`_JaggedAmp` 控制折线摆幅，`_JaggedFreq`（0.5~1）作为额外细节幅度倍率。

### 2. 点到线段精确距离（Polyline SDF）
每个像素在主干 32 条线段上循环，求点到线段的最近距离并取最小值（循环内滚动复用上一顶点，每个像素只需算 33 个顶点哈希）：
```hlsl
float2 ab = b - a;
float t = saturate(dot(uv - a, ab) / max(dot(ab, ab), 1e-6));
float d = length(uv - (a + ab * t)); // 点到线段的真欧氏垂直距离
if (d < minD) { minD = d; bestT = ((float)i + t) / 32.0; }
```
同时记录最近点在折线上的弧长参数 `bestT`（0 = 底端, 1 = 顶端），用来让主干近落雷点略粗、近云端略细（`lerp(1.2, 0.8, bestT)`）。
**为什么用线段距离而不是 `abs(uv.x - x_c(y))` 水平距离**：水平距离只在线段竖直时等于垂直距离；一旦折线段倾斜，`abs(x - x_c(y))` 会把斜线段的光晕拉扁或拉成水平切面条纹。点到线段距离 `length(p - closest)` 是严格垂直于每一段的欧氏距离，拐角处自然形成圆形斜接（miter），任何角度都粗细一致。

### 3. 亮核 + 双层外晕
```hlsl
core = (1.0 - smoothstep(cw * 0.5, cw * 1.8, dist)) + exp(-dist / cw) * 0.5;
halo = exp(-dist / gw) * 0.5 + exp(-dist / (gw * 0.3)) * 0.4;
```
- 第一段给边缘干净的主亮核，后两项指数衰减给紧贴亮核的内晕与外围蓝色电离晕。
- 颜色由 `_BoltColor`（亮蓝白）乘亮核项 + `_GlowColor`（电光蓝）乘光晕项，再统一乘 `_Intensity * _Strike * 同步闪烁` 输出（`Blend One One` 纯加法，不在 alpha 里二次衰减光晕）。

### 4. 分支折线：起点精确取主干点 + 10 段独立折线
每条分支（内置 3 条，起始高度分别为 `0.74`、`0.60`、`0.44`，斜率 `-0.25 / +0.28 / -0.19`）用 `TrunkPointAtY(startY)` **在主干折线段上做精确线性插值**取起点，保证分叉点 100% 长在主干线段上，不会悬空脱节。分支本身也是 10 段随机折点（横向抖动随进度 `u` 线性放大，分叉点处为 0），逐段求点到线段距离后按 `taper = 1 - bestU` 向末端收细并淡出。

### 5. 每次闪击换种子 + 多重回击包络（真实闪电的灵魂）
人眼认知里“真闪电”有两个关键特征：**每次路径不同**、**一次落雷其实是好几次回击组成的频闪**。放在 C# 控制器里最合适：
1. **换种子**：`StartNewStrike()` 每次用 `Random.Range` 更新材质 `_Seed`，哈希 `sin(k*12.9898 + _Seed*78.233)` 让 33 个顶点位置全部重排——下一道闪电就是全新骨架。
2. **回击包络**：`EvaluateEnvelope(u)` 叠加三个高斯脉冲（`u≈0.04` 主回击、`u≈0.24` 二次回击 0.85 强度、`u≈0.45` 余闪 0.5 强度）乘尾部衰减，同时驱动材质 `_Strike` 与点光源 `FlashLight` 强度，画面闪电亮度与场景照明完全同步。
3. 落雷点周围叠加一圈扁椭圆光斑 `groundGlow`（`uv ≈ (0.5, 0.02)`），模拟电弧接触点的辉光。

### 6. Y 轴广告牌（Y-Billboard）避免侧面穿帮
闪电是一条竖线，如果用交叉面片像火焰那样叠 3 张，侧面会看到好几条平行错位的闪电重影。这里用**单张面片绕 Y 轴旋转正对相机**（只在水平方向转，保持竖直不倒）：
- 取 `Camera.main` 水平位置向量 `toCam`（清零 `y`），`rotation = Quaternion.LookRotation(-toCam, Vector3.up)`（Unity Quad 正面法线为本地 `-Z`）。
- 绕闪电自身中心的竖直轴旋转不会改变底端 `(0, -height/2, 0)` 的位置，落雷点始终精确对准方尖碑顶。

### 7. 与调参面板友好共存
面板暴露了 `_Strike` 滑条。用户手动拖动 `_Strike` 时，控制器通过比较 `_lastAppliedStrike` 检测到外部修改（偏差 > 0.025）后进入 `_manualHold` 手动定格模式：闪电停住不灭，方便慢慢拖宽度/折线/分叉滑条观察结构；按**空格**立即退出定格并触发一道全新随机闪电。

## 参数暴露（Inspector / 运行时可调）

| 参数 | 说明 | 默认值 |
| --- | --- | --- |
| `_Intensity` | 闪电整体 HDR 亮度 | 4 |
| `_Strike` | 闪击强度系数（0 = 熄灭，1 = 峰值） | 1（自动闪击时由控制器驱动） |
| `_CoreWidth` | 主干宽度（UV 单位） | 0.0045 |
| `_GlowWidth` | 外晕辉光宽度（UV 单位） | 0.05 |
| `_JaggedAmp` | 折线扭曲幅度 | 0.18 |
| `_JaggedFreq` | 细节摆动幅度倍率（0.5~1，控制折点偏移强度） | 1 |
| `_Branches` | 分叉强度（0 = 无分叉单干） | 0.85 |
| `_Seed` | 随机种子（脚本每次闪击更新，也可在 Inspector 手改换形状） | 12.4 |
| `_BoltColor` / `_GlowColor` | 亮核颜色 / 辉光颜色（面板颜色选择器绑 `_GlowColor`） | 亮蓝白 / 电光蓝 |

## 场景结构

```
Lightning.unity
├── Night Light              (微弱冷蓝方向光，提供黑夜间歇时的剪影)
├── Ground                   (光滑度 0.42 的湿地面，映出闪击蓝光)
├── LightningRig             (挂 LightningController)
│   ├── Monolith / Base      (被劈中的中央方尖碑，碑顶 y = 2.4)
│   ├── RockSpire0..6        (后方与两侧错落的石柱群)
│   ├── LightningBolt        (闪电 Quad，底端位于 y = 2.4，挂 MaterialParameterPanel)
│   └── FlashLight           (点光源，强度与 _Strike 同步)
├── CameraFocus / Main Camera (环绕相机 + 后处理)
└── PostProcessVolume        (Bloom)
```

## 交互与一键重建

- **空格**：立即触发一道新形状闪电。
- **滑条**：拖 `_Strike` 定格闪击亮度，配合主干宽度/折线/分叉滑条做静态研究。
- 重建菜单：`ShaderGallery / 构建无贴图闪电场景`；命令行 `-executeMethod ShaderGallery.EditorTools.LightningSceneBuilder.BuildAll`。
- 预览图：`ScenePreviewRenderer.RenderLightning`（固定种子 12.4、`_Strike = 1`）；GIF 帧：`LightningPose` 在每个片段中排两次固定种子的闪击，中间保留黑夜间歇。

## 踩过的坑

1. **主干与分支角度一斜就“变细”或“脱节”** — 若直接用 `abs(uv.x - branchX(y))` 作为到分支的距离，斜率越大的分支横向跨度越大，视觉上宽度被拉薄。线段 SDF 的 `length(p - closest)` 垂直于每一段，彻底免疫角度问题；分支起点用 `TrunkPointAtY` 在主干线段上插值取值，保证永远长在主干上。
2. **主干周围反复出现梳齿状横向亮条（排查最久的一坑）** — 初版用连续噪声函数 `TrunkX(y)`（3 个倍频值噪声 `x = f(y)`）配合 `abs(uv.x - TrunkX(uv.y))` 水平距离画主干：
   - 先是误判为 Bloom 伪影：关掉后处理（`renderPostProcessing = false`）横条依旧存在；
   - 再误判为 MSAA 与空间闪烁项：改 MSAA、去掉 `sin` 的 `uv.y` 项也无效；
   - 用材质颜色隔离（只给 `_BoltColor` 上色 → 无横条；只给 `_GlowColor` 上色或关掉分叉 → 横条仍在）锁定问题在主干 `halo`；
   - 最后直接把 `trunkDist`（R 通道）、`trunkCore`（G 通道）、`trunkHalo`（B 通道）分别输出成 RGB 场图，肉眼看到 **R 通道距离场本身就带着一格格横条纹**，而 G 通道细曲线干净——根源是三个噪声倍频的斜率贡献相近（`1×15 ≈ 0.45×40 ≈ 0.2×91`），高频小锯齿让 `x = f(y)` 曲线每隔几像素就横向剧烈摆动，水平距离切出来的截面自然被切成梳齿。
   **最终解法是换成显式的 32 段折线顶点 + 逐段“点到线段”欧氏距离（Polyline SDF）**，从几何模型上消除了 `x = f(y)` 水平距离近似的一切缺陷。
3. **两端不固定导致落雷点偏离碑顶** — 顶点 X 偏移乘 `sin(y·π)` 包络，保证 k=0（地面碑顶）与 k=32（顶端）偏移严格为 0，闪电每次都精准劈中方尖碑顶中心。
4. **Quad 正面朝向与广告牌公式** — Unity 内置 Quad 的可见正面法线是本地 `-Z`，若写成 `LookRotation(toCam, up)` 会让 Quad 背对镜头（本例 `Cull Off` 双面虽能显示，但 UV.x 会镜像翻转）；用 `LookRotation(-toCam, up)` 让本地 `-Z` 指向相机。

## 后续可扩展

- 雷云背景提亮：在天空穹顶加暗紫云层噪声，在回击包络触发前先亮云、半拍后落雷（先见闪电先兆再闻雷鸣的视觉节奏）
- 二次细分折线：把 32 段折线在 C#/Shader 里做一次 midpoint displacement 细分出 64 段，兼顾尖角与更丰富的枝节
- 电弧冲击波：在落雷点放一个环形冲击波 Quad，每次闪击向外扩一圈
