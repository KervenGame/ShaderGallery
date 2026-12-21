using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace ShaderGallery.EditorTools
{
    /// <summary>
    /// 批量渲染主展厅预览图。
    /// Overlay 模式的 UI 无法进入 RenderTexture，这里把 Canvas 临时切到 ScreenSpaceCamera，
    /// 用正交相机精确映射到 1920x1080（orthoSize = 540, aspect = 16:9）。
    /// </summary>
    public static class GalleryPreviewRenderer
    {
        public static void Render()
        {
            EditorSceneManager.OpenScene("Assets/Demo/Scenes/Gallery.unity");

            var hub = Object.FindAnyObjectByType<ShaderGallery.Gallery.GalleryHubUI>();
            if (hub == null)
            {
                Debug.LogError("[GalleryPreviewRenderer] 场景里没有 GalleryHubUI");
                return;
            }

            // 展厅 UI 在 Start 中构建；批量模式下 Start 不会自动调用
            var startMethod = typeof(ShaderGallery.Gallery.GalleryHubUI)
                .GetMethod("Start", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
            startMethod?.Invoke(hub, null);

            Canvas.ForceUpdateCanvases();

            var canvas = hub.GetComponentInChildren<Canvas>();
            var scaler = canvas != null ? canvas.GetComponent<CanvasScaler>() : null;
            if (canvas == null)
            {
                Debug.LogError("[GalleryPreviewRenderer] 找不到 Canvas");
                return;
            }

            const int width = 1920;
            const int height = 1080;

            var camGo = new GameObject("GalleryCaptureCamera");
            var cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.055f, 0.062f, 0.078f);
            cam.orthographic = true;
            cam.orthographicSize = height * 0.5f;
            cam.cullingMask = -1; // 包含 UI 层
            cam.nearClipPlane = 0.1f;
            cam.farClipPlane = 100f;
            camGo.transform.position = new Vector3(0f, 0f, -10f);

            var rt = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32);
            rt.Create();
            cam.targetTexture = rt;

            var originalMode = canvas.renderMode;
            var originalCamera = canvas.worldCamera;
            var originalPlane = canvas.planeDistance;

            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = cam;
            canvas.planeDistance = 5f;

            var originalScaleMode = CanvasScaler.ScaleMode.ConstantPixelSize;
            var originalScaleFactor = 1f;
            if (scaler != null)
            {
                originalScaleMode = scaler.uiScaleMode;
                originalScaleFactor = scaler.scaleFactor;
                scaler.uiScaleMode = CanvasScaler.ScaleMode.ConstantPixelSize;
                scaler.scaleFactor = 1f;
            }

            Canvas.ForceUpdateCanvases();
            LayoutRebuilder.ForceRebuildLayoutImmediate((RectTransform)canvas.transform);
            Canvas.ForceUpdateCanvases();

            LogLayout(canvas);

            for (int i = 0; i < 4; i++)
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
            var outPath = Path.Combine(outDir, "Gallery_Preview.png");
            File.WriteAllBytes(outPath, tex.EncodeToPNG());
            Debug.Log("[GalleryPreviewRenderer] 主展厅预览图已输出: " + outPath);

            canvas.renderMode = originalMode;
            canvas.worldCamera = originalCamera;
            canvas.planeDistance = originalPlane;
            if (scaler != null)
            {
                scaler.uiScaleMode = originalScaleMode;
                scaler.scaleFactor = originalScaleFactor;
                if (originalScaleMode == CanvasScaler.ScaleMode.ScaleWithScreenSize)
                {
                    scaler.referenceResolution = new Vector2(1920f, 1080f);
                }
            }

            cam.targetTexture = null;
            rt.Release();
            Object.DestroyImmediate(camGo);
            Object.DestroyImmediate(tex);
        }

        private static void LogLayout(Canvas canvas)
        {
            var canvasRt = (RectTransform)canvas.transform;
            Debug.Log("[Gallery] Canvas rect=" + canvasRt.rect.width + "x" + canvasRt.rect.height);

            foreach (var name in new[] { "Sidebar", "Viewport", "Background", "PreviewFrame", "EnterButton" })
            {
                var child = canvasRt.Find(name);
                if (child == null)
                {
                    Debug.Log("[Gallery] " + name + " 缺失");
                    continue;
                }

                var rt = (RectTransform)child;
                Debug.Log("[Gallery] " + name + " size=" + rt.rect.width + "x" + rt.rect.height +
                          " pos=" + rt.anchoredPosition + " anchors=" + rt.anchorMin + "→" + rt.anchorMax);
            }

            var content = canvasRt.Find("Sidebar/Viewport/Content") as RectTransform;
            if (content != null)
            {
                Debug.Log("[Gallery] Content size=" + content.rect.width + "x" + content.rect.height +
                          " 卡片数=" + content.childCount);
            }
        }
    }
}

