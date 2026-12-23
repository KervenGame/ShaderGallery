# 局部溶解 / 物体靠近局部溶解（Proximity Dissolve）

![预览](../../Screenshots/ProximityDissolve_Preview.png)

## 效果目标

一颗发光的“侵蚀核心”在圆环、球体、胶囊三个物体之间穿梭；**核心靠近哪里，哪里就被蚀穿出一个带等离子发光边的不规则孔洞**，核心离开后物体又恢复完整。

对应参考原文案例 **#21「物体靠近局部溶解效果」**（原文链接文章为《Unity使用ShaderGraph实现根据坐标控制溶解的位置》），与基础溶解（`Dissolve`）的全局高度推进不同，这里是**局部空间距离场**驱动。

- Shader：`Assets/Shaders/ProximityDissolve.shader`（`Shader "ShaderGallery/ProximityDissolve"`）
- 材质：`Assets/Materials/ProximityDissolve.mat`
- 场景：`Assets/Demo/Scenes/ProximityDissolve.unity`
- 控制器：`Assets/Scripts/ProximityDissolve/ProximityDissolveController.cs`
- 构建器：`Assets/Scripts/Editor/ProximityDissolveSceneBuilder.cs`

## 实现方式

手写 HLSL（URP 双 Pass 不透明裁剪：`Queue = AlphaTest`）：

| Pass | LightMode / Cull | 作用 |
| --- | --- | --- |
| `ProximityForward` | `UniversalForward` / `Cull Back` | 外表面完整 PBR（`UniversalFragmentPBR`）+ 锐利能量边缘发光 |
| `ProximityBack` | `SRPDefaultUnlit` / `Cull Front` | 蚀穿后露出的内壁：压暗底色 + 窄边内发光，形成厚度与空腔感 |
| `ShadowCaster` | `ShadowCaster` | **同步执行同一距离场裁剪**，地上阴影会跟着洞一起缺一块，不留完整鬼影 |
| `DepthOnly` | `DepthOnly` | **同步裁剪深度写入**，`_CameraDepthTexture` 中也是蚀穿后的形状 |

公共部分（属性 CBUFFER、3D 值噪声、`EvalRemain` 剩余距离计算）写在 SubShader 的 `HLSLINCLUDE` 块中，四个 Pass 共用同一份函数，从结构上保证外壁、内壁、阴影、深度四条管线的裁剪边界**严格一致**。

## 核心技术点

### 1. 世界空间球心距离场 + 乘性噪声扰动
```hlsl
float dist = distance(positionWS, _DissolveCenter.xyz);
float perturbedDist = dist * (1.0 + (n - 0.5) * _NoiseStrength);
float holeRadius = _InfluenceRadius * _DissolveThreshold;
float remain = perturbedDist - holeRadius;
clip(remain); // remain < 0 的像素被裁掉
```
- `_DissolveCenter` 是**世界坐标**（由侵蚀核心 Transform 实时写入材质 Vector 属性）。三个主体共享同一个材质实例，所以同一个 `_DissolveCenter` 会同时作用于所有靠近核心的物体——不需要逐物体脚本，也不需要 `MaterialPropertyBlock` 逐个设不同中心。
- **为什么用乘性扰动而不是直接加噪声**：`dist` 本身 ≥ 0，乘以 `(1 + (n-0.5)*NoiseStrength)`（系数恒为正）后仍 ≥ 0。这样当 `_DissolveThreshold = 0` 时 `holeRadius = 0`，全场 `remain >= 0`，**严格保证 0 强度下没有任何像素被误裁**（加法扰动在阈值 0 时仍会因负噪声裁出零星小孔）。

### 2. 噪声使用物体本地坐标（防“游动”）
噪声采样坐标用 `positionOS * _NoiseScale`，而不是 `positionWS`：这样噪声凹凸花纹是**钉在物体表面上的**。如果侵蚀物体本身在移动，用世界坐标采样噪声会导致洞边花纹像水一样在表面上滑动（swimming artifact）。

### 3. 控制器与调参面板零冲突
项目里的 `MaterialParameterPanel` 管理所有 Float 滑条。控制器**只写 Vector 属性 `_DissolveCenter`、只改核心 Transform 和灯光强度**，从不碰面板上的任何 Float 参数，因此自动游走和拖滑条调半径/强度可以同时进行，互不打架。

### 4. 自动游走与鼠标牵引
- 默认走**整数频率比的利萨茹曲线**：`x = sin(t)·Ax`、`y = sin(2t+0.6)·Ay`、`z = cos(t)·Az`。整数频率比保证轨迹以 `2π / orbitSpeed` 为周期严格闭合——预览与 GIF 循环播放时没有跳帧接缝。
- 按住**鼠标右键**：从相机向光标方向发射射线，与“经过轨迹中心、面向相机”的平面求交，把屏幕光标映射为三维目标点，核心平滑跟随过去。

