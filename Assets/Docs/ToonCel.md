# 描边 + 卡渲（ToonCel）

![预览](../../Screenshots/ToonCel_Preview.png)

## 效果目标

一个可复用的卡通渲染材质，同时解决两件事：

- **卡渲（Cel Shading）**：把 `N·L` 量化成若干色阶，亮部 / 暗部各自使用独立颜色，得到干净的硬边明暗分界
- **描边（Outline）**：反向外扩（inverted hull）——只画背面、沿法线在屏幕空间外扩固定像素宽度，得到粗细一致的黑色描边

另外附带硬边高光（Blinn-Phong 量化）与菲涅尔边缘光，让角色在暗背景里也有轮廓。

## 实现方式

手写 HLSL（URP 双 Pass），一个材质同时包含描边 Pass 与卡渲 Pass。

- Shader：`Assets/Shaders/ToonCel.shader`
- 材质：`Assets/Materials/ToonCel.mat`（角色主体，调参面板目标）
- 场景：`Assets/Demo/Scenes/ToonCel.unity`
- 构建器：`Assets/Scripts/Editor/ToonCelSceneBuilder.cs`
- 控制器：`Assets/Scripts/ToonCel/ToonCelTurntable.cs`

## 核心技术点

1. **反向外扩描边**：Pass 0 用 `Cull Front` 只渲染背面；顶点阶段把法线转到视图空间，乘投影矩阵得到屏幕方向，再按 `2 / _ScreenParams.xy * _OutlineWidth * positionCS.w` 外扩。乘 `w` 是为了抵消透视除法，**任意距离下描边都是固定的像素宽度**
2. **描边 Pass 的 LightMode**：URP 不认自定义 LightMode，描边 Pass 必须写 `"LightMode" = "SRPDefaultUnlit"`，卡渲 Pass 写 `"UniversalForward"`，两者才能在同一个材质里都被 URP 渲染
3. **色阶量化 + 抗锯齿**：对 `N·L` 依次做 `smoothstep(阈值 - aa, 阈值 + aa)`（阈值 = `i / _RampSteps`），`aa` 取 `fwidth(N·L) * 0.75`。这样色阶边缘在远处也不会闪烁，近处是干净硬边
4. **`_RampBlend` 混合**：`lerp(N·L, 色阶, _RampBlend)`，1 为纯卡渲，0 退化成兰伯特，方便对比
5. **阴影**：`mainLight.shadowAttenuation` 先按 `_ShadowStrength` 混到 1，再乘进 `N·L`，避免阴影区全黑
6. **硬边高光**：Blinn-Phong 的 `pow(N·H, _SpecPower)` 过 `smoothstep(cutoff - 0.02, cutoff + 0.02, ...)`，`cutoff = lerp(0.95, 0.05, _SpecSize)` 控制光斑大小
7. **边缘光**：`pow(1 - N·V, _RimPower)` 再过 `smoothstep(0.55, 0.68, ...)`，只在轮廓附近出硬边亮环

## 参数暴露（Inspector / 运行时可调）

| 参数 | 说明 |
| --- | --- |
| `_BaseColor` | 亮部颜色 |
| `_ShadowColor` | 暗部颜色 |
| `_RampSteps` | 色阶数量（1 = 全亮，2 = 两段式，3+ = 多段）|
| `_RampBlend` | 色阶混合（1 纯卡渲 / 0 兰伯特）|
| `_ShadowStrength` | 接收实时阴影的强度 |
| `_AmbientStrength` | 环境光（SH）强度 |
| `_SpecColor` / `_SpecIntensity` / `_SpecPower` / `_SpecSize` | 高光颜色 / 强度 / 锐度 / 大小 |
| `_RimColor` / `_RimIntensity` / `_RimPower` | 边缘光颜色 / 强度 / 宽度 |
| `_OutlineColor` | 描边颜色 |
| `_OutlineWidth` | 描边宽度（**屏幕像素**）|

## 场景结构

