using UnityEngine;

namespace ShaderGallery.ProximityDissolve
{
    /// <summary>
    /// 局部溶解驱动器：控制一颗“侵蚀核心”在物体群中游走，
    /// 只把核心世界坐标写入材质的 _DissolveCenter，不占用面板上的任何 Float 参数，
    /// 因此调参面板的侵蚀强度 / 半径滑条不会和自动动画互相覆盖。
    /// </summary>
    [DisallowMultipleComponent]
    public class ProximityDissolveController : MonoBehaviour
    {
        [Header("目标")]
        public Material targetMaterial;
        [Tooltip("可见的侵蚀核心小球；留空时自动创建一个由脚本驱动的坐标")]
        public Transform sourceOrb;
        public Light coreLight;

        [Header("自动游走轨迹（利萨茹曲线）")]
        public bool autoMove = true;
        public float orbitSpeed = 0.6f;
        public Vector3 orbitCenter = new Vector3(0f, 1.3f, 0f);
        public Vector3 orbitAmplitude = new Vector3(2.4f, 0.8f, 0.8f);

        [Header("交互")]
        [Tooltip("按住该键（默认鼠标右键）用光标牵引侵蚀核心")]
        public KeyCode steerKey = KeyCode.Mouse1;
        [Tooltip("按下切换自动游走 / 悬停")]
        public KeyCode toggleKey = KeyCode.Space;

        private static readonly int CenterId = Shader.PropertyToID("_DissolveCenter");

        private float _time;
        private Vector3 _currentPos;

        private void Start()
        {
            _currentPos = sourceOrb != null ? sourceOrb.position : EvaluateOrbitPosition(0f);
            Apply(_currentPos);
        }

        private void Update()
        {
            if (Input.GetKeyDown(toggleKey))
            {
                autoMove = !autoMove;
            }

            Vector3 targetPos = _currentPos;
            bool steering = Input.GetKey(steerKey) && Camera.main != null;

            if (steering)
            {
                Ray ray = Camera.main.ScreenPointToRay(Input.mousePosition);
                // 与“过轨迹中心、面向相机”的平面求交，把屏幕光标映射到三维空间
                var plane = new Plane(Camera.main.transform.forward, orbitCenter);
                if (plane.Raycast(ray, out float enter))
                {
                    targetPos = ray.GetPoint(enter);
                }
                _currentPos = Vector3.Lerp(_currentPos, targetPos, 1f - Mathf.Exp(-14f * Time.deltaTime));
            }
            else if (autoMove)
            {
                _time += Time.deltaTime;
                targetPos = EvaluateOrbitPosition(_time);
                _currentPos = Vector3.Lerp(_currentPos, targetPos, 1f - Mathf.Exp(-6f * Time.deltaTime));
            }

            Apply(_currentPos);

            if (coreLight != null)
            {
                float pulse = 0.85f + 0.25f * Mathf.Sin(_time * 9f) + 0.1f * Mathf.Sin(_time * 23f);
                coreLight.intensity = 10f * pulse;
            }
        }

        /// <summary>利萨茹轨迹（整数频率比，一个周期 2π/orbitSpeed 首尾相接）：在物体群之间穿梭。</summary>
        public Vector3 EvaluateOrbitPosition(float seconds)
        {
            float t = seconds * orbitSpeed;
            Vector3 offset = new Vector3(
                Mathf.Sin(t) * orbitAmplitude.x,
                Mathf.Sin(t * 2f + 0.6f) * orbitAmplitude.y,
                Mathf.Cos(t) * orbitAmplitude.z);
            return orbitCenter + offset;
        }

        /// <summary>直接把侵蚀核心放到指定世界坐标（交互脚本或离线预览用）。</summary>
        public void SetCenterPosition(Vector3 worldPos)
        {
            _currentPos = worldPos;
            Apply(worldPos);
        }

        /// <summary>离线预览 / GIF 渲染专用：按确定时间摆放核心并立即写入材质。</summary>
        public void SetOrbitTime(float seconds)
        {
            _time = seconds;
            autoMove = false;
            _currentPos = EvaluateOrbitPosition(seconds);
            Apply(_currentPos);
        }

        private void Apply(Vector3 position)
        {
            if (sourceOrb != null)
            {
                sourceOrb.position = position;
            }

            if (targetMaterial != null)
            {
                targetMaterial.SetVector(CenterId, new Vector4(position.x, position.y, position.z, 0f));
            }
        }

        private void OnValidate()
        {
            if (Application.isPlaying)
            {
                return;
            }

            Vector3 pos = sourceOrb != null ? sourceOrb.position : orbitCenter;
            Apply(pos);
        }
    }
}
