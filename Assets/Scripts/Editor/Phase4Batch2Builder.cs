using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace ShaderGallery.EditorTools
{
    /// <summary>
    /// 第四阶段第二批（9 个效果）批量编排：构建全部场景 → 渲染预览 → 复原默认资产 →
    /// 同步主展厅缩略图与 ESC 返回组件 → 渲染主展厅预览 → GalleryVerify 校验。
    /// </summary>
    public static class Phase4Batch2Builder
    {
        [MenuItem("ShaderGallery/构建第四阶段第二批场景", false, 52)]
        public static void BuildAllScenes()
        {
            DecalMagicCircleSceneBuilder.BuildAll();
            ModelGraffitiSceneBuilder.BuildAll();
            ScratchCardSceneBuilder.BuildAll();
            BulletTrailSceneBuilder.BuildAll();
            ParticleDissolveSceneBuilder.BuildAll();
            SpriteOutline2DSceneBuilder.BuildAll();
            UITransitionSceneBuilder.BuildAll();
            MetalIceSceneBuilder.BuildAll();
            FlagWaveSceneBuilder.BuildAll();
            EnsureGalleryFirstInBuildSettings();
            AssetDatabase.SaveAssets();
            Debug.Log("[Phase4Batch2Builder] 第二批 9 个场景全部构建完成");
        }

        [MenuItem("ShaderGallery/渲染第四阶段第二批预览图", false, 53)]
        public static void RenderPreviews()
        {
            ScenePreviewRenderer.RenderPhase4Batch2();
        }

        /// <summary>命令行 -executeMethod 入口：一次完成构建、预览、主展厅同步与校验。</summary>
        public static void BuildRenderAndVerify()
        {
            BuildAllScenes();
            RenderPreviews();

            // 复原预览过程临时改动的材质/画布资产，再重挂所有目录项的 ESC 与缩略图
            BuildAllScenes();
            GalleryHubBuilder.BuildAll();
            GalleryPreviewRenderer.Render();
            AssetDatabase.SaveAssets();

            GalleryVerify.Run();
            EditorSceneManager.OpenScene("Assets/Demo/Scenes/Gallery.unity", OpenSceneMode.Single);
            Debug.Log("[Phase4Batch2Builder] BuildRenderAndVerify 完成");
        }

        private static void EnsureGalleryFirstInBuildSettings()
        {
            const string galleryPath = "Assets/Demo/Scenes/Gallery.unity";
            var existing = EditorBuildSettings.scenes;
            if (existing.Length > 0 && existing[0].path == galleryPath) return;

            var list = new List<EditorBuildSettingsScene> { new EditorBuildSettingsScene(galleryPath, true) };
            foreach (var s in existing)
            {
                if (s.path != galleryPath) list.Add(s);
            }
            EditorBuildSettings.scenes = list.ToArray();
        }
    }
}