```
ToonCel.unity
├── Key Light                 (暖色主光，带软阴影)
├── Rim Light                 (冷色背光)
├── Ground                    (低饱和地面)
├── Backdrop                  (深色远景板)
├── Pedestal                  (圆形台座)
├── ToonCharacter             (球头 + 胶囊身体 / 四肢 + 眼睛)
│   ├── Body                  (调参面板挂在身上)
│   └── ...
├── PropCube                  (旋转方块，同款材质)
├── PropSphere                (旋转高模球)
├── PostProcessVolume         (Bloom，阈值调高只给边缘光溢出)
├── CameraTarget
└── Main Camera               (CameraOrbitController)
```

角色与两个道具分别挂 `ToonCelTurntable` 做自转 / 呼吸，方便观察描边在运动时的稳定性。

## 调参方式

**方式一：编辑模式** 选中 `ToonCharacter/Body`，在 `MaterialParameterPanel` 里拖数值。

**方式二：运行时滑条** 点 Play 后左上角自动生成滑条。

**方式三：直接改材质** `Assets/Materials/ToonCel.mat`。

推荐组合：

- 两段式硬卡渲：`_RampSteps = 2`、`_RampBlend = 1`、`_SpecSize = 0.6`
- 三段式（动画风）：`_RampSteps = 3`、`_ShadowColor` 调亮一档
- 无描边：`_OutlineWidth = 0`
- 厚描边 / 手绘感：`_OutlineWidth = 5~8`、`_OutlineColor` 用深棕而不是纯黑

## 一键重建

菜单 `ShaderGallery / 构建描边卡渲场景`，或命令行：

```powershell
Unity.exe -batchmode -quit -projectPath <项目路径> `
  -executeMethod ShaderGallery.EditorTools.ToonCelSceneBuilder.BuildAll
```

## 踩过的坑

1. **描边 Pass 不生效** — URP 只渲染它认识的 LightMode。最初把描边 Pass 也写成 `UniversalForward`，结果只有一个 Pass 被画出来；改成 `SRPDefaultUnlit` 后两个 Pass 都正常。
2. **描边粗细随距离变化** — 直接在物体空间沿法线外扩，近处粗、远处细。改成屏幕空间外扩并乘 `positionCS.w` 后，任意视距都是固定像素。
3. **`MeshFactory.GetHighPolySphere` 的三角形绕序反了** — 这颗高模球的法线朝外、但三角形绕序是反的（所有三角形的 `cross(b-a, c-a)` 与顶点法线相反）。PBR 类效果看不出来，但 `Cull Back` + 反向外扩描边会把**整颗球**涂成描边色。已修正 `MeshFactory` 的绕序并重新生成网格资产，EnergyOrb 的两个 Pass 剔除方向也同步对调以保持原观感。
4. **色阶边缘闪烁** — 固定阈值在远处会产生锯齿。用 `fwidth(N·L)` 做 `smoothstep` 宽度补偿后，远处自动变软，近处保持硬边。
5. **阴影区全黑** — 直接把 `shadowAttenuation` 乘进 `N·L` 会让背光面变成纯描边色。加 `_ShadowStrength` 混合到 1 后，暗部仍是 `_ShadowColor`，只是更暗一档。

## 注意事项

- 反向外扩描边要求**网格封闭且法线连续**。硬边立方体的棱角处描边会断开，这是 inverted hull 的固有问题；需要严格闭合描边时改用后处理描边（Sobel / depth + normal）
- 描边 Pass 的 `ZWrite On`，物体互相遮挡时会正常剔除；但多个描边物体重叠时可能出现描边互相穿插
- 只支持主光；URP 的附加光（Additional Lights）不会参与卡渲色阶
- 预览图由 `ScenePreviewRenderer.RenderToonCel` 离线渲染

## 后续可扩展

- 后处理描边（深度 + 法线 Sobel），支持硬边模型与任意几何
- 头发高光 / 面部阴影贴图（SDF 面部阴影），做更完整的二次元角色
- 屏幕空间描边宽度随 FOV 自动补偿
- 支持附加光与阴影遮罩，接入 URP 的 Forward+ 光照
