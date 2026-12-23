# 自定义光照模型（CustomLighting）

![预览](../../Screenshots/CustomLighting_Preview.png)

## 效果目标

不依赖 URP 的 `UniversalFragmentPBR`，自己实现一整套 BRDF，并把 6 种经典光照模型并排放在同一个场景里对照：

| 编号 | 漫反射模型 | 特点 |
| --- | --- | --- |
| 0 | Lambert | 标准 `N·L`，最基础的参考 |
| 1 | Half-Lambert | 把 `N·L` 包裹到 `[0,1]` 再平方，明暗交界推过阴影侧，更柔和 |
| 2 | Oren-Nayar | 粗糙表面（月球 / 陶土），掠射角更亮、正面更平 |
| 3 | Minnaert | 边缘变暗的丝绒 / 皮肤质感 |
| 4 | 次表面（Subsurface） | 包裹漫反射 + 背光透射，模拟皮肤 / 蜡烛 / 玉 |
| 5 | 各向异性（Anisotropic） | Kajiya-Kay 环状高光，模拟头发 / 丝绸 / 拉丝金属 |

高光也用 Blinn-Phong 自己实现（模型 5 换成 Kajiya-Kay），另外附带菲涅尔边缘光。主光与两个点光持续绕展台旋转，能观察到每个模型在正面光 / 侧光 / 背光下的差异。

## 实现方式

手写 HLSL（URP 三 Pass：前向光照 + ShadowCaster + DepthOnly），完全自己实现光照公式。

- Shader：`Assets/Shaders/CustomLighting.shader`
- 材质：`Assets/Materials/CustomLighting_0.mat ~ CustomLighting_5.mat`（每个球一个）
- 场景：`Assets/Demo/Scenes/CustomLighting.unity`
- 构建器：`Assets/Scripts/Editor/CustomLightingSceneBuilder.cs`
- 控制器：`Assets/Scripts/CustomLighting/LightRigOrbit.cs`

## 核心技术点

1. **自定义 BRDF**：`ShadeLight()` 接收 `(N, V, L, lightColor, attenuation, albedo, tangent)`，按 `_ModelIndex` 选择漫反射与高光公式，主光与附加光复用同一个函数
2. **Half-Lambert**：`((N·L + wrap) / (1 + wrap))²`，`wrap` 越大明暗交界越靠后
3. **Oren-Nayar**：用 `L`、`V` 在切平面的投影夹角 `cosφ` 与 `sinα·tanβ` 修正，粗糙度 `σ` 同时影响 `A`、`B` 两个系数
4. **Minnaert**：`(N·L)^k · (N·V)^(1-k)`，`k > 1` 时边缘变暗，形成丝绒感
5. **次表面**：Half-Lambert 打底，再叠加 `pow(saturate(V·(-L)), lerp(8, 1.5, thickness))` 的背光透射项，厚度参数控制透光集中在轮廓还是整体
6. **Kajiya-Kay 各向异性**：切线用世界 up 投影到切平面（球体上得到水平环状高光），切线再沿法线偏移 `_AnisoShift` 得到第二条高光带
7. **Blinn-Phong 能量归一化**：`pow(N·H, exp2(lerp(2,10,smoothness))) * lerp(0.08, 0.6, smoothness)`，避免拖光滑度时亮度大幅跳变
8. **附加光循环**：用 URP 的 `LIGHT_LOOP_BEGIN` / `LIGHT_LOOP_END` 宏，同时兼容 Forward 与 Forward+ 两种渲染路径；`InputData` 只填 `positionWS` 与 `normalizedScreenSpaceUV` 两个 Forward+ 需要的字段
9. **ShadowCaster + DepthOnly**：自定义 Pass 也要自己写这两个，否则物体会不投影、也不参与深度纹理。ShadowCaster 里额外 include 了核心包的 `CommonMaterial.hlsl`（`Shadows.hlsl` 用到 `LerpWhiteTo`）

## 参数暴露（Inspector / 运行时可调）

