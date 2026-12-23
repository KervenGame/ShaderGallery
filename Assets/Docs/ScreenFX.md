# 屏幕后处理：模糊 / 马赛克 / 水波纹 / 扭曲 / 热浪（ScreenFX）

![预览](../../Screenshots/ScreenFX_Preview.png)

## 效果目标

一个全屏后处理 Shader 同时提供五种可叠加、可独立调 0 的画面效果：

- **马赛克 + 色调分离**：像素块吸附采样 UV + `Posterize` 色阶量化（参考林新发原文 #11）
- **圆心扩散水波纹**：以画面某点为圆心的正弦波环沿径向推拉 UV（参考原文 #17）
- **模糊**：9 抽头高斯模糊，可调像素半径
- **扭曲**：滚动噪声偏移屏幕 UV，让画面产生流动的波纹
- **热浪**：自下而上滚动的噪声抖动，越靠近画面底部（火盆位置）越强

默认场景开启「马赛克（5px）+ 色调分离（18 阶）+ 水波纹 + 轻微扭曲/热浪」，整体呈现带波纹的像素艺术画面；每一组的强度参数调到 **0** 即可单独关闭，方便逐项组合观察。

## 实现方式

手写 HLSL（URP Transparent，单 Pass），挂在相机前的全屏 Quad 上，采样 URP 的 `_CameraOpaqueTexture` 做二次处理。

- Shader：`Assets/Shaders/ScreenFX.shader`
- 材质：`Assets/Materials/ScreenFX.mat`
- 场景：`Assets/Demo/Scenes/ScreenFX.unity`
- 控制器：`Assets/Scripts/ScreenFX/ScreenFXController.cs`（只写 `_RippleCenter` 向量，不与面板冲突）
- 构建器：`Assets/Scripts/Editor/ScreenFXSceneBuilder.cs`

> 为什么不用 `ScriptableRendererFeature`：本项目的调参体系基于 `MaterialParameterPanel`（直接写材质属性），做成材质 + 全屏 Quad 可以与其它效果保持同一套 Inspector / 运行时滑条调参方式，且不污染全局渲染管线。代价是只作用于不透明物体（见注意事项）。

## 核心技术点

1. **全屏铺满**：顶点着色器忽略物体变换，直接把 Quad 的本地坐标 `(-0.5~0.5)` 乘 2 写到裁剪空间，`ZTest Always` 保证最后覆盖整屏
2. **UV 翻转修正**：渲染到 RenderTexture 时（`_ProjectionParams.x < 0`）手动翻转 UV，否则采样的不透明纹理上下颠倒
3. **处理顺序**：扭曲偏移 → 热浪偏移 → 水波纹径向偏移 → 马赛克 UV 吸附 → 高斯模糊 / 原图采样 → 色调 → `Posterize` → 暗角
   - 马赛克放在扭曲之后、模糊之前：扭曲的形变会被保留成大块像素，不会被模糊抹平
   - `Posterize` 放在采样和色调之后：直接对最终颜色做色阶分离，严格对应原文公式 `floor(col / step) * step`（`step = 1 / Steps`）
4. **马赛克块吸附**：
   - 像素坐标 `pixel = uv / _CameraOpaqueTexture_TexelSize.xy`
   - 块大小 `block = max(floor(_PixelSize + 0.5), 2)`，吸附到块中心 `(floor(pixel / block) + 0.5) * block`
   - 按 `_CameraOpaqueTexture_TexelSize` 换算，因此换分辨率后“块大小”始终以屏幕像素为单位
5. **圆心扩散水波纹**：
   - 先按屏幕宽高比修正 `delta.x *= aspect`，避免 16:9 下圆环被拉成椭圆
   - 波相位 `sin(dist * _RippleFrequency - t * _RippleSpeed)`，外包络 `exp(-dist * _RippleDecay)` 让波随距离自然衰减、无硬边界
   - 偏移方向为径向单位向量（转换回 UV 比例后乘 `_RippleStrength`），沿法线推拉波纹
6. **波纹中心解耦**：`ScreenFXController` 每帧只写 `_RippleCenter`（Vector），`MaterialParameterPanel` 只管 Float 列表，二者零冲突

## 参数暴露（Inspector / 运行时可调）

