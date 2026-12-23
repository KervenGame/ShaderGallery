using UnityEngine;

namespace ShaderGallery.MetalIce
{
    /// <summary>
    /// 不锈钢/冰晶演示驱动：缓慢旋转两组雕塑（旋转改变切线空间 View Direction，
    /// 从而驱动 Shader 内 UV 偏移产生流动金属纹与冰晶折射感）。只改 Transform，不写面板参数。
    /// </summary>
    [DisallowMultipleComponent]
    public class MetalIceController : MonoBehaviour
    {
        public Transform[] spinTargets;
        public float spinSpeed = 26f;
        public float bobAmplitude = 0.08f;
        public float bobSpeed = 1.3f;

        private Vector3[] _basePos;
        private float _time;

        private void Start()
        {
            CacheBase();
        }

        private void CacheBase()
        {
            if (spinTargets == null) return;
            _basePos = new Vector3[spinTargets.Length];
            for (int i = 0; i < spinTargets.Length; i++)
            {
                if (spinTargets[i] != null) _basePos[i] = spinTargets[i].position;
            }
        }

        private void Update()
        {
            if (_basePos == null) CacheBase();
            _time += Time.deltaTime;
            ApplyPose(_time);
        }

        public void ApplyPose(float seconds)
        {
            if (_basePos == null) CacheBase();
            if (spinTargets == null || _basePos == null) return;

            for (int i = 0; i < spinTargets.Length && i < _basePos.Length; i++)
            {
                var t = spinTargets[i];
                if (t == null) continue;
                t.Rotate(Vector3.up, spinSpeed * Time.deltaTime, Space.World);
                t.position = _basePos[i] + Vector3.up * (Mathf.Sin(seconds * bobSpeed + i * 1.3f) * bobAmplitude);
            }
        }

        /// <summary>离线确定性摆放（避免 Time.deltaTime 在编辑态为 0 导致不转）：按秒数设置绝对旋转角。</summary>
        public void ApplyOfflinePose(float seconds)
        {
            if (_basePos == null) CacheBase();
            if (spinTargets == null || _basePos == null) return;

            for (int i = 0; i < spinTargets.Length && i < _basePos.Length; i++)
            {
                var t = spinTargets[i];
                if (t == null) continue;
                t.rotation = Quaternion.Euler(0f, spinSpeed * seconds + i * 40f, 0f);
                t.position = _basePos[i] + Vector3.up * (Mathf.Sin(seconds * bobSpeed + i * 1.3f) * bobAmplitude);
            }
        }
    }
}
