# 红旗飘飘（Flag Wave）

![预览](../../Screenshots/FlagWave_Preview.png)

## 效果目标

一面带金色五角星徽章的红色布料旗子插在金属旗杆上迎风飘扬：靠近旗杆的根部牢牢固定不动，越往自由端摆幅越大；旗面有正弦主浪叠加噪声扰动的布料起伏，法线随波动实时重算使褶皱处受光明暗起伏逼真，并且**旗子的影子随着波浪摆动投影在后方的浅色石墙上**。

对应参考原文案例 **#10「红旗飘飘效果，主要节点 Simple Noise、UV、Position」**（原文核心思路：移动噪声作用到 `Position` 顶点位移，再用一个 UV 分量 `UV.x` 限制根部固定不动）。

- Shader：`Assets/Shaders/FlagWave.shader`（`Shader "ShaderGallery/FlagWave"`）
- 材质：`Assets/Materials/FlagWave.mat`
- 旗面网格：`Assets/Meshes/FlagMesh.asset`（`MeshFactory.GetFlagMesh()` 生成的 `2.4 × 1.5m`、`80 × 48` 细分平面网格）
- 场景：`Assets/Demo/Scenes/FlagWave.unity`
- 控制器：`Assets/Scripts/FlagWave/FlagWaveController.cs`
- 构建器：`Assets/Scripts/Editor/FlagWaveSceneBuilder.cs`

## 实现方式

手写 HLSL（URP Opaque PBR，`Cull Off` 双面布料 + 顶点位移，配合同步位移的 `ShadowCaster` 与 `DepthOnly` 三个不同 LightMode 的 Pass）。

## 核心技术点

### 1. `UV.x` 旗根固定权重（原文核心）
旗面网格建在本地 XY 平面上：**左边缘紧贴旗杆处 `x = 0`（`uv.x = 0`），右边缘自由端 `x = width`（`uv.x = 1`）**，左下角 `y = 0`、顶边 `y = height`。
波场偏移函数 `WaveOffset(uv)` 所有位移分量都乘上根部权重：
```hlsl
float pin = pow(saturate(uv.x), max(_RootPinPower, 0.01));
```
当 `uv.x = 0`（旗杆侧）时 `pin = 0`，位移严格为 `(0,0,0)`——**旗杆一侧的顶点永远不会被拉离旗杆或穿透旗杆**；越往右 `pin` 越大，振幅越大，自由边缘波浪最剧烈。`_RootPinPower`（默认 1.2）控制根部过渡的软硬。

### 2. 复合波场（正弦行进波 + 值噪声）与布料长度守恒
位移分量 `WaveOffset` 返回本地偏移 `(xOff, yOff, zOff)`：
- **主波**：`phase = uv.x * _WaveFrequency - _Time.y * _WindSpeed * 2` 沿横向 `u` 向右传播的行进波（`sin(phase)*0.62 + sin(phase*1.63 + uv.y*3.2)*0.38` 两个频率叠加，波峰沿斜向传播更像风从左往右吹）。
- **噪声扰动**：滚动二维值噪声 `valueNoise` 减去均值 `0.5` 后乘 `_NoiseStrength` 叠加到横向（Z 方向）位移，让褶皱不是机械正弦重复。
- **垂直轻颤**：`yOff` 分量幅度较小（`0.18` 系数），使上下边缘也有轻盈抖动。
- **布料长度近似守恒**：布料被吹皱时横向跨度应该缩短而不是把整面旗拉长——`xOff = -abs(zOff) * 0.32 * uv.x` 让波峰越高自由端轻微往回收，褶皱更自然。

### 3. 有限差分重算顶点法线（褶皱受光立体感的关键）
只移动顶点不重算法线，光照明暗不会随褶皱变化，旗子看起来像平涂红纸！在顶点着色器里对实际局部坐标做三次求值做有限差分：
```hlsl
p0 = DisplaceOS(posOS, uv);
pu = DisplaceOS(posOS + float3(W*du, 0, 0), uv + float2(du, 0));
pv = DisplaceOS(posOS + float3(0, H*dv, 0), uv + float2(0, dv));
normalOS = normalize(cross(pu - p0, pv - p0));
```
切向步长乘以真实旗面宽高 `(_MeshSize.x, _MeshSize.y)`，保证 `cross` 出来的法线方向与旗面缩放无关（默认朝 `+Z`，若长度退化兜底 `(0,0,1)`）。然后在片元端因为双面 `Cull Off`，用 **`if (dot(N, V) < 0) N = -N;` 让法线始终朝向观察者**——不需要关心三角形绕序或 `VFACE` 平台差异，正反两面光照都严格正确。

### 4. 随风摆动的影子（ShadowCaster 同步顶点位移）
在 `ShadowCaster` 和 `DepthOnly` Pass 中也调用**同一个 `WaveOffset`** 计算顶点位移后再投影裁剪空间，并设 `Cull Off`。因此投在后方石墙上的旗影也是布料波浪形状的、边缘随波浪起伏摆动，而不是一面矩形平影。这也满足深度预渲染与颜色 Pass 顶点位置一致的约束（避免深度错位）。

