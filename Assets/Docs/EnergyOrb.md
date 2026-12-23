# 能量球（Energy Orb）

![预览](../../Screenshots/EnergyOrb_Preview.png)

## 效果目标

球体表面呈流动液体感，顶点做正弦波动，内部有发光的能量核心，边缘带菲涅尔发光。
适合用于 Loading 界面、技能充能、能量核心、道具拾取等场景。

## 实现方式

手写 HLSL（URP Transparent），**两个 Pass** 叠加：

| Pass | LightMode | Cull | 作用 |
| --- | --- | --- | --- |
| `OrbInner` | `UniversalForward` | Back（近侧外表面） | 内芯：核心色 + 正对相机处 `pow(facing, 1.8)` 最亮 |
| `OrbOuter` | `SRPDefaultUnlit` | Front（远侧背面半球） | 菲涅尔边缘光（用 `abs(dot(N,V))` 保证边缘亮、中心透明）+ 表面流动纹理 |

两个 Pass 都用 `Blend SrcAlpha One`（加法混合）+ `ZWrite Off`，叠加后形成"体积发光"的感觉。

> 重要修复：第二个 Pass `OrbOuter` 早期也写成 `UniversalForward`，被 URP 忽略，实际只画了 `OrbInner` 单层。改为 `SRPDefaultUnlit` 恢复双层叠加时发现，`OrbOuter` 是 `Cull Front`（背面半球，法线 `dot(N,V) < 0`），原先直接 `saturate(dot(N,V))` 会把整个背面的菲涅尔算成恒 1，变成一层均匀青色薄饼盖住内芯；改为 `abs(dot(N,V))` 后菲涅尔在圆心为 0、轮廓边缘为 1，形成真正的“亮核 + 青色边缘光晕”叠加。预览图与 GIF 已同步重录。
这也是为什么不再额外套一层球壳——双 Pass 已经足够，套壳会在边缘出现一圈生硬的暗环。

- Shader：`Assets/Shaders/EnergyOrb.shader`
- 材质：`Assets/Materials/EnergyOrb.mat`
- 场景：`Assets/Demo/Scenes/EnergyOrb.unity`
- 网格：`Assets/Meshes/HighPolySphere.asset`（96×64 高精度球，顶点波动需要足够密度）

## 核心技术点

1. **顶点位移**：三层正弦波叠加（`sin·cos` 组合，再叠 `z` 与对角方向），沿法线方向偏移
2. **高精度网格**：Unity 默认 Sphere 面数太少，波动会显得棱角分明，因此程序化生成 96×64 球体并缓存为资源
3. **双层体积**：背面 Pass 画内芯（`pow(facing, 1.8)` 让正对相机处更亮），正面 Pass 画边缘光
4. **流动噪声**：两层 2D value noise 以不同方向、不同速度滚动，混合后调制亮度
5. **菲涅尔边缘光**：`pow(1 - dot(N,V), _FresnelPower)`
6. **脉冲**：低频正弦调制整体亮度，模拟能量涌动
7. **Bloom 后处理**：场景内挂全局 Volume，让高亮部分溢出辉光

## 参数暴露（Inspector / 运行时可调）

| 参数 | 说明 |
| --- | --- |
| `_BaseColor` | 主体颜色 |
| `_EdgeColor` | 边缘光颜色 |
| `_CoreColor` | 核心辉光颜色 |
| `_Intensity` | 整体亮度（配合 Bloom 使用）|
| `_Alpha` | 整体透明度 |
| `_WaveHeight` | 波动幅度 |
| `_WaveSpeed` | 波动速度 |
| `_WaveFrequency` | 波动频率 |
| `_NoiseScale` | 噪声缩放 |
| `_FlowSpeed1` / `_FlowSpeed2` | 两层噪声流速 |
| `_FlowStrength` | 流动强度 |
| `_FresnelPower` | 菲涅尔指数 |
| `_PulseSpeed` / `_PulseAmount` | 脉冲频率 / 强度 |

## 场景结构

```
EnergyOrb.unity
├── Directional Light
├── EnergyOrb              (EnergyOrbMotion + MaterialParameterPanel)
│   └── OrbCore            (高精度球, EnergyOrb.mat)
├── Pedestal               (发光圆台)
├── Ground                 (深色地面)
├── PostProcessVolume      (全局 Volume, Bloom)
└── Main Camera            (CameraOrbitController, 开启后处理)
```

## 调参方式

**方式一：编辑模式（Inspector）**
选中 `EnergyOrb`，在 `MaterialParameterPanel` 里拖动各项 `Value`，材质立刻更新。

**方式二：运行时滑条面板**
点 Play 后左上角自动生成滑条，拖动实时生效，面板高度自适应、超出可滚动。

**方式三：直接改材质资产**
选中 `Assets/Materials/EnergyOrb.mat` 调参同样实时生效。

## 一键重建

菜单 `ShaderGallery / 构建能量球场景`，或命令行：

```powershell
Unity.exe -batchmode -quit -projectPath <项目路径> `
  -executeMethod ShaderGallery.EditorTools.EnergyOrbSceneBuilder.BuildAll
```

## 注意事项

- 预览图 `EnergyOrb_Preview.png` 由 `ScenePreviewRenderer` 离线渲染；相机已开启 `renderPostProcessing` 并挂全局 Bloom Volume，离线预览同样包含 Bloom 辉光
- 若觉得太亮，优先调低 `_Intensity`；若边缘辉光不够，调高 Volume 里的 Bloom `intensity` 或降低 `threshold`

## 后续可扩展

- 加入吸收粒子的效果（粒子系统 + 向内收束）
- 表面加一层六边形能量网格（Hex Tiling 节点）
- 用 Flow Map 替代程序噪声，让流动更可控
- 增加能量满/空的状态过渡（缩放 + 颜色渐变）
