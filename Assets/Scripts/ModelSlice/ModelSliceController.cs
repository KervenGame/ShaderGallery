using UnityEngine;

namespace ShaderGallery.ModelSlice
{
    /// <summary>
    /// 模型裁切驱动器：按材质上的 _SliceTilt / _SliceYaw 计算切割平面法线，
    /// 根据目标物体集合的世界包围盒把进度映射到法向投影区间 [min, max]，
    /// 并同步移动/旋转/缩放“激光切面指示面片”。
    /// 面板的 _SliceProgress 滑条可直接覆盖进度（控制器检测到外部改动会采纳新值）。
    /// </summary>
    [DisallowMultipleComponent]
    public class ModelSliceController : MonoBehaviour
    {
        [Header("目标")]
        public Material targetMaterial;
        [Tooltip("参与整体裁切范围的渲染器（多个物体共用一把切刀）")]
        public Renderer[] targetRenderers;
        [Tooltip("激光切面指示面片（Quad，根节点）")]
        public Transform planeVisual;

        [Header("播放")]
        public float speed = 0.28f;
        public float holdTime = 0.8f;
        public bool pingPong = true;
        public bool autoPlay = true;
        [Range(0f, 1f)]
        public float initialProgress = 0.38f;

        [Header("按键")]
        public KeyCode triggerKey = KeyCode.Space;

        private static readonly int ProgressId = Shader.PropertyToID("_SliceProgress");
        private static readonly int TiltId = Shader.PropertyToID("_SliceTilt");
        private static readonly int YawId = Shader.PropertyToID("_SliceYaw");
        private static readonly int OriginId = Shader.PropertyToID("_SliceOrigin");
        private static readonly int MinId = Shader.PropertyToID("_SliceMin");
        private static readonly int MaxId = Shader.PropertyToID("_SliceMax");

        private float _progress;
        private int _direction = 1;
        private float _holdTimer;
        private bool _playing;

        /// <summary>与 Shader 中 GetSliceNormal 完全一致的法线公式。</summary>
        public static Vector3 ComputePlaneNormal(float tiltDeg, float yawDeg)
        {
            float t = tiltDeg * Mathf.Deg2Rad;
            float y = yawDeg * Mathf.Deg2Rad;
            return new Vector3(Mathf.Sin(y) * Mathf.Sin(t), Mathf.Cos(t), Mathf.Cos(y) * Mathf.Sin(t)).normalized;
        }

        private void Start()
        {
            _progress = Mathf.Clamp01(initialProgress);
            _playing = autoPlay;
            if (targetMaterial != null)
            {
                targetMaterial.SetFloat(ProgressId, _progress);
            }
            ApplyPlane();
        }

        private void Update()
        {
            if (Input.GetKeyDown(triggerKey))
            {
                PlayFromStart();
            }

            if (targetMaterial == null)
            {
                return;
            }

            // 面板滑条手动拖动时，材质里的值与内部值不一致 → 采纳外部值继续推进
            float matValue = targetMaterial.GetFloat(ProgressId);
            if (Mathf.Abs(matValue - _progress) > 0.015f)
            {
                _progress = Mathf.Clamp01(matValue);
            }

            if (_playing)
            {
                if (_holdTimer > 0f)
                {
                    _holdTimer -= Time.deltaTime;
                }
                else
                {
                    _progress += speed * _direction * Time.deltaTime;
                    if (_progress >= 1f)
                    {
                        _progress = 1f;
                        if (pingPong) { _direction = -1; _holdTimer = holdTime; } else { _playing = false; }
                    }
                    else if (_progress <= 0f)
                    {
                        _progress = 0f;
                        if (pingPong) { _direction = 1; _holdTimer = holdTime; } else { _playing = false; }
                    }
                    targetMaterial.SetFloat(ProgressId, _progress);
                }
            }

            ApplyPlane();
        }

