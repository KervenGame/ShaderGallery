# 溶解效果（Dissolve）实现规划

## 效果目标

物体从下到上（或按噪声方向）逐渐消失，边缘带发光烧灼感，适合用于怪物死亡、传送消失、场景切换等场景。

## 核心技术点

1. 噪声阈值裁剪：Noise > Threshold 的部分保留，其余 discard / Alpha 0
2. 边缘发光：Noise 与 Threshold 差值小于一定范围时输出 Emission
3. 渐变控制：Threshold 随时间从 0 → 1（由脚本驱动）
4. 噪声选择：Gradient Noise / Simplex Noise，可叠加多层增加细节
5. URP Transparent + Alpha Clipping（视效果选择）

## 参数暴露

- _DissolveThreshold：溶解进度（0-1，脚本驱动）
- _EdgeWidth：边缘发光宽度
- _EdgeColor：边缘发光颜色
- _NoiseScale：噪声缩放
- _ScrollSpeed：噪声滚动速度

## 实现步骤

1. 新建 Unlit ShaderGraph（Transparent，开启 Alpha Clipping）
2. Gradient Noise 采样世界坐标
3. Noise - Threshold 输出 Alpha，小于 0 时裁剪
4. abs(Noise - Threshold) < EdgeWidth 区域输出 EdgeColor 到 Emission
5. 脚本控制 Threshold 随时间变化
6. 材质保存到 Assets/Materials/Dissolve.mat
