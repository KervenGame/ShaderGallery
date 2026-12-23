using UnityEngine;
using UnityEngine.UI;

namespace ShaderGallery.UITransition
{
    /// <summary>
    /// UI 过场控制器：自动在 0→1→0 之间往返过场并支持手动切换 4 种模式；
    /// 面板拖动 _Progress 或 _Mode 滑条时控制器采纳外部修改（不抢滑条）。
    /// 空格切换到下一种过场模式并从 0 重新演示一次。
    /// </summary>
    [DisallowMultipleComponent]
    public class UITransitionController : MonoBehaviour
    {
        [Header("目标")]
        public Material targetMaterial;
        public Text modeLabelText;

        [Header("自动演示")]
        public bool autoPlay = true;
        public bool autoCycleModes = true;
        public float progressSpeed = 0.6f;
        public float holdTime = 0.8f;
        public float autoModeSeconds = 6f;

        private static readonly int ProgressId = Shader.PropertyToID("_Progress");
        private static readonly int ModeId = Shader.PropertyToID("_Mode");

        private static readonly string[] ModeNames =
        {
            "噪声溶解", "斜切扫场", "圆形扩散", "百叶窗格"
        };

        private float _progress;
        private float _mode;
        private int _direction = 1;
        private float _holdTimer;
        private float _modeTimer;
        private bool _playing = true;

        private void Start()
        {
            if (targetMaterial != null)
            {
                _progress = targetMaterial.GetFloat(ProgressId);
                _mode = Mathf.Round(targetMaterial.GetFloat(ModeId));
            }
            _playing = autoPlay;
            UpdateLabel();
        }

        private void Update()
        {
            if (Input.GetKeyDown(KeyCode.Space))
            {
                _mode = Mathf.Repeat(_mode + 1f, 4f);
                if (targetMaterial != null) targetMaterial.SetFloat(ModeId, _mode);
                PlayFromStart();
            }

            if (targetMaterial == null)
            {
                return;
            }

            // 面板滑条外部改动检测（进度与模式分别检测）
            float matP = targetMaterial.GetFloat(ProgressId);
            if (Mathf.Abs(matP - _progress) > 0.012f)
            {
                _progress = Mathf.Clamp01(matP);
            }

            float matM = Mathf.Round(targetMaterial.GetFloat(ModeId));
            if (Mathf.Abs(matM - _mode) > 0.5f)
            {
                _mode = Mathf.Clamp(matM, 0f, 3f);
                _modeTimer = 0f;
            }

            if (_playing)
            {
                _modeTimer += Time.deltaTime;
                if (autoCycleModes && _modeTimer >= autoModeSeconds)
                {
                    _modeTimer = 0f;
                    _mode = Mathf.Repeat(_mode + 1f, 4f);
                    targetMaterial.SetFloat(ModeId, _mode);
                }

                if (_holdTimer > 0f)
                {
                    _holdTimer -= Time.deltaTime;
                }
                else
                {
                    _progress += progressSpeed * _direction * Time.deltaTime;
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
                    targetMaterial.SetFloat(ProgressId, _progress);
                }
            }

            UpdateLabel();
        }

        private void UpdateLabel()
        {
            if (modeLabelText == null)
            {
                return;
            }

            int idx = Mathf.Clamp(Mathf.RoundToInt(_mode), 0, 3);
            modeLabelText.text = string.Format("UI 过场模式：{0}   |   进度 {1:F0}%   |   空格切换模式", ModeNames[idx], _progress * 100f);
        }

        public void PlayFromStart()
        {
            _progress = 0f;
            _direction = 1;
            _holdTimer = 0f;
            _playing = true;
            autoPlay = true;
            if (targetMaterial != null)
            {
                targetMaterial.SetFloat(ProgressId, 0f);
            }
            UpdateLabel();
        }

        /// <summary>离线预览 / GIF 专用：精确设置进度与模式（进度停止自动推进，不改 public autoPlay）。</summary>
        public void ApplyOfflinePose(float progress, float mode)
        {
            _playing = false;
            _progress = Mathf.Clamp01(progress);
            _mode = Mathf.Clamp(Mathf.Round(mode), 0f, 3f);
            if (targetMaterial != null)
            {
                targetMaterial.SetFloat(ProgressId, _progress);
                targetMaterial.SetFloat(ModeId, _mode);
            }
            UpdateLabel();
        }
    }
}
