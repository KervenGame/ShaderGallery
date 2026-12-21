# ShaderGallery

| 全息投影 | 能量球 | 溶解 | 卡通水面 |
| --- | --- | --- | --- |
| ![全息投影](Screenshots/Hologram_Preview.png) | ![能量球](Screenshots/EnergyOrb_Preview.png) | ![溶解](Screenshots/Dissolve_Preview.png) | ![卡通水面](Screenshots/ToonWater_Preview.png) |

基于 Unity URP 的手写 HLSL 特效展示库。每个效果做成独立展台，支持编辑模式与运行时实时调参，并附带实现原理文档、踩坑记录和一键重建脚本。

## 技术栈

- Unity 6000.0.46f1（Unity 6 LTS）
- Universal Render Pipeline 17.0.1
- 手写 HLSL（URP ShaderLab + HLSL，复杂效果直接写 Shader，便于阅读与调优）
- UGUI 运行时调参面板（`RuntimeParameterUI` 自动生成）

## 效果一览

| 效果 | 场景 | 核心技术 | 文档 |
| --- | --- | --- | --- |
| 全息投影 Hologram | `Assets/Demo/Scenes/Hologram.unity` | 菲涅尔边缘光 + 扫描线 + 流动噪声 + 闪烁，叠加混合 | [Hologram.md](Assets/Docs/Hologram.md) |
| 能量球 EnergyOrb | `Assets/Demo/Scenes/EnergyOrb.unity` | 双 Pass 加法混合、顶点正弦波、流动噪声、脉冲、Bloom | [EnergyOrb.md](Assets/Docs/EnergyOrb.md) |
| 溶解 Dissolve | `Assets/Demo/Scenes/Dissolve.unity` | 双 Pass 裁剪（外壁 PBR + 烧穿内壁）、3D 值噪声 + 世界高度渐变、烧灼边缘 | [Dissolve.md](Assets/Docs/Dissolve.md) |
| 卡通水面 ToonWater | `Assets/Demo/Scenes/ToonWater.unity` | 顶点波浪 + 解析法线、深度差岸线泡沫、三档卡通色阶、量化高光 | [ToonWater.md](Assets/Docs/ToonWater.md) |

每个效果在 `Assets/Shaders/` 下有同名 `.shader`，在 `Assets/Materials/` 下有同名 `.mat`，实现细节与完整参数表见各自文档。

## 快速开始

1. 用 Unity Hub 打开本仓库根目录（Unity 6000.0.46f1）
2. 通过菜单 `ShaderGallery → 打开xx演示场景` 切换效果（首次打开工程会自动进入全息投影场景）
3. 点 Play：左上角自动生成调参滑条；鼠标拖拽旋转视角、滚轮缩放
   - 溶解场景：按空格立即重播；取消 `DissolveController.autoPlay` 后可手动拖进度
   - 卡通水面：波浪、水纹、泡沫与高光均随时间流动
4. 不点 Play 也可以选中场景主体物体，在 `MaterialParameterPanel` 中拖动数值实时预览

## 效果清单

### 第一阶段 · 基础（已完成）
- [x] 全息投影（Hologram）
- [x] 能量球 / Loading 水球（EnergyOrb）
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

1. 手写 HLSL Shader（`Properties` 中文分组，核心算法带注释）
2. 材质与演示场景，配套一键重建脚本（菜单 `ShaderGallery / 构建xx场景`，也支持 `-executeMethod` 命令行调用）
3. 可调参数暴露（Inspector 与材质资产均可调）
4. 运行时调参面板（Play 后滑条实时调节，内容超出屏幕自动滚动）
5. 原理文档（效果目标、核心技术点、参数表、踩坑记录、后续扩展）
6. 预览图（`ScenePreviewRenderer` 离线渲染到 `Screenshots/`）

## 项目结构

```
ShaderGallery/
├── Assets/
│   ├── Shaders/               # 手写 HLSL Shader（每个效果一个）
│   ├── Materials/             # 效果材质与场景配色材质
│   ├── Meshes/                # 程序化生成并缓存的网格
│   ├── Demo/
│   │   └── Scenes/            # 演示场景（Hologram / EnergyOrb / Dissolve / ToonWater）
│   ├── Settings/              # URP 管线与 Volume 配置
│   ├── Scripts/
│   │   ├── CameraOrbit/       # 展台相机环绕控制
│   │   ├── ParameterPanel/    # 运行时调参 UI
│   │   ├── Hologram/          # 各效果专属脚本
│   │   ├── EnergyOrb/
│   │   ├── Dissolve/
│   │   └── Editor/            # 场景构建器、网格工厂、预览渲染、菜单
│   └── Docs/                  # 每个效果的原理文档
├── Screenshots/               # 效果预览图
├── ProjectSettings/           # Unity 项目设置
└── README.md
```

## 开发计划

- 第 1-2 周：搭项目骨架 + 完成第一阶段 4 个效果（已完成）
- 第 3-6 周：第二阶段，每周 2 个效果
- 第 7-10 周：第三阶段 + 主展厅整合 + README 打磨
- 第 11 周：录 GIF、写博客、开源发布

## 参考

- [林新发：Unity ShaderGraph 使用教程与各种特效案例](https://linxinfa.blog.csdn.net/article/details/108049048)
