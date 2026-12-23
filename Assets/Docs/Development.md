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

1. 菜单 `ShaderGallery → 渲染 GIF 帧序列`（或命令行 `-executeMethod ShaderGallery.EditorTools.GifFrameRenderer.RenderAll`），把全部 28 个效果逐帧渲染到 `Logs/gif_frames/<SceneName>/frame_000.png ...`（只渲染第一/第二批分别用 `RenderPhase4` / `RenderPhase4Batch2`）
2. 用 ffmpeg 给每个效果片段叠加中英文名称角标后 `concat` 拼接，再调色板生成 GIF。中文需指定系统字体（Windows 示例 `'C\:/Windows/Fonts/msyh.ttc'`，冒号前加反斜杠转义）：

```bash
# 每个片段先 drawtext 角标（[0:v]...[v0]），再用 concat=n=28:v=1:a=0 拼接，最后 palettegen/paletteuse
ffmpeg -y -framerate 12 -i Logs/gif_frames/Hologram/frame_%03d.png ... \
  -filter_complex "[0:v]drawtext=fontfile='C\:/Windows/Fonts/msyh.ttc':text='全息投影  Hologram':box=1:boxcolor=black@0.55:boxborderw=8:x=16:y=16[v0];...;[v0][v1]...concat=n=28:v=1:a=0,split[s0][s1];[s0]palettegen=max_colors=200:stats_mode=diff[p];[s1][p]paletteuse=dither=bayer:bayer_scale=4:diff_mode=rectangle" \
  -loop 0 Screenshots/ShaderGallery_Demo.gif
```

## 一键构建并校验第四阶段

命令行一条 `-executeMethod` 跑完「构建第四阶段全部场景（含更新后的 ScreenFX）→ 渲染新预览与 ScreenFX 预览 → 复原干净默认材质 → 同步 Resources 缩略图与 ESC 返回组件 → 渲染主展厅预览图 → 跑 `GalleryVerify`」：

```powershell
Unity.exe -batchmode -quit -projectPath <项目路径> `
  -executeMethod ShaderGallery.EditorTools.Phase4SceneBuilder.BuildRenderAndVerify -logFile Logs/phase4_build.log
```

## 一键构建并校验第四阶段第二批（9 个效果）

```powershell
Unity.exe -batchmode -quit -projectPath <项目路径> `
  -executeMethod ShaderGallery.EditorTools.Phase4Batch2Builder.BuildRenderAndVerify -logFile Logs/phase4_b2.log
```

> 构建器会确保 `PC_Renderer.asset` 挂有 `DecalRendererFeature`（ScreenSpace），并把法阵贴图与精灵贴图等生成到 `Assets/Textures/`；涂鸦与刮刮乐的画布使用可 CPU 读写的 `.asset` Texture2D。
>
> 注意：`GifFrameRenderer.RenderAll` 离线姿态写入会让部分旧控制器（`SkillRange` 等带 `OnValidate` 写材质的控制器）在 Unity 退出时把进度值保存回 `.mat`；跑完 GIF 帧渲染后请检查 `git status`，把非预期的 `.mat` 瞬时值改动 `git checkout --` 还原（或最后再跑一次干净构建复原材质）。

## URP 手写 Shader 易踩坑清单

- **同材质多 Pass 不能用两个相同的 `UniversalForward`**：URP 对同一 ShaderTagId 只绘制一次。需要同时画两个前向 Pass（如描边 + 卡渲、外壁 + 内壁）时，第二个 Pass 写 `"LightMode" = "SRPDefaultUnlit"`（URP 默认绘制列表包含它）。
- **裁剪效果要同步写阴影与深度裁剪**：只 `clip` 颜色 Pass 会导致“模型削掉了但地上完整影子/深度还在”。`ShadowCaster` 与 `DepthOnly` 也调用同一个裁剪判断函数（可用 SubShader 内 `HLSLINCLUDE` 共享函数与 `CBUFFER`，顺便满足 SRP Batcher 的 CBUFFER 布局一致要求）。
- **全屏 Quad 采样 `_CameraOpaqueTexture` 注意 UV 翻转**：顶点直接写裁剪空间时，渲染到 RenderTexture（`_ProjectionParams.x < 0`）要翻转采样 UV；需要 `PC_RPAsset` 开启 Opaque Texture。
- **离线批处理渲染要显式推进 `_Time` 与控制器姿态**：`cam.Render()` 在编辑模式下不会自动按播放时间推进 `_Time`，也不执行 `Start/Awake`。预览或 GIF 渲染用 `Shader.SetGlobalVector("_Time", ...)` 并调用各 Controller 的 `SetProgress` / `SetStrike` / `SetOrbitTime` 等确定性方法。
- **画电弧/曲线光晕用点到线段距离（Segment SDF）**：不要用 `abs(uv.x - f(uv.y))` 水平距离近似曲线光晕，陡坡段会出现梳齿状横向条纹。
- **HLSL 浮点字面量不要带 C# 的 `f` 后缀**：HLSL 里写 `0.5` / `1.0`，写 `0.5f` 会直接报 `unexpected token 'f'`；批处理检查不仅看 C# 报错，还要 `grep -a "Shader error"` 查日志。
- **URP DecalProjector 坐标约定**：内部预乘 `Euler(-90,0,0)`，GameObject 旋转应写 `Euler(90, yaw, 0)`；`size` 的 X、Y 分量是地面宽深、Z 分量是竖直高度裁剪跨度；`pivot` 设零避免固定偏移错位。
- **粒子离线渲染用 `ParticleSystem.Simulate(t, true, true)` 固定随机种子**：编辑态 `cam.Render()` 不模拟粒子；粒子随机差异可用出生时固定不变的顶点色 `Color.a` 做种子（同时关闭 `colorOverLifetime`）。

## 命名规范

- Shader：`PascalCase.shader`
- 材质：`PascalCase.mat`
- 文档：`PascalCase.md`
- 场景：`PascalCase.unity`

## 提交规范

- 提交信息使用中文
- 一次提交只做一件事（新增一个效果 / 修一个 Bug）
- 提交作者统一为 KervenGame <22899493+KervenGame@users.noreply.github.com>（仓库本地 `git config` 配置，不使用全局用户配置）
