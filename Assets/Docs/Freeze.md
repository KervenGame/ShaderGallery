# 冰冻 / 石化渐变材质（Freeze / Petrify）

![预览](../../Screenshots/Freeze_Preview.png)

## 效果目标

同一个 PBR 材质 Shader 支持两种渐变风格：**冰冻**（高光滑度、蓝色结晶面、菲涅尔冷色边缘光、青色发光前沿）与**石化**（低光滑度、灰色石质、Voronoi 裂纹、琥珀色前沿）。渐变按 3D 噪声 + 世界高度从下往上推进，未冻结 / 未石化的上半部分保持原本的 PBR 外观。

## 实现方式

手写 HLSL（URP Opaque，单 Pass，走 `UniversalFragmentPBR` 完整 PBR 光照），与溶解效果共用"世界包围盒高度 + 3D 噪声"的推进思路，但不裁剪几何，只混合材质表现。

- Shader：`Assets/Shaders/Freeze.shader`
- 材质：`Assets/Materials/FreezeIce.mat`（冰）、`Assets/Materials/FreezeStone.mat`（石）
- 场景：`Assets/Demo/Scenes/Freeze.unity`
- 控制器：`Assets/Scripts/Freeze/FreezeController.cs`
- 构建器：`Assets/Scripts/Editor/FreezeSceneBuilder.cs`

## 核心技术点

1. **推进场**：`value = lerp(noise3, heightGrad, _HeightWeight)`，其中 `heightGrad` 是按渲染器世界包围盒 Y 范围归一化的高度（由控制器写入 `_HeightMin` / `_HeightMax`），保证物体旋转 / 缩放后仍严格从下往上
2. **阈值与前沿**：`threshold = _Progress * 1.12 - 0.06`；`value < threshold` 的区域冻结（`smoothstep` 做柔和过渡）；`edge = saturate(1 - |threshold - value| / _EdgeWidth)` 给出前沿亮线，并用 `frontGate` 在进度 0 / 1 两端淡出，避免首尾残留亮线
3. **3D Voronoi**：遍历 27 个邻域细胞，同时得到
   - `edgeDist = f2 - f1`：到细胞边界的距离 → `1 - smoothstep(0, 0.14, edgeDist)` 画裂纹
   - `cellId`：细胞随机值 → 调制冻结色明暗与光滑度，形成结晶面 / 石块色差
4. **冰 / 石共用一套 Shader**：通过材质参数区分——
   - 冰：高 `_FrozenSmoothness`（0.88）、低 `_CrackStrength`（0.5，裂纹呈深蓝冰缝）、冷色 `_RimColor` + 菲涅尔边缘光、青色前沿
   - 石：低 `_FrozenSmoothness`（0.12）、高 `_CrackStrength`（0.95，深色裂纹）、几乎无边缘光、琥珀色前沿
5. **PBR 混合**：albedo / metallic / smoothness 按 `frozen` 在基础值与冻结值之间插值，裂纹处额外降低光滑度；`emission = 边缘光 * frozen + 前沿色 * edge²`，配合 Bloom 出辉光
6. **双球同步**：`FreezeController` 同时持有冰球与石球的材质引用，自动播放时把同一个 `_Progress` 写入两边；停止自动播放时以面板绑定的冰球材质为准同步给石球，拖面板进度条两个球一起变化

## 参数暴露（Inspector / 运行时可调）

| 参数 | 说明 |
| --- | --- |
| `_BaseColor` | 未冻结时的基础颜色 |
| `_Metallic` / `_Smoothness` | 未冻结时的金属度 / 光滑度 |
| `_Progress` | 渐变进度（0 = 原样，1 = 完全冻结 / 石化）|
| `_HeightWeight` | 高度权重（越大越严格从下往上）|
| `_HeightMin` / `_HeightMax` | 起始 / 结束高度（世界 Y，控制器按包围盒写入）|
| `_NoiseScale` / `_NoiseDetail` / `_ScrollSpeed` | 推进噪声的缩放 / 细节 / 翻滚速度 |
| `_FrozenColor` | 冻结后的颜色 |
| `_FrozenSmoothness` / `_FrozenMetallic` | 冻结后的光滑度 / 金属度 |
| `_PatternScale` | Voronoi 结晶 / 裂纹缩放 |
| `_PatternStrength` | 结晶面明暗强度 |
| `_CrackStrength` | 裂纹强度 |
| `_CrackColor` | 裂纹颜色 |
| `_RimColor` / `_RimPower` / `_RimIntensity` | 菲涅尔边缘光颜色 / 指数 / 强度 |
| `_EdgeColor` / `_EdgeWidth` / `_EdgeIntensity` | 前沿颜色 / 宽度 / 亮度 |

