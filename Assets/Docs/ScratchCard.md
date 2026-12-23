# 刮刮乐（Scratch Card）

![预览](../../Screenshots/ScratchCard_Preview.png)

## 效果目标

一张喜庆的奖品卡（金框红底、“幸运刮刮卡”、“¥ 88,888” 奖金牌与彩色彩蛋装饰），上面覆盖一层**带全息幻彩光泽的银色金属涂层**。用鼠标左键按住刮动即可把涂层一点点刮掉，露出下层奖品界面；刮痕边缘有银色剥落亮边，卡片上方实时显示刮开百分比。也支持自动演示路径帮你刮开一半看效果。

对应参考原文案例 **#25「刮刮乐效果」**（原文思路：用 RenderTexture 或遮罩贴图记录鼠标刮过的轨迹，让刮开区域的卡片材质透明剔除）。

- Shader：`Assets/Shaders/ScratchCard.shader`（`Shader "ShaderGallery/ScratchCard"`）
- 材质：`Assets/Materials/ScratchCard.mat`
- 涂层遮罩：`Assets/Textures/ScratchMask.asset`（`512×320` 可读写 `Texture2D`，`alpha = 1` 表示涂层在、`0` 表示刮掉）
- 场景：`Assets/Demo/Scenes/ScratchCard.unity`
- 控制器：`Assets/Scripts/ScratchCard/ScratchCardController.cs`
- 构建器：`Assets/Scripts/Editor/ScratchCardSceneBuilder.cs`

## 实现方式

**下层 UGUI 奖品界面 + 上层 UGUI `Image` 遮罩材质**的双层结构：
- 所有奖品 UI（金色外框、红底卡片、标题/副标题文本、奖金牌与文字、彩色小方块）都是标准 UGUI `Image` 与 `Text`（用内置 `LegacyRuntime.ttf` 渲染清晰中文），放在 `CardCanvas`（World Space Canvas）的下层。
- 最后创建的兄弟节点 `FoilOverlay` 是一张铺满内框的 `Image`（无 Sprite，UV 恰好为 `0~1`），材质赋为 `ScratchCard.mat`，绘制在所有奖品 UI 之上。
- 刮掉涂层的地方只要让涂层片元的输出 **`alpha = 0`**，URP 透明混合（`Blend SrcAlpha OneMinusSrcAlpha`）自然让下层 UGUI 画面透出来——不需要 Stencil Mask、不需要额外摄像机或 RT 分层渲染！

## 核心技术点

### 1. 遮罩像素擦除（CPU `Texture2D` 直接读写）
- 遮罩存于 `.asset` `Texture2D`（保证 `isReadable`），初始填充 `Color32(255,255,255,255)`（alpha 满值）。
- `ScratchAtUV(uv, radiusUV)` 在笔刷圆内按平滑衰减改写像素的 `alpha`：中心到 `45%` 半径处完全刮干净（alpha 归零），外圈渐变到原值。横向坐标不循环（防止刮左边缘漏到右边缘）。
- **精确刮开百分比零成本统计**：维护 `_clearedCount` 计数器，每次像素 alpha 跨越阈值 `128`（从 ≥128 变 <128 或反向）时 `+1` / `-1`，无需每帧全图扫描 `GetPixels` 统计，实时算出 `刮开比例 = _clearedCount / 总像素数`。当刮开超过 50% 时，提示文字自动变成“大奖揭晓！”。

### 2. 连续刮痕轨迹插值
如果鼠标快速滑动只在离散鼠标事件点擦圆，涂层上会留下一串不相连的圆饼孔。`Update` 中记录上一帧刮擦 UV `_lastUV`，当前帧在 `_lastUV → uv` 线段上按 `radius * 0.35` 的步距密集插值打点，保证任何手速下刮痕都是连续平滑的一条带。

### 3. 刮痕剥落亮边与全息金属涂层 Shader
`ScratchCard.shader` 每像素采样遮罩 5 次（中心 + 上下左右 4 个邻域）：
- 中心遮罩 `m` 直接作为输出 alpha。
- 若当前像素 `m` 高于周围最小邻域 `minNeighbor`（说明它正好处在被刮开洞的“边缘墙”上），差值 `saturate((m - minNeighbor)*3)` 产生一圈沿刮痕轮廓的亮边，叠加 `_FoilColor * _EdgeHighlight` 提亮。配合 Bloom，刮痕边缘像被刮起的薄金属屑一样闪闪发亮。
- **全息幻彩银色涂层**：底色由暗纹扭索纹（`sin(x+y)*sin(x-y)` 低对比混合）与斜向明暗渐变组成，再叠一层随位置变化的正弦余弦彩虹色带 `(cos(0, 2.09, 4.18) + uv.x*24 - uv.y*15)`，外加一道随时间缓慢扫过的镜面反光带，呈现真实刮刮卡全息银箔的质感，而不是死灰格子纸。

