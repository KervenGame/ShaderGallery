using UnityEngine;

namespace ShaderGallery.Dissolve
{
    /// <summary>
    /// 溶解效果驱动器：让材质的 _DissolveThreshold 在 0→1 之间循环，
    /// 并可选择"溶解完再复原"（PingPong）。
    /// </summary>
    [DisallowMultipleComponent]
    public class DissolveController : MonoBehaviour
    {
        [Header("目标")]
        [Tooltip("留空时自动取本物体或子物体上的 Renderer 材质")]
        public Material targetMaterial;

        [Header("播放")]
        [Tooltip("每秒推进的溶解进度")]
        public float speed = 0.35f;
        [Tooltip("到达两端后停留的时间（秒）")]
        public float holdTime = 1.2f;
        [Tooltip("溶解完是否自动复原（false 则停在完全消失）")]
        public bool pingPong = true;
        [Tooltip("是否一开始自动播放")]
        public bool autoPlay = true;

        [Header("按键（可选）")]
        [Tooltip("按下该键立即从头播放一次溶解，留空则不启用")]
        public KeyCode triggerKey = KeyCode.Space;

        private static readonly int ThresholdId = Shader.PropertyToID("_DissolveThreshold");
        private static readonly int HeightMinId = Shader.PropertyToID("_HeightMin");
        private static readonly int HeightMaxId = Shader.PropertyToID("_HeightMax");

        private float _threshold;
        private int _direction = 1;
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
            ApplyHeightBounds();
            _playing = autoPlay;
            ApplyThreshold();
        }

        /// <summary>
        /// 用渲染器的包围盒世界 Y 范围写入材质，让溶解严格"从下往上"。
        /// 物体移动或缩放后可以在运行时再调一次。
        /// </summary>
        public void ApplyHeightBounds()
        {
            if (targetMaterial == null)
            {
                return;
            }

            var renderer = GetComponentInChildren<Renderer>();
            if (renderer == null)
            {
                return;
            }

            var bounds = renderer.bounds;
            targetMaterial.SetFloat(HeightMinId, bounds.min.y);
            targetMaterial.SetFloat(HeightMaxId, bounds.max.y);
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

            if (_holdTimer > 0f)
            {
                _holdTimer -= Time.deltaTime;
                return;
            }

            _threshold += speed * _direction * Time.deltaTime;

            if (_threshold >= 1f)
            {
                _threshold = 1f;

                if (pingPong)
                {
                    _direction = -1;
                    _holdTimer = holdTime;
                }
                else
                {
                    _playing = false;
                }
            }
            else if (_threshold <= 0f)
            {
                _threshold = 0f;

                if (pingPong)
                {
                    _direction = 1;
                    _holdTimer = holdTime;
                }
                else
                {
                    _playing = false;
                }
            }

            ApplyThreshold();
        }

        /// <summary>从 0 开始重新播放一次溶解。</summary>
        public void PlayFromStart()
        {
            _threshold = 0f;
            _direction = 1;
            _holdTimer = 0f;
            _playing = true;
            ApplyThreshold();
        }

        /// <summary>直接设置进度（0~1），同时停止自动播放。</summary>
        public void SetThreshold(float value)
        {
            _threshold = Mathf.Clamp01(value);
            _playing = false;
            ApplyThreshold();
        }

        private void ApplyThreshold()
        {
            if (targetMaterial != null)
            {
                targetMaterial.SetFloat(ThresholdId, _threshold);
            }
        }

        private void OnValidate()
        {
            // 编辑模式下直接预览当前进度
            if (Application.isPlaying || targetMaterial == null)
            {
                return;
            }

            targetMaterial.SetFloat(ThresholdId, Mathf.Clamp01(_threshold));
        }

        [ContextMenu("按当前包围盒重算高度范围")]
        private void RecalculateBoundsFromMenu()
        {
            ApplyHeightBounds();
        }
    }
}

