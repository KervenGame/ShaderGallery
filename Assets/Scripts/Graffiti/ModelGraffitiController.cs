using UnityEngine;

namespace ShaderGallery.Graffiti
{
    /// <summary>
    /// 模型涂鸦控制器：在 CPU 内存像素数组上对 .asset Texture2D 画笔点阵做径向软笔刷叠加。
    /// - 自动模式：画笔沿平滑利萨茹 UV 轨迹喷涂霓虹彩虹色带
    /// - 手动模式：按住鼠标右键在带 MeshCollider 的模型表面喷涂（左键仍留给环绕相机）
    /// - 画笔半径读取材质上的 _BrushSize（由 MaterialParameterPanel 滑条控制，本脚本只读不写）
    /// </summary>
    [DisallowMultipleComponent]
    public class ModelGraffitiController : MonoBehaviour
    {
        [Header("画布与材质")]
        public Texture2D paintTexture;
        public Material targetMaterial;
        public Renderer paintTarget;

        [Header("自动喷涂轨迹")]
        public bool autoPaint = true;
        public float patternSpeed = 1f;
        public float autoCycleSeconds = 12f;

        [Header("画笔颜色（数字键 1~6 切换，右键手动喷涂使用）")]
        public Color manualColor = new Color(0.1f, 1f, 0.9f, 1f);

        private static readonly int BrushSizeId = Shader.PropertyToID("_BrushSize");
        private static readonly Color[] Palette =
        {
            new Color(0.1f, 1f, 0.95f, 1f),
            new Color(1f, 0.2f, 0.6f, 1f),
            new Color(1f, 0.78f, 0.1f, 1f),
            new Color(0.45f, 1f, 0.15f, 1f),
            new Color(0.62f, 0.25f, 1f, 1f),
            new Color(1f, 0.38f, 0.1f, 1f)
        };

        private Color32[] _pixels;
        private Color32[] _clearPixels;
        private float _paintTime;
        private Vector2 _lastUV;
        private bool _hasLastUV;

        private void Awake()
        {
            EnsureBuffers();
        }

        private void Start()
        {
            EnsureBuffers();
            if (autoPaint)
            {
                _hasLastUV = false;
            }
        }

        private void EnsureBuffers()
        {
            if (paintTexture == null)
            {
                return;
            }

            if (_pixels == null || _pixels.Length != paintTexture.width * paintTexture.height)
            {
                _pixels = new Color32[paintTexture.width * paintTexture.height];
                _clearPixels = new Color32[_pixels.Length];
                System.Array.Clear(_clearPixels, 0, _clearPixels.Length);
                _pixels = paintTexture.GetPixels32();
            }
        }

        private void Update()
        {
            if (Input.GetKeyDown(KeyCode.Space))
            {
                RestartAutoPaint();
            }

            if (Input.GetKeyDown(KeyCode.Alpha1)) manualColor = Palette[0];
            if (Input.GetKeyDown(KeyCode.Alpha2)) manualColor = Palette[1];
            if (Input.GetKeyDown(KeyCode.Alpha3)) manualColor = Palette[2];
            if (Input.GetKeyDown(KeyCode.Alpha4)) manualColor = Palette[3];
            if (Input.GetKeyDown(KeyCode.Alpha5)) manualColor = Palette[4];
            if (Input.GetKeyDown(KeyCode.Alpha6)) manualColor = Palette[5];

            EnsureBuffers();
            if (paintTexture == null)
            {
                return;
            }

            // 右键手动喷涂优先
            if (Input.GetMouseButton(1) && Camera.main != null)
            {
                Ray ray = Camera.main.ScreenPointToRay(Input.mousePosition);
                if (Physics.Raycast(ray, out RaycastHit hit, 100f) &&
                    (paintTarget == null || hit.collider.GetComponent<Renderer>() == paintTarget))
                {
                    Vector2 uv = hit.textureCoord;
                    float radius = GetBrushRadius();
                    if (_hasLastUV && Vector2.Distance(uv, _lastUV) < 0.2f)
                    {
                        StrokeBetween(_lastUV, uv, radius, manualColor);
                    }
                    else
                    {
                        PaintAtUV(uv, radius, manualColor);
                    }
                    _lastUV = uv;
                    _hasLastUV = true;
                    Commit();
                    return;
                }
            }

            if (!autoPaint)
            {
                _hasLastUV = false;
                return;
            }

            // 自动喷涂：双画笔交错喷涂，沿轨迹连续打点覆盖上下整圈表面
            float prevTime = _paintTime;
            _paintTime += Time.deltaTime * patternSpeed;
            float radiusAuto = GetBrushRadius();
            const int steps = 6;
            for (int i = 1; i <= steps; i++)
            {
                float t = Mathf.Lerp(prevTime, _paintTime, (float)i / steps);
                PaintAtUV(EvalBrushUV(t), radiusAuto, Color.HSVToRGB(Mathf.Repeat(t * 0.14f, 1f), 0.9f, 1f));
                PaintAtUV(EvalBrushUV(t + 2.1f), radiusAuto, Color.HSVToRGB(Mathf.Repeat(t * 0.14f + 0.35f, 1f), 0.9f, 1f));
            }
            Commit();
        }

