using System.IO;
using UnityEditor;
using UnityEngine;

namespace ShaderGallery.EditorTools
{
    /// <summary>
    /// 程序化贴图工厂：在 Editor 中生成静态 PNG 贴图（走标准 TextureImporter，带 mipmap / alpha 设置）
    /// 与可 CPU 实时涂写的 .asset Texture2D（天生 isReadable=true，避免 PNG 不可读异常）。
    /// </summary>
    public static class ProceduralTextureFactory
    {
        public static Texture2D SavePngTexture(string assetPath, Texture2D source, bool alphaIsTransparency, TextureWrapMode wrap = TextureWrapMode.Clamp)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(assetPath));
            string fullPath = Path.Combine(Application.dataPath, "../" + assetPath).Replace("\\", "/");
            File.WriteAllBytes(fullPath, source.EncodeToPNG());
            Object.DestroyImmediate(source);

            AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceSynchronousImport | ImportAssetOptions.ForceUpdate);
            var importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (importer != null)
            {
                importer.textureType = TextureImporterType.Default;
                importer.alphaIsTransparency = alphaIsTransparency;
                importer.sRGBTexture = true;
                importer.mipmapEnabled = true;
                importer.wrapMode = wrap;
                importer.filterMode = FilterMode.Bilinear;
                importer.maxTextureSize = 2048;
                importer.SaveAndReimport();
            }

            return AssetDatabase.LoadAssetAtPath<Texture2D>(assetPath);
        }

        /// <summary>可 CPU 读写的持久化纹理资产（用于涂鸦画布、刮刮乐遮罩等每帧 SetPixels32 的场景）。</summary>
        public static Texture2D EnsureMutableAssetTexture(string assetPath, int width, int height, Color32 initialColor)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(assetPath));
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(assetPath);
            if (tex == null)
            {
                tex = new Texture2D(width, height, TextureFormat.RGBA32, false, false)
                {
                    name = Path.GetFileNameWithoutExtension(assetPath),
                    wrapMode = TextureWrapMode.Clamp,
                    filterMode = FilterMode.Bilinear
                };
                AssetDatabase.CreateAsset(tex, assetPath);
            }

            var fill = new Color32[width * height];
            for (int i = 0; i < fill.Length; i++) fill[i] = initialColor;
            tex.SetPixels32(fill);
            tex.Apply(false, false);
            EditorUtility.SetDirty(tex);
            return tex;
        }

        // ---------------- 纯像素数组绘图工具（坐标系：左下角 (0,0) 原点，与 Texture2D 一致）----------------

        public static void BlendPixel(Color[] pixels, int w, int h, int x, int y, Color col, float coverage)
        {
            if (x < 0 || x >= w || y < 0 || y >= h) return;
            float a = Mathf.Clamp01(col.a * coverage);
            if (a <= 0.0001f) return;

            int idx = y * w + x;
            Color dst = pixels[idx];
            float outA = a + dst.a * (1f - a);
            if (outA <= 1e-5f) return;

            Color result = (col * a + dst * (dst.a * (1f - a))) / outA;
            result.a = outA;
            pixels[idx] = result;
        }

        public static void DrawCircle(Color[] pixels, int w, int h, float cx, float cy, float radius, Color color, float featherPx = 1.5f)
        {
            int minX = Mathf.Max(0, Mathf.FloorToInt(cx - radius - featherPx));
            int maxX = Mathf.Min(w - 1, Mathf.CeilToInt(cx + radius + featherPx));
            int minY = Mathf.Max(0, Mathf.FloorToInt(cy - radius - featherPx));
            int maxY = Mathf.Min(h - 1, Mathf.CeilToInt(cy + radius + featherPx));

            for (int y = minY; y <= maxY; y++)
            {
                for (int x = minX; x <= maxX; x++)
                {
                    float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(cx, cy));
                    float cov = Mathf.Clamp01((radius - d) / Mathf.Max(featherPx, 0.01f) + 0.5f);
                    if (cov > 0.001f) BlendPixel(pixels, w, h, x, y, color, cov);
                }
            }
        }

        public static void DrawRing(Color[] pixels, int w, int h, float cx, float cy, float radius, float ringWidth, Color color, float featherPx = 1.2f)
        {
            float half = ringWidth * 0.5f;
            int outer = Mathf.CeilToInt(radius + half + featherPx);
            for (int y = Mathf.Max(0, Mathf.FloorToInt(cy) - outer); y <= Mathf.Min(h - 1, Mathf.CeilToInt(cy) + outer); y++)
            {
                for (int x = Mathf.Max(0, Mathf.FloorToInt(cx) - outer); x <= Mathf.Min(w - 1, Mathf.CeilToInt(cx) + outer); x++)
                {
                    float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(cx, cy));
                    float cov = Mathf.Clamp01((half - Mathf.Abs(d - radius)) / Mathf.Max(featherPx, 0.01f) + 0.5f);
                    if (cov > 0.001f) BlendPixel(pixels, w, h, x, y, color, cov);
                }
            }
        }

        public static void DrawRoundedRect(Color[] pixels, int w, int h, float x0, float y0, float rw, float rh, float cornerRadius, Color color, float featherPx = 1f)
        {
            int minX = Mathf.Max(0, Mathf.FloorToInt(x0 - 2));
            int maxX = Mathf.Min(w - 1, Mathf.CeilToInt(x0 + rw + 2));
            int minY = Mathf.Max(0, Mathf.FloorToInt(y0 - 2));
            int maxY = Mathf.Min(h - 1, Mathf.CeilToInt(y0 + rh + 2));
            float r = Mathf.Min(cornerRadius, Mathf.Min(rw, rh) * 0.5f);

            for (int y = minY; y <= maxY; y++)
            {
                for (int x = minX; x <= maxX; x++)
                {
                    float px = x + 0.5f;
                    float py = y + 0.5f;
                    // 圆角矩形 SDF
                    float qx = Mathf.Abs(px - (x0 + rw * 0.5f)) - (rw * 0.5f - r);
                    float qy = Mathf.Abs(py - (y0 + rh * 0.5f)) - (rh * 0.5f - r);
                    float sdf = Mathf.Sqrt(Mathf.Max(qx, 0f) * Mathf.Max(qx, 0f) + Mathf.Max(qy, 0f) * Mathf.Max(qy, 0f))
                                + Mathf.Min(Mathf.Max(qx, qy), 0f) - r;
                    float cov = Mathf.Clamp01(0.5f - sdf / Mathf.Max(featherPx, 0.01f));
                    if (cov > 0.001f) BlendPixel(pixels, w, h, x, y, color, cov);
                }
            }
        }

        public static void DrawLine(Color[] pixels, int w, int h, Vector2 a, Vector2 b, float thickness, Color color, float featherPx = 1.2f)
        {
            Vector2 ab = b - a;
            float lenSq = Mathf.Max(ab.sqrMagnitude, 1e-4f);
            float half = thickness * 0.5f;
            float bound = half + featherPx + 2f;
            int minX = Mathf.Max(0, Mathf.FloorToInt(Mathf.Min(a.x, b.x) - bound));
            int maxX = Mathf.Min(w - 1, Mathf.CeilToInt(Mathf.Max(a.x, b.x) + bound));
            int minY = Mathf.Max(0, Mathf.FloorToInt(Mathf.Min(a.y, b.y) - bound));
            int maxY = Mathf.Min(h - 1, Mathf.CeilToInt(Mathf.Max(a.y, b.y) + bound));

            for (int y = minY; y <= maxY; y++)
            {
                for (int x = minX; x <= maxX; x++)
                {
                    Vector2 p = new Vector2(x + 0.5f, y + 0.5f);
                    float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / lenSq);
                    float d = Vector2.Distance(p, a + ab * t);
                    float cov = Mathf.Clamp01((half - d) / Mathf.Max(featherPx, 0.01f) + 0.5f);
                    if (cov > 0.001f) BlendPixel(pixels, w, h, x, y, color, cov);
                }
            }
        }

        public static Texture2D CreateTextureFromPixels(int w, int h, Color[] pixels, string name)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, true, false) { name = name };
            tex.SetPixels(pixels);
            tex.Apply(true, false);
            return tex;
        }
    }
}
