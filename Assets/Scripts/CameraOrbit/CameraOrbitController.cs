using UnityEngine;

namespace ShaderGallery.CameraOrbit
{
    /// <summary>
    /// 展台相机环绕控制：拖拽旋转、滚轮缩放。
    /// </summary>
    public class CameraOrbitController : MonoBehaviour
    {
        [Header("目标")]
        public Transform target;

        [Header("旋转")]
        public float rotationSpeed = 120f;
        public float minYaw = -180f;
        public float maxYaw = 180f;

        [Header("缩放")]
        public float zoomSpeed = 5f;
        public float minDistance = 2f;
        public float maxDistance = 10f;

        [Header("初始角度")]
        [Tooltip("运行时进入场景时的俯视角（度）")]
        public float initialPitch = 15f;

        private float _distance;
        private float _yaw;
        private float _pitch;

        private void Start()
        {
            if (target == null)
            {
                Debug.LogWarning("[CameraOrbit] 未设置 target，请在 Inspector 中拖入展台物体");
                enabled = false;
                return;
            }

            _pitch = initialPitch;
            _distance = Vector3.Distance(transform.position, target.position);
            UpdateTransform();
        }

        private void LateUpdate()
        {
            if (target == null) return;

            if (Input.GetMouseButton(0))
            {
                _yaw += Input.GetAxis("Mouse X") * rotationSpeed * Time.deltaTime;
                _pitch -= Input.GetAxis("Mouse Y") * rotationSpeed * 0.5f * Time.deltaTime;
                _pitch = Mathf.Clamp(_pitch, -20f, 80f);
            }

            _distance -= Input.mouseScrollDelta.y * zoomSpeed * Time.deltaTime * 10f;
            _distance = Mathf.Clamp(_distance, minDistance, maxDistance);

            UpdateTransform();
        }

        private void UpdateTransform()
        {
            var rot = Quaternion.Euler(_pitch, _yaw, 0f);
            transform.position = target.position + rot * new Vector3(0f, 0f, -_distance);
            transform.LookAt(target.position);
        }
    }
}
