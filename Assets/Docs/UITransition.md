# UI 过场（UI Transition）

![预览](../../Screenshots/UITransition_Preview.png)

## 效果目标

两块风格完全不同的 UI 界面（暖琥珀色「控制台 A」与冷靛青色「数据面板 B」）在一块显示器大屏幕上做炫酷的过场切换，支持 **4 种经典过场模式**与发光过渡前沿：
- `0` **噪声溶解**：有机噪声斑驳推进，边缘亮青色能量边蔓延。
- `1` **斜切扫场**：沿任意方向角斜切扫过屏幕，干净利落。
- `2` **圆形扩散**：从画面中心一个正圆逐渐扩张吞没整屏。
- `3` **百叶窗格**：12 条竖向条纹错峰展开，像百叶窗一样把新界面露出来。

对应参考原文案例 **#30「UI 过场效果」**（原文工程为 `UnityShaderGraphPanelTransition`，用噪声/遮罩图配合进度控制 UI Panel 切换显隐）。

- Shader：`Assets/Shaders/UITransition.shader`（`Shader "ShaderGallery/UITransition"`）
- 材质：`Assets/Materials/UITransition.mat`
- UI 界面贴图：`Assets/Textures/UITransitionPageA.png`、`UITransitionPageB.png`（构建器纯像素绘图生成的模拟 UI 界面：顶栏、按钮、侧栏、数据卡片、柱状图、环形仪表，色彩区分鲜明，过场分界一眼可辨）
- 场景：`Assets/Demo/Scenes/UITransition.unity`
- 控制器：`Assets/Scripts/UITransition/UITransitionController.cs`
- 构建器：`Assets/Scripts/Editor/UITransitionSceneBuilder.cs`

## 实现方式

手写 HLSL（URP Transparent，`Blend SrcAlpha OneMinusSrcAlpha`，单 Pass 同时采样 `_PageATex` 与 `_PageBTex` 两张界面贴图），挂在显示器屏幕 Quad 上；外接模式与进度标签 Canvas + `MaterialParameterPanel` 调参。

## 核心技术点

### 1. 单 Pass 双贴图混合优于双物体切换遮罩
在 Unity UI 里要对一个完整 Panel（含子文本、按钮、图片）做任意 Shader 溶解遮罩，通常需要 `Canvas` + `Mask`（Stencil 模板缓存）或把 Panel 先烘到 RenderTexture，Stencil 在多材质 UI 下容易互相污染。

本展台把两张界面画面采样进**同一个片元着色器**完成 `lerp(colA, colB, mask)`：
- 没有任何额外 RT 或 Stencil 开销，进度滑条拖动 0~1 完全连续、零跳变。
- 两个页面都是普通 Texture2D，天然支持替换为任意真实 UI 截图或烘焙画面（游戏结算页切换、loading 画面切换直接可用）。

### 2. 统一“阈值场 `field`”抽象四种模式
四种模式看似不同，本质都是给屏幕上每个像素 `(uv)` 计算一个**被新页面覆盖的临界进度阈值 `field ∈ [0,1]`**：当 `_Progress > field` 时该像素显示 B，否则显示 A。用同一个公式做抗锯齿与边缘发光，代码极简且通用：

1. **模式 0（噪声溶解）**：两层值噪声 `valueNoise(uv*scale)` 加权混合后，用 `saturate((n - 0.15) / 0.7)` 把原本聚集在 `[0.15, 0.85]` 附近的值域拉满到 `[0,1]`。**这一步归一化很重要**：不归一化会导致进度拖到 1 时还有局部最高噪声块没切换过去。
2. **模式 1（斜切扫场）**：方向角 `_Angle` 转成单位向量 `dir = (cosθ, sinθ)`，点积投影 `dot(uv, dir)` 在正方形上的最小值是 `min(0,dir.x) + min(0,dir.y)`、最大值是 `max(0,dir.x) + max(0,dir.y)`（把负半轴投影计入才能精确覆盖矩形对角起点和终点！），线性映射到 `[0,1]` 后，任意角度扫场在 `_Progress=0` 时整屏为 A、`_Progress=1` 时整屏为 B，且保证扫场方向干净平行。
3. **模式 2（圆形扩散）**：像素偏移乘宽高比修正向量 `(_Aspect, 1)` 后求长度，除以四角最大半径 `length((_Aspect, 1)*0.5)`。修正宽高比确保 16:10 屏幕上扩散出来的是**正圆而不是椭圆**，进度 1 时四角刚好被圈入。
4. **模式 3（百叶窗格）**：横坐标 `uv.x * 12` 分成 12 个竖向条纹，列号 `col` 给出错峰延迟 `(col/12)*0.42`，列内局部坐标 `lx` 给出从左向右展开的相位 `lx * 0.55`，两式相加后严格落在 `[0, 0.97]` 内——形成斜向波浪式推进的百叶窗展开效果。

