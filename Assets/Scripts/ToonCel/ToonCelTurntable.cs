using UnityEngine;

namespace ShaderGallery.ToonCel
{
    /// <summary>
    /// 卡渲展台动画：整体缓慢转台 + 轻微呼吸缩放。
    /// 只动 Transform，不写材质属性，避免覆盖 MaterialParameterPanel 的实时调参。
    /// </summary>
    public class ToonCelTurntable : MonoBehaviour
    {
        [Header("转台")]
        [Tooltip("绕世界 Y 轴旋转速度（度/秒）")]
        public float spinSpeed = 22f;

        [Header("呼吸")]
        [Tooltip("缩放振幅，0 关闭")]
        [Range(0f, 0.2f)]
        public float breatheAmount = 0.035f;
        [Tooltip("呼吸速度")]
        public float breatheSpeed = 1.6f;

        private Vector3 _baseScale;

        private void Start()
        {
            _baseScale = transform.localScale;
        }

        private void Update()
        {
            transform.Rotate(Vector3.up, spinSpeed * Time.deltaTime, Space.World);

            if (breatheAmount > 0f)
            {
                float k = 1f + Mathf.Sin(Time.time * breatheSpeed) * breatheAmount;
                // 竖向放大时横向略收，保持体积感
                transform.localScale = new Vector3(
                    _baseScale.x / Mathf.Sqrt(k),
                    _baseScale.y * k,
                    _baseScale.z / Mathf.Sqrt(k));
            }
        }
    }
}
