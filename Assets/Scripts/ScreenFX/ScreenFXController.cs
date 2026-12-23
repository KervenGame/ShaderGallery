using UnityEngine;

namespace ShaderGallery.ScreenFX
{
    /// <summary>
    /// 屏幕后处理水波纹中心驱动：默认让波纹中心绕画面中央缓慢游走；
    /// 按住鼠标右键（或按鼠标位置）时把波纹中心移到光标处，便于定点观察扩散波环。
    /// 只写 Vector 属性 _RippleCenter，不影响 MaterialParameterPanel 的所有强度滑条。
    /// </summary>
    [DisallowMultipleComponent]
    public class ScreenFXController : MonoBehaviour
    {
        public Material targetMaterial;
        [Tooltip("波纹中心自动缓慢游走")]
        public bool autoDriftCenter = true;
        [Tooltip("按住该键让水波纹中心跟随鼠标")]
        public KeyCode followMouseKey = KeyCode.Mouse1;
        public KeyCode toggleKey = KeyCode.Space;

        private static readonly int RippleCenterId = Shader.PropertyToID("_RippleCenter");
        private float _time;

        private void Update()
        {
            if (Input.GetKeyDown(toggleKey))
            {
                autoDriftCenter = !autoDriftCenter;
            }

            Vector2 center;
            if (Input.GetKey(followMouseKey))
            {
                center = new Vector2(Input.mousePosition.x / Mathf.Max(Screen.width, 1),
                                     Input.mousePosition.y / Mathf.Max(Screen.height, 1));
            }
            else if (autoDriftCenter)
            {
                _time += Time.deltaTime;
                center = new Vector2(
                    0.5f + Mathf.Sin(_time * 0.65f) * 0.22f,
                    0.5f + Mathf.Cos(_time * 0.47f) * 0.16f);
            }
            else
            {
                return;
            }

            ApplyCenter(center);
        }

        public void SetCenter(Vector2 uvCenter)
        {
            autoDriftCenter = false;
            ApplyCenter(uvCenter);
        }

        private void ApplyCenter(Vector2 center)
        {
            if (targetMaterial != null)
            {
                targetMaterial.SetVector(RippleCenterId, new Vector4(center.x, center.y, 0f, 0f));
            }
        }
    }
}
