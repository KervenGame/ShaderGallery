using UnityEngine;

namespace ShaderGallery.Freeze
{
    /// <summary>
    /// 冰冻 / 石化渐变驱动器：让冰球与石球的 _Progress 在 0→1 之间循环。
    /// 停止自动播放时，以冰球材质为准同步给石球（这样面板拖进度时两个球一起变）。
    /// </summary>
    [DisallowMultipleComponent]
    public class FreezeController : MonoBehaviour
    {
        [Header("目标")]
        public Material iceMaterial;
        public Material stoneMaterial;
        public Renderer iceRenderer;
        public Renderer stoneRenderer;

        [Header("播放")]
        [Tooltip("每秒推进的渐变进度")]
        public float speed = 0.3f;
        [Tooltip("到达两端后停留的时间（秒）")]
        public float holdTime = 1.2f;
        [Tooltip("渐变完是否自动复原（false 则停在完全冻结 / 石化）")]
        public bool pingPong = true;
        [Tooltip("是否一开始自动播放")]
        public bool autoPlay = true;
        [Tooltip("初始进度（自动播放时从该值开始推进）")]
        [Range(0f, 1f)]
        public float initialProgress = 0f;

        [Header("按键（可选）")]
        [Tooltip("按下该键立即从头播放一次渐变，留空则不启用")]
        public KeyCode triggerKey = KeyCode.Space;

        private static readonly int ProgressId = Shader.PropertyToID("_Progress");
        private static readonly int HeightMinId = Shader.PropertyToID("_HeightMin");
        private static readonly int HeightMaxId = Shader.PropertyToID("_HeightMax");

        private float _progress;
        private int _direction = 1;
        private float _holdTimer;
        private bool _playing;

        private void Awake()
        {
            if (iceRenderer == null)
            {
                iceRenderer = GetComponentInChildren<Renderer>();
            }

            if (iceMaterial == null && iceRenderer != null)
            {
                iceMaterial = iceRenderer.sharedMaterial;
            }
        }

        private void Start()
        {
            _progress = Mathf.Clamp01(initialProgress);
            _playing = autoPlay;
            ApplyHeightBounds();
            Apply();
        }

        /// <summary>
        /// 用渲染器包围盒的世界 Y 范围写入材质，让渐变严格"从下往上"。
        /// 物体移动或缩放后可以在运行时再调一次。
        /// </summary>
        public void ApplyHeightBounds()
        {
            ApplyBoundsTo(iceMaterial, iceRenderer);
            ApplyBoundsTo(stoneMaterial, stoneRenderer);
        }

        private static void ApplyBoundsTo(Material material, Renderer renderer)
        {
            if (material == null || renderer == null)
            {
                return;
            }

            var bounds = renderer.bounds;
            material.SetFloat(HeightMinId, bounds.min.y);
            material.SetFloat(HeightMaxId, bounds.max.y);
        }

        private void Update()
        {
            if (triggerKey != KeyCode.None && Input.GetKeyDown(triggerKey))
            {
                PlayFromStart();
            }

            if (iceMaterial == null)
            {
                return;
            }

            if (!_playing)
            {
                // 手动模式：以面板绑定的冰球材质为准，同步给石球
                _progress = Mathf.Clamp01(iceMaterial.GetFloat(ProgressId));
                Apply();
                return;
            }

            if (_holdTimer > 0f)
            {
                _holdTimer -= Time.deltaTime;
                return;
            }

            _progress += speed * _direction * Time.deltaTime;

            if (_progress >= 1f)
            {
                _progress = 1f;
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
            else if (_progress <= 0f)
            {
                _progress = 0f;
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

            Apply();
        }

        /// <summary>从 0 开始重新播放一次渐变。</summary>
        public void PlayFromStart()
        {
            _progress = 0f;
            _direction = 1;
            _holdTimer = 0f;
            _playing = true;
            Apply();
        }

        /// <summary>直接设置进度（0~1），同时停止自动播放。</summary>
        public void SetProgress(float value)
        {
            _progress = Mathf.Clamp01(value);
            _playing = false;
            Apply();
        }

        private void Apply()
        {
            if (iceMaterial != null)
            {
                iceMaterial.SetFloat(ProgressId, _progress);
            }

            if (stoneMaterial != null)
            {
                stoneMaterial.SetFloat(ProgressId, _progress);
            }
        }

        private void OnValidate()
        {
            if (Application.isPlaying)
            {
                return;
            }

            if (iceMaterial != null)
            {
                iceMaterial.SetFloat(ProgressId, Mathf.Clamp01(_progress));
            }

            if (stoneMaterial != null)
            {
                stoneMaterial.SetFloat(ProgressId, Mathf.Clamp01(_progress));
            }
        }

        [ContextMenu("按当前包围盒重算高度范围")]
        private void RecalculateBoundsFromMenu()
        {
            ApplyHeightBounds();
        }
    }
}
