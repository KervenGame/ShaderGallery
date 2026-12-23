# 屏幕空间折射（ScreenRefraction）

![预览](../../Screenshots/ScreenRefraction_Preview.png)

## 效果目标

透明玻璃材质：透过它看到的背景会被**偏移、放大、抖动**，边缘带色散彩边，掠射角反射环境，粗糙度可以调成磨砂玻璃。演示场景里同时放了玻璃球、玻璃方块、玻璃圆环，三者共用同一个材质，用来观察同一个 Shader 在不同几何体上的表现。

- **折射**：按 IOR 与表面法线真正计算折射方向，再用"从表面沿折射方向走一段厚度"的位置反投影到屏幕，采样 `_CameraOpaqueTexture`
- **色散**：R / G / B 使用略微不同的 IOR，分别采样后合成，形成边缘彩边
- **吸收**：Beer–Lambert 定律，光程越长（越接近正视）颜色越深、越偏 `_Tint`
- **磨砂**：按 `_Roughness` 对三个通道各自做 5 抽头十字模糊，再和清晰采样插值
- **反射**：Schlick 菲涅尔 + 程序化环境渐变 + 屏幕空间反向采样，掠射角更亮
- **高光 / 边缘光**：主光 Blinn-Phong 高光，加一层菲涅尔边缘光勾轮廓

## 实现方式

手写 HLSL（URP Transparent，单 Pass），挂在普通不透明几何体上，直接采样 URP 的 `_CameraOpaqueTexture`。

- Shader：`Assets/Shaders/ScreenRefraction.shader`
- 材质：`Assets/Materials/ScreenRefraction.mat`
- 场景：`Assets/Demo/Scenes/ScreenRefraction.unity`
- 构建器：`Assets/Scripts/Editor/ScreenRefractionSceneBuilder.cs`
- 控制器：`Assets/Scripts/ScreenRefraction/ScreenRefractionController.cs`
- 棋盘贴图：`Assets/Textures/RefractionChecker.png`（构建器程序化生成）

> 为什么不用 `RenderObjects` / `ScriptableRendererFeature` 抓取：本项目的调参体系基于 `MaterialParameterPanel`（直接写材质属性），做成透明材质 + `_CameraOpaqueTexture` 可以和其它效果保持同一套 Inspector / 运行时滑条调参方式，也能被任意物体复用。代价是不能折射透明物体（见注意事项）。

## 核心技术点

1. **采样时机**：材质 `Queue = Transparent`，URP 在渲染不透明物体后才拷贝 `_CameraOpaqueTexture`，所以透明物体采样到的是"自己身后的完整画面"，不会采到自己
2. **折射方向 → 屏幕 UV**：没有用"屏幕坐标 + 二维偏移"，而是把 `positionWS + refractDir * 厚度距离` 这个**三维采样点**用 `TransformWorldToHClip` 重新投影成 `ndc`，再手动换算成 UV（Y 轴乘 `_ProjectionParams.x`，与 `ComputeScreenPos` 的翻转规则一致）。这样得到的偏移天然带透视，玻璃中心和边缘的弯折强度不相等，更像真实玻璃
3. **厚度按物体尺寸缩放**：取世界矩阵三个基向量的长度作为物体大小，`_Thickness` 是相对值——同一个材质放在 3 米球和 0.3 米方块上，折射偏移都合适
4. **色散**：`iorR = IOR * (1 - d)`、`iorB = IOR * (1 + d)`，三个方向分别采样一次，取各自的通道合成。`_Dispersion` 为 0 时三次采样位置完全重合，没有额外开销之外的副作用
5. **全反射保护**：`refract()` 在全反射时返回 0 向量，`RefractSafe` 检测长度退化回入射方向，避免 UV 变成 `(0,0)` 导致整块变成同一个像素颜色
6. **磨砂**：先算清晰采样，再按 `_BlurRadius * _Roughness` 做模糊，最后 `lerp(sharp, blurred, _Roughness * 2)`；半径是 0 时跳过模糊，省掉 15 次采样
7. **反射**：程序化环境 `lerp(地面色, 天空色, R.y * 0.5 + 0.5)`，再加反向屏幕采样（步进 1.5 倍厚度）。纯程序化环境不会像真反射那样有内容，但能提供掠射角的方向感
8. **透明度**：`Blend SrcAlpha OneMinusSrcAlpha`，`_Opacity` 作为 alpha 输出，`ZWrite Off` 避免排序问题

## 参数暴露（Inspector / 运行时可调）

| 参数 | 说明 |
| --- | --- |
| `_IOR` | 折射率，1.0 无折射，1.45 玻璃，2.0 接近钻石 |
| `_RefractionStrength` | 折射偏移整体缩放（0 关闭折射）|
| `_Thickness` | 折射厚度，相对物体尺寸的倍数 |
| `_Dispersion` | 色散强度，R/B 相对 G 的 IOR 偏差 |
| `_Roughness` | 磨砂程度，0 为完全清晰 |
| `_BlurRadius` | 磨砂模糊半径（像素）|
| `_Tint` | 玻璃色调，同时参与吸收系数计算 |
| `_Absorption` | 吸收强度，越大颜色越深 |
| `_ReflectionColor` | 反射整体色调 |
| `_ReflectionStrength` | 反射强度（乘在菲涅尔上）|
| `_FresnelPower` | 菲涅尔指数，越大反射越集中在边缘 |
| `_ScreenReflection` | 屏幕空间反射占比 |
| `_EnvSkyColor` / `_EnvGroundColor` | 程序化环境渐变两端颜色 |
| `_SpecularColor` / `_SpecularIntensity` / `_SpecularSmoothness` | 高光颜色 / 强度 / 锐度 |
| `_RimColor` / `_RimIntensity` / `_RimPower` | 边缘光颜色 / 强度 / 宽度 |
| `_Opacity` | 整体不透明度 |

