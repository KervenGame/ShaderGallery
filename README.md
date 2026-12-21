# ShaderGallery

| 全息投影 | 能量球 | 溶解 | 卡通水面 |
| --- | --- | --- | --- |
| ![全息投影](Screenshots/Hologram_Preview.png) | ![能量球](Screenshots/EnergyOrb_Preview.png) | ![溶解](Screenshots/Dissolve_Preview.png) | ![卡通水面](Screenshots/ToonWater_Preview.png) |

基于 Unity URP + ShaderGraph 的可交互式特效展示库。每个效果做成独立展台，支持运行时调参，并附带实现原理说明。

## 技术栈

- Unity 6000.0.46f1（Unity 6 LTS）
- Universal Render Pipeline (URP)
- ShaderGraph + 手写 HLSL（复杂效果走 HLSL，便于阅读与调优）

## 项目结构

```
ShaderGallery/
├── Assets/
│   ├── Shaders/           # ShaderGraph 源文件
│   ├── Materials/         # 各效果对应材质
│   ├── Demo/
│   │   └── Scenes/        # 展示场景
│   ├── Scripts/
│   │   ├── ParameterPanel # 运行时调参 UI
│   │   └── CameraOrbit    # 展台相机控制
│   └── Docs/              # 每个效果的原理说明
├── Screenshots/           # 效果 GIF / 截图
├── ProjectSettings/       # Unity 项目设置
└── README.md
```

## 效果清单（规划中）

### 第一阶段 · 基础
- [x] 全息投影（Hologram）
- [x] 能量球 / Loading 水球
- [x] 溶解效果（Dissolve）
- [x] 卡通水面（ToonWater）

### 第二阶段 · 进阶
- [ ] 屏幕后处理：模糊 / 扭曲 / 热浪
- [ ] 技能范围指示圈
- [ ] 流光材质（Flow Map）
- [ ] 传送门效果
- [ ] 冰冻 / 石化渐变材质

### 第三阶段 · 高级
- [ ] 体积光 / God Rays
- [ ] 屏幕空间折射
- [ ] 描边 + 卡渲风格化渲染
- [ ] 自定义光照模型

## 每个效果的交付标准

1. ShaderGraph 源文件（节点图整洁、有注释分组）
2. 可调参数暴露（Inspector 中可调强度 / 颜色 / 速度）
3. 运行时调参面板（UI 滑条实时调节）
4. 原理文档（半页 Markdown：技术点 + 连线思路）

## 开发计划

- 第 1-2 周：搭项目骨架 + 完成第一阶段 4 个效果
- 第 3-6 周：第二阶段，每周 2 个效果
- 第 7-10 周：第三阶段 + 主展厅整合 + README 打磨
- 第 11 周：录 GIF、写博客、开源发布

## 参考

- [林新发：Unity ShaderGraph 使用教程与各种特效案例](https://linxinfa.blog.csdn.net/article/details/108049048)