| 参数 | 说明 |
| --- | --- |
| `_ModelIndex` | 光照模型 0~5（拖动可以让 0 号球在 6 种模型间切换）|
| `_BaseColor` | 基础颜色 |
| `_AmbientStrength` | 环境光（SH）强度 |
| `_Wrap` | Half-Lambert 包裹量 |
| `_OrenRoughness` | Oren-Nayar 粗糙度 `σ` |
| `_MinnaertPower` | Minnaert 指数 `k` |
| `_Thickness` | 次表面厚度（越大越集中轮廓）|
| `_Translucency` | 次表面透光强度 |
| `_SSSColor` | 次表面透光颜色 |
| `_SpecColor` / `_SpecIntensity` / `_Smoothness` | 高光颜色 / 强度 / 光滑度 |
| `_Anisotropy` / `_AnisoShift` | 各向异性强度 / 高光带偏移 |
| `_RimColor` / `_RimIntensity` / `_RimPower` | 边缘光颜色 / 强度 / 宽度 |

## 场景结构

```
CustomLighting.unity
├── Key Light                 (缓慢环绕的主光，带软阴影)
├── Point Light Warm / Cool   (两个互补色点光，验证附加光循环)
├── LightRig                  (LightRigOrbit：主光 + 点光环绕)
├── Ground / Backdrop
├── Model_0_Lambert           (6 个对照球 + 底座 + 文字标签)
├── Model_1_Half-Lambert
├── ...
├── Model_5_Anisotropic
├── CameraTarget
└── Main Camera               (CameraOrbitController)
```

## 调参方式

**方式一：编辑模式** 选中 `Model_0_Lambert`，在 `MaterialParameterPanel` 里拖 `_ModelIndex`，0 号球会实时在 6 种模型间变化，与右边固定模型的球直接对照。

**方式二：运行时滑条** 点 Play 后左上角自动生成滑条。

**方式三：直接改材质** `Assets/Materials/CustomLighting_*.mat`。

## 一键重建

菜单 `ShaderGallery / 构建自定义光照场景`，或命令行：

```powershell
Unity.exe -batchmode -quit -projectPath <项目路径> `
  -executeMethod ShaderGallery.EditorTools.CustomLightingSceneBuilder.BuildAll
```

## 踩过的坑

1. **ShadowCaster 报 `LerpWhiteTo` 未定义** — `Shadows.hlsl` 里调用了核心包 `CommonMaterial.hlsl` 的 `LerpWhiteTo`，而 URP 的 `Core.hlsl` 并不包含它。手动在 `Shadows.hlsl` 之前 include `Packages/com.unity.render-pipelines.core/ShaderLibrary/CommonMaterial.hlsl` 即可。
2. **只写前向 Pass 物体不投影** — 自定义 shader 必须自带 `ShadowCaster`（`LightMode = ShadowCaster`）和 `DepthOnly` 两个 Pass，否则地面收不到阴影、深度纹理里也没有它。
3. **Forward+ 下附加光循环编译失败** — 直接用 `for (uint i = 0; i < GetAdditionalLightsCount(); i++)` 在 Forward+ 下拿不到正确的光源索引。改用 URP 的 `LIGHT_LOOP_BEGIN(count)` / `LIGHT_LOOP_END`，它会根据渲染路径自动展开成簇遍历或普通循环；Forward+ 分支还要求作用域里有一个名字叫 `inputData`、带 `normalizedScreenSpaceUV` 和 `positionWS` 的 `InputData`。
4. **6 个球全白、看不出差别** — 主光强度 3.2 + 两个 26 强度的点光 + 0.3 环境光直接过曝。降到 1.55 / 9 / 0.14，并把基础色改成饱和的陶土橙后，各模型的明暗交界才分得开。
5. **各向异性高光没有方向** — 球体网格没有切线。用「世界 up 投影到切平面」构造切线后，球面上得到水平环状高光；再沿法线偏移得到第二条高光带，才有头发 / 丝绸的观感。

## 注意事项

- 只支持**实时主光 + 附加光**，不接光照贴图 / 光照探针（`LIGHTMAP_ON` 等 keyword 只是避免编译报错）
- 附加光受 URP 每物体光源上限（当前 PC 质量为 4 个）约束
- 各向异性高光的切线是程序化构造的，只在球体上效果稳定；接真实模型时应传入网格切线
- 预览图由 `ScenePreviewRenderer.RenderCustomLighting` 离线渲染

## 后续可扩展

- 接入 Disney Principled BRDF 的完整参数（sheen / clearcoat / subsurface radius）
- 支持光照贴图与光照探针，接入 URP 的混合光照
- 用 LUT 预积分漫反射，把 Oren-Nayar 等昂贵模型做成贴图采样
