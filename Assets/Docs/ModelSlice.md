# 模型裁切（Model Slice）

![预览](../../Screenshots/ModelSlice_Preview.png)

## 效果目标

用一把可任意倾斜、旋转的“激光切面”把多个物体沿同一平面切开，露出带发光轮廓和技术网格的截面，并配有跟随切面的半透明激光框。切面滑到 0% 时物体完整，滑到 100% 时全部切光。

对应参考原文案例 **#1「模型裁切，主要节点 Position、AlphaClip」**（含进阶“裁剪边缘光 `Smoothstep`”），并在其基础上扩展了**任意朝向切面、实心断面网格、同步裁剪阴影/深度、激光指示框**。

- Shader：`Assets/Shaders/ModelSlice.shader`（`Shader "ShaderGallery/ModelSlice"`）
- 材质：`Assets/Materials/ModelSlice.mat`
- 场景：`Assets/Demo/Scenes/ModelSlice.unity`
- 控制器：`Assets/Scripts/ModelSlice/ModelSliceController.cs`
- 构建器：`Assets/Scripts/Editor/ModelSliceSceneBuilder.cs`

## 实现方式

手写 HLSL（URP 双 Pass 不透明裁剪），4 个 Pass 在 `HLSLINCLUDE` 中共享平面方程：

| Pass | LightMode / Cull | 作用 |
| --- | --- | --- |
| `ModelSliceForward` | `UniversalForward` / `Cull Back` | 外表面 PBR（`UniversalFragmentPBR`）+ 激光切缘发光 |
| `ModelSliceCrossSection` | `SRPDefaultUnlit` / `Cull Front` | 切口处可见的背面：技术网格线 + 能量扫描纹 + 切缘亮线，表现“实心断面”而非薄纸壳 |
| `ShadowCaster` | `Cull Back` | 只投射切剩部分的阴影 |
| `DepthOnly` | `Cull Back` | 只写入切剩部分的深度 |

## 核心技术点

### 1. 平面方程裁切（Position + AlphaClip 的手写实现）
```hlsl
float3 GetSliceNormal()
{
    float t = radians(_SliceTilt);   // 倾斜角：0° 时法线竖直向上，越大越斜切
    float y = radians(_SliceYaw);    // 方位角：旋转切面朝向
    return normalize(float3(sin(y) * sin(t), cos(t), cos(y) * sin(t)));
}

float EvalSliceRemain(float3 positionWS)
{
    float planeOffset = lerp(_SliceMax, _SliceMin, saturate(_SliceProgress));
    return planeOffset - dot(positionWS - _SliceOrigin.xyz, GetSliceNormal());
}
// 片段中：clip(EvalSliceRemain(positionWS));
```
- 原理即空间解析几何的点到平面距离：点积 `dot(P - O, N)` 是点沿法线方向离基准点 O 的高度；`remain >= 0` 表示点在切面下方（保留），`< 0` 被 `clip` 裁掉。
- **保留下半部分、自上而下切**：若保留上半部分，切口朝地面，站在上方相机只能看到剩下的圆顶外壳，看不到断面。保留下半部分后，切口截面朝上正对镜头，断面网格一览无遗。`planeOffset = lerp(_SliceMax, _SliceMin, _SliceProgress)` 让进度 0 对应最高切面（不切）、进度 1 对应最低切面（切光）。

### 2. 控制器按包围盒自动求法向区间（物体缩放/摆放后进度仍然均匀）
材质只有 0~1 的 `_SliceProgress` 滑条，而 3 个物体高度不同（Cube、Capsule、Torus）。`ModelSliceController` 每帧把目标 `Renderer` 集合的世界包围盒 8 个角点投影到当前法线上，求出投影最小/最大值并留 8% 余量，写入 `_SliceMin` / `_SliceMax`（Float，不在面板里）和 `_SliceOrigin`（Vector）。
- 好处：**进度 0 一定刚好不切到最高点，进度 100 一定刚好切光最低点**，不会出现“拖到 1 还剩一截没切完”。
- 用户在滑条面板拖动 `_SliceTilt` 或 `_SliceYaw` 改变切面角度时，区间会自动按新法线重算，无需手动改任何参数。

### 3. 激光切面指示框同步
控制器同时驱动场景中的 `SlicePlaneVisual`（根节点空物体，内含默认关闭的加法半透明面片 `Sheet` + 四条发光边框子物体；默认只显示发光边框以免盖住断面，想观察面片时可在 Hierarchy 勾选 `Sheet`）：
- 位置：`origin + normal * planeOffset`（精确落在当前切面上）
- 朝向：`Quaternion.LookRotation(normal, uAxis)`，使面片局部 XY 平面与切面完全重合
- 尺寸：取所有目标包围盒角点在面片 X/Y 轴上的投影跨度乘 1.16，刚好罩住全部被切物体

