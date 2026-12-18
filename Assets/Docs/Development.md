# ShaderGallery 开发指南

## 环境要求

- Unity 2022.3 LTS 或更高
- Universal Render Pipeline (URP) 包
- ShaderGraph 包（随 URP 自动依赖）

## 打开项目

1. 用 Unity Hub 打开本仓库根目录
2. 首次打开时 Unity 会生成 Library / ProjectSettings 等文件
3. 确认 Edit → Project Settings → Graphics 中当前渲染管线为 URP

## 新增一个特效的流程

1. 在 `Assets/Shaders/` 下新建 ShaderGraph（命名与效果一致，如 `Hologram.shadergraph`）
2. 在 `Assets/Materials/` 下创建对应材质（如 `Hologram.mat`）
3. 在 `Assets/Docs/` 下写实现规划文档（参考已有的四个示例）
4. 在 `Assets/Demo/Scenes/` 下搭建展示场景
5. 挂载 `MaterialParameterPanel` 暴露可调参数
6. 挂载 `CameraOrbitController` 提供环绕查看
7. 录制 GIF 放入 `Screenshots/`，更新 README

## 命名规范

- Shader：`PascalCase.shadergraph`
- 材质：`PascalCase.mat`
- 文档：`PascalCase.md`
- 场景：`PascalCase.unity`

## 提交规范

- 提交信息使用中文
- 一次提交只做一件事（新增一个效果 / 修一个 Bug）
- 提交作者统一为 hankangwen <hankangwen@qq.com>
