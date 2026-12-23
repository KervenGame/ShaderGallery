# 模型涂鸦（Model Graffiti）

![预览](../../Screenshots/ModelGraffiti_Preview.png)

## 效果目标

在一尊光滑深色圆环雕塑上，用彩色软笔刷**直接在模型表面喷涂涂鸦**：喷漆随 UV 贴合曲面、带湿润漆面高光与微微荧光。既可以看自动彩虹喷漆笔沿曲线环绕喷涂，也可以自己按住鼠标右键用光标在雕塑任意位置画画。

对应参考原文案例 **#24「在模型上涂鸦」**（原文思路：射线检测得到模型 UV 坐标，在遮罩贴图上画圆再与模型贴图叠加）。这里用持久化的可读写 `Texture2D` 配合 PBR Shader 混合实现。

- Shader：`Assets/Shaders/Graffiti.shader`（`Shader "ShaderGallery/Graffiti"`）
- 材质：`Assets/Materials/Graffiti.mat`
- 涂鸦画布：`Assets/Textures/GraffitiPaint.asset`（`Texture2D` 资产，512×512 RGBA32）
- 场景：`Assets/Demo/Scenes/ModelGraffiti.unity`
- 控制器：`Assets/Scripts/Graffiti/ModelGraffitiController.cs`
- 构建器：`Assets/Scripts/Editor/ModelGraffitiSceneBuilder.cs`

## 实现方式

手写 HLSL（URP Opaque，单前向 PBR Pass + `ShadowCaster` + `DepthOnly`），配合 C# 内存像素数组实时绘图。

### 1. 为什么画布用 `.asset Texture2D` 而不是 PNG
Unity 导入的 PNG 纹理默认 **`isReadable = false`**，在运行时或脚本里调用 `GetPixels32` / `SetPixels32` 会直接抛异常；即使手动改导入设置打开 Read/Write 也要占双份显存。用 `AssetDatabase.CreateAsset` 直接创建的 `Texture2D` 资产天生支持 CPU 读写，且同样能被材质 `_PaintTex` 正常引用和序列化保存。

### 2. 像素笔刷与 `src-over` 混色
`ModelGraffitiController` 在内存里维护两块 `Color32[]` 缓存（`_pixels` 当前画布、`_clearPixels` 全零透明缓存，避免每次分配大数组产生 GC）：
- `PaintAtUV(Vector2 uv, float radiusUV, Color color)` 按笔刷半径算出方形像素块范围，对块内每个像素计算到笔刷中心的归一化距离 `d ∈ [0,1]`：
  - `d <= 0.55` 中心实色区；`0.55 ~ 1.0` 用 `smoothstep` 平滑羽化到边缘，形成喷罐软边而不是硬圆片。
  - 按 `src-over` 公式把新颜色叠到旧像素上（alpha 累积 `oldA + a*(1 - oldA)`），多次叠涂颜色会更浓更实。
  - 横向像素坐标 `px` 做模 `width` **循环回绕**，因此笔刷跨过 UV 的 `u = 1 → 0` 接缝时图案连续包裹，不会在圆环接缝处断成两截。
- 每帧画完调一次 `paintTexture.SetPixels32(_pixels); paintTexture.Apply(false, false);`（`512×512` 上传量很小，实时涂鸦毫无卡顿）。

### 3. 右击模型射线取 UV（MeshCollider 不可少）
- 在目标圆环上挂 **`MeshCollider`**（`sharedMesh` 设为同一个 Torus 网格）：只有 `MeshCollider` 做射线检测时，`RaycastHit.textureCoord` 才会由三角形顶点 UV 插值出精确的命中 UV；普通 `BoxCollider` / `CapsuleCollider` 返回的 `textureCoord` 是 `(0,0)`！
- 按住**鼠标右键**时从相机向光标发射射线，命中涂鸦雕塑则取 `hit.textureCoord` 与上一帧 UV 之间做等距插值连线（`StrokeBetween`），鼠标划得快也不会断成虚线点。
- **左键保留给相机环绕**（`CameraOrbitController` 本身用左键旋转），所以涂鸦专门绑定右键，左键转视角、右键喷漆互不干扰。

