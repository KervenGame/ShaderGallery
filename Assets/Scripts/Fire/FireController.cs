using UnityEngine;

namespace ShaderGallery.Fire
{
    /// <summary>
    /// 无贴图火焰控制器：火焰本体随 _Time 自动流动，
    /// 脚本负责让火堆点光源做非周期闪烁并轻微晃动，让周围石头和地面被火光映动。
    /// 不写 MaterialParameterPanel 管理的参数，面板与灯光互不干扰。
    /// </summary>
    [DisallowMultipleComponent]
    public class FireController : MonoBehaviour
    {
        [Header("火光")]
        public Light fireLight;
        public float baseIntensity = 24f;
        public float flickerAmount = 0.3f;
        public float flickerSpeed = 6.5f;

        private Vector3 _lightHomeLocalPos;
        private bool _homeCached;
        private float _time;

        private void Awake()
        {
            CacheHomeIfNeeded();
        }

        private void CacheHomeIfNeeded()
        {
            // 离线预览不调用 Awake，第一次 ApplyPose 时惰性缓存场景里的原始局部位置
            if (!_homeCached && fireLight != null)
            {
                _lightHomeLocalPos = fireLight.transform.localPosition;
                _homeCached = true;
            }
        }

        private void Update()
        {
            _time += Time.deltaTime;
            ApplyPose(_time);
        }

        /// <summary>按指定秒数计算火光强度与位置（Play、预览渲染、GIF 渲染共用同一公式）。</summary>
        public void ApplyPose(float seconds)
        {
            if (fireLight == null)
            {
                return;
            }
            CacheHomeIfNeeded();

            float t = seconds * flickerSpeed;
            // 三个非整数比正弦叠加，模拟柴火的非周期跳动
            float n = Mathf.Sin(t) * 0.5f + Mathf.Sin(t * 1.73f + 1.1f) * 0.3f + Mathf.Sin(t * 2.61f + 2.4f) * 0.2f;
            fireLight.intensity = baseIntensity * Mathf.Max(0.2f, 1f + n * flickerAmount);
            fireLight.transform.localPosition = _lightHomeLocalPos + new Vector3(
                Mathf.Sin(t * 0.8f) * 0.06f,
                Mathf.Sin(t * 1.3f) * 0.08f,
                Mathf.Cos(t * 0.9f) * 0.06f);
        }
    }
}
