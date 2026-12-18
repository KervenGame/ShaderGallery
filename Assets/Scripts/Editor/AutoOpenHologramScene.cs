using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ShaderGallery.EditorTools
{
    /// <summary>
    /// 打开工程时若当前是空白未命名场景，自动打开全息投影演示场景。
    /// </summary>
    [InitializeOnLoad]
    public static class AutoOpenHologramScene
    {
        private const string PrefKey = "ShaderGallery.AutoOpenedHologram";
        private const string ScenePath = "Assets/Demo/Scenes/Hologram.unity";

        static AutoOpenHologramScene()
        {
            if (EditorPrefs.GetBool(PrefKey, false))
            {
                return;
            }

            EditorApplication.delayCall += TryOpen;
        }

        private static void TryOpen()
        {
            // 进入播放模式后不允许再调用 OpenScene，直接跳过
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                return;
            }

            var active = SceneManager.GetActiveScene();

            // 用户已经打开了具体场景，不打断
            if (!string.IsNullOrEmpty(active.path))
            {
                EditorPrefs.SetBool(PrefKey, true);
                return;
            }

            if (!System.IO.File.Exists(ScenePath))
            {
                return;
            }

            // 当前是 Untitled 空场景：直接切到演示场景（不弹保存框）
            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            EditorPrefs.SetBool(PrefKey, true);
            Debug.Log("[AutoOpenHologramScene] 已自动打开全息投影演示场景");
        }

        [MenuItem("ShaderGallery/打开全息投影演示场景")]
        public static void OpenFromMenu()
        {
            OpenSceneSafe(ScenePath);
        }

        [MenuItem("ShaderGallery/打开能量球演示场景")]
        public static void OpenEnergyOrbFromMenu()
        {
            OpenSceneSafe("Assets/Demo/Scenes/EnergyOrb.unity");
        }

        private static void OpenSceneSafe(string path)
        {
            if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
            }
        }
    }
}


