# 卡通水面实现规划

## 效果目标

风格化卡通水面，顶点做波浪起伏，表面带流动纹理与边缘泡沫，适合用于卡通渲染场景、休闲游戏水面等。

## 核心技术点

1. 顶点波浪：多层 Gerstner 波或正弦波叠加
2. 流动 UV：两张水纹理以不同速度、不同方向滚动混合
3. 边缘泡沫：深度纹理对比或 Fresnel 判断岸线，输出白色泡沫
4. 卡通色阶：将光照 / 高光量化为 2-3 档，形成赛璐璐感
5. URP Lit / Unlit 均可，视是否需要真实光照

## 参数暴露

- _WaveSpeed：波浪速度
- _WaveHeight：波浪幅度
- _FlowSpeed1 / _FlowSpeed2：两层水纹流速
- _FoamColor：泡沫颜色
- _FoamWidth：泡沫宽度
- _WaterColor1 / _WaterColor2：水面双色

## 实现步骤

1. 新建 Lit ShaderGraph（Opaque 或 Transparent 视需求）
2. 顶点阶段叠加 2-3 层正弦波
3. 片元阶段两张噪声 / 水纹以不同速度滚动，Lerp 混合
4. Fresnel 或深度差判断边缘，输出泡沫色
5. 高光做 Step 量化，形成卡通光斑
6. 材质保存到 Assets/Materials/ToonWater.mat