### 3. 发光过渡前沿（`_EdgeColor` / `_EdgeWidth` / `_EdgeIntensity`）
得到 `reveal = _Progress - field` 后：
- `mask = smoothstep(-0.006, 0.006, reveal)` 用于 A/B 画面切换（约几个像素过渡带消除锯齿）。
- `edge = (1 - saturate(abs(reveal) / _EdgeWidth)) * gate` 以 `reveal = 0` 这条切换分界线为中心向两侧各 `_EdgeWidth` 范围做对称衰减亮带，再平方提亮核心并乘 `_EdgeIntensity`（HDR）加在颜色上。
- `gate = smoothstep(0, 0.04, _Progress) * (1 - smoothstep(0.96, 1, _Progress))`：**进度在 0% 与 100% 两端自动把亮边门控归零**，不会在新页面铺满全屏后还残留一圈青色发光边框。

### 4. 控制器与滑条的和谐共处
`_Progress` 和 `_Mode` 都放在滑条面板上，控制器也做自动往返与定时切换模式，如何防止“抢滑条”？
控制器每帧读取材质当前值并与自己内部记录值对比：
- 如果用户拖动了 `_Progress` 滑条（外部值与内部 `_progress` 偏差 > 0.012），控制器采纳滑条新值并更新内部记录，下一次自动推进从用户选的进度平滑继续，不会弹回。
- 如果用户拖动了 `_Mode` 滑条，控制器四舍五入并 `Clamp(0, 3)` 采纳新模式（Shader 内部同样 `floor(_Mode + 0.5)` 取整，所以滑条停在 `1.3` 也明确对应模式 `1`）。
- 上方世界空间文字标签实时显示当前模式中文名与进度百分比，看画面即知当前模式。

## 参数暴露（Inspector / 运行时可调）

| 参数 | 说明 | 默认值 |
| --- | --- | --- |
| `_Progress` | 过场进度（0 = 完整显示 A，1 = 完整显示 B） | 0.42 |
| `_Mode` | 模式选择（0 噪声 / 1 斜切 / 2 圆扩 / 3 百叶） | 0 |
| `_NoiseScale` | 噪声模式的噪声缩放 | 14 |
| `_Angle` | 斜切扫场方向角（度） | 35 |
| `_EdgeColor`（面板颜色选择器） | 过渡亮边颜色 | 冰青 |
| `_EdgeWidth` | 过渡亮边半宽（UV 比例） | 0.04 |
| `_EdgeIntensity` | 过渡亮边发光亮度 | 3.5 |
| `_Aspect`（材质 Inspector） | 屏幕宽高比（默认屏幕 4.8:3.0 = 1.6） | 1.6 |

## 交互说明

- **左上滑条**：任意拖动进度或模式实时查看；`_Angle` 配合斜切模式（模式 1）能看到扫场方向随之转动。
- **空格**：切换到下一种过场模式（0→1→2→3→0）并立刻从 0 开始自动演示一次。
- **自动模式轮播**：控制器默认 `autoCycleModes = true`，每约 5.2 秒自动切换到下一模式循环展示四种过场；想固定当前模式慢慢调参数，在 Inspector 取消勾选 `autoCycleModes` 或拖动 `_Mode` 滑条即可。

## 一键重建

菜单 `ShaderGallery / 构建UI过场场景`，或命令行 `-executeMethod ShaderGallery.EditorTools.UITransitionSceneBuilder.BuildAll`。

## 踩过的坑

1. **圆形扩散在宽屏上变成横向椭圆** — 直接在原始 `uv` 上算 `length(uv - 0.5)` 忽略了屏幕宽高比，在 1.6 宽屏幕上 x 方向 1 个 UV 单位比 y 方向长 1.6 倍。先把偏移乘 `(_Aspect, 1)` 再求距离，圆就正了。
2. **斜切扫场在特定角度留有对角死角切不到** — 直接用 `dot(uv, dir)` 当 0~1 阈值没考虑 `dir` 有负分量时 `uv ∈ [0,1]` 上的最小值可能为负（例如 `dir=(-0.7, 0.7)` 时左下角投影为 -0.7）。加入 `min(0,dir.x)+min(0,dir.y)` 的最小值平移与总跨度归一化后，任意角度都精确从一端扫到另一端。
3. **UI 贴图上下颠倒或文字绘制上下反** — `Texture2D` 像素数组索引 `y=0` 对应 UV 底部（左下原点）。`ProceduralTextureFactory` 的所有绘图工具统一采用“左下角 (0,0) 原点”约定，顶栏画在 `y = h - 88` 处，与 UV 采样方向一致，无需额外翻转 V。

## 后续可扩展

- 模式 4「像素化过渡」：在 `field` 阈值附近先把采样 UV 量化为大块像素再切换 A/B，做出经典复古马赛克切屏（可复用 `ScreenFX` 的像素吸附公式）
- 直接接真实 UGUI 页面：在切换瞬间用相机把两个真实 UI Canvas 渲染到 `RenderTexture` 分别赋给 `_PageATex` 和 `_PageBTex`，即可让项目中任何复杂真实 UI 界面走这套过场 Shader
