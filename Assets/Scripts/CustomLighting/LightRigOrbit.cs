using UnityEngine;

namespace ShaderGallery.CustomLighting
{
    /// <summary>
    /// 自定义光照展台：让主光源绕展台缓慢旋转，并让点光源做环绕动画。
    /// 旋转光源能直观暴露不同漫反射模型的差异（尤其是背光透射与掠射角行为）。
    /// </summary>
    public class LightRigOrbit : MonoBehaviour
    {
        [Header("绕展台旋转的主光")]
        [Tooltip("要旋转的平行光")]
        public Transform keyLight;
        [Tooltip("旋转速度（度/秒）")]
        public float keySpinSpeed = 14f;
        [Tooltip("俯仰角（度），决定光从多高照下来")]
        [Range(5f, 85f)]
        public float keyPitch = 28f;

        [Header("环绕点光")]
        [Tooltip("绕展台转的点光源")]
        public Transform[] pointLights = new Transform[0];
        [Tooltip("点光环绕速度（度/秒）")]
        public float pointSpinSpeed = 26f;
        [Tooltip("点光绕展台中心的高度")]
        public float pointHeight = 2.2f;
        [Tooltip("点光环绕半径")]
        public float pointRadius = 3.6f;

        private float _keyYaw;
        private float _pointAngle;

        private void Start()
        {
            if (keyLight != null)
            {
                _keyYaw = keyLight.eulerAngles.y;
            }
        }

        private void Update()
        {
            float dt = Time.deltaTime;

            if (keyLight != null)
            {
                // 平行光的"位置"无意义，直接改旋转来控制照射方向
                _keyYaw += keySpinSpeed * dt;
                keyLight.rotation = Quaternion.Euler(keyPitch, _keyYaw, 0f);
            }

            if (pointLights != null && pointLights.Length > 0)
            {
                _pointAngle += pointSpinSpeed * dt;
                for (int i = 0; i < pointLights.Length; i++)
                {
                    var light = pointLights[i];
                    if (light == null)
                    {
                        continue;
                    }

                    float angle = _pointAngle + i * (360f / pointLights.Length);
                    float rad = angle * Mathf.Deg2Rad;
                    light.position = new Vector3(
                        Mathf.Cos(rad) * pointRadius,
                        pointHeight + Mathf.Sin(rad * 2f) * 0.35f,
                        Mathf.Sin(rad) * pointRadius);
                }
            }
        }
    }
}