### 4. 断面抗锯齿网格（fwidth 屏幕空间导数）
直接 `frac(planarUV)` 画网格在远处会出现摩尔纹。这里用 `fwidth(planeUV)` 估算相邻像素在网格坐标下的步长：
```hlsl
float2 fw = max(fwidth(planeUV), float2(0.0001, 0.0001));
float2 g = abs(frac(planeUV - 0.5) - 0.5) / fw;
float gridLine = 1.0 - saturate(min(g.x, g.y));
```
网格线宽度自动维持在约 1 屏幕像素，近看远拉都干净锐利。平面局部坐标通过切面的正交基 `t1 = normalize(cross(n, refAxis))`、`t2 = cross(n, t1)` 投影得到，因此图案严格贴在切面上，不随物体自身朝向旋转。

### 5. 切缘发光门控
`edge = (1 - saturate(remain / _EdgeWidth)) * edgeGate`，其中 `edgeGate = smoothstep(0, 0.03, p) * (1 - smoothstep(0.97, 1, p))`：进度在 0%（尚未接触物体）或 100%（已全部切光）时自动隐藏切缘亮线，避免残留一圈悬空发光环。

## 参数暴露（Inspector / 运行时可调）

| 参数 | 说明 | 默认值 |
| --- | --- | --- |
| `_SliceProgress` | 裁切进度（0 = 完整，1 = 全部切光） | 0.38 |
| `_SliceTilt` | 切面倾斜角（度，0 = 纯水平面） | 14 |
| `_SliceYaw` | 切面方位角（度） | 200 |
| `_EdgeColor` | 切缘激光颜色 | (0.25, 0.9, 1) |
| `_EdgeWidth` | 切缘发光宽度（米） | 0.02 |
| `_EdgeIntensity` | 切缘发光亮度 | 7 |
| `_GridScale` | 断面网格密度 | 8 |
| `_Metallic` / `_Smoothness` / `_BaseColor` | 外表面 PBR 属性 | 0.6 / 0.55 / 蓝灰 |
| `_SliceOrigin` / `_SliceMin` / `_SliceMax` | 包围盒投影中心与上下限（控制器自动写入） | 脚本计算 |

## 交互与快捷键

- **左上滑条**：调裁切进度、切面倾斜角/方位角、网格密度、切缘亮度等。面板拖动进度时，控制器检测到外部改动会采纳滑条值，不会抢滑条。
- **空格**：从 0%（完整）重新自动播放一遍自上而下裁切并往返的过程。
- **鼠标拖拽 / 滚轮**：环绕 / 缩放观察截面网格。

## 一键重建

菜单 `ShaderGallery / 构建模型裁切场景`，或：

```powershell
Unity.exe -batchmode -quit -projectPath <项目路径> `
  -executeMethod ShaderGallery.EditorTools.ModelSliceSceneBuilder.BuildAll
```

预览图：`ScenePreviewRenderer.RenderModelSlice`。

## 踩过的坑

1. **保留上半部导致“只看见切剩下的外壳，看不见截面”** — 第一版 `clip(dot(P-O,N) - offset)` 保留了切面上方，结果从上方看过去只剩圆顶外壳，切口朝下不可见。改为保留切面下方、从顶部往下切后切口朝上。
2. **切面方位角把切口朝到了背离相机的一侧** — 当 `_SliceYaw = 25°` 时法线 `z` 分量为正（指向远处 +Z），水平投影再叠上 X 偏移后左侧 Cube 刚好整体在保留侧完全没被切到；把方位角改为 200°（法线朝 `-Z` 即朝相机方向）并把俯角抬到 28°，切口正面朝向镜头，三个物体同时被切且断面正对视线。
3. **断面网格怎么都不显示，根因是第二个 Pass 写了 `UniversalForward`** — 截面网格明明写在内壁 Pass 里，预览却只见外表面。排查发现两个 Pass 都写了 `"LightMode" = "UniversalForward"`，URP 对同一 ShaderTagId 只绘制一次，直接把第二个 Pass 丢掉了（与 `ToonCel.md` 记录的坑完全相同）。把截面内壁 Pass 改为 `"LightMode" = "SRPDefaultUnlit"` 后，抗锯齿网格与扫描纹正常画出。
4. **控制器只按世界 Y 包围盒算高度会导致倾斜切面进度偏差** — 当 `_SliceTilt` 改变时，沿世界 Y 的高度不等于沿法线的距离；统一用 8 角点投影到法线求 `min/max` 后，任意角度下 0→1 进度都严格线性对应切面扫过物体的过程。
5. **被裁掉的部分仍在地面投下完整阴影** — 初版没有带裁剪的 `ShadowCaster` Pass，被切掉的部分还会在地上留完整黑影。`ShadowCaster` 与 `DepthOnly` 共用 `EvalSliceRemain` 后，阴影和深度严格跟随切口。

## 后续可扩展

- 若使用**封闭实心模型**并希望切口是“完全平整的实心盖面”而不是内壁曲面，可再加一个位于切面方程处的专用 Cap 平面网格（用同一世界坐标采样截面纹理/网格），与 `clip` 位置对齐即可实现真正的实心布尔截面。
- 支持多个切面交集（`min` 多个平面距离，切出楔形/立方体块）。
- 加刀痕余温：切完后切缘颜色随时间从白青冷却到暗红（传入切割时间戳 `_LastCutTime`）。
