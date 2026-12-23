# URP Decal 法阵投影（Decal Magic Circle）

![预览](../../Screenshots/DecalMagicCircle_Preview.png)

## 效果目标

把一张程序化生成的多层符文法阵贴图（青色刻度环 + 紫色六芒星 + 金色五芒星 + 发光核心），通过 **URP `DecalProjector`** 从高处垂直投射到**高低错落的石阶、石块顶面、竖直侧面和斜面上**，法阵自动贴合凹凸表面边缘弯曲延伸；法阵原地旋转并呼吸淡入淡出，外围一圈手写 HLSL 能量光环衬底。

对应参考原文案例 **#29「技能地面贴花效果」完整版**。与 `SkillRange` 展台的程序化 SDF 画在平面 Quad 上不同，这里演示的是原文链接文章真正的方案：**贴图 + URP Decal Projector 投影**（原文方案二；原文方案一为借屏幕空间深度重建位置的 Cube 投影，URP ScreenSpace Decal 底层正是用屏幕深度重建世界坐标）。

- 法阵贴图：`Assets/Textures/MagicCircle.png`（由构建器纯代码绘制，无外部素材依赖）
- 投影材质：`Assets/Materials/MagicCircleDecal.mat`（克隆 URP 自带默认 Decal 材质，保留其官方 Shader 设置）
- 外圈光环材质：`Assets/Materials/DecalMagicCircle.mat`（手写 HLSL `ShaderGallery/DecalMagicCircle`）
- 场景：`Assets/Demo/Scenes/DecalMagicCircle.unity`
- 控制器：`Assets/Scripts/DecalMagicCircle/DecalMagicCircleController.cs`
- 构建器：`Assets/Scripts/Editor/DecalMagicCircleSceneBuilder.cs`

## 实现方式

场景由两部分协同组成，职责清晰分离：

| 部分 | 实现 | 负责内容 |
| --- | --- | --- |
| 法阵本体 | URP `DecalProjector` + `DecalRendererFeature`（ScreenSpace 技术）+ `Shader Graphs/Decal` 材质 | 把法阵贴图按屏幕深度重建世界坐标后投影到不透明物体表面，自动贴合台阶顶面、侧面与斜面 |
| 外围光环与滑条 | 手写 HLSL `DecalMagicCircle.shader`（地面平铺 Quad）+ `MaterialParameterPanel` | 双圈发光环、刻度虚线、柔光与呼吸脉冲；面板滑条调光环颜色、亮度、半径、脉冲等 |

`MaterialParameterPanel` 直接写材质 Float 属性，因此把外圈光环做成手写 HLSL 材质挂在面板上提供丰富滑条；而法阵贴图投影的旋转、呼吸与缩放由控制器驱动 `DecalProjector` 组件自身的公开属性（`transform.rotation`、`fadeFactor`、`size`），**完全不碰材质 Float，与面板零冲突**。

## 核心技术点

### 1. 接入 URP DecalRendererFeature
Decal Projector 只有在 Renderer 资产里挂载了 `DecalRendererFeature` 才会真正参与渲染。本仓库原本只开了 SSAO，因此构建器的 `EnsureDecalRendererFeature()` 自动完成：
- 在 `Assets/Settings/PC_Renderer.asset` 的 `rendererFeatures` 列表里查找是否已有 `DecalRendererFeature`，没有则创建并作为子资产 `AssetDatabase.AddObjectToAsset` 加进去。
- 用 `SerializedObject` 把 `m_Settings.technique` 设为 `2`（`DecalTechniqueOption.ScreenSpace`；枚举顺序为 `0 = Automatic, 1 = DBuffer, 2 = ScreenSpace`）。选 ScreenSpace 是因为 `PC_RPAsset` 已开启 `_CameraDepthTexture`，ScreenSpace 直接靠深度纹理重建世界位置，开销小且不依赖 DBuffer 多渲染目标。
- 同步序列化字段 `m_RendererFeatureMap`（各 Feature 的 `localId`），再调用公开的 `rendererData.SetDirty()`，让 URP 下次渲染时正确重建 Renderer。

URP 内部 `DecalEntityManager.Get()` 首次创建时会 `FindObjectsByType<DecalProjector>` 扫描场景内所有已激活 Projector，因此编辑态打开场景调用 `cam.Render()` 也能自动注册投影。

### 2. URP Projector 的坐标与尺寸约定（本次踩坑最深的地方）
阅读 URP 源码 `DecalUpdateCachedSystem.cs` 与 `ShaderPassDecal.hlsl` 可得出精确公式：
- `localToWorld` 内部预乘了 `k_MinusYtoZRotation = Euler(-90°, 0, 0)`；片元中 `positionDS = TransformWorldToObject(positionWS) * float3(1,-1,1)`，UV 为 `positionDS.xz + 0.5`，裁剪条件是 `abs(positionDS)` 三轴均 ≤ 0.5。
- **所以投影仪 GameObject 的基础旋转应设为 `Euler(90, yaw, 0)`**（与官方菜单 `CreateDecalProjector` 的 `RotateAround(right, 90°)` 一致）：`Euler(90°) * Euler(-90°) = identity`，此时 `positionDS` 的 X 对应本地 X（纹理 U），Z 对应本地 Z（纹理 V），Y（负号）对应竖直高度（裁剪深度）。
- 尺寸字段映射（`decalSize = new Vector3(size.x, size.z, size.y)`）：
  - `size.x` → 法阵宽度（沿 U 轴）
  - `size.y` → 法阵纵深（沿 V 轴）
  - `size.z` → **投影高度方向的裁剪跨度**（不是 `size.y`！）
