using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace ShaderGallery.EditorTools
{
    /// <summary>批量模式下渲染场景预览图，用于检查效果。</summary>
    public static class ScenePreviewRenderer
    {
        public static void RenderHologram() =>
            Render("Assets/Demo/Scenes/Hologram.unity", "Hologram_Preview.png", "Hologram");

        public static void RenderEnergyOrb() =>
            Render("Assets/Demo/Scenes/EnergyOrb.unity", "EnergyOrb_Preview.png", "EnergyOrb");

        /// <summary>主预览图：停在中途进度，突出烧灼边缘。</summary>
        public static void RenderDissolve() =>
            Render("Assets/Demo/Scenes/Dissolve.unity", "Dissolve_Preview.png", "Dissolve", 0.5f);

        /// <summary>卡通水面预览图。</summary>
        public static void RenderToonWater() =>
            Render("Assets/Demo/Scenes/ToonWater.unity", "ToonWater_Preview.png", "ToonWater");

        /// <summary>渲染溶解过程的多个进度，拼成一张对照图。</summary>
        public static void RenderDissolveSequence()
        {
            const string scenePath = "Assets/Demo/Scenes/Dissolve.unity";
            EditorSceneManager.OpenScene(scenePath);

            var controller = Object.FindAnyObjectByType<ShaderGallery.Dissolve.DissolveController>();
            if (controller == null)
            {
                Debug.LogError("[ScenePreviewRenderer] 场景中没有 DissolveController");
                return;
            }

            controller.enabled = false; // 关掉自动播放，手动控制进度
            controller.ApplyHeightBounds(); // 按包围盒重算世界高度范围

            var cam = Camera.main;
            if (cam == null)
            {
                Debug.LogError("[ScenePreviewRenderer] 未找到主相机");
                return;
            }

            const int width = 480;
            const int height = 300;
            float[] thresholds = { 0f, 0.25f, 0.5f, 0.75f, 0.92f };

            var rt = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
            rt.Create();
            cam.targetTexture = rt;

            var sheet = new Texture2D(width * thresholds.Length, height, TextureFormat.RGB24, false);

            for (int i = 0; i < thresholds.Length; i++)
            {
                controller.SetThreshold(thresholds[i]);
                for (int f = 0; f < 4; f++)
                {
                    cam.Render();
                }

                RenderTexture.active = rt;
                var tex = new Texture2D(width, height, TextureFormat.RGB24, false);
                tex.ReadPixels(new Rect(0, 0, width, height), 0, 0);
                tex.Apply();
                RenderTexture.active = null;

                sheet.SetPixels(i * width, 0, width, height, tex.GetPixels());
                Object.DestroyImmediate(tex);
            }

            sheet.Apply();

            var outDir = Path.Combine(Application.dataPath, "../Screenshots");
            Directory.CreateDirectory(outDir);
            var outPath = Path.Combine(outDir, "Dissolve_Sequence.png");
            File.WriteAllBytes(outPath, sheet.EncodeToPNG());

            Object.DestroyImmediate(sheet);
            cam.targetTexture = null;
            rt.Release();

            controller.SetThreshold(0f);
            Debug.Log("[ScenePreviewRenderer] 溶解过程对照图已输出: " + outPath);
        }

        private static void Render(string scenePath, string fileName, string label, float dissolveThreshold = -1f)
        {
            EditorSceneManager.OpenScene(scenePath);

            // 溶解类效果需要在打开场景后再设定进度
            if (dissolveThreshold >= 0f)
            {
                var controller = Object.FindAnyObjectByType<ShaderGallery.Dissolve.DissolveController>();
                if (controller != null)
                {
                    controller.enabled = false;
                    controller.ApplyHeightBounds();
                    controller.SetThreshold(dissolveThreshold);
                }
            }

            var cam = Camera.main;
            if (cam == null)
            {
                Debug.LogError("[ScenePreviewRenderer] 未找到主相机: " + scenePath);
                return;
            }

            const int width = 960;
            const int height = 600;
            var rt = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32)
            {
                antiAliasing = 4
            };
            rt.Create();

            cam.targetTexture = rt;

            // 动画类效果：多渲染几帧，让 _Time 推进到有代表性的相位
            for (int i = 0; i < 6; i++)
            {
                cam.Render();
            }

            RenderTexture.active = rt;
            var tex = new Texture2D(width, height, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, width, height), 0, 0);
            tex.Apply();
            RenderTexture.active = null;

            var outDir = Path.Combine(Application.dataPath, "../Screenshots");
            Directory.CreateDirectory(outDir);
            var outPath = Path.Combine(outDir, fileName);
            File.WriteAllBytes(outPath, tex.EncodeToPNG());
            Debug.Log("[ScenePreviewRenderer] " + label + " 预览图已输出: " + outPath);

            cam.targetTexture = null;
            rt.Release();
        }
    }
}







