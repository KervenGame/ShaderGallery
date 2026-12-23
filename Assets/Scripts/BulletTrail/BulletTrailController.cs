using UnityEngine;

namespace ShaderGallery.BulletTrail
{
    /// <summary>
    /// 子弹拖尾演示驱动：3 枚发光弹丸沿交错螺旋弹道飞行，拖尾采用“相机朝向的程序化条带网格”渲染。
    /// 相比原生 TrailRenderer，程序化条带在编辑态离线渲染与 Play 模式下表现完全一致、首尾 UV 严格可控。
    /// 面板只改材质参数，本脚本只写网格顶点与弹丸 Transform。
    /// </summary>
    [DisallowMultipleComponent]
    public class BulletTrailController : MonoBehaviour
    {
        [Header("弹丸与条带网格")]
        public Transform[] bullets;
        [Tooltip("与 bullets 一一对应的拖尾 MeshFilter（使用本脚本写入的条带网格）")]
        public MeshFilter[] trailMeshes;

        [Header("运动")]
        public float orbitRadiusX = 2.3f;
        public float orbitRadiusZ = 1.3f;
        public float orbitHeightCenter = 1.45f;
        public float orbitHeightAmp = 0.85f;
        public float orbitSpeed = 1.6f;
        public float trailDuration = 0.85f;
        public float headWidth = 0.36f;

        [Header("交互")]
        public KeyCode pauseKey = KeyCode.Space;
        public bool autoPlay = true;

        private const int PoseSamples = 48;
        private float _time = 0.6f;

        private Vector3[] _verts;
        private Vector2[] _uvs;
        private int[] _tris;

        private void EnsureBuffers()
        {
            if (_verts != null) return;
            _verts = new Vector3[PoseSamples * 2];
            _uvs = new Vector2[PoseSamples * 2];
            _tris = new int[(PoseSamples - 1) * 6];
            for (int s = 0; s < PoseSamples - 1; s++)
            {
                int t = s * 6;
                int v = s * 2;
                _tris[t] = v;
                _tris[t + 1] = v + 2;
                _tris[t + 2] = v + 1;
                _tris[t + 3] = v + 1;
                _tris[t + 4] = v + 2;
                _tris[t + 5] = v + 3;
            }
        }

        private void Start()
        {
            EnsureBuffers();
            ApplyPoseInternal(_time);
        }

        private void Update()
        {
            if (Input.GetKeyDown(pauseKey))
            {
                autoPlay = !autoPlay;
            }

            if (!autoPlay)
            {
                return;
            }

            _time += Time.deltaTime;
            ApplyPoseInternal(_time);
        }

        /// <summary>单枚弹丸的确定性轨迹（整数频率比利萨茹曲线，周期 2π/orbitSpeed 闭合，多枚弹丸错开相位）。</summary>
        public Vector3 EvaluateBulletPosition(int index, float time)
        {
            float phase = index * (Mathf.PI * 2f / 3f);
            float t = time * orbitSpeed + phase;
            return new Vector3(
                Mathf.Sin(t) * orbitRadiusX,
                orbitHeightCenter + Mathf.Sin(t * 2f) * orbitHeightAmp,
                Mathf.Sin(t * 3f + phase) * orbitRadiusZ);
        }

        private void ApplyPoseInternal(float time)
        {
            EnsureBuffers();
            if (bullets == null) return;

            Vector3 camPos = Camera.main != null ? Camera.main.transform.position : new Vector3(0f, 2f, -7f);

            for (int i = 0; i < bullets.Length; i++)
            {
                if (bullets[i] == null) continue;
                bullets[i].position = EvaluateBulletPosition(i, time);

                if (trailMeshes == null || i >= trailMeshes.Length || trailMeshes[i] == null) continue;
                var filter = trailMeshes[i];
                var mesh = filter.sharedMesh;
                if (mesh == null) continue;

                for (int j = 0; j < PoseSamples; j++)
                {
                    // u = 0 最老尾点 → u = 1 当前弹头点
                    float u = (float)j / (PoseSamples - 1);
                    float sampleTime = time - (1f - u) * trailDuration;
                    Vector3 p = EvaluateBulletPosition(i, sampleTime);
                    Vector3 tangent = (EvaluateBulletPosition(i, sampleTime + 0.02f) -
                                       EvaluateBulletPosition(i, sampleTime - 0.02f)).normalized;

                    Vector3 side = Vector3.Cross(tangent, camPos - p);
                    if (side.sqrMagnitude < 1e-6f) side = Vector3.right;
                    side.Normalize();

                    float width = headWidth * Mathf.Lerp(0.05f, 1f, Mathf.Pow(u, 0.7f));
                    _verts[j * 2] = p - side * width * 0.5f;
                    _verts[j * 2 + 1] = p + side * width * 0.5f;
                    _uvs[j * 2] = new Vector2(u, 0f);
                    _uvs[j * 2 + 1] = new Vector2(u, 1f);
                }

                mesh.Clear();
                mesh.SetVertices(_verts);
                mesh.SetUVs(0, _uvs);
                mesh.SetTriangles(_tris, 0);
                mesh.RecalculateBounds();
            }
        }

        /// <summary>离线预览 / GIF 逐帧专用：按确定时间重建弹丸与条带网格。</summary>
        public void ApplyPose(float seconds)
        {
            _time = seconds;
            ApplyPoseInternal(seconds);
        }
    }
}
