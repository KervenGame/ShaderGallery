using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace ShaderGallery.EditorTools
{
    /// <summary>批量模式下渲染全息投影场景预览图，用于检查效果。</summary>
    public static class HologramPreviewRenderer
    {
        public static void RenderPreview()
        {
            EditorSceneManager.OpenScene("Assets/Demo/Scenes/Hologram.unity");
            var cam = Camera.main;
            if (cam == null)
            {
                Debug.LogError("未找到主相机");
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
            cam.Render();

            RenderTexture.active = rt;
            var tex = new Texture2D(width, height, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, width, height), 0, 0);
            tex.Apply();
            RenderTexture.active = null;

            var outDir = Path.Combine(Application.dataPath, "../Screenshots");
            Directory.CreateDirectory(outDir);
            var outPath = Path.Combine(outDir, "Hologram_Preview.png");
            File.WriteAllBytes(outPath, tex.EncodeToPNG());
            Debug.Log("[HologramPreviewRenderer] 预览图已输出: " + outPath);

            cam.targetTexture = null;
            rt.Release();
        }
    }
}