## 场景结构

```
ScreenRefraction.unity
├── Key Light / Fill Light          (暖主光 + 冷补光)
├── Warm Point / Cool Point         (两点光，给玻璃边缘加色彩)
├── Ground                          (棋盘贴图地面，折射偏移最直观)
├── Backdrop                        (13 条彩色条纹墙，色散观察目标)
├── Floaters                        (8 个悬浮彩色方块，提供前后层次)
├── InteriorOrbs                    (3 个玻璃球内部的自发光小球)
├── GlassSphere                     (高模球 + ScreenRefraction.mat + 调参面板)
├── GlassCube                       (旋转方块，同材质)
├── GlassTorus                      (旋转圆环，同材质)
├── GlassMotion                     (ScreenRefractionController：旋转 + 浮动)
├── PostProcessVolume               (Bloom)
├── CameraTarget
└── Main Camera                     (CameraOrbitController)
```

## 调参方式

**方式一：编辑模式（Inspector）** 选中 `GlassSphere`，在 `MaterialParameterPanel` 中拖动数值。

**方式二：运行时滑条面板** 点 Play 后左上角自动生成滑条，拖动实时生效。三个玻璃物体共享同一个材质，所以拖一次全部同步变化。

**方式三：直接改材质资产** `Assets/Materials/ScreenRefraction.mat`。

想看不同玻璃外观，建议这样调：

- 清晰玻璃：`_Roughness = 0`、`_Absorption = 0.2`、`_Dispersion = 0.015`
- 冰晶：`_IOR = 1.31`、`_Dispersion = 0.06`、`_RimIntensity = 1.2`
- 磨砂玻璃：`_Roughness = 0.7`、`_BlurRadius = 16`、`_Absorption = 1.0`

## 一键重建

菜单 `ShaderGallery / 构建屏幕空间折射场景`，或命令行：

```powershell
Unity.exe -batchmode -quit -projectPath <项目路径> `
  -executeMethod ShaderGallery.EditorTools.ScreenRefractionSceneBuilder.BuildAll
```

## 踩过的坑

1. **直接用屏幕 UV 采样会"贴"在玻璃上不动** — 初版用 `screenPos.xy / screenPos.w` 直接采样，结果看到的是玻璃正后方的像素，玻璃一动画面就跟着动，完全没有折射感。改成沿折射方向步进一个**世界空间厚度**再反投影，才有"看到物体内部被弯折的背景"的效果；厚度必须按物体尺寸缩放，否则大球上偏移过大、小方块上几乎看不出来。
2. **RenderTexture 下折射位置上下颠倒** — `TransformWorldToHClip` 得到的 NDC 是标准数学方向的 Y 向上，而屏幕 UV 在 D3D 的 RT 里是 Y 向下。手写 `ndc.y * 0.5 + 0.5` 不乘 `_ProjectionParams.x` 时，编辑器里看着正常、导出预览图却上下镜像。乘上这个符号后，Game 视图与离线预览图一致（本项目的预览渲染走 RenderTexture，正是这个坑暴露出来的地方）。
3. **全反射时整块玻璃变成纯色** — `refract()` 在超过临界角时返回 `(0,0,0)`，UV 直接落到左下角，整块区域都是一个像素。加 `RefractSafe` 退化回入射方向后才恢复正常。
4. **色散按 UV 偏移做会脏** — 初版把色散写成三个 UV 偏移量，钻石边缘出现彩色噪点而不是彩边。改成三个 **IOR** 分别走一次完整折射计算，物理上更合理，彩边也干净。
5. **磨砂 + 色散采样次数爆炸** — 三个通道各做 5 抽头 = 15 次采样，边缘更是每个通道模糊都重新走一遍折射。把"清晰采样"和"模糊"分层缓存、并在 `_Roughness` 接近 0 时直接跳过模糊后，1080p 下性能可接受。
6. **透明物体不写深度导致内部小球被裁** — 玻璃球里的自发光小球是不透明物体，渲染顺序在前，正常可见；但如果把玻璃改成 `ZWrite On`，球内小球会被玻璃自身遮挡。保持 `ZWrite Off` 并按 URP 的透明排序渲染即可。

## 注意事项

- 依赖 URP 的 **Opaque Texture**：`PC_RPAsset` 已开启 `Require Opaque Texture`；`Mobile_RPAsset` 未开启，切到 Mobile 质量时折射会退化为纯色
- 只采样不透明纹理，**其它透明物体不会出现在折射画面里**
- 屏幕空间反射是取反方向的一个样本，**不是真正的光线追踪反射**，运动相机下会有拉伸
- 玻璃物体关闭了阴影投射（`ShadowCastingMode.Off`），否则会在地面上留下黑块；需要接触阴影可以改用 `ShadowsOnly`
- 预览图由 `ScenePreviewRenderer.RenderScreenRefraction` 离线渲染

## 后续可扩展

- 用 `ScriptableRendererFeature` 抓取包含透明物体的颜色缓冲，支持玻璃里看到其它透明物体
- 加厚度纹理（thickness map）替代"世界尺寸 × 常数"，让空心物体边缘更像真实玻璃
- 沿折射方向做屏幕空间光线步进，找到真正的背景交点而不是固定厚度
- 用 `_CameraDepthTexture` 做背景遮挡判断，避免折射采样到玻璃前方的物体

