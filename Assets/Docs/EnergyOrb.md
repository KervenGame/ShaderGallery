# 能量球 / Loading 水球实现规划

## 效果目标

球体表面呈现流动液体感，顶点做正弦波动，表面带流动纹理与菲涅尔发光，适合用于 Loading 界面、技能充能、能量核心等场景。

## 核心技术点

1. 顶点位移：World Position / Object Position Y 叠加多层正弦波
2. 流动纹理：两张噪声图以不同速度、不同方向滚动后混合
3. 菲涅尔边缘光：增强球体轮廓
4. UV 扭曲：噪声扰动采样坐标，让纹理产生流动感
5. 透明混合 + 高光：URP Transparent，Specular 可选

## 参数暴露

- _WaveSpeed：波动速度
- _WaveHeight：波动幅度
- _FlowSpeed1 / _FlowSpeed2：两层噪声流速
- _FresnelPower：菲涅尔指数
- _FresnelColor：边缘光颜色
- _BaseColor：主体颜色

## 实现步骤

1. 新建 Unlit / Lit ShaderGraph（Transparent）
2. 顶点阶段：Position Y + sin(Time * Speed + Position.x * Freq) * Height
3. 片元阶段：两张 Gradient Noise 以不同速度滚动，Add 混合
4. 噪声扰动 UV 后采样主纹理
5. Fresnel 节点输出到 Emission
6. 材质保存到 Assets/Materials/EnergyOrb.mat
