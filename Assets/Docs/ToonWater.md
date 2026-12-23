# 卡通水面（Toon Water）

![预览](../../Screenshots/ToonWater_Preview.png)

## 效果目标

风格化卡通水面：顶点做波浪起伏，表面带流动水纹与卡通高光，岸边 / 礁石 / 桥桩周围自动生成白色泡沫。
适合用于卡通渲染场景、休闲游戏水面、小池塘展台等。

## 实现方式

手写 HLSL（URP Transparent，单 Pass），基于 **深度纹理 + 顶点波浪 + 分档量化** 实现。

- Shader：`Assets/Shaders/ToonWater.shader`
- 材质：`Assets/Materials/ToonWater.mat`
- 场景：`Assets/Demo/Scenes/ToonWater.unity`
- 网格：`Assets/Meshes/WaterPlane.asset`（160m 变形网格，320×320 段，中心密、四周疏）

## 核心技术点

1. **顶点波浪**：4 层方向正弦波叠加，位移与法线梯度用同一组 `sin/cos` 解析求出（不做差分），法线更平滑；波浪用世界 XZ 采样，多块水面也能无缝衔接
2. **变形网格**：160m 见方、中心密四周疏（`pow(|u|, 1.8)` 映射），近处顶点间距约 0.25m 足以表现波浪，远处自动变疏省面数
3. **流动水纹**：两层 2D 值噪声以不同方向、不同速度滚动（`_FlowSpeed1` / `_FlowSpeed2`）后混合，超过阈值输出硬边亮带；同一噪声的梯度还会扰动法线做细波
4. **深度差泡沫**：采样 `_CameraDepthTexture` 得到场景深度，与水面片元深度相减得到"水有多深"，除以 `_FoamWidth` 后用滚动噪声调制阈值，得到锯齿状硬边白泡沫；水底、岩石、桥桩都会自动出泡沫，不需要额外画泡沫贴图
5. **卡通色阶**：深浅按 3 档量化（`smoothstep` + `fwidth` 抗锯齿，边缘干净不闪）；主光方向同样做 3 档明暗
6. **卡通高光**：半程向量点乘后取高次幂，按阈值 `step` 成硬边光斑，随波浪移动成块状高光
7. **菲涅尔亮边**：掠射角（远处水面）叠加浅色亮边
8. **透明度**：浅水更透、深水更实，泡沫与高光完全不透明

## 参数暴露（Inspector / 运行时可调）

| 参数 | 说明 |
| --- | --- |
| `_WaveSpeed` | 波浪推进速度 |
| `_WaveHeight` | 波浪幅度 |
| `_WaveFrequency` | 波浪频率（越大波长越短）|
| `_FlowScale` | 水纹缩放 |
| `_FlowSpeed1` / `_FlowSpeed2` | 两层水纹流速（方向由符号决定）|
| `_RippleStrength` | 细波强度（噪声梯度扰动法线）|
| `_WaterColor1` / `_WaterColor2` | 浅水 / 深水颜色 |
| `_DepthFade` | 深浅过渡距离（3 档色阶的分界）|
| `_Opacity` | 整体不透明度（浅水端为 45%）|
| `_FresnelPower` | 菲涅尔指数 |
| `_SpecColor` | 高光颜色 |
| `_SpecSize` | 高光大小（0 最小，1 最大）|
| `_SpecPower` | 高光锐度（越大光斑越碎）|
| `_FoamColor` | 泡沫颜色 |
| `_FoamWidth` | 泡沫宽度 |
| `_FoamNoiseScale` | 泡沫纹理缩放 |
| `_FoamSpeed` | 泡沫流动速度 |

## 场景结构

```
ToonWater.unity
├── Sun Light          (主光：低角度暖色逆光，水面才有高光带)
├── Fill Light         (冷色补光，照亮主体正面)
├── Lakebed            (水底沙地，y = -1.5，浅水区透出沙色)
├── Island             (沙丘 + 草顶 + Tree1 / Tree2)
├── Dock               (Deck + Post1 / Post2，桥桩穿过水面产生泡沫)
├── Rocks              (Rock1 ~ Rock5，大半沉在水下)
├── Water              (WaterPlane 网格 + ToonWater.mat + MaterialParameterPanel)
├── CameraFocus        (相机环绕焦点)
└── Main Camera        (CameraOrbitController，初始俯视 32°)
```

## 调参方式

**方式一：编辑模式（Inspector）**
选中 `Water`，在 `MaterialParameterPanel` 里拖动各项 `Value`，材质立刻更新。

**方式二：运行时滑条面板**
点 Play 后左上角自动生成滑条，拖动实时生效。

**方式三：直接改材质资产**
选中 `Assets/Materials/ToonWater.mat` 调参同样实时生效。

## 一键重建

菜单 `ShaderGallery / 构建卡通水面场景`，或命令行：

```powershell
Unity.exe -batchmode -quit -projectPath <项目路径> `
  -executeMethod ShaderGallery.EditorTools.ToonWaterSceneBuilder.BuildAll
```

## 踩过的坑

1. **水面远处缺块、露出水底** — 321×321 = 103041 个顶点超过 65535，`Mesh` 默认 16 位索引，超出的三角形索引回绕成垃圾数据。必须 `mesh.indexFormat = IndexFormat.UInt32`（且在 `SetVertices` 之前设置）。
2. **高光糊成一大片白** — 一开始高光阈值太宽（`_SpecPower` 32，相当于 12° 锥角），再叠加噪声扰动法线，整片水面直接过曝。收紧到 `_SpecPower` 420，并改用波浪法线（不受细波扰动）计算高光，才得到离散的卡通光斑。
3. **画面里拍到了水底平面边缘和天空** — 旧的相机默认俯角 15° + FOV 40 会把水平线拍进来。给 `CameraOrbitController` 增加 `initialPitch`（默认 15°，旧场景不受影响），本场景设为 32°、距离 9.8m，整屏都是水面。
4. **高光发黄像沙子** — 高光颜色直接乘主光颜色（暖黄）偏米色，改成 `0.4 + 0.6 × 主光颜色` 后接近白色，和泡沫、水色区分得开。

## 注意事项

- 依赖 URP 的 Depth Texture：`PC_RPAsset` 已开启 `Require Depth Texture`（当前 Quality 为 PC）
- 预览图由 `ScenePreviewRenderer` 离线渲染，水面动画在 Play 模式下才流动
- 想要更平静的水面：降低 `_WaveHeight`、调小 `_RippleStrength`；想要更碎的高光：提高 `_SpecPower` 或调小 `_SpecSize`
- 想换浅水 / 深水颜色：改材质上的 `_WaterColor1` / `_WaterColor2`（面板上的颜色属性只绑定了 `_WaterColor1`）

## 后续可扩展

- 加入岸边焦散（Caustics）投射到水底
- 漂浮物随波浪起伏（用同一套波浪函数驱动浮标 / 小船）
- 加入水面反射（Planar Reflection 或 SSR）
- 用 Flow Map 控制水纹方向，让水流绕过礁石
- 雨滴涟漪：在指定点叠加扩散的环形波
