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

        private static void Render(string scenePath, string fileName, string label)
        {
            EditorSceneManager.OpenScene(scenePath);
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



