# 传送门效果（Portal）

![预览](../../Screenshots/Portal_Preview.png)

## 效果目标

奇幻风格的传送门：圆形能量漩涡门面（螺旋臂 + 流动噪声 + 中心亮核 + 呼吸边缘光环），外围一圈由 18 块石块拼成的环形门框，配紫色点光源与 Bloom 辉光。

## 实现方式

手写 HLSL（URP Transparent，单 Pass，加法混合），门面是一片朝向相机的 Quad，石阵与断柱是普通 URP Lit 几何体。

- Shader：`Assets/Shaders/Portal.shader`
- 材质：`Assets/Materials/Portal.mat`
- 场景：`Assets/Demo/Scenes/Portal.unity`
- 构建器：`Assets/Scripts/Editor/PortalSceneBuilder.cs`

## 核心技术点

1. **圆形门面**：`r = length((uv - 0.5) * 2)`，`smoothstep` 裁出半径 `Reff` 的圆；`Reff` 随方位角做 `sin(ang * 10 + t * 2.6)` 的轻微起伏，模拟能量边缘波动
2. **漩涡采样**：`swirlAng = ang + _Swirl * (1 - r / Reff) * 2.4 - t * _SwirlSpeed`，角度随半径扭转产生漩涡；用 `float2(cos(swirlAng), sin(swirlAng)) * (0.08 + r * _NoiseScale)` 映射到噪声空间，既保证 `atan2` 接缝连续，又避免圆心奇点
3. **两层噪声 + 细节**：`lerp(n1, n1 * 0.62 + n2 * 0.38, _Detail)`，随 `_NoiseSpeed` 向内滚动
4. **螺旋臂**：`pow(0.5 + 0.5 * sin(ang * N + r * 10 - t * _SwirlSpeed * 2.2), 3)`，`N` 取整保证接缝连续，与噪声能量叠加后形成明暗相间的旋臂
5. **色彩层次**：深处紫 → 主色紫 → 高亮青，中心叠加高斯亮核 `exp(-r² * 16)`，贴近边缘压暗以突出光环
6. **边缘光环**：高斯环（宽度 `_RimWidth`）+ 内圈细亮线 + 外侧指数衰减光晕，整体乘脉冲 `0.82 + 0.18 * sin(t * _RimPulse)`
7. **光晕收边**：外侧光晕乘 `1 - smoothstep(1.02, 1.28, r)`，在 Quad 边界（r ≈ 1.414）前衰减到 0，不露出方形面片轮廓
8. **场景配合**：18 块带随机抖动的石块围成环形门框（内径 ≈ 门面半径，遮挡住面片外圈），两侧断柱、紫色点光、Bloom 后处理

## 参数暴露（Inspector / 运行时可调）

| 参数 | 说明 |
| --- | --- |
| `_Radius` | 传送门半径（归一化，0.86 约等于门面 86% 半宽）|
| `_Swirl` | 漩涡扭曲强度 |
| `_SwirlSpeed` | 漩涡旋转速度（负值反向）|
| `_SpiralArms` | 螺旋臂数量（自动取整）|
| `_NoiseScale` | 噪声缩放 |
| `_NoiseSpeed` | 噪声流动速度 |
| `_Detail` | 细节层次 |
| `_ColorDeep` / `_ColorMain` / `_ColorHot` | 深处 / 主色 / 高亮色 |
| `_RimColor` | 边缘光环颜色 |
| `_Intensity` | 发光强度 |
| `_RimWidth` | 边缘光环宽度 |
| `_RimPulse` | 光环脉冲速度 |

## 场景结构

```
Portal.unity
├── Key Light                  (冷色主光)
├── Portal Light               (门前的紫色点光源，照亮石阵与地面)
├── Ground                     (暗色地面)
├── PortalFrame                (Block1 ~ Block18，环形石阵，位置 / 旋转 / 缩放带确定性抖动)
├── Pillars                    (左右两根断柱)
├── Portal                     (门面 Quad + Portal.mat + MaterialParameterPanel)
├── CameraFocus                (环绕焦点)
├── Main Camera                (CameraOrbitController，初始俯视 6°，开启后处理)
└── PostProcessVolume          (Bloom，PortalVolumeProfile)
```

## 调参方式

**方式一：编辑模式** 选中 `Portal`，在 `MaterialParameterPanel` 中拖动数值。

**方式二：运行时滑条** 点 Play 后左上角生成 10 项滑条，漩涡与光环随 `_Time` 自动运动。

**方式三：直接改材质资产** `Assets/Materials/Portal.mat`。

## 一键重建

菜单 `ShaderGallery / 构建传送门场景`，或命令行：

```powershell
Unity.exe -batchmode -quit -projectPath <项目路径> `
  -executeMethod ShaderGallery.EditorTools.PortalSceneBuilder.BuildAll
```

## 踩过的坑

1. **光晕在面片边界被硬切，露出方形轮廓** — 外侧指数光晕衰减不够快，到 Quad 边界时仍有约 6% 的亮度，暗背景下一眼就能看到方形。乘 `1 - smoothstep(1.02, 1.28, r)` 让光晕在边界前归零后，只剩圆形光环。
2. **漩涡角度接缝** — 与技能指示圈同理，螺旋臂数量必须取整，否则 `atan2` 在 ±π 处出现一条径向亮线；噪声用 `cos/sin` 映射到二维空间，避免在角度接缝处采样跳变。
3. **圆心奇点** — 若直接用 `r * scale` 作为噪声半径，r = 0 处角度无定义会产生一个闪烁的奇异点；给半径加 0.08 的偏移并用中心亮核盖住后视觉干净。
4. **门面与石框穿帮** — 面片放在石块中心稍后方（z = +0.06），由石块挡住面片外圈；面片半径略大于石块内径，保证两者严丝合缝。

## 注意事项

- 门面是加法混合，不写深度；相机穿到门后看会看到门面背面（`Cull Off`），如需单面可自行改 `Cull Back`
- 场景开启了 Bloom 后处理（`Assets/Settings/PortalVolumeProfile.asset`）
- 预览图由 `ScenePreviewRenderer.RenderPortal` 离线渲染

## 后续可扩展

- 在门内用 `_CameraOpaqueTexture` 做折射扭曲，透出另一侧的景象
- 粒子被吸入门的螺旋轨迹
- 门面尺寸 / 颜色随传送目的地切换
- 与流光材质 / 屏幕扭曲结合：靠近门边缘的屏幕空间扭曲
