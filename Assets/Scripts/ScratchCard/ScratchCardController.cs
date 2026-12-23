using UnityEngine;
using UnityEngine.UI;

namespace ShaderGallery.ScratchCard
{
    /// <summary>
    /// 刮刮乐控制器：涂层 Image 的遮罩 Texture2D（.asset，保证 CPU 可读写）初始 alpha=255，
    /// 玩家鼠标左键按住刮动或自动演示路径把圆内 alpha 擦成 0，露出下层 UGUI 奖品界面。
    /// 刮刀半径从材质 _BrushSize（滑条控制）读取，避免和面板抢写。
    /// </summary>
    [DisallowMultipleComponent]
    public class ScratchCardController : MonoBehaviour
    {
        [Header("目标")]
        public Material targetMaterial;
        public Texture2D maskTexture;
        public Image overlayImage;
        public RectTransform cardRect;
        public Text progressText;
        public Transform brushCursor;

        [Header("自动演示")]
        public bool autoPlay = true;
        [Tooltip("完成一次自动刮卡演示所需的秒数")]
        public float demoDuration = 4.2f;
        public float holdRevealedSeconds = 2.2f;
        public KeyCode resetKey = KeyCode.Space;

        private static readonly int BrushSizeId = Shader.PropertyToID("_BrushSize");

        private Color32[] _maskPixels;
        private Color32[] _cleanPixels;
        private int _clearedCount;
        private float _demoTime;
        private Vector2 _lastUV;
        private bool _hasLastUV;
        private float _uiRefreshTimer;

        private void Awake()
        {
            EnsureBuffers();
        }

        private void Start()
        {
            EnsureBuffers();
            // Play 开始时从全新涂层自动开刮，直观展示刮刮乐过程
            ResetCard();
            autoPlay = true;
        }

        private void EnsureBuffers()
        {
            if (maskTexture == null)
            {
                return;
            }

            if (_maskPixels == null || _maskPixels.Length != maskTexture.width * maskTexture.height)
            {
                int count = maskTexture.width * maskTexture.height;
                _maskPixels = new Color32[count];
                _cleanPixels = new Color32[count];
                for (int i = 0; i < count; i++)
                {
                    _cleanPixels[i] = new Color32(255, 255, 255, 255);
                }
                _maskPixels = maskTexture.GetPixels32();
                _clearedCount = 0;
                for (int i = 0; i < count; i++)
                {
                    if (_maskPixels[i].a < 128) _clearedCount++;
                }
            }
        }

        private void Update()
        {
            if (Input.GetKeyDown(resetKey))
            {
                RestartDemo();
            }

            EnsureBuffers();
            if (maskTexture == null)
            {
                return;
            }

            // 左键按住手动刮卡（本场景无左键环绕冲突）
            if (Input.GetMouseButton(0))
            {
                if (TryGetPointerUV(out Vector2 uv))
                {
                    autoPlay = false;
                    float radius = GetBrushRadiusUV();
                    if (_hasLastUV && Vector2.Distance(uv, _lastUV) < 0.3f)
                    {
                        Vector2 prev = _lastUV;
                        float d = Vector2.Distance(prev, uv);
                        int steps = Mathf.Max(1, Mathf.CeilToInt(d / Mathf.Max(radius * 0.35f, 0.002f)));
                        for (int i = 1; i <= steps; i++)
                        {
                            ScratchAtUV(Vector2.Lerp(prev, uv, (float)i / steps), radius);
                        }
                    }
                    else
                    {
                        ScratchAtUV(uv, radius);
                    }
                    _lastUV = uv;
                    _hasLastUV = true;
                    UpdateBrushCursor(uv, true);
                    Commit();
                    UpdateProgressText();
                }
            }
            else
            {
                _hasLastUV = false;
                UpdateBrushCursor(Vector2.zero, false);
            }

            if (autoPlay)
            {
                _demoTime += Time.deltaTime;
                if (_demoTime <= demoDuration)
                {
                    // 推进到当前演示时间：在相邻两帧轨迹间补点
                    float t1 = Mathf.Max(0f, _demoTime - Time.deltaTime);
                    float t2 = _demoTime;
                    Vector2 p0 = EvalDemoUV(t1);
                    Vector2 p1 = EvalDemoUV(t2);
                    StrokeDemo(p0, p1, GetBrushRadiusUV());
                    Commit();
                    UpdateProgressText();
                }
                else if (_demoTime > demoDuration + holdRevealedSeconds)
                {
                    RestartDemo();
                }
            }
        }

        private float GetBrushRadiusUV()
        {
            return targetMaterial != null ? targetMaterial.GetFloat(BrushSizeId) : 0.06f;
        }

        /// <summary>自动刮卡轨迹：先横扫中间大字区，再上下拉出两条长斜线，露出大奖主体。</summary>
        public Vector2 EvalDemoUV(float t)
        {
            float p = Mathf.Clamp01(t / Mathf.Max(demoDuration, 0.01f));
            // 分段路径：上横弧 -> 中横弧（穿过大字） -> 下横弧，整体覆盖约 45~55% 涂层
            float u = p * 3f;
            if (u < 1f)
            {
                return new Vector2(Mathf.Lerp(0.2f, 0.8f, u), 0.72f + Mathf.Sin(u * Mathf.PI) * 0.04f);
            }
            if (u < 2f)
            {
                float k = u - 1f;
                return new Vector2(Mathf.Lerp(0.8f, 0.2f, k), 0.5f + Mathf.Sin(k * Mathf.PI * 2f) * 0.03f);
            }
            float u3 = u - 2f;
            return new Vector2(Mathf.Lerp(0.2f, 0.78f, u3), 0.28f + Mathf.Sin(u3 * Mathf.PI) * 0.04f);
        }

