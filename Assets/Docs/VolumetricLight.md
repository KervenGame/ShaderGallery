# 体积光（Volumetric Light / God Rays）

![预览](../../Screenshots/VolumetricLight_Preview.png)

## 效果目标

阳光穿过窗口与柱林，在空气中形成可见的光柱。用于教堂/遗迹氛围、室内场景、
过场镜头里的"神圣感"营造。

## 实现方式

**全屏光线步进（raymarch）+ 主光阴影采样**，挂在相机前的 Quad 上做后处理。

与 ScreenFX 一样采样 `_CameraOpaqueTexture`，但额外采样 `_CameraDepthTexture`
重建世界坐标，然后从相机沿视线步进，逐步采样主光阴影贴图。

- Shader：`Assets/Shaders/VolumetricLight.shader`
- 材质：`Assets/Materials/VolumetricLight.mat`
- 场景：`Assets/Demo/Scenes/VolumetricLight.unity`

## 核心算法

```
for i in steps:
    t          = (i + jitter) * stepSize
    samplePos  = camPos + rayDir * t
    shadow     = MainLightRealtimeShadow(samplePos)
    extinction += shadow * density * stepSize
shaped = smoothstep(floor, ..., extinction)
scatter = scatterColor * lightColor * shaped * phaseHG * intensity
result  = sceneColor + scatter
```

要点：

1. **深度重建世界坐标**：`SampleSceneDepth` + `ComputeWorldSpacePosition`，
   得到该像素对应表面位置，从而把步进限制在相机到表面之间
2. **Henyey-Greenstein 相位函数**：`g = 0.62`，视线越贴近光线方向散射越强，
   这是"迎着光看更亮"的物理依据
3. **高通去雾**：体积步进天然会给整屏蒙一层均匀雾（因为空气本身处处有点散射）。
   用 `saturate((extinction - _Floor) * _Contrast)` 减掉基线，只保留光柱部分
4. **Beer-Lambert 软上限**：`x / (1 + x)` 防止直视光源时数值爆炸
5. **抖动（jitter）**：每像素随机偏移起始步位置，把步进条带打散成细噪点；
   静态截图会看到颗粒，运行时配合 TAA/后处理不明显

## 参数

| 参数 | 说明 |
| --- | --- |
| `_RaySteps` | 步进次数（8–256），越高越平滑越慢 |
| `_MaxDistance` | 最大步进距离 |
| `_Density` | 介质密度，决定光柱浓淡 |
| `_ScatterIntensity` | 散射强度（整体亮度）|
| `_ScatterColor` | 散射颜色（偏暖黄更像阳光）|
| `_Anisotropy` | 前向散射强度，越大越"迎着光看更亮" |
| `_Floor` | 雾基线（高通阈值），越大背景越干净 |
| `_Contrast` | 光柱增益，越大边缘越锐利 |
| `_NoiseScale` / `_NoiseSpeed` / `_NoiseStrength` | 3D 噪声，让光柱内部有絮状流动 |
| `_HeightFalloff` / `_HeightBase` | 高度衰减，模拟地面附近尘埃更浓 |
| `_DistanceFade` | 距离衰减 |
| `_Jitter` | 抖动强度 |
| `_VolShadowBias` | 体积阴影偏置（沿光线方向推开采样点，抑制自阴影噪点）|

## 场景结构

```
VolumetricLight.unity
├── Sun                    (26° 俯角，从窗口外侧射入)
├── WindowWall             (终点墙 + 3 个竖窗，窗台/过梁)
├── WallLeft / WallRight   (挡杂光)
├── Ceiling
├── PillarForest           (6 根柱子，切割光柱)
├── Debris                 (地面碎块)
├── Ground
├── PostProcessVolume      (Bloom 0.22)
├── VolumetricLight        (全屏 Quad, 挂在相机下, MaterialParameterPanel)
└── Main Camera            (CameraOrbitController, 开启后处理)
```

## 踩坑记录

1. **主光方向反了** — 光从相机背后射向窗口墙，整个房间被照亮，
   体积雾均匀发光糊成一片。修正为 `Euler(26, 180, 0)`：从墙外射入、朝 -Z 略向下。

2. **`shadowNormalBias` 设太大** — 早期为压噪点把 `shadowNormalBias` 调到 2.0，
   导致 0.5 米厚的顶棚/墙体完全漏光，消光整屏饱和。0.15 才是合适的量级。

3. **抖动公式写错** — `(_Jitter * 2.0 - 1.0)` 在 `_Jitter = 0` 时等于 `-1`，
   相当于"关掉抖动反而全屏随机偏移"。正确写法是先算 `[−1,1]` 随机数再乘强度：
   `_Jitter * (hash * 2.0 - 1.0)`。

4. **体积内没有表面可做 normal bias** — 步进点位于空气中，常规的
   normal bias 无处着力，所以额外加了 `_VolShadowBias`：把采样点沿光线方向推开，
   并做两次采样平均，抑制自阴影噪点。

5. **均匀雾覆盖整屏** — 必须做高通（减去 `_Floor`）。直观理解：
   空气本身处处散射一点光，你看到的是"沿途所有被照亮段的总和"，
   不减基线的话光柱和背景的亮度差不足以形成对比。

## 一键重建

```powershell
Unity.exe -batchmode -quit -projectPath <项目路径> `
  -executeMethod ShaderGallery.EditorTools.VolumetricLightSceneBuilder.BuildAll
```

## 后续可扩展

- 加 TAA / 时间累积，抖动噪点可以更激进从而减少步进次数
- 支持点光源体积光（需要逐光源阴影）
- 加入体积阴影的体积雾（local volumetric fog volume），限制只在某个盒子里生效
- 光柱里加粒子（尘埃），视觉层次更丰富
