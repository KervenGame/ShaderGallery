# 溶解效果（Dissolve）

![预览](../../Screenshots/Dissolve_Preview.png)

溶解过程（进度 0 → 0.25 → 0.5 → 0.75 → 0.92）：

![过程对照](../../Screenshots/Dissolve_Sequence.png)

## 效果目标

物体从下往上逐渐消失，消失边缘带高温烧灼的橙红辉光。
适合用于怪物死亡、传送消失、场景切换、拾取道具等场景。

## 实现方式

手写 HLSL（URP Lit 光照 + 双 Pass），基于 **3D 值噪声 + 世界坐标高度渐变** 做阈值裁剪。

| Pass | LightMode | Cull | 作用 |
| --- | --- | --- | --- |
| `DissolveForward` | `UniversalForward` | Back | 正常 PBR 光照（`UniversalFragmentPBR`）|
| `DissolveBack` | `SRPDefaultUnlit` | Front | 溶解后露出的内壁，压暗基础色 + 更亮的烧灼边缘 |

两个 Pass 共用同一套溶解计算，保证内外壁的裁剪边界完全一致，不会出现"外壁没了内壁还在"的穿帮。

> 重要修复：第二个 Pass `DissolveBack` 早期也写成 `UniversalForward`。URP 对同一 ShaderTagId 只绘制一次，导致内壁 Pass 从未被执行（孔洞处只是直接看穿背景）。改为 `SRPDefaultUnlit`（URP 默认绘制列表包含该 Tag）后，真正出现了带压暗内壁与烧灼内缘的断面层次，预览图与 GIF 已同步重录。

- Shader：`Assets/Shaders/Dissolve.shader`
- 材质：`Assets/Materials/Dissolve.mat`
- 场景：`Assets/Demo/Scenes/Dissolve.unity`
- 网格：`Assets/Meshes/Torus.asset`（96×48 程序化圆环）

## 核心技术点

1. **3D 值噪声**：哈希函数 + 三线性插值，三层不同频率（1×、2.17×、4.43×）叠加，避免重复感
2. **阈值裁剪**：`clip(value - _DissolveThreshold)`，`value` 是噪声与高度渐变的混合
3. **世界坐标高度渐变**：`_HeightMin` / `_HeightMax` 由脚本按渲染器包围盒写入，保证不管物体怎么旋转，"从下往上"都成立
   - 早期版本用物体本地 Y，圆环一旋转方向就歪了，这是踩过的坑
4. **烧灼边缘**：`edge = 1 - saturate(d / _EdgeWidth)`，再平方让边缘更锐利
5. **边缘发光**：`emission = _EdgeColor * _EdgeIntensity * edge²`，配合 Bloom 出辉光
6. **内外壁一致**：两个 Pass 用同一份噪声函数与参数，边界严丝合缝

## 参数暴露（Inspector / 运行时可调）

| 参数 | 说明 |
| --- | --- |
| `_BaseColor` | 物体基础颜色 |
| `_Metallic` / `_Smoothness` | PBR 金属度 / 光滑度 |
| `_DissolveThreshold` | 溶解进度（0 完整，1 完全消失）|
| `_HeightWeight` | 高度渐变权重，0 纯噪声、1 纯高度 |
| `_HeightMin` / `_HeightMax` | 世界 Y 范围，由脚本自动计算 |
| `_NoiseScale` | 噪声缩放，越大碎块越细 |
| `_NoiseDetail` | 噪声细节层数权重 |
| `_ScrollSpeed` | 噪声翻滚速度 |
| `_EdgeColor` | 烧灼边缘颜色 |
| `_EdgeWidth` | 烧灼边缘宽度 |
| `_EdgeIntensity` | 烧灼边缘亮度（配合 Bloom）|

## 场景结构

```
Dissolve.unity
├── Key Light              (主光，带软阴影)
├── Fill Light             (冷色补光)
├── DissolveSubject        (DissolveController + MaterialParameterPanel)
│   └── Torus              (程序化圆环, Dissolve.mat)
├── Ground                 (深色地面)
├── PostProcessVolume      (全局 Volume, Bloom)
└── Main Camera            (CameraOrbitController, 开启后处理)
```

## 播放控制

`DissolveController` 负责驱动 `_DissolveThreshold`：

| 字段 | 说明 |
| --- | --- |
| `speed` | 每秒推进的进度 |
| `holdTime` | 到达两端后停留时间 |
| `pingPong` | 溶解完是否自动复原（关闭则停在完全消失）|
| `autoPlay` | 是否一开始自动播放 |
| `triggerKey` | 按下该键立即重播一次（默认空格）|

## 一键重建

菜单 `ShaderGallery / 构建溶解场景`，或命令行：

```powershell
Unity.exe -batchmode -quit -projectPath <项目路径> `
  -executeMethod ShaderGallery.EditorTools.DissolveSceneBuilder.BuildAll
```

## 注意事项

- 预览图与对照图由 `ScenePreviewRenderer` 离线渲染；相机已开启 `renderPostProcessing` 并配置全局 Bloom Volume，因此离线预览同样包含 Bloom 辉光
- 物体移动或缩放后，调用 `DissolveController.ApplyHeightBounds()`（或右键菜单"按当前包围盒重算高度范围"）重算世界高度范围
- 想改成"从上往下"或"从左往右"，把 `ComputeDissolve` 里的 `positionWS.y` 换成立轴即可

## 后续可扩展

- 溶解时伴随粒子（灰烬飘散）
- 用贴图控制溶解方向（火焰蔓延路径）
- 加入顶点抖动，让溶解边缘有"被烧蚀"的形变
- 溶解完成后播放音效（嘶嘶声）