## 参数暴露（Inspector / 运行时可调）

| 参数 | 说明 | 默认值 |
| --- | --- | --- |
| `_DissolveThreshold` | 侵蚀强度（乘基础半径得到洞半径，0 = 完全不溶解） | 0.95 |
| `_InfluenceRadius` | 基础影响半径（米） | 1.25 |
| `_NoiseScale` | 物体空间 3D 噪声缩放 | 3.2 |
| `_NoiseStrength` | 噪声对距离的扰动比例（0~1.5） | 0.85 |
| `_ScrollSpeed` | 噪声随时间流动速度 | 0.45 |
| `_EdgeColor` | 能量边缘颜色 | (0.1, 0.72, 1) |
| `_EdgeWidth` | 发光边缘宽度（米） | 0.05 |
| `_EdgeIntensity` | 边缘发光亮度（配合 Bloom） | 5.5 |
| `_BaseColor` / `_Metallic` / `_Smoothness` | 外表面 PBR 基础属性 | 蓝灰 / 0.35 / 0.55 |
| `_DissolveCenter` | 侵蚀中心世界坐标（脚本驱动，不在滑条面板内） | 脚本写入 |

## 交互说明

- **鼠标拖拽 / 滚轮**：环绕观察三个主体（`CameraOrbitController`）。
- **按住鼠标右键移动**：手动牵引发光核心去靠近任意物体。
- **空格**：切换核心“自动游走 / 停在原地”（停下后拖侵蚀强度滑条可慢慢撑大孔洞观察细节）。
- **左上滑条**：实时调整侵蚀强度、半径、噪声、边缘宽度与亮度。

## 一键重建与预览

```powershell
# 一键重建局部溶解场景
Unity.exe -batchmode -quit -projectPath <项目路径> `
  -executeMethod ShaderGallery.EditorTools.ProximityDissolveSceneBuilder.BuildAll

# 渲染预览图
Unity.exe -batchmode -quit -projectPath <项目路径> `
  -executeMethod ShaderGallery.EditorTools.ScenePreviewRenderer.RenderProximityDissolve
```

菜单：`ShaderGallery / 构建局部溶解场景`、`ShaderGallery / 打开局部溶解演示场景`。

## 踩过的坑

1. **初版核心和边缘发光强度过高导致泛白失真** — HDR 颜色在绿色通道到 5~7 时经过 sRGB 转换与 Bloom 会整体逼近纯白，青蓝色完全丢失，而且宽衰减 `exp(-remain*5)` 会把内壁照得和外壁一样亮。把衰减收紧到 `exp(-remain*26)`、边缘亮度降到 5.5 并把核心发光降到 `(0.15, 2.2, 3.5)` 后，得到了饱和的青蓝亮边和暗色内壁层次。
2. **只裁颜色和 ZWrite 导致“洞有了、影子和深度还在”** — 很多裁剪类 Shader 不写 `ShadowCaster`/`DepthOnly` 裁剪（或直接省略这两 Pass），结果是洞透出背景，但地上阴影、SSAO 或后处理深度却仍是完整物体。这里四个 Pass 共用 `EvalRemain`，一次性消除这类穿帮。
3. **内外壁裁剪不一致** — 若内壁单独复制一份略有差异的公式（比如漏掉 `_Time` 项或缩放不同），孔边会出现外壁裁掉内壁没裁的碎边。`HLSLINCLUDE` 共用 `EvalRemain` 后彻底杜绝。
4. **URP 只画第一个 `UniversalForward` Pass（导致内壁完全不渲染）** — 初版外壁 `ProximityForward` 与内壁 `ProximityBack` 都标了 `"LightMode" = "UniversalForward"`，预览时发现孔洞里只是透明的“看穿到背景”，看不到压暗的内壁。改成 `"LightMode" = "SRPDefaultUnlit"`（URP 默认 ShaderTagId 列表同时包含两者，同一 Tag 只画一次）后内壁立刻出现。**本仓库 `ToonCel.md` 也记录过这条 URP 规则；同一批也顺手修复了存在同样问题的旧 `Dissolve` 与 `EnergyOrb` 的第二个 Pass。**

## 后续可扩展

- 支持最多 4 个同时作用的侵蚀中心（`float4 _Centers[4]` + 距离 `min`，用于多个敌人靠近角色局部隐身/溶解）
- 加一层溶解边缘折射（采样 `_CameraOpaqueTexture` 沿噪声法线偏移 UV），靠近时空间扭曲感更强
- 与角色武器碰撞体绑定：攻击轨迹实时写入多个历史点形成刀痕溶解
