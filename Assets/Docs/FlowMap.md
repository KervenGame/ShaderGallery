# 流光材质 Flow Map（FlowMap）

![预览](../../Screenshots/FlowMap_Preview.png)

## 效果目标

用流向图（Flow Map）驱动的高对比能量流光材质：一张 RG 通道编码方向的流向图决定每个像素往哪流、流多快，Shader 按流向对噪声纹理做双相位采样，得到沿流场弯曲、连续流动的亮丝，配合 Bloom 呈现"能量河流"效果。

## 实现方式

手写 HLSL（URP Transparent，单 Pass，加法混合），贴在平面上的流光面片 + 程序化生成的流向图。

- Shader：`Assets/Shaders/FlowMap.shader`
- 材质：`Assets/Materials/FlowMap.mat`
- 流向图：`Assets/Textures/FlowMap.png`（128×128，构建器程序化生成）
- 场景：`Assets/Demo/Scenes/FlowMap.unity`
- 构建器：`Assets/Scripts/Editor/FlowMapSceneBuilder.cs`

## 核心技术点

1. **流向图编码**：RG 两通道存方向向量（`R = dir.x * 0.5 + 0.5`，`G = dir.y * 0.5 + 0.5`），长度编码流速（0.55~1.0）；构建器用「整体向右的波动流 + 三个涡旋」合成流场并导出 PNG
2. **流向图导入设置**：必须 `sRGBTexture = false`、不压缩、无 mipmap，否则方向数据会被 gamma 校正和压缩破坏
3. **双相位流动（Dual-Phase Flow）**：同一时刻采样两次——
   - 相位 A：`phase0 = frac(t)`，采样位置 `uv - flow * phase0`
   - 相位 B：`phase1 = frac(t + 0.5)`，采样位置 `uv - flow * phase1`
   - 权重 `w = 1 - |2 * phase - 1|`，按权重归一化混合
   - 相位回绕时该路权重正好为 0，因此循环无缝、不会整片跳变
4. **细亮丝纹理**：两层 2D 值噪声混合后做 ridged 变换 `pow(1 - |2n - 1|, 3)`，得到细而亮的丝状纹理
5. **颜色渐变**：暗蓝 → 主色 → 亮青白，另加高次幂噪声做细碎闪烁点
6. **边缘处理**：面片四周按 UV 距离淡出，最外圈叠一层细边框辉光
7. **Bloom**：相机开启后处理，Volume 使用 `FlowMapVolumeProfile`（强度 0.55、阈值 1.0、冷色 tint）

## 参数暴露（Inspector / 运行时可调）

| 参数 | 说明 |
| --- | --- |
| `_FlowMap` | 流向图纹理 |
| `_FlowSpeed` | 流动速度（相位推进速率）|
| `_FlowStrength` | 流动强度（UV 偏移幅度）|
| `_FlowPhaseOffset` | 双相位间隔（默认 0.5）|
| `_PatternScale` | 流光纹理缩放（越大丝越密）|
| `_Detail` | 细节层次（第二层噪声占比）|
| `_Sparkle` | 闪烁强度 |
| `_ColorDark` / `_ColorMain` / `_ColorHot` | 暗部 / 主色 / 高亮色 |
| `_Intensity` | 发光强度 |
| `_EdgeFade` | 边缘淡出宽度 |
| `_EdgeGlow` | 边框辉光强度 |

## 场景结构

```
FlowMap.unity
├── Key Light / Fill Light     (冷色主光 + 补光)
├── Ground                     (暗色地面)
├── FlowSurface                (12m×5.5m 平面 + FlowMap.mat + MaterialParameterPanel)
├── EnergyNodes                (Source / Sink 两个自发光球，提示流向两端)
├── Rocks                      (5 块礁石，分布在流光平面四周)
├── CameraFocus                (环绕焦点)
├── Main Camera                (CameraOrbitController，初始俯视 40°，开启后处理)
└── PostProcessVolume          (Bloom，FlowMapVolumeProfile)
```

## 调参方式

**方式一：编辑模式** 选中 `FlowSurface`，在 `MaterialParameterPanel` 中拖动数值。

**方式二：运行时滑条** 点 Play 后左上角生成 8 项滑条，流光随 `_Time` 自动流动。

**方式三：直接改材质资产** `Assets/Materials/FlowMap.mat`。

## 一键重建

菜单 `ShaderGallery / 构建流光材质场景`，或命令行：

```powershell
Unity.exe -batchmode -quit -projectPath <项目路径> `
  -executeMethod ShaderGallery.EditorTools.FlowMapSceneBuilder.BuildAll
```

流向图已存在时不会覆盖；想重新生成流向图，删掉 `Assets/Textures/FlowMap.png` 再执行构建即可。

## 踩过的坑

1. **流向图被 sRGB 校正** — 直接按普通贴图导入时，RG 通道会被 gamma 编码，解码出的方向整体偏移。导入时关闭 sRGB、不压缩、关 mipmap，并在材质里直接采样原始值。
2. **单相位循环会整片跳变** — 只用 `frac(t)` 推进相位时，回绕瞬间纹理整体跳回起点。改成双相位错开 0.5 并做权重混合后，循环处权重为 0，肉眼看不到切换。
3. **初版糊成一片白蓝斑块** — ridged 噪声没取高次幂、缩放只有 2.6，亮部连成大片且 `_Intensity` 3.5 + Bloom 0.8 直接过曝，完全看不出流向。改为 `pow(..., 3)` 细丝、缩放 5、亮度 2.4、Bloom 0.55/1.0 后，清晰的丝状流线才出来。
4. **礁石摆在平面边缘像浮球** — 初版礁石贴着平面四边，大半沉在平面下方只露出顶部弧线。移到平面外侧并调整位置后画面干净很多。

## 注意事项

- 依赖 URP 的 Opaque Texture？不依赖；本效果是普通透明面片 + Bloom 后处理
- 流向图是二维流场，平面 UV 直接映射；如果用在曲面（如圆环）上，需要按 UV 展开重新设计流向图
- 预览图由 `ScenePreviewRenderer.RenderFlowMap` 离线渲染

## 后续可扩展

- 用真实贴图替换程序化 ridged 噪声（噪声图 / 火焰序列帧）
- 在流向图上叠加障碍物遮罩，让水流绕开物体
- 支持顶点动画（顶点随流向图起伏）
- 结合溶解 / 传送门做流动的能量护盾
