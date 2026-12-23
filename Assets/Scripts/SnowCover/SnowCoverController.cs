using UnityEngine;

namespace ShaderGallery.SnowCover
{
    /// <summary>
    /// 积雪覆盖驱动器：驱动共享 SnowCover 材质的 _Progress 在 0~1 间往返，
    /// 地面与道具同步落雪 / 融雪。检测到面板滑条外部改动时采纳滑条数值继续推进。
    /// </summary>
    [DisallowMultipleComponent]
    public class SnowCoverController : MonoBehaviour
    {
        [Header("目标（共享材质）")]
        public Material targetMaterial;

        [Header("播放")]
        public float speed = 0.22f;
        public float holdTime = 1.1f;
        public bool pingPong = true;
        public bool autoPlay = true;
        [Range(0f, 1f)]
        public float initialProgress = 0.58f;

        [Header("按键")]
        [Tooltip("按下立即从无雪开始重播落雪")]
        public KeyCode triggerKey = KeyCode.Space;

        private static readonly int ProgressId = Shader.PropertyToID("_Progress");

        private float _progress;
        private int _direction = 1;
        private float _holdTimer;
        private bool _playing;

        private void Start()
        {
            _progress = Mathf.Clamp01(initialProgress);
            _playing = autoPlay;
            Apply();
        }

        private void Update()
        {
            if (triggerKey != KeyCode.None && Input.GetKeyDown(triggerKey))
            {
                PlayFromStart();
            }

            if (targetMaterial == null)
            {
                return;
            }

            float matVal = targetMaterial.GetFloat(ProgressId);
            if (Mathf.Abs(matVal - _progress) > 0.01f)
            {
                _progress = Mathf.Clamp01(matVal);
            }

            if (!_playing)
            {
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
                if (pingPong) { _direction = -1; _holdTimer = holdTime; } else { _playing = false; }
            }
            else if (_progress <= 0f)
            {
                _progress = 0f;
                if (pingPong) { _direction = 1; _holdTimer = holdTime; } else { _playing = false; }
            }

            Apply();
        }

        public void PlayFromStart()
        {
            _progress = 0f;
            _direction = 1;
            _holdTimer = 0f;
            _playing = true;
            Apply();
        }

        /// <summary>设置积雪进度（0~1），同时停止自动播放（预览与 GIF 渲染用）。</summary>
        public void SetProgress(float value)
        {
            _progress = Mathf.Clamp01(value);
            _playing = false;
            Apply();
        }

        private void Apply()
        {
            if (targetMaterial != null)
            {
                targetMaterial.SetFloat(ProgressId, _progress);
            }
        }
    }
}
