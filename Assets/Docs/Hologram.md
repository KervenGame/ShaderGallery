# 全息投影（Hologram）实现规划

## 效果目标

角色 / 物体呈现半透明全息质感，带扫描线、边缘发光、轻微闪烁，适合用于科幻类游戏中的通讯投影、角色出场等场景。

## 核心技术点

1. 菲涅尔边缘光（Fresnel）：视角与法线夹角越大越亮，形成轮廓光
2. 扫描线：基于世界坐标 Y 轴的条纹噪声，随时间向上滚动
3. 噪声扰动：Simplex / Gradient Noise 对 UV 做偏移，增加不稳定感
4. 透明混合：URP Transparent 表面，关闭深度写入
5. 闪烁：基于 Time 的正弦或噪声控制整体亮度

## 参数暴露（Inspector 可调）

- _ScanSpeed：扫描线滚动速度
- _ScanIntensity：扫描线强度
- _FresnelPower：菲涅尔指数
- _FresnelColor：边缘光颜色
- _FlickerSpeed：闪烁频率
- _BaseColor：主体颜色

## 实现步骤

1. 在 Assets/Shaders 下新建 Unlit ShaderGraph（Transparent）
2. 连接 Fresnel Effect 节点 → Emission
3. 用 World Position Y + Time 生成扫描线，叠加到 Emission
4. Gradient Noise 扰动 UV / 亮度
5. 输出到 Base Color + Eission，Alpha 由整体强度控制
6. 材质保存到 Assets/Materials/Hologram.mat
7. 场景中放置角色模型，挂载材质，录制 GIF
