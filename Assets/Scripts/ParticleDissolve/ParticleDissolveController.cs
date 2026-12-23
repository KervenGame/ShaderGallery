using UnityEngine;

namespace ShaderGallery.ParticleDissolve
{
    /// <summary>
    /// 粒子溶解驱动器：循环推动材质 _DissolveProgress，让粒子群一波波灼烧消散并重新涌出；
    /// 面板拖动溶解进度滑条时可手动接管；离线预览 / GIF 通过 Simulate 快进粒子运动再叠加溶解进度。
    /// </summary>
    [DisallowMultipleComponent]
    public class ParticleDissolveController : MonoBehaviour
    {
        [Header("目标")]
        public Material targetMaterial;
        public ParticleSystem particles;

        [Header("播放")]
        public float speed = 0.38f;
        public float holdTime = 0.5f;
        public bool autoPlay = true;
        [Range(0f, 1f)]
        public float initialProgress = 0.38f;
        public KeyCode replayKey = KeyCode.Space;

        private static readonly int ProgressId = Shader.PropertyToID("_DissolveProgress");

        private float _progress;
        private int _direction = 1;
        private float _holdTimer;
        private bool _playing;

        private void Start()
        {
            _progress = Mathf.Clamp01(initialProgress);
            _playing = autoPlay;
            ApplyProgress(_progress);
        }

        private void Update()
        {
            if (replayKey != KeyCode.None && Input.GetKeyDown(replayKey))
            {
                PlayFromStart();
            }

            if (targetMaterial == null)
            {
                return;
            }

            // 面板滑条外部改动检测
            float matVal = targetMaterial.GetFloat(ProgressId);
            if (Mathf.Abs(matVal - _progress) > 0.012f)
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
                _direction = -1;
                _holdTimer = holdTime;
            }
            else if (_progress <= 0f)
            {
                _progress = 0f;
                _direction = 1;
                _holdTimer = holdTime;
            }

            ApplyProgress(_progress);
        }

        public void PlayFromStart()
        {
            _progress = 0f;
            _direction = 1;
            _holdTimer = 0f;
            _playing = true;
            ApplyProgress(_progress);
        }

        public void SetProgress(float value)
        {
            _progress = Mathf.Clamp01(value);
            _playing = false;
            ApplyProgress(_progress);
        }

        /// <summary>离线预览 / GIF 专用：从 0 确定性模拟粒子到 simSeconds 并设置溶解进度。</summary>
        public void ApplyOfflinePose(float simSeconds, float progress)
        {
            SetProgress(progress);
            if (particles != null)
            {
                particles.Simulate(simSeconds, true, true);
            }
        }

        private void ApplyProgress(float value)
        {
            if (targetMaterial != null)
            {
                targetMaterial.SetFloat(ProgressId, value);
            }
        }
    }
}
