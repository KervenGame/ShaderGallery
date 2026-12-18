using UnityEngine;

namespace ShaderGallery.EnergyOrb
{
    /// <summary>
    /// 能量球演示控制：缓慢自转 + 上下浮动 + 整体缩放呼吸。
    /// </summary>
    [DisallowMultipleComponent]
    public class EnergyOrbMotion : MonoBehaviour
    {
        [Header("自转")]
        public float rotateSpeed = 20f;

        [Header("浮动")]
        public float floatAmplitude = 0.12f;
        public float floatSpeed = 1.2f;

        [Header("呼吸缩放")]
        public float breathAmplitude = 0.05f;
        public float breathSpeed = 1.6f;

        private Vector3 _origin;
        private Vector3 _baseScale;
        private float _phase;

        private void Awake()
        {
            _origin = transform.position;
            _baseScale = transform.localScale;
            _phase = Random.Range(0f, Mathf.PI * 2f);
        }

        private void Update()
        {
            float t = Time.time + _phase;

            transform.Rotate(Vector3.up, rotateSpeed * Time.deltaTime, Space.World);
            transform.position = _origin + Vector3.up * (Mathf.Sin(t * floatSpeed) * floatAmplitude);

            float breath = 1f + Mathf.Sin(t * breathSpeed) * breathAmplitude;
            transform.localScale = _baseScale * breath;
        }
    }
}
