using UnityEngine;

namespace ShaderGallery.SpriteOutline2D
{
    /// <summary>
    /// 2D 描边展台控制器：只做三个小精灵的轻微上下浮动（改 Transform，不改材质 Float 参数），
    /// 让玩家在调描边宽度、彩虹或噪声滑条时画面保持生动。
    /// </summary>
    [DisallowMultipleComponent]
    public class SpriteOutline2DController : MonoBehaviour
    {
        public Transform[] floatTargets;
        public float floatAmplitude = 0.08f;
        public float floatSpeed = 1.8f;

        private Vector3[] _homePositions;
        private float _time;

        private void Start()
        {
            CacheHome();
        }

        private void CacheHome()
        {
            if (floatTargets == null) return;
            _homePositions = new Vector3[floatTargets.Length];
            for (int i = 0; i < floatTargets.Length; i++)
            {
                if (floatTargets[i] != null) _homePositions[i] = floatTargets[i].position;
            }
        }

        private void Update()
        {
            if (_homePositions == null)
            {
                CacheHome();
            }

            _time += Time.deltaTime;
            ApplyFloat(_time);
        }

        public void ApplyFloat(float seconds)
        {
            if (_homePositions == null)
            {
                CacheHome();
            }

            if (floatTargets == null || _homePositions == null) return;
            for (int i = 0; i < floatTargets.Length && i < _homePositions.Length; i++)
            {
                if (floatTargets[i] == null) continue;
                floatTargets[i].position = _homePositions[i] +
                    Vector3.up * (Mathf.Sin(seconds * floatSpeed + i * 1.7f) * floatAmplitude);
            }
        }

        /// <summary>离线预览 / GIF 用：先缓存基准点再按时间偏移，重复调用不会累积漂移。</summary>
        public void ApplyOfflinePose(float seconds)
        {
            ApplyFloat(seconds);
        }
    }
}
