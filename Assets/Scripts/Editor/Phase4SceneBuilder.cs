using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace ShaderGallery.EditorTools
{
    /// <summary>
    /// 第四阶段批量编排：一键构建本批全部场景、渲染预览图、复原干净材质、
    /// 同步主展厅缩略图与 ESC 返回组件、渲染主展厅预览并执行导航校验。
    /// </summary>
    public static class Phase4SceneBuilder
    {
        [MenuItem("ShaderGallery/构建第四阶段全部场景", false, 50)]
        public static void BuildAllScenes()
        {
            ProximityDissolveSceneBuilder.BuildAll();
            ModelSliceSceneBuilder.BuildAll();
            SnowCoverSceneBuilder.BuildAll();
            FireSceneBuilder.BuildAll();
            LightningSceneBuilder.BuildAll();
            LiquidLoadingSceneBuilder.BuildAll();
            ScreenFXSceneBuilder.BuildAll();
            EnsureGalleryFirstInBuildSettings();
            AssetDatabase.SaveAssets();
            Debug.Log("[Phase4SceneBuilder] 第四阶段场景（含更新后的 ScreenFX）全部构建完成");
        }

        [MenuItem("ShaderGallery/渲染第四阶段预览图", false, 51)]
        public static void RenderPreviews()
        {
            ScenePreviewRenderer.RenderPhase4Batch1();
            ScenePreviewRenderer.RenderScreenFX();
        }

        /// <summary>命令行 -executeMethod 专用：一次完成构建、预览、展厅同步与校验。</summary>
        public static void BuildRenderAndVerify()
        {
            // 1. 先构建一遍，保证所有场景存在
            BuildAllScenes();

            // 2. 渲染新效果与更新后 ScreenFX 的预览图（过程中会改动内存里的材质进度）
            RenderPreviews();

            // 3. 再构建一遍场景与材质，把预览用的临时进度重置回干净的默认参数
            BuildAllScenes();

            // 4. 同步预览图到 Resources 并给所有目录内场景挂 ESC 返回组件
            GalleryHubBuilder.BuildAll();

            // 5. 渲染更新后的主展厅预览图（此时左侧已是 19 张卡片）
            GalleryPreviewRenderer.Render();

            AssetDatabase.SaveAssets();

            // 6. 校验目录、Build Settings、展厅组件与全部效果场景的 ESC 返回组件
            GalleryVerify.Run();

            EditorSceneManager.OpenScene("Assets/Demo/Scenes/Gallery.unity", OpenSceneMode.Single);
            Debug.Log("[Phase4SceneBuilder] BuildRenderAndVerify 全部完成");
        }

        /// <summary>命令行专用：重渲双 Pass 修复后的预览与 GIF 帧、复原默认材质、同步缩略图并校验。</summary>
        public static void RenderLegacyPassFixAndVerify()
        {
            ScenePreviewRenderer.RenderDissolveAndEnergyOrbPreviews();
            GifFrameRenderer.RenderDissolveAndEnergyOrbFrames();

            // 预览阶段改动过内存材质进度，这里复原为构建器默认参数
            DissolveSceneBuilder.BuildMaterial();
            EnergyOrbSceneBuilder.BuildMaterial();
            AssetDatabase.SaveAssets();

            GalleryHubBuilder.BuildAll();
            GalleryVerify.Run();

            EditorSceneManager.OpenScene("Assets/Demo/Scenes/Gallery.unity", OpenSceneMode.Single);
            Debug.Log("[Phase4SceneBuilder] RenderLegacyPassFixAndVerify 完成");
        }

        private static void EnsureGalleryFirstInBuildSettings()
        {
            const string galleryPath = "Assets/Demo/Scenes/Gallery.unity";
            var existing = EditorBuildSettings.scenes;
            if (existing.Length > 0 && existing[0].path == galleryPath)
            {
                return;
            }

            var list = new System.Collections.Generic.List<EditorBuildSettingsScene>
            {
                new EditorBuildSettingsScene(galleryPath, true)
            };
            foreach (var s in existing)
            {
                if (s.path != galleryPath) list.Add(s);
            }
            EditorBuildSettings.scenes = list.ToArray();
        }
    }
}