        private void StrokeDemo(Vector2 a, Vector2 b, float radius)
        {
            float d = Vector2.Distance(a, b);
            int steps = Mathf.Max(1, Mathf.CeilToInt(d / Mathf.Max(radius * 0.3f, 0.002f)));
            for (int i = 1; i <= steps; i++)
            {
                ScratchAtUV(Vector2.Lerp(a, b, (float)i / steps), radius);
            }
        }

        public void ScratchAtUV(Vector2 uv, float radiusUV)
        {
            EnsureBuffers();
            if (_maskPixels == null || maskTexture == null)
            {
                return;
            }

            int w = maskTexture.width;
            int h = maskTexture.height;
            float cx = uv.x * w;
            float cy = uv.y * h;
            // 遮罩像素与卡片像素宽高比近似一致，圆形刮痕不会拉成椭圆
            int rPx = Mathf.Max(2, Mathf.RoundToInt(radiusUV * w));

            for (int dy = -rPx; dy <= rPx; dy++)
            {
                int py = Mathf.RoundToInt(cy) + dy;
                if (py < 0 || py >= h) continue;

                for (int dx = -rPx; dx <= rPx; dx++)
                {
                    float d = Mathf.Sqrt(dx * dx + dy * dy) / rPx;
                    if (d > 1f) continue;

                    int px = Mathf.RoundToInt(cx) + dx;
                    if (px < 0 || px >= w) continue;

                    int idx = py * w + px;
                    Color32 old = _maskPixels[idx];
                    float t = Mathf.Clamp01((d - 0.45f) / 0.55f);
                    float remainFactor = t * t * (3f - 2f * t);
                    int newA = Mathf.RoundToInt(old.a * remainFactor);

                    if (old.a >= 128 && newA < 128) _clearedCount++;
                    else if (old.a < 128 && newA >= 128) _clearedCount--;

                    _maskPixels[idx] = new Color32(255, 255, 255, (byte)Mathf.Clamp(newA, 0, 255));
                }
            }
        }

        private bool TryGetPointerUV(out Vector2 uv)
        {
            uv = Vector2.zero;
            if (Camera.main == null || cardRect == null)
            {
                return false;
            }

            Ray ray = Camera.main.ScreenPointToRay(Input.mousePosition);
            Vector3 normal = -cardRect.forward;
            var plane = new Plane(normal, cardRect.position);
            if (!plane.Raycast(ray, out float enter))
            {
                return false;
            }

            Vector3 worldHit = ray.GetPoint(enter);
            Vector3 local = cardRect.InverseTransformPoint(worldHit);
            Rect rect = cardRect.rect;
            uv = new Vector2((local.x - rect.xMin) / Mathf.Max(rect.width, 1f),
                             (local.y - rect.yMin) / Mathf.Max(rect.height, 1f));
            return uv.x >= 0f && uv.x <= 1f && uv.y >= 0f && uv.y <= 1f;
        }

        private void UpdateBrushCursor(Vector2 uv, bool visible)
        {
            if (brushCursor == null || cardRect == null)
            {
                return;
            }

            brushCursor.gameObject.SetActive(visible);
            if (visible)
            {
                Vector3 local = new Vector3((uv.x - 0.5f) * cardRect.rect.width, (uv.y - 0.5f) * cardRect.rect.height, -0.12f);
                brushCursor.position = cardRect.TransformPoint(local);
            }
        }

        private void Commit()
        {
            if (maskTexture != null && _maskPixels != null)
            {
                maskTexture.SetPixels32(_maskPixels);
                maskTexture.Apply(false, false);
            }
        }

        public void ResetCard()
        {
            EnsureBuffers();
            if (_maskPixels == null)
            {
                return;
            }
            System.Array.Copy(_cleanPixels, _maskPixels, _maskPixels.Length);
            _clearedCount = 0;
            Commit();
            UpdateProgressText();
        }

        public void RestartDemo()
        {
            ResetCard();
            _demoTime = 0f;
            autoPlay = true;
        }

        private void UpdateProgressText()
        {
            if (progressText == null || _maskPixels == null)
            {
                return;
            }

            float ratio = (float)_clearedCount / Mathf.Max(_maskPixels.Length, 1);
            progressText.text = ratio >= 0.5f
                ? string.Format("已刮开 {0:F0}%  ·  大奖揭晓！", ratio * 100f)
                : string.Format("已刮开 {0:F0}%  ·  按住左键刮开涂层", ratio * 100f);
        }

        /// <summary>离线预览 / GIF 专用：按确定时间重放自动刮卡轨迹（不改动 public autoPlay）。</summary>
        public void ApplyOfflineScratch(float seconds)
        {
            _demoTime = seconds;
            ResetCard();

            float dt = 0.03f;
            Vector2 prev = EvalDemoUV(0f);
            float radius = GetBrushRadiusUV();
            for (float t = 0f; t <= Mathf.Min(seconds, demoDuration); t += dt)
            {
                Vector2 cur = EvalDemoUV(t);
                StrokeDemo(prev, cur, radius);
                prev = cur;
            }

            Commit();
            UpdateProgressText();
        }
    }
}
