# 技能范围指示圈（Skill Range Indicator）

![预览](../../Screenshots/SkillRange_Preview.png)

## 效果目标

MOBA / ARPG 风格的贴地技能指示圈：外圈虚线环、极坐标网格底圈、内圈参考环、雷达扫描、带流动斜纹的径向填充区、发光波前、朝向标记，以及充满时的施法闪光。所有图案都用极坐标在片元里程序化绘制，不需要任何贴图。

## 实现方式

手写 HLSL（URP Transparent，单 Pass，加法混合），一个放平的 Quad 贴在地面上方。

- Shader：`Assets/Shaders/SkillRange.shader`
- 材质：`Assets/Materials/SkillRange.mat`
- 场景：`Assets/Demo/Scenes/SkillRange.unity`
- 控制器：`Assets/Scripts/SkillRange/SkillRangeController.cs`
- 构建器：`Assets/Scripts/Editor/SkillRangeSceneBuilder.cs`

## 核心技术点

1. **极坐标 SDF**：`p = (uv - 0.5) * 2`，半径 `r = length(p)`，方位角 `ang = atan2(p.y, p.x)`；外圈、内圈、虚线环、朝向标记全部用 `r` / `ang` 的解析距离画出，分辨率无关
2. **径向填充**：`fillR = _Fill * R`，半径小于 `fillR` 的区域显示填充色，填充区内叠加正弦波纹和随时间滚动的斜条纹（hatch）
3. **发光波前**：填充边界处用两段 `smoothstep` 夹出一条亮线，进度为 0 时隐藏
4. **旋转虚线外环**：`frac(ang / 2π * N - t * speed)` 取整后的 `N` 保证 `atan2` 在 ±π 处连续，再用 `smoothstep` 裁出占空比为 `_DashRatio` 的弧形虚线
5. **极坐标网格**：同心环 `frac(r * N * 0.5)` + 旋转辐条 `frac(ang / 2π * N)`，靠中心处淡出避免糊成一团
6. **雷达扫描**：`pow(1 - frac((ang - t * _Speed) / 2π), 6)` 形成带拖尾的扫描扇面
7. **朝向标记**：沿 +X 方向的一段窄亮条（`abs(ang)` 夹紧），表示技能朝向
8. **施法闪光**：`_CastFlash` 同时提亮外圈、填充区并叠一层光晕，由控制器在充能满时触发并衰减
9. **加法混合 + 深度偏移**：`Blend One One`、`ZWrite Off`、`Offset -1, -1`，Quad 抬高 0.035m，避免与地面 z-fighting

## 参数暴露（Inspector / 运行时可调）

| 参数 | 说明 |
| --- | --- |
| `_OuterRadius` | 外圈半径（归一化，1 = Quad 半边长）|
| `_InnerRing` | 内圈半径 |
| `_Fill` | 填充进度（0~1）|
| `_CastFlash` | 施法闪光强度（控制器驱动）|
| `_BaseColor` | 底圈颜色 |
| `_FillColor` | 填充区颜色 |
| `_EdgeColor` | 边缘 / 虚线 / 波前高亮颜色 |
| `_Speed` | 旋转速度（负值反向）|
| `_DashCount` | 外圈虚线数量（自动取整）|
| `_DashRatio` | 虚线占空比 |
| `_GridScale` | 内部纹理密度（自动取整）|
| `_PulseSpeed` | 整体脉冲速度 |
| `_Intensity` | 整体亮度 |

## 场景结构

```
SkillRange.unity
├── Key Light / Fill Light     (主光 + 补光)
├── Ground                     (暗色地面)
├── SkillRange                 (贴地 Quad + SkillRange.mat + SkillRangeController + MaterialParameterPanel)
├── Caster                     (施法者：身体 + 头 + 悬浮水晶 + 青色点光)
├── Dummies                    (5 个假人：圈内 3 个、圈外 2 个)
├── Pillars                    (四角石柱)
├── CameraFocus                (环绕焦点)
├── Main Camera                (CameraOrbitController，初始俯视 44°，开启后处理)
└── PostProcessVolume          (Bloom，轻微辉光)
```

## 控制器行为

`SkillRangeController` 让 `_Fill` 以 `fillSpeed` 从 0 充能到 1，充满后进入 `holdTime` 停留并播放 `_CastFlash` 闪光（随时间衰减），随后归零重新充能。

- 空格键：立即从 0 重新充能
- 取消 `autoPlay`：停止自动播放，可以直接拖面板上的「填充进度」
- `SetFill(value)`：脚本 / 离线渲染用，直接停在指定进度

## 调参方式

**方式一：编辑模式** 选中 `SkillRange`，在 `MaterialParameterPanel` 中拖动数值。

**方式二：运行时滑条** 点 Play 后左上角生成 10 项滑条；空格重播。

**方式三：直接改材质资产** `Assets/Materials/SkillRange.mat`。

## 一键重建

菜单 `ShaderGallery / 构建技能范围指示圈场景`，或命令行：

```powershell
Unity.exe -batchmode -quit -projectPath <项目路径> `
  -executeMethod ShaderGallery.EditorTools.SkillRangeSceneBuilder.BuildAll
```

## 踩过的坑

1. **atan2 接缝裂缝** — 辐条和虚线用 `ang / 2π * N` 做周期图案时，如果 `N` 不是整数，`atan2` 在 ±π 两侧的值不连续，圆盘正左方会出现一条明显的裂缝。把 `_DashCount` / `_GridScale` 在着色器里 `round` 成整数后接缝消失。
2. **加 Bloom 后整圈发白** — 初版没有后处理时颜色很浓郁；开启 Bloom 后填充区从橙色变成粉白，外圈糊成一圈白光。把整体亮度降到 1.9、Bloom 强度压到 0.15、阈值提到 1.1，只保留一圈很淡的辉光。
3. **贴地 Quad 与地面 z-fighting** — 单纯抬高 0.01m 在斜视角下仍有闪烁，最终抬高 0.035m 并加 `Offset -1, -1` 双保险。

## 注意事项

- 指示圈图案基于 Quad 的 UV，缩放 Quad 只改变世界尺寸，不改变图案比例
- 预览图由 `ScenePreviewRenderer.RenderSkillRange` 离线渲染，停在充能 62% 的进度
- 场景开启了 Bloom 后处理（`Assets/Settings/SkillRangeVolumeProfile.asset`）

## 后续可扩展

- 扇形 / 直线 / 矩形技能指示器（换成角度夹紧或 SDF 矩形）
- 方向由施法者朝向实时驱动（控制器写入朝向角度，Shader 旋转朝向标记）
- 点击地面移动指示圈（射线检测 + 平滑跟随）
- 敌我双方用不同配色，进入范围的目标高亮