- **`pivot` 默认 `z = 0.5` 的偏移不乘尺寸缩放**：在 `sizeOffsets = Translate(decalOffset) * Scale(decalSize)` 中 `decalOffset` 不随缩放放大。为了让盒子严格以投影器坐标为中心，把 `pivot` 设为 `Vector3.zero`。配合投影器中心 `y = 2.8`、`size.z = 6`（深度），盒子覆盖 **`y ∈ [-0.2, 5.8]`**，把 `y = 0` 地面和所有石阶完整包进去。

### 3. 外圈手写能量光环
`DecalMagicCircle.shader` 在贴地 Quad 上用极坐标画双细环、36 等分旋转刻度线与指数柔光。注意它的坐标 `p = (uv - 0.5) * 2` 已经把域放大到 `[-1,1]`（半径 `r` 到 Quad 边为 `1.0`），因此边缘淡出必须写 `1 - smoothstep(0.94, 1.0, r)`，不能写 UV 半宽 `0.5`（否则默认半径 `0.88` 的光环会被边缘淡出整体乘成 0）。

## 参数暴露（外圈光环面板，Inspector / 运行时可调）

| 参数 | 说明 | 默认值 |
| --- | --- | --- |
| `_Radius` | 光环中心半径（Quad 半宽比例） | 0.88 |
| `_RingWidth` | 光环线条宽度 | 0.02 |
| `_OuterRingRatio` | 内外双环间距比例 | 1.08 |
| `_GlowSoftness` | 光环柔光扩散宽度 | 0.05 |
| `_Intensity` | 光环发光亮度 | 2.4 |
| `_PulseSpeed` / `_PulseAmount` | 呼吸脉冲速度 / 幅度 | 2.0 / 0.25 |
| `_SpinSpeed` | 光环刻度旋转速度 | 0.6 |
| `_Opacity` | 光环整体不透明度 | 0.9 |
| `_BaseColor`（面板颜色选择器） | 光环颜色 | 冰蓝 |

法阵本体的旋转速度与呼吸参数在 `DecalMagicCircleRoot` 上的 `DecalMagicCircleController` Inspector 字段中调节（`spinSpeed`、`breatheSpeed`、`minFade` 等）。

## 交互与场景结构

- **左上滑条 / Inspector**：调外圈能量光环各项参数。
- **鼠标左键拖拽 / 滚轮**：环绕观察法阵爬上石块侧面的效果。
- **空格**：暂停 / 恢复法阵自转与呼吸。

```
DecalMagicCircle.unity
├── SteppedTerrain (地面 + 中央平台 + 6 块不同高度石阶 + 斜立方块与圆石)
├── OuterHalo                (地面能量光环 Quad + MaterialParameterPanel)
├── MagicCircleProjector     (URP DecalProjector，Euler(90, yaw, 0))
├── DecalMagicCircleRoot     (挂 DecalMagicCircleController + MaterialParameterPanel)
└── PostProcessVolume        (Bloom)
```

## 一键重建

菜单 `ShaderGallery / 构建Decal法阵投影场景`，或：

```powershell
Unity.exe -batchmode -quit -projectPath <项目路径> `
  -executeMethod ShaderGallery.EditorTools.DecalMagicCircleSceneBuilder.BuildAll
```

## 踩过的坑

1. **投影盒悬空没碰到任何地面与石块** — 初版把投影器放在 `y=4.8`、`size.z=6` 且保留默认 `pivot=(0,0,0.5)`，又因为误用恒等旋转导致高度跨度取自 `size.y=4.4`，计算后实际 Y 裁剪区间为 `[1.3, ...]`（后来换 2.5 中心时也为 `[0.3, 4.7]`），把地面 `y=0` 与石阶底部直接裁在盒外。查清源码后改为 `pivot=0`、旋转 `Euler(90,yaw,0)`、`size=(4.4,4.4,6)`、位置 `y=2.8` 后，地面与石块完整覆盖，侧面竖直法阵线立刻出现。
2. **把法阵材质属性名想当然写成 `_BaseMap`** — URP `Decal.shadergraph` 的属性引用名实际是无下划线的 `Base_Map`（纹理）与 `Normal_Blend`（浮点）。构建器通过遍历 `shader.GetPropertyCount()` 按类型和名称匹配实际属性名，避免名字不符导致贴图写进无效键里。
3. **纹理本身没问题但投影出来是几块生硬三角形** — 初版纹理 `V` 方向沿世界 Y 竖直映射（水平切片穿过竖直圆环截面），投在水平石顶就成了斜切三角块。旋转改为 `Euler(90, yaw, 0)` 让 UV 落在 XZ 地面后，法阵圆环正确平铺并贴合石块侧面。
4. **外圈光环完全看不见，只从石块缝隙漏出微光** — 光环 Quad 在地面 `y=0.02` 处位于石块下方属正常遮挡，但外圈半径 `0.88` 又被 `smoothstep(0.46, 0.5, r)` 的边缘淡出清零了。修正坐标域对应的淡出区间（`0.94~1.0`）后双环完整出现。

## 注意事项与后续扩展

- **适用管线与表面**：当前仅在 `PC_Renderer` 添加了 `DecalRendererFeature`；`Mobile_RPAsset` 未开深度纹理（`m_RequireDepthTexture = 0`），切到 Mobile 质量时 ScreenSpace Decal 不会显示（切到 Mobile 需开深度纹理并挂 Decal Feature）。
- Decal 投在**不透明物体**上最准确（ScreenSpace 依赖深度缓冲）；透明物体上没有深度写入，不会被贴上法阵。
- 后续扩展：把 `MagicCircle.png` 换成自己的技能贴图只需替换材质 `Base_Map`；或用代码把 `DecalProjector` 的 `uvScale` / `uvBias` 做缩放脉冲实现“法阵由小变大展开”的施法动画。