### 4. 涂鸦与基底材质的融合（PBR + 荧光喷漆）
`Graffiti.shader` 采样 `_PaintTex` 得到 `paint`（rgb 为颜料颜色，a 为覆盖率 `paintA`）：
- `albedo = lerp(_BaseColor, paint.rgb, paintA)`：有颜料处覆盖基底深色，未涂处露出雕塑底色。
- `smoothness = lerp(_Smoothness, _PaintGloss, paintA)`：颜料覆盖处切换到更高光滑度 `_PaintGloss`（湿亮喷漆质感），基底本身偏哑光。
- `emission = paint.rgb * paintA * _EmissionBoost`：给颜料一点自发光，配合场景 Bloom 呈现“霓虹喷漆”微光效果（`0` 则为普通不发光油漆）。

### 5. 自动彩虹双笔喷涂与离线回放
- 自动模式下两条轨迹相位相差 `2.1` 的画笔沿双频利萨茹曲线 `EvalBrushUV(t)` 游走，色相 `hue` 随时间推进循环流转，形成两条交织的霓虹彩虹色带，覆盖圆环上下整圈表面。
- **离线预览 / GIF 不依赖 Play 状态**：`ApplyOfflinePaint(seconds)` 先把内存像素恢复为全透明并上传，再按固定步长 `0.025s` 从 `t=0` 确定性重放到指定时间。因此预览图和 GIF 每一帧都是精确可复现的进度。

## 参数暴露（Inspector / 运行时可调）

| 参数 | 说明 | 默认值 |
| --- | --- | --- |
| `_BrushSize` | 笔刷半径（UV 比例，控制器只读，滑条实时改大小） | 0.042 |
| `_EmissionBoost` | 荧光涂鸦亮度（0 = 普通哑光油漆） | 0.55 |
| `_PaintGloss` | 颜料覆盖处的漆面光滑度 | 0.72 |
| `_Smoothness` | 雕塑基底光滑度 | 0.3 |
| `_Metallic` | 雕塑基底金属度 | 0.15 |
| `_RimIntensity` | 雕塑边缘光强度 | 0.35 |
| `_BaseColor`（面板颜色选择器） | 雕塑基底颜色（调整底色可对比各色喷漆） | 深灰蓝 |

控制器字段 `autoPaint`、`patternSpeed` 可在 Inspector 调整。

## 交互快捷键

| 操作 | 作用 |
| --- | --- |
| **按住鼠标右键**移动 | 在雕塑表面手动涂鸦（自动切换为手动喷涂，松开右键恢复） |
| **数字键 `1` ~ `6`** | 切换右键手动喷漆的颜色（青、品红、金、绿、紫、橙） |
| **空格** | 清空画布并从 0 重新自动喷涂 |
| 左键拖拽 / 滚轮 | 环绕 / 缩放相机 |

## 一键重建

菜单 `ShaderGallery / 构建模型涂鸦场景`，或命令行 `-executeMethod ShaderGallery.EditorTools.ModelGraffitiSceneBuilder.BuildAll`。

## 踩过的坑

1. **初版笔迹只覆盖圆环上半截** — 最早的利萨茹频率 `1.35` 与 `0.97` 周期很长，短时间喷涂只走到上半段轨迹，雕塑下半圈光秃秃。改成单双画笔交错（`EvalBrushUV(t)` 与 `EvalBrushUV(t + 2.1f)`）并提高 `u` 频率到 `1.9` 后，两条彩虹带交织覆盖整个圆环，构图饱满。
2. **右键手动涂鸦没有落点颜色或涂在地面也触发** — 射线只判断“打中了 Renderer”还不够，如果场景里其他物体也挂 Collider 会误涂；代码里用 `hit.collider.GetComponent<Renderer>() == paintTarget` 限定只有雕塑本身响应，并在 `MeshCollider` 上取 `textureCoord`。
3. **笔刷与调参面板抢参数导致拖滑条跳回** — 笔刷半径不存放在控制器私有字段里独占，而是放在材质 `_BrushSize` 属性上由滑条写入、控制器每次喷涂时只读 `GetFloat`，彻底避开“面板写一次、脚本下一帧又盖回去”的冲突。

## 后续可扩展

- 喷漆粒子：笔刷移动时在命中点发射少量同色小粒子增强喷漆雾感（与画布互不干扰）
- 橡皮擦模式：笔刷把像素 alpha 往 `0` 擦除即可局部擦掉涂鸦（与刮刮乐复用同一像素机制）
- 无限画布 / 局部脏矩形上传：只上传修改过的像素块（`SetPixels32(x, y, blockW, blockH, ...)`）降低大屏高频刷写开销
