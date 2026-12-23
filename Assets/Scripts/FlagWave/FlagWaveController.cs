using UnityEngine;

namespace ShaderGallery.FlagWave
{
    /// <summary>
    /// 红旗演示控制器：只做旗杆与旗面的轻微迎风转向摆动（改 Transform）。
    /// 旗面布料波动本身由 Shader 的 _Time 驱动，面板波浪/风速滑条实时直接生效，控制器不碰材质。
    /// </summary>
    [DisallowMultipleComponent]
    public class FlagWaveController : MonoBehaviour
    {
        public Transform flagPoleRoot;
        public float swayAngle = 6f;
        public float swaySpeed = 0.7f;

        private Quaternion _baseRot;
        private float _time;
        private bool _cached;

        private void Start()
        {
            CacheRot();
        }

        private void CacheRot()
        {
            if (flagPoleRoot != null && !_cached)
            {
                _baseRot = flagPoleRoot.rotation;
                _cached = true;
            }
        }

        private void Update()
        {
            CacheRot();
            _time += Time.deltaTime;
            ApplyPose(_time);
        }

        public void ApplyPose(float seconds)
        {
            CacheRot();
            if (flagPoleRoot == null) return;
            flagPoleRoot.rotation = _baseRot * Quaternion.Euler(0f, Mathf.Sin(seconds * swaySpeed) * swayAngle, 0f);
        }
    }
}
