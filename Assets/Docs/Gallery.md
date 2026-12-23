# 主展厅（Gallery Hub）

![主展厅](../../Screenshots/Gallery_Preview.png)

## 这是什么

把 28 个独立效果串成一个可交互入口的场景。目标是把"28 个 Demo"变成"1 个作品"。

## 功能

| 功能 | 说明 |
| --- | --- |
| 效果列表 | 左侧可滚动列表展示全部 28 张卡片，显示名称、英文名、技术标签 |
| 大图预览 | 右侧实时显示所选效果的截图与描述 |
| 点击进入 | 点卡片选中，点「进入演示  ▶」或按回车加载对应场景 |
| 数字键切换 | `1`–`9` 快速选中前 9 个效果 |
| 方向键选择 | `↑` / `↓` 逐个切换全部 28 个效果，左侧列表自动滚动保证选中卡片可见 |
| ESC 返回 | 进入演示后按 `ESC` 回到展厅 |
| 鼠标悬停 | 卡片高亮 |

## 实现要点

### 1. 纯代码 UI

展厅 UI 全部由 `GalleryHubUI` 在运行时生成，不依赖预制体。好处是：
- 版本管理干净（没有巨大的 `.prefab` 二进制差异）
- 改布局只需改代码
- 新增效果不用手工拖 UI

### 2. 缩略图走 Resources

`screenshots/*.png` 会被 `GalleryHubBuilder` 同步到 `Assets/Resources/GalleryPreviews/`，
运行时用 `Resources.Load<Texture2D>()` 读取。这样不用维护 `AssetDatabase` 引用，
换图只需重跑构建脚本。

### 3. 导航状态不进 PlayerPrefs

`GalleryNavigator` 挂 `DontDestroyOnLoad` 跨场景存活，是否"从展厅进入"存在实例字段里。
早期版本用 `PlayerPrefs` 记录，会残留到下一次启动，导致在编辑器里直接打开效果场景按 ESC 会莫名跳走。

### 4. 两个类不能同文件

Unity 只把**与文件同名的类**识别为脚本资产。`GalleryReturnOnEsc` 最初写在
`GalleryNavigator.cs` 里，结果场景里挂载的是失效引用（`m_Script` 指向本地 fileID），
在 Inspector 里显示为 "Missing (Mono Script)"。拆成独立文件后正常。

## 相关文件

| 文件 | 作用 |
| --- | --- |
| `Assets/Scripts/Gallery/GalleryCatalog.cs` | 28 个效果的元数据（名称、场景、缩略图、标签、描述）|
| `Assets/Scripts/Gallery/GalleryHubUI.cs` | 主展厅 UI 构建与交互 |
| `Assets/Scripts/Gallery/GalleryNavigator.cs` | 场景加载与返回 |
| `Assets/Scripts/Gallery/GalleryReturnOnEsc.cs` | 效果场景里的 ESC 返回组件 |
| `Assets/Scripts/Editor/GalleryHubBuilder.cs` | 一键构建：同步缩略图 + 生成场景 + 挂载返回组件 |
| `Assets/Scripts/Editor/GalleryPreviewRenderer.cs` | 渲染主展厅预览图（Overlay UI 需临时切 ScreenSpaceCamera）|
| `Assets/Scripts/Editor/GalleryVerify.cs` | 校验导航链路完整性 |

## 一键重建

菜单 `ShaderGallery / 构建主展厅`，或：

```powershell
Unity.exe -batchmode -quit -projectPath <项目路径> `
  -executeMethod ShaderGallery.EditorTools.GalleryHubBuilder.BuildAll
```

构建脚本会做三件事：
1. 把 `Screenshots/*_Preview.png` 同步到 `Assets/Resources/GalleryPreviews/`
2. 生成 `Assets/Demo/Scenes/Gallery.unity`（并提升为 Build Settings 第一项）
3. 给全部 28 个效果场景挂上 `GalleryReturnOnEsc`（幂等，重复执行不会叠加）

## 校验

```powershell
Unity.exe -batchmode -quit -projectPath <项目路径> `
  -executeMethod ShaderGallery.EditorTools.GalleryVerify.Run
```

检查项：目录项与场景/缩略图是否齐全、Build Settings 是否以展厅开头且包含全部场景、
展厅是否有导航器与 UI、28 个效果场景是否都挂上 ESC 返回组件。

## 新增效果的步骤

1. 在 `GalleryCatalog.Entries` 里加一项（名称、场景名、缩略图、标签、描述）
2. 用 `ScenePreviewRenderer` 渲染该效果的预览图到 `Screenshots/`
3. 重跑 `GalleryHubBuilder.BuildAll`

展厅会自动多出一张卡片，缩略图自动同步，ESC 返回组件自动挂上。