        private float GetBrushRadius()
        {
            return targetMaterial != null ? targetMaterial.GetFloat(BrushSizeId) : 0.042f;
        }

        /// <summary>双频率利萨茹涂鸦轨迹，上下左右覆盖整个 UV 表面，永不越界。</summary>
        public Vector2 EvalBrushUV(float t)
        {
            float u = 0.5f + Mathf.Sin(t * 1.9f) * 0.44f;
            float v = 0.5f + Mathf.Sin(t * 1.25f + 0.9f) * 0.42f;
            return new Vector2(u, v);
        }

        private void StrokeBetween(Vector2 a, Vector2 b, float radius, Color color)
        {
            float dist = Vector2.Distance(a, b);
            int steps = Mathf.Max(1, Mathf.CeilToInt(dist / Mathf.Max(radius * 0.4f, 0.001f)));
            for (int i = 1; i <= steps; i++)
            {
                PaintAtUV(Vector2.Lerp(a, b, (float)i / steps), radius, color);
            }
        }

        public void PaintAtUV(Vector2 uv, float radiusUV, Color color)
        {
            EnsureBuffers();
            if (_pixels == null || paintTexture == null)
            {
                return;
            }

            int w = paintTexture.width;
            int h = paintTexture.height;
            float cx = Mathf.Repeat(uv.x, 1f) * w;
            float cy = Mathf.Clamp01(uv.y) * h;
            int rPx = Mathf.Max(2, Mathf.RoundToInt(radiusUV * w));

            for (int dy = -rPx; dy <= rPx; dy++)
            {
                int py = Mathf.RoundToInt(cy) + dy;
                if (py < 0 || py >= h) continue;

                for (int dx = -rPx; dx <= rPx; dx++)
                {
                    float d = Mathf.Sqrt(dx * dx + dy * dy) / rPx;
                    if (d > 1f) continue;

                    int px = ((Mathf.RoundToInt(cx) + dx) % w + w) % w;
                    int idx = py * w + px;

                    float t = Mathf.Clamp01((d - 0.55f) / 0.45f);
                    float a = (1f - t * t * (3f - 2f * t)) * 0.85f;
                    Color32 old = _pixels[idx];

                    float outR = Mathf.Lerp(old.r, color.r * 255f, a);
                    float outG = Mathf.Lerp(old.g, color.g * 255f, a);
                    float outB = Mathf.Lerp(old.b, color.b * 255f, a);
                    float outA = old.a + a * (255f - old.a);

                    _pixels[idx] = new Color32((byte)outR, (byte)outG, (byte)outB, (byte)Mathf.Clamp(outA, 0f, 255f));
                }
            }
        }

        public void ResetCanvas()
        {
            EnsureBuffers();
            if (_pixels != null)
            {
                System.Array.Copy(_clearPixels, _pixels, _pixels.Length);
                Commit();
            }
            _hasLastUV = false;
        }

        private void Commit()
        {
            if (paintTexture != null && _pixels != null)
            {
                paintTexture.SetPixels32(_pixels);
                paintTexture.Apply(false, false);
            }
        }

        public void RestartAutoPaint()
        {
            ResetCanvas();
            _paintTime = 0f;
            autoPaint = true;
        }

        /// <summary>离线预览 / GIF 专用：清空后确定性回放 0~seconds 的喷涂过程（不修改 public autoPlay 开关）。</summary>
        public void ApplyOfflinePaint(float seconds)
        {
            ResetCanvas();
            _paintTime = seconds;
            float dt = 0.025f;
            Vector2 prevA = EvalBrushUV(0f);
            Vector2 prevB = EvalBrushUV(2.1f);
            float radius = GetBrushRadius();

            for (float t = 0f; t <= seconds; t += dt)
            {
                Vector2 curA = EvalBrushUV(t);
                Vector2 curB = EvalBrushUV(t + 2.1f);
                Color colA = Color.HSVToRGB(Mathf.Repeat(t * 0.14f, 1f), 0.9f, 1f);
                Color colB = Color.HSVToRGB(Mathf.Repeat(t * 0.14f + 0.35f, 1f), 0.9f, 1f);
                StrokeBetween(prevA, curA, radius, colA);
                StrokeBetween(prevB, curB, radius, colB);
                prevA = curA;
                prevB = curB;
            }
            Commit();
        }
    }
}
