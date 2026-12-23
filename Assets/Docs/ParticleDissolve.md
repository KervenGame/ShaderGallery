# 粒子系统溶解（Particle Dissolve）

![预览](../../Screenshots/ParticleDissolve_Preview.png)

## 效果目标

一个魔法喷泉持续喷出蓝色光粒，粒子在向上飞散的过程中**被程序化噪声逐渐蚀穿出洞洞、边缘亮起金橙色灼烧光，最后整颗化烟消散**；随后新一波粒子又补充上来，循环不息。可以实时调溶解进度、裁剪噪声、粒子错峰程度和烧灼边亮度，也可以拖溶解进度滑条手动控制。

对应参考原文案例 **#20「粒子系统溶解效果」**（原文链接文章为《Unity ShaderGraph溶解效果运用到粒子系统中》，思路是把溶解 Shader 用于粒子材质，并处理粒子实例差异）。

- Shader：`Assets/Shaders/ParticleDissolve.shader`（`Shader "ShaderGallery/ParticleDissolve"`）
- 材质：`Assets/Materials/ParticleDissolve.mat`
- 场景：`Assets/Demo/Scenes/ParticleDissolve.unity`
- 控制器：`Assets/Scripts/ParticleDissolve/ParticleDissolveController.cs`
- 构建器：`Assets/Scripts/Editor/ParticleDissolveSceneBuilder.cs`

## 实现方式

手写 HLSL（URP 纯加法 `Blend One One`、`ZWrite Off`、`Cull Off`）+ Unity 原生 `ParticleSystem`（Billboard 渲染模式，自定义材质替换默认粒子材质）。

## 核心技术点

### 1. 用顶点色 `Color.a` 当每颗粒子的“稳定随机种子”
做粒子溶解最容易踩的坑是：**所有粒子共用同一个 Shader 进度时，粒子画面完全同步、像一群克隆体齐刷刷被切掉**；而如果直接用 `positionWS` 求哈希做随机种子，粒子每帧在飞、位置在变，随机种子每帧都在变，洞洞会疯狂闪烁乱抖。

本展台的做法巧妙且零原生 API 风险：
1. 在 `ParticleSystem.MainModule` 把 `startColor` 设为**双颜色随机**（`ParticleSystemGradientMode.TwoColors`）：最小色 `(1,1,1, 0.08)`、最大色 `(1,1,1, 1)`，RGB 都是纯白，只有 Alpha 在粒子出生时随机取一个 `[0.08, 1]` 的值。
2. 在 `ParticleSystem` 中**关闭 `colorOverLifetime` 模块**（并确认不写 `Start Color` 的随机 alpha 被生命周期曲线覆盖）：这样粒子从出生到消亡，它携带的顶点色 Alpha 保持不变！
3. Shader 顶点属性里读 `float4 color : COLOR`，**不使用它的 alpha 做透明度，而是把它当作 `seed = input.color.a` 传进片元**：
   - 片元噪声 UV 加上 `float2(seed * 73.1, seed * 41.7)` 的随机大偏移 → **每一颗粒子内部抽取的噪声图案完全不同**（不会全部切成同一个形状）。
   - 全局进度叠加每粒子错峰：`p = saturate((_DissolveProgress - seed * _SeedSpread) / (1 - _SeedSpread))` → `_SeedSpread`（默认 0.35）让抗性高的粒子晚一点开始溶、溶得慢一点，成群粒子高低错落地消散，非常自然。

### 2. 程序化粒子形状（无需粒子贴图）+ 严格端点的裁剪公式
- 粒子形状本身也是程序化的：`uv - 0.5` 求径向距离 `rad`（中心 0、边缘 1），`glow = pow(saturate(1 - rad), 1.6)` 得到柔和圆润的发光球团，叠两层噪声调制亮度——不依赖任何外部粒子贴图，因此节点干净。
- **裁剪场严格闭合到端点**：
  ```hlsl
  float field = n * 0.62 + saturate(1.0 - rad) * 0.38; // ∈ [0,1]
  float remain = (field * 0.9 + 0.05) - p * 1.1;
  clip(remain);
  ```
  `remain` 在 `p = 0` 时最小值为 `0.05`（**严格大于 0，绝不会在 0 进度误裁任何一个像素**）；在 `p = 1` 时最大值为 `0.95 - 1.1 = -0.15`（**严格小于 0，100% 全部裁光**）。这对支持“进度滑条拖到 0 看完整粒子”至关重要。
- 烧灼边缘 `edge = (1 - saturate(remain / _EdgeWidth)) * gate`，其中 `gate = smoothstep(0, 0.04, _DissolveProgress)` 在刚开始溶解的极初期隐藏亮边，避免刚冒头粒子外圈平白亮一圈。

### 3. 离线预览 / GIF 的粒子确定性模拟（`ParticleSystem.Simulate`）
原生 `ParticleSystem` 在编辑模式的 `cam.Render()` 里**不会自动播放或发射粒子**（`playOnAwake` 只在运行态生效），所以初写预览时直接渲染会得到一个空喷泉底座、一颗粒子都没有。

