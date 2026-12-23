# 子弹拖尾（Bullet Trail）

![预览](../../Screenshots/BulletTrail_Preview.png)

## 效果目标

三枚彩色等离子弹丸沿交错的利萨茹螺旋弹道穿梭于竖立的细霓虹光环靶门之间，身后拖出**头部炽亮、尾端消散、内芯发光、带流动能量丝纹理的立体光带**。支持实时滑条调拖尾颜色、亮核宽度、羽化与流光密度。

对应参考原文案例 **#23「子弹拖尾效果」**。原文链接文章用粒子系统配合 TrailRenderer 制作拖尾；本展台采用弹丸驱动**相机朝向的程序化条带网格 + 手写 HLSL 拖尾 Shader**，视觉等价且离线渲染完全可控。

- Shader：`Assets/Shaders/BulletTrail.shader`（`Shader "ShaderGallery/BulletTrail"`）
- 材质：`Assets/Materials/BulletTrail.mat`（主控青色弹丸）、`BulletTrail_B.mat`（品红）、`BulletTrail_C.mat`（翠绿）
- 条带网格资产：`Assets/Meshes/BulletTrailMesh_0/1/2.asset`（由控制器每帧写入顶点）
- 场景：`Assets/Demo/Scenes/BulletTrail.unity`
- 控制器：`Assets/Scripts/BulletTrail/BulletTrailController.cs`
- 构建器：`Assets/Scripts/Editor/BulletTrailSceneBuilder.cs`

## 实现方式

手写 HLSL（URP 纯加法 `Blend One One`、`ZWrite Off`、`Cull Off`）+ C# 程序化条带网格生成器。

### 1. 为什么用程序化条带网格而不是原生 `TrailRenderer`
第一版使用原生 `TrailRenderer` 在离线批处理渲染时发现：**预览图里拖尾完全没出来，只剩弹丸和背景环**。原因是 `TrailRenderer` 给每个内部点记录时间戳并按 `trail.time` 实时裁剪过期点，它的内部更新逻辑为运行时 `Play` 模式设计，在编辑态 `cam.Render()` 里 `SetPositions` 后不能稳定地产出可渲染网格。

改为自绘条带后：
- **Play 模式与离线预览 / GIF 逐帧渲染完全走同一个函数 `ApplyPose(seconds)`**，结果严格一致，不存在“编辑器里看得到、游戏里不一样”或反过来。
- UV 的头尾方向 100% 可控：数组 `j = 0` 是最老的尾点（`u = 0`），`j = N-1` 是当前弹丸头点（`u = 1`），不用猜组件内部 UV 约定。
- 每帧每条带仅 48 个采样点（96 顶点），C# 组顶点 + `mesh.Clear(); SetVertices/SetUVs/SetTriangles` 开销不到 0.2ms。

### 2. 相机朝向条带的顶点构造（Billboard Ribbon）
给定当前时间 `t` 和弹丸在 `t - (1-u) * trailDuration` 时刻的轨迹历史点 `P(u)`：
1. **切线**：用中心差分求解析轨迹在该采样点的速度方向 `T = normalize(P(t_s + 0.02) - P(t_s - 0.02))`（首尾端点不 clamp，两端朝向一样准确）。
2. **侧向向量**：`side = normalize(cross(T, camPos - P))` —— 垂直于运动轨迹又垂直于视线，使条带在任意观察角度都正对镜头（相当于把条带立在视线上，侧面看不会变薄成一条线）；若轨迹几乎正对相机导致叉积接近零，用 `Vector3.right` 兜底防 NaN。
3. **宽度渐变**：尾端宽为 `headWidth * 0.05` 逐渐收窄成尖，向头部平滑展开到 `headWidth`（`Mathf.Pow(u, 0.7)` 曲线）。
4. **三角形条带**：每个采样点发出左右两个顶点 `(uv = (u, 0))` 与 `(uv = (u, 1))`，相邻截面连两个三角形，整条轨迹连成连续闭合带。

### 3. 拖尾 Shader 的发光层次
在条带 UV `(u, v)`（`u` 沿长度 0→1，`v` 横向 0→1）上叠加四层效果：
- **横向截面羽化**：`across = abs(v - 0.5) * 2`，`body = pow(saturate(1 - across), _EdgeSoftness)` 让带两侧柔和消隐，完全看不到几何硬边。
- **亮核通道**：`_CoreWidth` 控制中央窄亮通道宽度，`core²` 叠加高亮核心，弹头附近最炽热。
- **滚动流光丝**：沿 `u` 的高频正弦条纹（`sin(u * _NoiseScale + t * _FlowSpeed + v * 相位)`）随时间向头部滚动，形成高速能量向后流动的速度感。
- **头尾颜色渐变与消散**：颜色由尾端 `_ColorTail` → 中段 `_ColorMid` → 头部亮核 `_ColorHead` 平滑插值，整体乘长度衰减 `pow(u, _TailFalloff)` 让尾巴自然消失在空气里。纯加法 `Blend One One` 输出 HDR 颜色，交给场景 Bloom 拉出辉光。

