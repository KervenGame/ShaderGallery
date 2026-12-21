# 屏幕后处理：模糊 / 扭曲 / 热浪（ScreenFX）

![预览](../Screenshots/ScreenFX_Preview.png)

## 效果目标

一个全屏后处理 Shader 同时提供三种可叠加的画面效果，并在同一场景里直观展示：

- **模糊**：9 抽头高斯模糊，可调像素半径
- **扭曲**：滚动噪声偏移屏幕 UV，让画面产生流动的波纹
- **热浪**：自下而上滚动的噪声抖动，越靠近画面底部（火盆位置）越强

三种强度都可以独立调到 0，方便单独观察某一种效果。

## 实现方式

手写 HLSL（URP Transparent，单 Pass），挂在相机下的全屏 Quad 上，采样 URP 的 `_CameraOpaqueTexture` 做二次处理。

- Shader：`Assets/Shaders/ScreenFX.shader`
- 材质：`Assets/Materials/ScreenFX.mat`
- 场景：`Assets/Demo/Scenes/ScreenFX.unity`
- 构建器：`Assets/Scripts/Editor/ScreenFXSceneBuilder.cs`

> 为什么不用 `ScriptableRendererFeature`：本项目的调参体系基于 `MaterialParameterPanel`（直接写材质属性），做成材质 + 全屏 Quad 可以与其它效果保持同一套 Inspector / 运行时滑条调参方式，且不污染全局渲染管线。代价是只作用于不透明物体（见注意事项）。

## 核心技术点

1. **全屏铺满**：顶点着色器忽略物体变换，直接把 Quad 的本地坐标 `(-0.5~0.5)` 乘 2 写到裁剪空间，`ZTest Always` 保证最后覆盖整屏
2. **UV 翻转修正**：渲染到 RenderTexture 时（`_ProjectionParams.x < 0`）需要手动翻转 UV，否则采样的不透明纹理上下颠倒
3. **扭曲**：两层不同相位、不同滚动方向的 2D 值噪声合成偏移向量，加到采样 UV 上
4. **热浪**：两层向上滚动的值噪声（横向被压扁，模拟上升气流）驱动水平为主、垂直为辅的 UV 抖动，乘 `saturate(1 - uv.y / _HeatHeight)` 做底部强顶部弱的遮罩
5. **模糊**：对（扭曲 + 热浪之后的）UV 做 9 抽头高斯模糊——中心权重 0.25、十字 4 点各 0.125、对角 4 点各 0.0625，权重和正好为 1；步长取 `_CameraOpaqueTexture_TexelSize.xy * _BlurRadius`
6. **色调与暗角**：整体乘 `_Tint`，再按到屏幕中心距离做 `smoothstep` 暗角

## 参数暴露（Inspector / 运行时可调）

| 参数 | 说明 |
| --- | --- |
| `_BlurRadius` | 模糊半径（像素，0 关闭）|
| `_DistortStrength` | 扭曲强度（UV 偏移幅度）|
| `_DistortScale` | 扭曲噪声缩放（越大波纹越密）|
| `_DistortSpeed` | 扭曲流动速度 |
| `_HeatStrength` | 热浪强度（UV 抖动幅度）|
| `_HeatScale` | 热浪噪声缩放 |
| `_HeatSpeed` | 热浪上升速度（负值向下）|
| `_HeatHeight` | 热浪影响高度（屏幕底部起算的比例）|
| `_Tint` | 画面色调 |
| `_Vignette` | 暗角强度 |

## 场景结构

```
ScreenFX.unity
├── Key Light / Fill Light     (主光 + 冷色补光)
├── ColorWall                  (11×7 彩色方块墙，模糊 / 扭曲 / 热浪的观察目标)
├── Ground                     (暗色地面)
├── FloatingSpheres            (4 个前景彩色球，增加前后层次)
├── Brazier                    (底座 + 自发光火球，为热浪提供视觉来源)
└── Main Camera                (静态相机)
    └── ScreenFX               (全屏 Quad + ScreenFX.mat + MaterialParameterPanel)
```

## 调参方式

**方式一：编辑模式（Inspector）** 选中相机下的 `ScreenFX`，在 `MaterialParameterPanel` 中拖动数值。

**方式二：运行时滑条面板** 点 Play 后左上角自动生成滑条，拖动实时生效。

**方式三：直接改材质资产** `Assets/Materials/ScreenFX.mat`。

## 一键重建

菜单 `ShaderGallery / 构建屏幕后处理场景`，或命令行：

```powershell
Unity.exe -batchmode -quit -projectPath <项目路径> `
  -executeMethod ShaderGallery.EditorTools.ScreenFXSceneBuilder.BuildAll
```

## 踩过的坑

1. **预览图上下颠倒** — 全屏 Quad 在顶点着色器里直接输出裁剪空间坐标，绕过了投影矩阵；渲染到 RenderTexture（D3D）时相机投影被翻转，而 Quad 的 UV 没有跟着翻转，采样 `_CameraOpaqueTexture` 得到整幅倒置的画面。加上 `UNITY_UV_STARTS_AT_TOP` 下按 `_ProjectionParams.x < 0` 翻转 UV 后正常。
2. **扭曲 / 热浪幅度按屏幕比例算，初版直接糊屏** — UV 偏移 0.012 / 0.018 在 960 宽画面上相当于 11~17 像素的抖动，整屏像失焦。降到 0.006 / 0.016 并把热浪收窄到底部 45% 后，既能看清扭曲和热浪，又保留了画面结构。
3. **火盆被画面底部裁掉** — 初版相机高度和火盆位置让热浪的来源几乎不可见，调整相机位置并把火盆抬高、加大后，底部能清楚看到自发光火球和它上方的热浪抖动。

## 注意事项

- 依赖 URP 的 **Opaque Texture**：`PC_RPAsset` 已开启 `Require Opaque Texture`（当前 Quality 为 PC）；`Mobile_RPAsset` 未开启，切到 Mobile 质量时该效果会失效
- 只采样不透明纹理，**透明物体不会出现在后处理画面里**
- 场景相机是静态的，没有挂 `CameraOrbitController`（后处理效果以固定构图展示更直观）
- 预览图由 `ScenePreviewRenderer.RenderScreenFX` 离线渲染

## 后续可扩展

- 用 `ScriptableRendererFeature` + `RenderGraph` 实现真正的全屏 Pass，支持透明物体与自定义 Renderer 顺序
- 加入色散（RGB 通道分离偏移）与径向模糊（速度线）
- 基于深度纹理做景深模糊
- 热浪遮罩改为世界空间高度，让热源可以放在场景任意位置