        public void PlayFromStart()
        {
            _progress = 0f;
            _direction = 1;
            _holdTimer = 0f;
            _playing = true;
            if (targetMaterial != null)
            {
                targetMaterial.SetFloat(ProgressId, _progress);
            }
            ApplyPlane();
        }

        /// <summary>直接设置进度（0~1），停止自动播放并刷新切面。</summary>
        public void SetProgress(float value)
        {
            _progress = Mathf.Clamp01(value);
            _playing = false;
            if (targetMaterial != null)
            {
                targetMaterial.SetFloat(ProgressId, _progress);
            }
            ApplyPlane();
        }

        /// <summary>按当前 _SliceProgress / _SliceTilt / _SliceYaw 重算区间与指示面片（编辑模式与预览可用）。</summary>
        public void ApplyPlane()
        {
            if (targetMaterial == null || targetRenderers == null || targetRenderers.Length == 0)
            {
                return;
            }

            Vector3 normal = ComputePlaneNormal(targetMaterial.GetFloat(TiltId), targetMaterial.GetFloat(YawId));

            Vector3 sumCenter = Vector3.zero;
            int validCount = 0;
            foreach (var r in targetRenderers)
            {
                if (r == null) continue;
                sumCenter += r.bounds.center;
                validCount++;
            }
            if (validCount == 0)
            {
                return;
            }
            Vector3 origin = sumCenter / validCount;

            float minP = float.MaxValue;
            float maxP = float.MinValue;
            float minR = float.MaxValue, maxR = float.MinValue;
            float minU = float.MaxValue, maxU = float.MinValue;

            // 面片局部坐标轴：localZ = 平面法线，localY 尽量朝上
            Vector3 uAxis = Vector3.ProjectOnPlane(Vector3.up, normal);
            if (uAxis.sqrMagnitude < 0.0001f) uAxis = Vector3.ProjectOnPlane(Vector3.forward, normal);
            uAxis.Normalize();
            Vector3 rAxis = Vector3.Cross(uAxis, normal).normalized;

            foreach (var r in targetRenderers)
            {
                if (r == null) continue;
                Bounds b = r.bounds;
                for (int i = 0; i < 8; i++)
                {
                    Vector3 corner = b.center + Vector3.Scale(b.extents, new Vector3(
                        (i & 1) == 0 ? -1f : 1f,
                        (i & 2) == 0 ? -1f : 1f,
                        (i & 4) == 0 ? -1f : 1f));
                    Vector3 rel = corner - origin;
                    float p = Vector3.Dot(rel, normal);
                    minP = Mathf.Min(minP, p);
                    maxP = Mathf.Max(maxP, p);

                    float pr = Vector3.Dot(rel, rAxis);
                    float pu = Vector3.Dot(rel, uAxis);
                    minR = Mathf.Min(minR, pr); maxR = Mathf.Max(maxR, pr);
                    minU = Mathf.Min(minU, pu); maxU = Mathf.Max(maxU, pu);
                }
            }

            float span = Mathf.Max(maxP - minP, 0.1f);
            float pad = span * 0.08f + 0.05f;
            float sMin = minP - pad;
            float sMax = maxP + pad;

            targetMaterial.SetVector(OriginId, new Vector4(origin.x, origin.y, origin.z, 0f));
            targetMaterial.SetFloat(MinId, sMin);
            targetMaterial.SetFloat(MaxId, sMax);

            if (planeVisual != null)
            {
                float progress = targetMaterial.GetFloat(ProgressId);
                // 与 Shader EvalSliceRemain 一致：进度 0 切平面在上，进度 1 切平面落到底
                float offset = Mathf.Lerp(sMax, sMin, progress);
                planeVisual.SetPositionAndRotation(origin + normal * offset, Quaternion.LookRotation(normal, uAxis));
                planeVisual.localScale = new Vector3((maxR - minR) * 1.16f, (maxU - minU) * 1.16f, 1f);
            }
        }

        private void OnValidate()
        {
            if (!Application.isPlaying)
            {
                ApplyPlane();
            }
        }
    }
}