解决方案在控制器的 `ApplyOfflinePose(simSeconds, progress)` 中：
1. 先设置材质溶解进度 `progress`；
2. 调用 `particles.Simulate(simSeconds, withChildren: true, restart: true)` —— 参数 `restart: true` 让粒子系统**从第 0 秒重置后快进模拟到 `simSeconds` 秒**。
3. 配合构建器关闭 `useAutoRandomSeed` 并固定 `ps.randomSeed = 2026`，每次相同 `simSeconds` 模拟出的粒子位置、速度与随机种子 alpha **逐位一致**，彻底可复现。
4. 预览渲染器把 Shader 全局 `_Time` 也同步设为 `simSeconds`，让 Shader 噪声流动相位与粒子物理模拟时间对齐，不打架。

### 4. 尺寸动态缩放与软叠加
顶点着色器对公告板本地偏移 `posOS.xy *= _SizeScale` 做缩放，使面板上的「粒子尺寸倍率」滑条可以整体放大/缩小所有光球。纯加法混合（`Blend One One`）输出 HDR 颜色并配合 Bloom，多重叠处自然增亮；把默认 `_Intensity` 控制在 `1.35` 能保留蓝色粒子本体色相，让金橙色烧灼边清晰可辨而不是糊成一团白。

## 参数暴露（Inspector / 运行时可调）

| 参数 | 说明 | 默认值 |
| --- | --- | --- |
| `_DissolveProgress` | 溶解进度（0 = 完整，1 = 全部消散；滑条可手动接管） | 0.38 |
| `_NoiseScale` | 裁剪噪声缩放（越大洞洞越细碎） | 9 |
| `_SeedSpread` | 粒子间错峰幅度（0 = 所有粒子同步溶，越大越错落） | 0.35 |
| `_EdgeColor`（面板颜色选择器） | 烧灼边缘颜色 | 金橙 |
| `_EdgeWidth` | 烧灼边宽度 | 0.08 |
| `_EdgeIntensity` | 烧灼边亮度 | 7 |
| `_ColorMain` / `_ColorCore`（材质 Inspector） | 粒子主色 / 核心色（不在滑条列表内，可直接改材质） | 蓝青 / 浅青 |
| `_Intensity` | 粒子发光强度（避免过曝压掉色相） | 1.35 |
| `_Opacity` | 整体亮度倍率 | 1 |
| `_SizeScale` | 粒子尺寸倍率 | 1 |

## 交互说明

- **左上滑条**：拖动「溶解进度」时控制器检测到外部数值变化会采纳滑条位置（停在手动值或从该值继续往返），不会抢滑条。
- **空格**：溶解进度归零并重新自动播放波浪式溶解。
- **左键拖拽 / 滚轮**：环绕观察喷泉粒子群的立体消散。

## 一键重建

菜单 `ShaderGallery / 构建粒子溶解场景`，或命令行 `-executeMethod ShaderGallery.EditorTools.ParticleDissolveSceneBuilder.BuildAll`。

## 踩过的坑

1. **离线预览里粒子一颗都没有** — 编辑态 `cam.Render()` 不推进 ParticleSystem 模拟。加上固定随机种子 `randomSeed = 2026` 并调用 `ParticleSystem.Simulate(t, true, true)` 后，编辑态批处理能渲染出与 Play 相同的喷泉粒子群。
2. **粒子图案全部一样齐刷刷消失，或洞纹随飞行乱闪** — 一开始只用 `uv` 做噪声（每张公告板图案完全相同），又想用位置哈希区分粒子导致随运动闪动。改用粒子出生时就固定、生命周期内不再变化的 `startColor.a` 随机值当种子后，既“每颗不同”又“终生稳定”。注意必须关闭 `colorOverLifetime`，否则生命周期颜色模块会每帧改 alpha，种子又不稳定了。
3. **进度为 0 时粒子边缘仍有细小被裁缺口** — 直接拿 `noise - progress` 做 `clip` 时，progress = 0 处 `noise` 接近 0 的外圈像素会被误裁。把场值线性映射到 `(0.05, 0.95)` 区间、进度映射到 `0~1.1` 跨度后，数学上严格保证 0 点满保留、1 点全裁净。

## 后续可扩展

- 生命周期自动溶解（不打断粒子自然寿命）：把“年龄比例”也通过顶点流 `Custom1`（`ParticleSystemVertexStream.Custom1`）传进 UV2，让每颗粒子在接近生命末期自动开始自溶，无需全局进度
- 灰烬火星飞溅：在溶解中的粒子位置触发二级火星粒子系统，母粒子消失时子火星迸射
- 支持 Soft Particles（开启 `_CameraDepthTexture` 采样做软相交），让粒子贴近喷泉石盆处柔和淡出