| 参数 | 说明 | 默认值（场景） |
| --- | --- | --- |
| `_PixelSize` | 马赛克块大小（像素，0 = 关闭） | 5 |
| `_PosterizeSteps` | 色调分离色阶数（0 = 关闭） | 18 |
| `_RippleStrength` | 水波纹 UV 偏移强度（0 = 关闭） | 0.016 |
| `_RippleFrequency` | 水波纹空间频率（环密度） | 38 |
| `_RippleSpeed` | 水波纹扩散角速度（正向外扩） | 7 |
| `_RippleDecay` | 水波纹距离衰减系数（越大扩散越近） | 2.4 |
| `_RippleCenter` | 水波纹圆心 UV（控制器驱动） | (0.42, 0.56) |
| `_BlurRadius` | 模糊半径（像素，0 关闭） | 0 |
| `_DistortStrength` / `_DistortScale` / `_DistortSpeed` | 扭曲强度 / 缩放 / 流速 | 0.004 / 8 / 1 |
| `_HeatStrength` / `_HeatScale` / `_HeatSpeed` / `_HeatHeight` | 热浪强度 / 缩放 / 上升速度 / 影响高度 | 0.012 / 18 / 2.2 / 0.45 |
| `_Tint` / `_Vignette` | 画面色调 / 暗角强度 | 白 / 0.22 |

## 交互与调参

- **左上滑条**：拖动任意参数实时生效，把某组强度拖回 `0` 即可关闭该组。
- **鼠标右键（按住）**：把水波纹中心移到光标位置；松开后恢复自动游走。
- **空格**：切换水波纹中心“自动游走 / 固定在当前位置”。
- **编辑模式**：选中相机下的 `ScreenFX`，在 Inspector 的 `MaterialParameterPanel` 中直接改数值。

## 场景结构

```
ScreenFX.unity
├── Key Light / Fill Light     (主光 + 冷色补光)
├── ColorWall                  (11×7 彩色方块墙，马赛克 / 色调分离 / 扭曲的观察目标)
├── Ground                     (暗色地面)
├── FloatingSpheres            (4 个前景彩色球，增加前后层次)
├── Brazier                    (底座 + 自发光火球，为热浪提供视觉来源)
└── Main Camera                (静态相机)
    └── ScreenFX               (全屏 Quad + ScreenFX.mat + MaterialParameterPanel + ScreenFXController)
```

## 一键重建

菜单 `ShaderGallery / 构建屏幕后处理场景`，或命令行：

```powershell
Unity.exe -batchmode -quit -projectPath <项目路径> `
  -executeMethod ShaderGallery.EditorTools.ScreenFXSceneBuilder.BuildAll
```

## 踩过的坑

1. **预览图上下颠倒** — 全屏 Quad 在顶点着色器里直接输出裁剪空间坐标，绕过了投影矩阵；渲染到 RenderTexture（D3D）时相机投影被翻转，而 Quad 的 UV 没有跟着翻转。加上 `UNITY_UV_STARTS_AT_TOP` 下按 `_ProjectionParams.x < 0` 翻转 UV 后正常。
2. **扭曲 / 热浪幅度过大糊屏** — UV 偏移 0.012 / 0.018 在 960 宽画面上相当于 11~17 像素抖动；降到 0.004 / 0.012 量级后保留画面结构。
3. **马赛克块大小不能直接用 UV 固定值** — 直接用 UV 除以固定块数，换分辨率后块的大小会跟着变，不是真正的“像素块”。改用 `_CameraOpaqueTexture_TexelSize.xy` 换算成屏幕像素再取整吸附，才是稳定的像素化马赛克。
4. **水波纹在 16:9 下变椭圆** — 直接在 `uv` 上求 `length(uv - center)`，横纵各向异性会导致正圆变椭圆；先对 `delta.x` 乘宽高比求距离与相位，再把方向向量转回 UV 比例，圆环在任何分辨率下都是圆的。

## 注意事项

- 依赖 URP 的 **Opaque Texture**：`PC_RPAsset` 已开启 `Require Opaque Texture`；`Mobile_RPAsset` 未开启，切到 Mobile 质量时该效果会失效
- 只采样不透明纹理，**透明物体不会出现在后处理画面里**
- 场景相机是静态的（后处理效果以固定构图展示更直观）
- 预览图由 `ScenePreviewRenderer.RenderScreenFX` 离线渲染

## 后续可扩展

- 用 `ScriptableRendererFeature` + `RenderGraph` 实现真正的全屏 Pass，支持透明物体
- 支持点击屏幕生成“一次性冲击波纹”（维护环形缓冲的波纹列表，每个波自带出生时间）
- 加入色散（RGB 通道分离偏移）与基于深度纹理的景深模糊
