using UnityEngine;

namespace ShaderGallery.Lightning
{
    /// <summary>
    /// 无贴图闪电控制器：
    /// - 每次闪击随机更换 _Seed，使每道闪电形状都不同（不是同一条线在闪）
    /// - 用多次回击脉冲包络驱动材质 _Strike 与场景点光源强度，形成真实“主回击 + 再回击”的频闪
    /// - 让闪电面片绕 Y 轴朝向相机（Y-Billboard），环绕观察时不会穿帮
    /// - 面板拖动 _Strike 滑条时自动暂停自动闪击，便于静态观察闪电几何细节；按空格恢复
    /// </summary>
    [DisallowMultipleComponent]
    public class LightningController : MonoBehaviour
    {
        [Header("目标")]
        public Material targetMaterial;
        [Tooltip("需要绕 Y 轴朝向相机的闪电面片")]
        public Transform boltVisual;
        public Light flashLight;

        [Header("自动闪击")]
        public bool autoStrike = true;
        public float intervalMin = 1.5f;
        public float intervalMax = 2.9f;
        public float strikeDuration = 0.55f;
        public float baseLightIntensity = 65f;
        public KeyCode triggerKey = KeyCode.Space;

        private static readonly int StrikeId = Shader.PropertyToID("_Strike");
        private static readonly int SeedId = Shader.PropertyToID("_Seed");

        private float _nextStrikeTimer = 0.35f;
        private float _strikeElapsed = 99f;
        private bool _manualHold;
        private float _lastAppliedStrike = -1f;

        private void Update()
        {
            FaceCamera();

            if (targetMaterial == null)
            {
                return;
            }

            if (Input.GetKeyDown(triggerKey))
            {
                StartNewStrike();
                return;
            }

            // 检测调参面板是否手动改动了 _Strike
            float matStrike = targetMaterial.GetFloat(StrikeId);
            if (_lastAppliedStrike >= 0f && Mathf.Abs(matStrike - _lastAppliedStrike) > 0.025f)
            {
                _manualHold = true;
                _strikeElapsed = strikeDuration;
            }

            if (_manualHold)
            {
                ApplyStrikeAndLight(matStrike);
                return;
            }

            if (_strikeElapsed < strikeDuration)
            {
                _strikeElapsed += Time.deltaTime;
                float env = _strikeElapsed < strikeDuration ? EvaluateEnvelope(_strikeElapsed / strikeDuration) : 0f;
                ApplyStrikeAndLight(env);
                return;
            }

            if (!autoStrike)
            {
                return;
            }

            _nextStrikeTimer -= Time.deltaTime;
            if (_nextStrikeTimer <= 0f)
            {
                StartNewStrike();
            }
        }

        /// <summary>多重回击脉冲包络：u ∈ [0,1] 为一次闪击的归一化时间。</summary>
        public float EvaluateEnvelope(float u)
        {
            u = Mathf.Clamp01(u);
            // 三次回击峰：主峰、0.24 秒处的再回击、0.45 秒处的余闪
            float p1 = Mathf.Exp(-Mathf.Pow((u - 0.04f) / 0.035f, 2f));
            float p2 = Mathf.Exp(-Mathf.Pow((u - 0.24f) / 0.045f, 2f)) * 0.85f;
            float p3 = Mathf.Exp(-Mathf.Pow((u - 0.45f) / 0.065f, 2f)) * 0.5f;
            float tailFade = Mathf.Clamp01((1f - u) * 4f);
            return Mathf.Clamp01((p1 + p2 + p3) * tailFade);
        }

        /// <summary>立即触发一次全新闪电（新随机种子）。</summary>
        public void StartNewStrike()
        {
            if (targetMaterial == null)
            {
                return;
            }

            _manualHold = false;
            targetMaterial.SetFloat(SeedId, Random.Range(0f, 100f));
            _strikeElapsed = 0f;
            _nextStrikeTimer = Random.Range(intervalMin, intervalMax);
            ApplyStrikeAndLight(EvaluateEnvelope(0f));
        }

        /// <summary>静态设置闪击强度与种子（预览图与 GIF 渲染用），并立即对齐朝向。</summary>
        public void SetStrike(float value, float seed = -1f)
        {
            autoStrike = false;
            _manualHold = false;
            _strikeElapsed = strikeDuration;

            if (targetMaterial != null)
            {
                if (seed >= 0f)
                {
                    targetMaterial.SetFloat(SeedId, seed);
                }
                ApplyStrikeAndLight(Mathf.Clamp01(value));
            }

            FaceCamera();
        }

        private void ApplyStrikeAndLight(float value)
        {
            _lastAppliedStrike = value;
            if (targetMaterial != null)
            {
                targetMaterial.SetFloat(StrikeId, value);
            }

            if (flashLight != null)
            {
                flashLight.intensity = baseLightIntensity * value;
            }
        }

        private void FaceCamera()
        {
            if (boltVisual == null || Camera.main == null)
            {
                return;
            }

            Vector3 toCam = Camera.main.transform.position - boltVisual.position;
            toCam.y = 0f;
            if (toCam.sqrMagnitude < 0.0001f)
            {
                return;
            }

            // Unity Quad 正面法线为本地 -Z，因此让本地 +Z 背向相机（即 -toCam）
            boltVisual.rotation = Quaternion.LookRotation(-toCam.normalized, Vector3.up);
        }

        private void OnValidate()
        {
            if (!Application.isPlaying && targetMaterial != null)
            {
                FaceCamera();
            }
        }
    }
}
