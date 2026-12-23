using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace ShaderGallery.EditorTools
{
    /// <summary>校验主展厅与目录中全部效果场景的导航链路完整性。</summary>
    public static class GalleryVerify
    {
        public static void Run()
        {
            int fail = 0;

            // 1. 目录项与场景/缩略图
            foreach (var e in ShaderGallery.Gallery.GalleryCatalog.Entries)
            {
                string scene = "Assets/Demo/Scenes/" + e.SceneName + ".unity";
                if (!File.Exists(scene))
                {
                    Debug.LogError("[Verify] 场景缺失: " + scene);
                    fail++;
                }

                string thumb = "Assets/Resources/" + e.Thumbnail + ".png";
                if (!File.Exists(thumb))
                {
                    Debug.LogError("[Verify] 缩略图缺失: " + thumb);
                    fail++;
                }
            }
            Debug.Log("[Verify] 目录项=" + ShaderGallery.Gallery.GalleryCatalog.Entries.Length);

            // 2. 构建列表：展厅第一，13 个效果全部在列
            var scenes = EditorBuildSettings.scenes;
            Debug.Log("[Verify] BuildSettings 数量=" + scenes.Length + " 第一项=" + (scenes.Length > 0 ? scenes[0].path : "空"));

            var set = new HashSet<string>();
            foreach (var s in scenes)
            {
                set.Add(s.path);
                if (!s.enabled)
                {
                    Debug.LogWarning("[Verify] 场景未启用: " + s.path);
                }
                if (!File.Exists(s.path))
                {
                    Debug.LogError("[Verify] BuildSettings 中的场景不存在: " + s.path);
                    fail++;
                }
            }

            if (scenes.Length == 0 || scenes[0].path != "Assets/Demo/Scenes/Gallery.unity")
            {
                Debug.LogError("[Verify] 主展厅不是 BuildSettings 第一项");
                fail++;
            }

            foreach (var e in ShaderGallery.Gallery.GalleryCatalog.Entries)
            {
                string scene = "Assets/Demo/Scenes/" + e.SceneName + ".unity";
                if (!set.Contains(scene))
                {
                    Debug.LogError("[Verify] 场景不在 BuildSettings: " + scene);
                    fail++;
                }
            }

            // 3. 展厅场景组件
            var hubScene = EditorSceneManager.OpenScene("Assets/Demo/Scenes/Gallery.unity");
            bool hasNavigator = false, hasUi = false;
            foreach (var go in hubScene.GetRootGameObjects())
            {
                if (go.GetComponent<ShaderGallery.Gallery.GalleryNavigator>() != null) hasNavigator = true;
                if (go.GetComponent<ShaderGallery.Gallery.GalleryHubUI>() != null) hasUi = true;
            }
            Debug.Log("[Verify] Gallery: Navigator=" + hasNavigator + " HubUI=" + hasUi);
            if (!hasNavigator || !hasUi) fail++;

            // 4. 每个效果场景都要有 ESC 返回组件
            foreach (var e in ShaderGallery.Gallery.GalleryCatalog.Entries)
            {
                string path = "Assets/Demo/Scenes/" + e.SceneName + ".unity";
                var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);

                bool found = false;
                foreach (var go in scene.GetRootGameObjects())
                {
                    if (go.GetComponentInChildren<ShaderGallery.Gallery.GalleryReturnOnEsc>(true) != null)
                    {
                        found = true;
                        break;
                    }
                }

                if (!found)
                {
                    Debug.LogError("[Verify] 缺少 ESC 返回组件: " + e.EnglishName);
                    fail++;
                }
            }
            Debug.Log("[Verify] " + ShaderGallery.Gallery.GalleryCatalog.Entries.Length + " 个效果场景的 ESC 返回组件已核对");

            // 回到展厅
            EditorSceneManager.OpenScene("Assets/Demo/Scenes/Gallery.unity", OpenSceneMode.Single);

            Debug.Log("[Verify] 失败项=" + fail);
            Debug.Log("[Verify] DONE");
        }
    }
}