## 场景结构

```
Freeze.unity
├── Key Light / Fill Light / Rim Light   (暖色主光 + 冷色补光 + 背后轮廓光)
├── Ground                               (暗色地面)
├── Pedestals                            (PedestalLeft / PedestalRight)
├── FreezeSubject                        (FreezeController)
│   ├── IceSphere                        (FreezeIce.mat + MaterialParameterPanel)
│   └── StoneSphere                      (FreezeStone.mat)
├── CameraFocus                          (环绕焦点)
├── Main Camera                          (CameraOrbitController，初始俯视 10°，开启后处理)
└── PostProcessVolume                    (Bloom，FreezeVolumeProfile)
```

## 控制器行为

`FreezeController` 让进度以 `speed` 在 0→1 之间循环，到达两端停留 `holdTime` 秒后反向（`pingPong`）；启动时 `ApplyHeightBounds()` 按两个球的世界包围盒写入 `_HeightMin` / `_HeightMax`。

- 空格键：立即从 0 重播
- 取消 `autoPlay`：停止自动播放，直接拖面板上的「渐变进度」；冰球与石球同步变化
- `SetProgress(value)`：脚本 / 离线渲染用
- 物体移动 / 缩放后：右键控制器选「按当前包围盒重算高度范围」

## 调参方式

**方式一：编辑模式** 选中 `IceSphere`，在 `MaterialParameterPanel` 中拖动数值（冰球参数实时生效；进度同步到石球需在 Play 模式或通过控制器 `OnValidate`）。

**方式二：运行时滑条** 点 Play 后左上角生成 12 项滑条；空格重播。

**方式三：直接改材质资产** `FreezeIce.mat` 与 `FreezeStone.mat` 分别调参。

## 一键重建

菜单 `ShaderGallery / 构建冰冻石化场景`，或命令行：

```powershell
Unity.exe -batchmode -quit -projectPath <项目路径> `
  -executeMethod ShaderGallery.EditorTools.FreezeSceneBuilder.BuildAll
```

## 踩过的坑

1. **进度 0 / 1 时首尾残留亮线** — 前沿光按 `|threshold - value|` 计算，进度为 0 时前沿正好压在球体底部，进度为 1 时压在顶部，都会露出一圈光。乘 `frontGate = smoothstep(0, 0.06, p) * (1 - smoothstep(0.94, 1, p))` 在两端淡出。
2. **冰球发白、看不出结晶面** — 初版冻结色偏亮、边缘光和 Bloom 又强，高光 + 泛光把 Voronoi 结晶面的明暗差完全洗掉，冰球下半部分像一颗纯白塑料球。降低冻结色亮度、边缘光与 Bloom，同时提高 `_PatternStrength` 与 `_CrackStrength`，并给裂纹配深蓝色后，结晶分块与冰缝才显现出来。
3. **石化裂纹不明显** — Voronoi 边界宽度只有 0.10 且裂纹强度 0.85 但颜色不够深，叠加前沿亮光后石球看起来像光滑的米色球。边界加宽到 0.14、裂纹色压到接近黑色、前沿亮度从 2.6 降到 1.6 后，裂纹清晰可见。
4. **双球进度不同步** — 面板只绑定一个材质，手动拖进度时石球不动。控制器在非自动播放状态下每帧读取冰球材质的 `_Progress` 写给石球，解决同步问题。

## 注意事项

- 依赖 URP 的完整 PBR 光照，场景中需要至少一盏主光才能看出金属 / 光滑度变化
- 面板只绑定冰球材质，石球的材质参数（颜色、裂纹、光滑度等）直接改 `Assets/Materials/FreezeStone.mat`
- 预览图由 `ScenePreviewRenderer.RenderFreeze` 离线渲染，停在进度 55%
- 与溶解效果类似，`_HeightMin` / `_HeightMax` 由控制器按世界包围盒计算，不要手填物体未居中时的默认值

## 后续可扩展

- 在冻结区域叠加法线扰动，做出冰晶棱面的法线细节
- 冰冻后材质切换为半透明（需要额外透明 Pass + 折射）
- 石化时加入少量碎屑掉落 / 表面风化
- 用顶点位移让冰面微微膨胀
