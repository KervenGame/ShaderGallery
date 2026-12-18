using UnityEngine;

namespace ShaderGallery.Hologram
{
    /// <summary>
    /// 让物体缓慢自转，并周期性做一次"信号抖动"，用于全息投影演示。
    /// </summary>
    [DisallowMultipleComponent]
    public class HologramSpinner : MonoBehaviour
    {
        [Header("自转")]
        [Tooltip("每秒旋转的角度（世界 Y 轴）")]
        public float rotateSpeed = 25f;

        [Header("信号抖动")]
        [Tooltip("是否开启周期性位置抖动")]
        public bool enableGlitch = true;
        [Tooltip("抖动间隔（秒）")]
        public float glitchInterval = 3f;
        [Tooltip("抖动幅度（米）")]
        public float glitchAmplitude = 0.03f;

        private Vector3 _origin;
        private float _nextGlitchTime;
        private float _glitchEndTime;

        private void Awake()
        {
            _origin = transform.position;
            _nextGlitchTime = Time.time + glitchInterval;
        }

        private void Update()
        {
            transform.Rotate(Vector3.up, rotateSpeed * Time.deltaTime, Space.World);

            if (!enableGlitch)
            {
                return;
            }

            if (Time.time >= _nextGlitchTime)
            {
                _nextGlitchTime = Time.time + glitchInterval;
                _glitchEndTime = Time.time + 0.12f;
            }

            if (Time.time < _glitchEndTime)
            {
                transform.position = _origin + new Vector3(
                    Random.Range(-glitchAmplitude, glitchAmplitude),
                    Random.Range(-glitchAmplitude, glitchAmplitude),
                    0f);
            }
            else
            {
                transform.position = _origin;
            }
        }
    }
}
