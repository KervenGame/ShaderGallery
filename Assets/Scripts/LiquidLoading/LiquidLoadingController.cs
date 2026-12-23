using UnityEngine;

namespace ShaderGallery.LiquidLoading
{
    /// <summary>
    /// Loading 水球驱动器：水位 0 → 1 充能，充满后停留片刻再归零循环。
    /// 同时同步 3D Quad 材质与 UGUI Image 材质（两者可使用独立材质实例），
    /// 并支持面板 _Fill 滑条手动接管水位。
    /// </summary>
    [DisallowMultipleComponent]
    public class LiquidLoadingController : MonoBehaviour
    {
        [Header("材质（同步水位）")]
        public Material quadMaterial;
        public Material uiMaterial;

        [Header("充能循环")]
        public float fillDuration = 4.2f;
        public float holdFullTime = 0.9f;
        public float holdEmptyTime = 0.3f;
        public bool autoPlay = true;
        [Range(0f, 1f)]
        public float initialFill = 0.62f;

        [Header("按键")]
        [Tooltip("按下立即从 0% 重新充能")]
        public KeyCode triggerKey = KeyCode.Space;

        private static readonly int FillId = Shader.PropertyToID("_Fill");

        private float _fill;
        private int _phase; // 0 = 充能, 1 = 满水停留, 2 = 归零停留
        private float _timer;

        private void Start()
        {
            _fill = Mathf.Clamp01(initialFill);
            Apply();
        }

        private void Update()
        {
            if (triggerKey != KeyCode.None && Input.GetKeyDown(triggerKey))
            {
                PlayFromStart();
            }

            // 面板拖动 _Fill 时采纳面板数值
            if (quadMaterial != null)
            {
                float matVal = quadMaterial.GetFloat(FillId);
                if (Mathf.Abs(matVal - _fill) > 0.012f)
                {
                    _fill = Mathf.Clamp01(matVal);
                    _phase = 0;
                    _timer = 0f;
                }
            }

            if (!autoPlay)
            {
                return;
            }

            float dt = Time.deltaTime;
            if (_phase == 0)
            {
                _fill += dt / Mathf.Max(fillDuration, 0.1f);
                if (_fill >= 1f)
                {
                    _fill = 1f;
                    _phase = 1;
                    _timer = holdFullTime;
                }
            }
            else if (_phase == 1)
            {
                _timer -= dt;
                if (_timer <= 0f)
                {
                    _fill = 0f;
                    _phase = 2;
                    _timer = holdEmptyTime;
                }
            }
            else
            {
                _timer -= dt;
                if (_timer <= 0f)
                {
                    _phase = 0;
                }
            }

            Apply();
        }

        public void PlayFromStart()
        {
            _fill = 0f;
            _phase = 0;
            _timer = 0f;
            autoPlay = true;
            Apply();
        }

        /// <summary>直接设置水位（0~1），停止自动循环并同步两个材质（预览 / GIF 用）。</summary>
        public void SetFill(float value)
        {
            _fill = Mathf.Clamp01(value);
            autoPlay = false;
            _phase = 0;
            Apply();
        }

        // 两个材质保持完全一致的参数表（面板只写 quadMaterial，这里镜像到 uiMaterial）
        private static readonly string[] SyncFloats =
        {
            "_Radius", "_WaveAmplitude", "_WaveFrequency", "_WaveSpeed", "_WaveTilt",
            "_FoamWidth", "_BubbleStrength", "_RimWidth", "_GlassAlpha", "_Intensity"
        };

        private static readonly string[] SyncColors =
        {
            "_LiquidColorDeep", "_LiquidColorTop", "_FoamColor", "_RimColor", "_GlassColor"
        };

        private void Apply()
        {
            if (quadMaterial != null)
            {
                quadMaterial.SetFloat(FillId, _fill);
            }

            if (uiMaterial != null && uiMaterial != quadMaterial)
            {
                uiMaterial.SetFloat(FillId, _fill);
                if (quadMaterial != null)
                {
                    foreach (var p in SyncFloats)
                    {
                        uiMaterial.SetFloat(p, quadMaterial.GetFloat(p));
                    }
                    foreach (var c in SyncColors)
                    {
                        uiMaterial.SetColor(c, quadMaterial.GetColor(c));
                    }
                }
            }
        }
    }
}
