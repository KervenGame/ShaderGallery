using UnityEngine;

namespace ShaderGallery.ScreenRefraction
{
    /// <summary>
    /// 屏幕空间折射演示的动画驱动器：让玻璃方块 / 圆环缓慢旋转、上下浮动。
    /// 球体本身静止放在地面上，避免穿模。
    /// 所有玻璃物体共享同一个材质，因此这里只动 Transform，不写材质属性，
    /// 这样不会和 MaterialParameterPanel 的实时调参互相覆盖。
    /// </summary>
    public class ScreenRefractionController : MonoBehaviour
    {
        [Header("旋转")]
        [Tooltip("需要绕世界 Y 轴旋转的物体（方块、圆环）")]
        public Transform[] spinTargets = new Transform[0];
        [Tooltip("旋转速度（度/秒）")]
        public float spinSpeed = 18f;

        [Header("浮动")]
        [Tooltip("上下浮动的物体")]
        public Transform[] bobTargets = new Transform[0];
        [Tooltip("浮动振幅（米）")]
        public float bobAmplitude = 0.08f;
        [Tooltip("浮动速度")]
        public float bobSpeed = 0.8f;
        [Tooltip("相邻物体之间的相位差")]
        public float bobPhaseStep = 1.3f;

        private Vector3[] _bobBasePositions;

        private void Start()
        {
            _bobBasePositions = new Vector3[bobTargets.Length];
            for (int i = 0; i < bobTargets.Length; i++)
            {
                _bobBasePositions[i] = bobTargets[i] != null ? bobTargets[i].position : Vector3.zero;
            }
        }

        private void Update()
        {
            float dt = Time.deltaTime;

            foreach (var target in spinTargets)
            {
                if (target != null)
                {
                    target.Rotate(Vector3.up, spinSpeed * dt, Space.World);
                }
            }

            if (_bobBasePositions == null || _bobBasePositions.Length != bobTargets.Length)
            {
                return;
            }

            float t = Time.time * bobSpeed;
            for (int i = 0; i < bobTargets.Length; i++)
            {
                var target = bobTargets[i];
                if (target == null)
                {
                    continue;
                }

                float offset = Mathf.Sin(t + i * bobPhaseStep) * bobAmplitude;
                target.position = _bobBasePositions[i] + Vector3.up * offset;
            }
        }
    }
}
