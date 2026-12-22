using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using ShaderGallery.Gallery;

namespace ShaderGallery.EditorTools
{
    /// <summary>
    /// 一键生成主展厅：把预览图导入 Resources，生成 Gallery 场景，并给 13 个效果场景挂上 ESC 返回组件。
    /// 菜单：ShaderGallery/构建主展厅
    /// </summary>
    public static class GalleryHubBuilder
    {
        private const string ScenePath = "Assets/Demo/Scenes/Gallery.unity";
        private const string ThumbDir = "Assets/Resources/GalleryPreviews";
        private const string ScreenshotDir = "Screenshots";

        public static void BuildAll()
        {
            SyncThumbnails();

            // 展厅场景一旦存在就不再重建：UI 是运行时生成的，
            // 改效果列表不需要动场景，重建只会产生无意义的 fileID churn
            if (!File.Exists(ScenePath))
            {
                BuildScene();
            }

            AttachReturnComponents();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[GalleryHubBuilder] 主展厅构建完成: " + ScenePath);
        }

        [MenuItem("ShaderGallery/构建主展厅", false, 20)]
        public static void BuildAllFromMenu()
        {
            BuildAll();
            if (EditorUtility.DisplayDialog("完成", "主展厅已生成，是否立即打开？", "打开", "稍后"))
            {
                EditorSceneManager.OpenScene(ScenePath);
            }
        }

        // ------------------------------------------------------------------
        // 1. 同步缩略图到 Resources
        // ------------------------------------------------------------------

        private static void SyncThumbnails()
        {
            Directory.CreateDirectory(ThumbDir);

            foreach (var entry in GalleryCatalog.Entries)
            {
                string fileName = Path.GetFileName(entry.Thumbnail) + ".png";
                string src = Path.Combine(ScreenshotDir, fileName);
                string dst = Path.Combine(ThumbDir, fileName);

                if (!File.Exists(src))
                {
                    Debug.LogWarning("[GalleryHubBuilder] 缺少预览图: " + src + "（先跑一次 ScenePreviewRenderer）");
                    continue;
                }

                bool needCopy = !File.Exists(dst) ||
                                File.GetLastWriteTimeUtc(src) > File.GetLastWriteTimeUtc(dst) ||
                                new FileInfo(src).Length != new FileInfo(dst).Length;

                if (needCopy)
                {
                    File.Copy(src, dst, true);
                    AssetDatabase.ImportAsset(dst, ImportAssetOptions.ForceUpdate);
                }

                ConfigureTexture(dst);
            }
        }

        private static void ConfigureTexture(string path)
        {
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null)
            {
                return;
            }

            bool dirty = false;

            if (importer.textureType != TextureImporterType.Default)
            {
                importer.textureType = TextureImporterType.Default;
                dirty = true;
            }

            if (importer.sRGBTexture != true)
            {
                importer.sRGBTexture = true;
                dirty = true;
            }

            if (importer.mipmapEnabled)
            {
                importer.mipmapEnabled = false;
                dirty = true;
            }

            if (importer.wrapMode != TextureWrapMode.Clamp)
            {
                importer.wrapMode = TextureWrapMode.Clamp;
                dirty = true;
            }

            if (dirty)
            {
                importer.SaveAndReimport();
            }
        }

        // ------------------------------------------------------------------
        // 2. 生成展厅场景
        // ------------------------------------------------------------------

        private static void BuildScene()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            RenderSettings.skybox = null;
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.05f, 0.06f, 0.08f);
            RenderSettings.fog = false;

            // 展厅是纯 UI，相机只负责清屏
            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            var cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.055f, 0.062f, 0.078f);
            cam.orthographic = true;
            cam.orthographicSize = 5f;
            cam.cullingMask = 0;
            camGo.AddComponent<AudioListener>();
            camGo.transform.position = new Vector3(0f, 0f, -10f);

            var camData = camGo.GetComponent<UniversalAdditionalCameraData>();
            if (camData == null)
            {
                camData = camGo.AddComponent<UniversalAdditionalCameraData>();
            }
            camData.renderPostProcessing = false;

            // 导航器（DontDestroyOnLoad，负责加载场景）
            var navGo = new GameObject("GalleryNavigator");
            navGo.AddComponent<GalleryNavigator>();

            // UI 根节点
            var uiGo = new GameObject("GalleryUI");
            uiGo.AddComponent<GalleryHubUI>();

            Directory.CreateDirectory(Path.GetDirectoryName(ScenePath));
            EditorSceneManager.SaveScene(scene, ScenePath);

            EnsureFirstInBuildSettings(ScenePath);
        }

        private static void EnsureFirstInBuildSettings(string scenePath)
        {
            var list = new System.Collections.Generic.List<EditorBuildSettingsScene>();
            list.Add(new EditorBuildSettingsScene(scenePath, true));

            foreach (var s in EditorBuildSettings.scenes)
            {
                if (s.path == scenePath)
                {
                    continue;
                }
                list.Add(s);
            }

            EditorBuildSettings.scenes = list.ToArray();
        }

        // ------------------------------------------------------------------
        // 3. 给 13 个效果场景挂 ESC 返回组件
        // ------------------------------------------------------------------

        private static void AttachReturnComponents()
        {
            var current = EditorSceneManager.GetActiveScene().path;

            foreach (var entry in GalleryCatalog.Entries)
            {
                string path = "Assets/Demo/Scenes/" + entry.SceneName + ".unity";
                if (!File.Exists(path))
                {
                    Debug.LogWarning("[GalleryHubBuilder] 场景不存在: " + path);
                    continue;
                }

                var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);

                // 检查是否已有可用的返回组件；有就不动，避免每次构建都改动场景文件
                bool alreadyValid = false;
                var staleObjects = new System.Collections.Generic.List<GameObject>();

                foreach (var go in scene.GetRootGameObjects())
                {
                    if (go.name != "GalleryReturn")
                    {
                        continue;
                    }

                    // 组件能取到说明脚本引用是有效的；取不到说明是早前留下的失效引用
                    if (go.GetComponent<GalleryReturnOnEsc>() != null)
                    {
                        alreadyValid = true;
                    }
                    else
                    {
                        staleObjects.Add(go);
                    }
                }

                if (alreadyValid && staleObjects.Count == 0)
                {
                    continue;
                }

                foreach (var go in staleObjects)
                {
                    Object.DestroyImmediate(go);
                }

                if (!alreadyValid)
                {
                    var holder = new GameObject("GalleryReturn");
                    holder.AddComponent<GalleryReturnOnEsc>();
                }

                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene, path);
                Debug.Log("[GalleryHubBuilder] 已修复 " + entry.EnglishName + " 场景的 ESC 返回组件");
            }

            // 回到展厅场景，避免停留在最后一个效果场景
            if (File.Exists(ScenePath))
            {
                EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            }
            else if (!string.IsNullOrEmpty(current))
            {
                EditorSceneManager.OpenScene(current, OpenSceneMode.Single);
            }
        }
    }
}






