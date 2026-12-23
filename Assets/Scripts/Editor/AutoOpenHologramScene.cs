using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ShaderGallery.EditorTools
{
    /// <summary>
    /// 打开工程时的场景入口。
    /// 首次打开工程会进入主展厅（之后不再自动切换，避免打断你的工作）。
    /// 想切到别的场景请用 ShaderGallery 菜单，或直接双击场景文件。
    /// </summary>
    [InitializeOnLoad]
    public static class AutoOpenHologramScene
    {
        private const string DefaultScene = "Assets/Demo/Scenes/Gallery.unity";
        private const string AutoOpenedKey = "ShaderGallery.AutoOpenedScene";

        static AutoOpenHologramScene()
        {
            if (EditorPrefs.GetBool(AutoOpenedKey, false))
            {
                return;
            }

            EditorApplication.delayCall += TryOpenFirstTime;
        }

        private static void TryOpenFirstTime()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                return;
            }

            // 已经有场景打开（用户自己双击的），不打断
            var active = SceneManager.GetActiveScene();
            if (!string.IsNullOrEmpty(active.path))
            {
                EditorPrefs.SetBool(AutoOpenedKey, true);
                return;
            }

            if (!File.Exists(DefaultScene))
            {
                return;
            }

            EditorPrefs.SetBool(AutoOpenedKey, true);
            EditorSceneManager.OpenScene(DefaultScene, OpenSceneMode.Single);
            Debug.Log("[AutoOpenHologramScene] 首次打开工程，已进入主展厅");
        }

        [MenuItem("ShaderGallery/打开主展厅", false, -10)]
        public static void OpenGalleryFromMenu() => OpenSceneSafe("Assets/Demo/Scenes/Gallery.unity");

        [MenuItem("ShaderGallery/打开全息投影演示场景", false, 0)]
        public static void OpenFromMenu() => OpenSceneSafe("Assets/Demo/Scenes/Hologram.unity");

        [MenuItem("ShaderGallery/打开能量球演示场景", false, 1)]
        public static void OpenEnergyOrbFromMenu() => OpenSceneSafe("Assets/Demo/Scenes/EnergyOrb.unity");

        [MenuItem("ShaderGallery/打开溶解演示场景", false, 2)]
        public static void OpenDissolveFromMenu() => OpenSceneSafe("Assets/Demo/Scenes/Dissolve.unity");

        [MenuItem("ShaderGallery/打开卡通水面演示场景", false, 3)]
        public static void OpenToonWaterFromMenu() => OpenSceneSafe("Assets/Demo/Scenes/ToonWater.unity");

        [MenuItem("ShaderGallery/打开屏幕后处理演示场景", false, 4)]
        public static void OpenScreenFXFromMenu() => OpenSceneSafe("Assets/Demo/Scenes/ScreenFX.unity");

        [MenuItem("ShaderGallery/打开技能范围指示圈演示场景", false, 5)]
        public static void OpenSkillRangeFromMenu() => OpenSceneSafe("Assets/Demo/Scenes/SkillRange.unity");

        [MenuItem("ShaderGallery/打开流光材质演示场景", false, 6)]
        public static void OpenFlowMapFromMenu() => OpenSceneSafe("Assets/Demo/Scenes/FlowMap.unity");

        [MenuItem("ShaderGallery/打开传送门演示场景", false, 7)]
        public static void OpenPortalFromMenu() => OpenSceneSafe("Assets/Demo/Scenes/Portal.unity");

        [MenuItem("ShaderGallery/打开冰冻石化演示场景", false, 8)]
        public static void OpenFreezeFromMenu() => OpenSceneSafe("Assets/Demo/Scenes/Freeze.unity");

        [MenuItem("ShaderGallery/打开体积光演示场景", false, 9)]
        public static void OpenVolumetricLightFromMenu() => OpenSceneSafe("Assets/Demo/Scenes/VolumetricLight.unity");

        [MenuItem("ShaderGallery/打开屏幕空间折射演示场景", false, 10)]
        public static void OpenScreenRefractionFromMenu() => OpenSceneSafe("Assets/Demo/Scenes/ScreenRefraction.unity");

        [MenuItem("ShaderGallery/打开描边卡渲演示场景", false, 11)]
        public static void OpenToonCelFromMenu() => OpenSceneSafe("Assets/Demo/Scenes/ToonCel.unity");

        [MenuItem("ShaderGallery/打开自定义光照演示场景", false, 12)]
        public static void OpenCustomLightingFromMenu() => OpenSceneSafe("Assets/Demo/Scenes/CustomLighting.unity");

        [MenuItem("ShaderGallery/打开局部溶解演示场景", false, 13)]
        public static void OpenProximityDissolveFromMenu() => OpenSceneSafe("Assets/Demo/Scenes/ProximityDissolve.unity");

        [MenuItem("ShaderGallery/打开模型裁切演示场景", false, 14)]
        public static void OpenModelSliceFromMenu() => OpenSceneSafe("Assets/Demo/Scenes/ModelSlice.unity");

        [MenuItem("ShaderGallery/打开积雪覆盖演示场景", false, 15)]
        public static void OpenSnowCoverFromMenu() => OpenSceneSafe("Assets/Demo/Scenes/SnowCover.unity");

        [MenuItem("ShaderGallery/打开无贴图火焰演示场景", false, 16)]
        public static void OpenFireFromMenu() => OpenSceneSafe("Assets/Demo/Scenes/Fire.unity");

        [MenuItem("ShaderGallery/打开无贴图闪电演示场景", false, 17)]
        public static void OpenLightningFromMenu() => OpenSceneSafe("Assets/Demo/Scenes/Lightning.unity");

        [MenuItem("ShaderGallery/打开Loading水球演示场景", false, 18)]
        public static void OpenLiquidLoadingFromMenu() => OpenSceneSafe("Assets/Demo/Scenes/LiquidLoading.unity");

        private static void OpenSceneSafe(string path)
        {
            if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
            }
        }
    }
}