### 4. 屏幕坐标转遮罩 UV（精确对齐涂层 Image）
鼠标射线与过卡片中心、法线朝向相机的平面求交得到世界命中点，再调用 `cardRect.InverseTransformPoint(hit)` 转回局部坐标。注意 **`cardRect` 传的是涂层 `FoilOverlay` 自身的 `RectTransform`**（内缩了 10px 边距），而不是外层 Canvas——因为 Shader 里的 `uv` 也是相对于涂层 Image 自己的矩形定义的，这样二者严格一一对应，刮的位置丝毫不偏。

### 5. 固定机位避免输入冲突
刮刮乐天生应该用鼠标左键“刮”。项目默认的 `CameraOrbitController` 也是用左键拖拽旋转相机，两者同场景会互相干扰。因此本场景**不挂 `CameraOrbitController`**（与 `ScreenFX` 固定机位同理），把左键完整留给刮卡交互，构图正对着卡片最直观。

## 参数暴露（Inspector / 运行时可调）

| 参数 | 说明 | 默认值 |
| --- | --- | --- |
| `_BrushSize` | 刮刀半径（UV 比例，控制器只读，滑条随时改大小） | 0.075 |
| `_FoilPatternScale` | 涂层防伪扭索纹密度 | 28 |
| `_FoilShine` | 涂层扫光反光强度 | 0.85 |
| `_EdgeHighlight` | 刮痕剥落亮边亮度 | 1.5 |
| `_FoilColor`（面板颜色选择器） | 涂层主亮色（可换成金色涂层试试） | 亮银 |

控制器 Inspector 字段 `demoDuration`（自动演示刮卡时长，默认 4.2 秒）与 `holdRevealedSeconds`（刮完停留时间）可调整。

## 交互说明

- **按住鼠标左键在卡片上移动**：手动刮开涂层；一旦手动刮过就停止自动演示，把舞台交给你。
- **空格**：清空刮痕恢复整张银色涂层，并立即从头开始自动刮卡演示。

## 一键重建

菜单 `ShaderGallery / 构建刮刮乐场景`，或命令行 `-executeMethod ShaderGallery.EditorTools.ScratchCardSceneBuilder.BuildAll`。

## 踩过的坑

1. **自定义纹理的 `_MaskTex_TexelSize` 未声明导致编译错误** — URP 里 `_CameraOpaqueTexture_TexelSize` 能用是因为 `DeclareOpaqueTexture.hlsl` 里手动声明了同名 `float4`；普通自定义 `_MaskTex` 不会自动有对应的 `_TexelSize` 变量。在 Shader 中显式声明 `float4 _MaskTex_TexelSize;`（放在 CBUFFER 外）后，Unity 会自动填充该纹理的像素尺寸倒数，邻域采样正确工作。
2. **初版涂层像灰色方格纸** — 扭索纹对比度设得太高（0.65），远看是黑白棋盘格。把扭索纹权重降到 0.28 让斜向明暗渐变主导，并叠一层柔和的全息幻彩色带后，银色金属箔质感立刻出来。
3. **进度标签被刮刮卡涂层盖住一半** — 如果把进度文字放在奖品同一 Canvas 里，未刮的银色涂层会把它挡住。进度提示单独放在上方的独立 World Space Canvas，任何刮擦进度下都清晰可见。

## 后续可扩展

- 刮完自动判定中奖：当 `_clearedCount` 比例超过阈值（如 60%）且尚未发奖时触发一次礼花粒子与音效，随即自动换下一局奖品文案
- 支持多种奖品文案切换：用 UGUI 节点列表切换不同奖项再 `ResetCard`
- GPU RenderTexture 版：如果要支持手机触屏多指同时刮或超大尺寸高分辨率画布，可改为 `Graphics.Blit` 到 `RenderTexture` 累积笔刷遮罩
