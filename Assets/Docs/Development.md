# ShaderGallery 开发指南

## 环境要求

- Unity 6000.0.46f1（Unity 6 LTS）
- Universal Render Pipeline (URP) 17.0.1
- 手写 HLSL（URP ShaderLab + HLSL）

## 打开项目

1. 用 Unity Hub 打开本仓库根目录
2. 首次打开时 Unity 会生成 Library / ProjectSettings 等文件
3. 确认 Edit → Project Settings → Graphics 中当前渲染管线为 URP

## 新增一个特效的流程

1. 在 `Assets/Shaders/` 下新建手写 HLSL Shader（命名与效果一致，如 `Hologram.shader`）
2. 在 `Assets/Materials/` 下创建对应材质（如 `Hologram.mat`）
3. 在 `Assets/Docs/` 下写实现文档（效果目标、核心技术点、参数表、踩坑记录）
4. 在 `Assets/Scripts/Editor/` 下写场景构建器（参考 `HologramSceneBuilder.cs`），一键生成展示场景
5. 在 `Assets/Demo/Scenes/` 下生成展示场景，挂载 `MaterialParameterPanel` 暴露可调参数
6. 挂载 `CameraOrbitController` 提供环绕查看，并在 `AutoOpenHologramScene` 添加打开菜单
7. 在 `ScenePreviewRenderer` 添加预览渲染入口，输出 `Screenshots/<效果>_Preview.png`，更新 README

## 重新生成演示 GIF

1. 菜单 `ShaderGallery → 渲染 GIF 帧序列`（或命令行 `-executeMethod ShaderGallery.EditorTools.GifFrameRenderer.RenderAll`），逐帧输出到 `Logs/gif_frames/<效果名>/`
2. 每个效果单独合成 GIF 到 `Screenshots/Gifs/<效果名>.gif`：

```bash
for n in Hologram EnergyOrb Dissolve ToonWater ScreenFX SkillRange FlowMap Portal Freeze VolumetricLight ScreenRefraction ToonCel CustomLighting; do
  ffmpeg -framerate 12 -i "Logs/gif_frames/$n/frame_%03d.png" \
    -vf "split[s0][s1];[s0]palettegen=max_colors=180:stats_mode=diff[p];[s1][p]paletteuse=dither=bayer:bayer_scale=4:diff_mode=rectangle" \
    -loop 0 "Screenshots/Gifs/$n.gif"
done
```

3. 把各效果帧按 README 顺序拼成连续序列后，合成总览 GIF：

```bash
ffmpeg -framerate 12 -i seq_%04d.png \
  -vf "split[s0][s1];[s0]palettegen=max_colors=200:stats_mode=diff[p];[s1][p]paletteuse=dither=bayer:bayer_scale=4:diff_mode=rectangle" \
  -loop 0 Screenshots/ShaderGallery_Demo.gif
```

## 命名规范

- Shader：`PascalCase.shader`
- 材质：`PascalCase.mat`
- 文档：`PascalCase.md`
- 场景：`PascalCase.unity`

## 提交规范

- 提交信息使用中文
- 一次提交只做一件事（新增一个效果 / 修一个 Bug）
- 提交作者统一为 hankangwen <hankangwen@qq.com>