### 5. 精确五角星徽章（射线与线段求交 SDF）
徽章画在 UV `(0.26, 0.62)`（旗面左上角靠杆侧），用极坐标折叠法求精确五角星多边形：
- 五角星一个尖角朝上（`angle - π/2`），将角度折叠进 `[0, π/5]`（`36°` 半扇区）得到局部角 `local`；
- 在外尖点 `(R, 0)` 与内凹点 `(r cosφ, r sinφ)`（`φ = π/5`）之间连线段，求射线与该线段的精确交点半径 `ρ(a) = R·r·sinφ / (r·sin(φ-a) + R·sin(a))`；
- `length(p) - ρ` 用 `smoothstep` 抗锯齿，得到**笔直边角的五角星**，外加一圈金色细圆环。徽章 UV 跟随网格顶点，所以旗帜褶皱弯曲时徽章会跟着布料自然弯折拉伸，非常真实。

### 6. 旗杆微摆动与 `ShadoW` 承接墙布置
- `FlagPoleRoot` 的空物体枢轴设在旗杆中轴线上，控制器只驱动 `FlagPoleRoot` 绕世界 Y 做 ±7° 的缓慢迎风转向（旗与杆一起转，旗根不离杆）。控制器不碰材质属性，所有布料参数滑条由 `MaterialParameterPanel` 直接控制。
- **承接影子的石墙放在旗子后方（正 Z 方向 `z = +2.4`，相机在负 Z 侧 `z ≈ -6.5` 看向 `+Z`）**，方向光从相机侧斜向 `+Z` 照射（俯角 30°、偏航 25°），把旗影斜投到旗子右侧的浅色墙面上，旗子本体与旗影同框入镜一目了然。

## 参数暴露（Inspector / 运行时可调）

| 参数 | 说明 | 默认值 |
| --- | --- | --- |
| `_WaveAmplitude` | 波浪幅度（自由端最大摆幅，米） | 0.3 |
| `_WaveFrequency` | 波浪空间频率（横向波数） | 4.5 |
| `_WindSpeed` | 风速（波场推进速度） | 2.4 |
| `_NoiseScale` | 噪声缩放 | 3 |
| `_NoiseStrength` | 噪声扰动强度（0 = 纯正弦波） | 0.35 |
| `_RootPinPower` | 旗根固定指数（越大根部固定越紧） | 1.2 |
| `_Smoothness` | 布料光滑度 | 0.28 |
| `_EmblemRadius` | 徽章半径（UV 比例） | 0.16 |
| `_BaseColor`（面板颜色选择器） | 旗面颜色 | 鲜红 |

## 交互说明

- **左上滑条**：把「风速」调高、「波浪频率」调大，就能看到红旗剧烈猎猎作响；把「风速」拉到 0 则定格波峰静态观察褶皱光影。
- **左键拖拽 / 滚轮**：环绕到旗子背面观察双面光照（背面同样正常受光，无死黑面）。

## 一键重建

菜单 `ShaderGallery / 构建红旗飘飘场景`，或命令行 `-executeMethod ShaderGallery.EditorTools.FlagWaveSceneBuilder.BuildAll`。

## 踩过的坑

1. **相机对着一堵蓝色大墙，完全看不见旗子** — 初版把承接旗影的背景墙放在了 `z = -2.3`，而相机位于 `z = -6.5`（负 Z 侧）：背景墙正好挡在相机和旗子中间，画面只剩一整面墙！正确摆法是墙在旗子后方（`z = +2.4`），主光从相机侧向 `+Z` 方向照，旗影投在旗后方的墙上且偏移到一侧同框可见。
2. **默认波幅偏小，旗子看着像块平红板** — 初版 `_WaveAmplitude = 0.16` 相对 2.4m 宽旗面起伏太小，且 `pin` 让左半旗很平。把默认波幅提高到 `0.3`、频率调到 `4.5` 后，右侧自由端波浪翻飞明显，墙上的旗影也有起伏轮廓。
3. **双面布料法线朝向问题** — `Cull Off` 关闭面剔除后，从背面看时插值法线仍朝原面方向，会导致背面光照像背光死黑。片元中按 `dot(N, V) < 0` 翻转法线后正背两面光照一致，省去跨平台 VFACE 宏的兼容麻烦。

## 后续可扩展

- 旗角破损/边缘毛边：在片元中用噪声对右侧自由端 UV 做 `clip` 裁出细小缺口，做旧战旗效果（ShadowCaster 也同步 `clip`）
- 多面旗帜阵列：同一材质用 `MaterialPropertyBlock` 给不同旗杆传不同 `_PhaseOffset` 相位，让一排旗帜此起彼伏地飘
