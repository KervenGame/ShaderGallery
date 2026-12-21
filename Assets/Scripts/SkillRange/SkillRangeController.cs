using UnityEngine;

namespace ShaderGallery.SkillRange
{
    /// <summary>
    /// 技能范围指示圈驱动器：让 _Fill 从 0 充能到 1，
    /// 充满后触发一次施法闪光（_CastFlash），停留片刻再重新充能。
    /// </summary>
    [DisallowMultipleComponent]
    public class SkillRangeController : MonoBehaviour
    {
        [Header("目标")]
        [Tooltip("留空时自动取本物体或子物体上的 Renderer 材质")]
        public Material targetMaterial;

        [Header("播放")]
        [Tooltip("每秒推进的填充进度")]
        public float fillSpeed = 0.45f;
        [Tooltip("充满后停留的时间（秒），期间播放施法闪光")]
        public float holdTime = 0.9f;
        [Tooltip("是否一开始自动播放")]
        public bool autoPlay = true;

        [Header("按键（可选）")]
        [Tooltip("按下该键立即从 0 重新充能，留空则不启用")]
        public KeyCode triggerKey = KeyCode.Space;

        private static readonly int FillId = Shader.PropertyToID("_Fill");
        private static readonly int FlashId = Shader.PropertyToID("_CastFlash");

        private float _fill;
        private float _flash;
        private float _holdTimer;
        private bool _playing;

        private void Awake()
        {
            if (targetMaterial == null)
            {
                var renderer = GetComponentInChildren<Renderer>();
                if (renderer != null)
                {
                    targetMaterial = renderer.sharedMaterial;
                }
            }
        }

        private void Start()
        {
            _playing = autoPlay;
            Apply();
        }

        private void Update()
        {
            if (triggerKey != KeyCode.None && Input.GetKeyDown(triggerKey))
            {
                PlayFromStart();
            }

            if (!_playing || targetMaterial == null)
            {
                return;
            }

            if (_fill < 1f)
            {
                _fill = Mathf.Min(1f, _fill + fillSpeed * Time.deltaTime);
                _flash = 0f;
                if (_fill >= 1f)
                {
                    _holdTimer = holdTime;
                }
            }
            else
            {
                _holdTimer -= Time.deltaTime;
                _flash = Mathf.Clamp01(_holdTimer / Mathf.Max(holdTime * 0.7f, 0.001f));
                if (_holdTimer <= 0f)
                {
                    _fill = 0f;
                    _flash = 0f;
                }
            }

            Apply();
        }

        /// <summary>从 0 开始重新充能一次。</summary>
        public void PlayFromStart()
        {
            _fill = 0f;
            _flash = 0f;
            _holdTimer = 0f;
            _playing = true;
            Apply();
        }

        /// <summary>直接设置填充进度（0~1），同时停止自动播放。</summary>
        public void SetFill(float value)
        {
            _fill = Mathf.Clamp01(value);
            _flash = 0f;
            _playing = false;
            Apply();
        }

        private void Apply()
        {
            if (targetMaterial == null)
            {
                return;
            }

            targetMaterial.SetFloat(FillId, _fill);
            targetMaterial.SetFloat(FlashId, _flash);
        }

        private void OnValidate()
        {
            if (Application.isPlaying || targetMaterial == null)
            {
                return;
            }

            targetMaterial.SetFloat(FillId, Mathf.Clamp01(_fill));
            targetMaterial.SetFloat(FlashId, Mathf.Clamp01(_flash));
        }
    }
}