### 4. 运动轨迹与环圈场景
三枚弹丸共享同一组整数频率比例萨茹轨迹公式：
`x = sin(t')·Rx`、`y = H0 + sin(2t')·Hy`、`z = sin(3t' + φᵢ)·Rz`（`t' = time*orbitSpeed + phaseᵢ`，三枚弹丸相位错开 `2π/3`）。
因为 `t` 的系数全是整数比，轨迹以 `2π / orbitSpeed` 为严格闭合周期——**GIF 循环播放时首尾帧弹丸位置与拖尾形状完全一致，没有跳变接缝**。
背景三个细光环采用 `MeshFactory.GetThinRingMesh()`（主半径 0.46、管径 0.022 细环网格）旋转立起，而不是直接用默认 `Torus`（默认 Torus 管径占主半径 40%，看着像三个胖甜甜圈圆饼）。

## 参数暴露（Inspector / 运行时可调，作用于主控青色拖尾）

| 参数 | 说明 | 默认值 |
| --- | --- | --- |
| `_Intensity` | 拖尾整体发光亮度 | 2.4 |
| `_CoreWidth` | 亮核相对宽度（0.05~1） | 0.42 |
| `_EdgeSoftness` | 边缘羽化锐度（越大边缘越柔） | 1.6 |
| `_TailFalloff` | 尾部消散锐度（越大尾巴越短促集中） | 1.5 |
| `_NoiseScale` | 流光纹理沿拖尾密度 | 14 |
| `_FlowSpeed` | 流光滚动速度（正负改变流向） | 8 |
| `_InvertUV` | 翻转 UV 头尾（调试用，正常保持 0） | 0 |
| `_ColorMid`（面板颜色选择器） | 拖尾中段主色 | 青色 |

另两枚品红 / 翠绿拖尾使用独立预设材质 `BulletTrail_B.mat`、`BulletTrail_C.mat`，也可在 `Assets/Materials/` 里直接修改配色。弹丸大小、宽度与速度在 `BulletTrailController` Inspector 字段（`headWidth`、`trailDuration`、`orbitSpeed` 等）中调整。

## 交互说明

- **左上滑条**：实时调整主控拖尾发光与纹理参数。
- **空格**：暂停 / 恢复三枚弹丸飞行（停下后可细拖滑条观察条带截面和流光细节）。
- **鼠标左键拖拽 / 滚轮**：环绕观察立体弹道与拖尾遮挡关系。

## 一键重建

菜单 `ShaderGallery / 构建子弹拖尾场景`，或命令行 `-executeMethod ShaderGallery.EditorTools.BulletTrailSceneBuilder.BuildAll`。

## 踩过的坑

1. **原生 `TrailRenderer` 在离线预览中完全不显示** — 初版给弹丸挂 `TrailRenderer` 并用 `Clear()` + `SetPositions()` 填历史点，离线 `cam.Render()` 画面里只有弹丸光点和三个环，一条拖尾也没有。改用自己生成相机朝向条带网格后立刻正常显示，同时消除了 Play 帧率波动对拖尾疏密的影响。
2. **背景靶环像三个大圆饼** — 第一版直接用 `MeshFactory.GetTorus()`（管半径 0.2 / 主半径 0.5）缩小，得到管径很粗的实心甜甜圈，和细线条拖尾风格冲突。在 `MeshFactory` 新增细管 `GetThinRingMesh()`（管半径 0.022）后，三个霓虹细环衬托得拖尾更轻盈。
3. **C# 数组下标与时间方向的对应** — 轨迹历史如果按“时间从早到晚”填成数组 `0..N-1`，`u` 也必须对应 `0=尾、1=头` 与 Shader 公式一致；统一明确约定 `_verts[2*j]` 对应 `u = j/(N-1)`（0 为尾、1 为头）并在注释里写明，避免调反。

## 后续可扩展

- 子弹击中靶环时的命中火花：当弹丸轨迹经过环中心平面时触发一圈扩散波纹（可结合 `SkillRange` 材质）
- 支持预烘焙样条曲线（Bezier / Catmull-Rom）：把 `EvaluateBulletPosition` 换成读取编辑好的路径点插值，做出固定航线的巡逻导弹弹道
