# 全息投影（Hologram）

![预览](../Screenshots/Hologram_Preview.png)

## 效果目标

角色 / 物体呈现半透明全息质感，带扫描线、边缘发光、轻微闪烁，适合用于科幻类游戏中的通讯投影、角色出场等场景。

## 实现方式

本效果直接手写 HLSL（URP Unlit + 自定义 Pass），而非 ShaderGraph。
原因：需要 `discard` 之外的精确 Alpha 控制、自定义值噪声函数与逐像素扫描线相位，手写 Shader 更直观且便于阅读。

- Shader：`Assets/Shaders/Hologram.shader`
- 材质：`Assets/Materials/Hologram.mat`
- 场景：`Assets/Demo/Scenes/Hologram.unity`

## 核心技术点

1. **菲涅尔边缘光**：`pow(1 - saturate(dot(N, V)), _FresnelPower)`，视角越倾斜越亮，形成轮廓包裹感
2. **扫描线**：沿世界 Y 轴 `sin(positionWS.y * density - time * speed)` 取高频幂次，形成细亮条
3. **值噪声**：基于哈希的 2D value noise，随时间在世界 XZ 平面流动，扰动整体亮度
4. **闪烁**：低频正弦调制整体亮度与 Alpha，模拟信号不稳定
5. **叠加混合**：`Blend SrcAlpha One` + `ZWrite Off`，得到自发光叠加感

## 参数暴露（Inspector 可调）

| 参数 | 说明 |
| --- | --- |
| `_BaseColor` | 主体颜色 |
| `_FresnelColor` | 边缘光颜色 |
| `_FresnelPower` | 菲涅尔指数，越大边缘越窄 |
| `_Alpha` | 整体透明度 |
| `_ScanDensity` | 扫描线密度 |
| `_ScanSpeed` | 扫描线滚动速度（负值反向） |
| `_ScanIntensity` | 扫描线强度 |
| `_NoiseScale` | 噪声缩放 |
| `_NoiseSpeed` | 噪声流动速度 |
| `_NoiseAmount` | 噪声对亮度的影响强度 |
| `_FlickerSpeed` | 闪烁频率 |
| `_FlickerAmount` | 闪烁强度 |

## 场景结构

```
Hologram.unity
├── Directional Light
├── HologramSubject           (HologramSpinner + MaterialParameterPanel)
│   ├── Body    (Capsule, Hologram.mat)
│   └── Head    (Sphere,  Hologram.mat)
├── ProjectorBase             (Cylinder, 发光底座)
├── Ground                    (Plane, 深色地面)
└── Main Camera               (CameraOrbitController)
```

## 一键重建

菜单 `ShaderGallery / 构建全息投影场景`，或命令行：

```powershell
Unity.exe -batchmode -quit -projectPath <项目路径> `
  -executeMethod ShaderGallery.EditorTools.HologramSceneBuilder.BuildAll
```

## 后续可扩展

- 加入 `_RimMask` 贴图控制哪些部位发光
- 顶点扰动 + 三角面撕裂，强化"信号不稳"
- 接入后处理 Bloom 让边缘更亮
- 换成 ShaderGraph 版本作为教学对照
