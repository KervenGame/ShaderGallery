using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace ShaderGallery.EditorTools
{
    /// <summary>程序化网格工厂：生成并缓存常用网格资源。</summary>
    public static class MeshFactory
    {
        private const string SphereMeshPath = "Assets/Meshes/HighPolySphere.asset";

        /// <summary>
        /// 高精度球体（默认 96x64）。Unity 自带 Sphere 面数太少，
        /// 顶点位移类效果会出现明显棱角，因此这里程序化生成并缓存为资源。
        /// </summary>
        public static Mesh GetHighPolySphere(int longitude = 96, int latitude = 64)
        {
            var cached = AssetDatabase.LoadAssetAtPath<Mesh>(SphereMeshPath);
            if (cached != null)
            {
                return cached;
            }

            Directory.CreateDirectory(Path.GetDirectoryName(SphereMeshPath));

            var vertices = new List<Vector3>();
            var normals = new List<Vector3>();
            var uvs = new List<Vector2>();
            var triangles = new List<int>();

            for (int lat = 0; lat <= latitude; lat++)
            {
                float v = (float)lat / latitude;
                float phi = v * Mathf.PI;

                for (int lon = 0; lon <= longitude; lon++)
                {
                    float u = (float)lon / longitude;
                    float theta = u * Mathf.PI * 2f;

                    var n = new Vector3(
                        Mathf.Sin(phi) * Mathf.Cos(theta),
                        Mathf.Cos(phi),
                        Mathf.Sin(phi) * Mathf.Sin(theta));

                    vertices.Add(n * 0.5f);
                    normals.Add(n);
                    uvs.Add(new Vector2(u, 1f - v));
                }
            }

            int row = longitude + 1;
            for (int lat = 0; lat < latitude; lat++)
            {
                for (int lon = 0; lon < longitude; lon++)
                {
                    int a = lat * row + lon;
                    int b = a + row;

                    // 绕序必须与顶点法线同向（逆时针为正面），否则 Cull Back 会剔掉外表面，
                    // 反向外扩描边也会把整颗球涂成描边色
                    triangles.Add(a);
                    triangles.Add(a + 1);
                    triangles.Add(b);

                    triangles.Add(a + 1);
                    triangles.Add(b + 1);
                    triangles.Add(b);
                }
            }

            var mesh = new Mesh { name = "HighPolySphere" };
            mesh.SetVertices(vertices);
            mesh.SetNormals(normals);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateBounds();
            mesh.UploadMeshData(false);

            AssetDatabase.CreateAsset(mesh, SphereMeshPath);
            return mesh;
        }

        private const string TorusMeshPath = "Assets/Meshes/Torus.asset";

        /// <summary>圆环网格，用作溶解演示的主体（有内外壁，能看出烧穿的效果）。</summary>
        public static Mesh GetTorus(int majorSegments = 96, int minorSegments = 48,
                                    float majorRadius = 0.5f, float minorRadius = 0.2f)
        {
            var cached = AssetDatabase.LoadAssetAtPath<Mesh>(TorusMeshPath);
            if (cached != null)
            {
                return cached;
            }

            Directory.CreateDirectory(Path.GetDirectoryName(TorusMeshPath));

            var vertices = new List<Vector3>();
            var normals = new List<Vector3>();
            var uvs = new List<Vector2>();
            var triangles = new List<int>();

            for (int i = 0; i <= majorSegments; i++)
            {
                float u = (float)i / majorSegments;
                float theta = u * Mathf.PI * 2f;

                var center = new Vector3(Mathf.Cos(theta) * majorRadius, 0f, Mathf.Sin(theta) * majorRadius);
                var dirOut = new Vector3(Mathf.Cos(theta), 0f, Mathf.Sin(theta));

                for (int j = 0; j <= minorSegments; j++)
                {
                    float v = (float)j / minorSegments;
                    float phi = v * Mathf.PI * 2f;

                    var normal = dirOut * Mathf.Cos(phi) + Vector3.up * Mathf.Sin(phi);
                    vertices.Add(center + normal * minorRadius);
                    normals.Add(normal);
                    uvs.Add(new Vector2(u, v));
                }
            }

            int ring = minorSegments + 1;
            for (int i = 0; i < majorSegments; i++)
            {
                for (int j = 0; j < minorSegments; j++)
                {
                    int a = i * ring + j;
                    int b = a + ring;

                    triangles.Add(a);
                    triangles.Add(a + 1);
                    triangles.Add(b);

                    triangles.Add(a + 1);
                    triangles.Add(b + 1);
                    triangles.Add(b);
                }
            }

            var mesh = new Mesh { name = "Torus" };
            mesh.SetVertices(vertices);
            mesh.SetNormals(normals);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateBounds();
            mesh.UploadMeshData(false);

            AssetDatabase.CreateAsset(mesh, TorusMeshPath);
            return mesh;
        }

        private const string ThinRingMeshPath = "Assets/Meshes/ThinRing.asset";

        /// <summary>细管霓虹圆环网格（在 XZ 平面），用作目标靶环 / 装饰光环，避免默认 Torus 管径过粗。</summary>
        public static Mesh GetThinRingMesh(int majorSegments = 96, int minorSegments = 16,
                                          float majorRadius = 0.46f, float minorRadius = 0.022f)
        {
            var cached = AssetDatabase.LoadAssetAtPath<Mesh>(ThinRingMeshPath);
            if (cached != null)
            {
                return cached;
            }

            var vertices = new List<Vector3>();
            var normals = new List<Vector3>();
            var uvs = new List<Vector2>();
            var triangles = new List<int>();

            for (int i = 0; i <= majorSegments; i++)
            {
                float u = (float)i / majorSegments;
                float theta = u * Mathf.PI * 2f;
                Vector3 center = new Vector3(Mathf.Cos(theta) * majorRadius, 0f, Mathf.Sin(theta) * majorRadius);
                Vector3 dirOut = new Vector3(Mathf.Cos(theta), 0f, Mathf.Sin(theta));

                for (int j = 0; j <= minorSegments; j++)
                {
                    float v = (float)j / minorSegments;
                    float phi = v * Mathf.PI * 2f;
                    Vector3 normal = dirOut * Mathf.Cos(phi) + Vector3.up * Mathf.Sin(phi);
                    vertices.Add(center + normal * minorRadius);
                    normals.Add(normal);
                    uvs.Add(new Vector2(u, v));
                }
            }

            int ring = minorSegments + 1;
            for (int i = 0; i < majorSegments; i++)
            {
                for (int j = 0; j < minorSegments; j++)
                {
                    int a = i * ring + j;
                    int b = a + ring;
                    triangles.Add(a);
                    triangles.Add(a + 1);
                    triangles.Add(b);

                    triangles.Add(a + 1);
                    triangles.Add(b + 1);
                    triangles.Add(b);
                }
            }

            var mesh = new Mesh { name = "ThinRing" };
            mesh.SetVertices(vertices);
            mesh.SetNormals(normals);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateBounds();
            mesh.UploadMeshData(false);
            AssetDatabase.CreateAsset(mesh, ThinRingMeshPath);
            return mesh;
        }

        private const string FlagMeshPath = "Assets/Meshes/FlagMesh.asset";

        /// <summary>
        /// 旗面细分网格：位于本地 XY 平面，左边缘 x=0 固定在旗杆上（UV.x=0），右侧自由端 UV.x=1。
        /// </summary>
        public static Mesh GetFlagMesh(float width = 2.4f, float height = 1.5f, int segX = 80, int segY = 48)
        {
            var cached = AssetDatabase.LoadAssetAtPath<Mesh>(FlagMeshPath);
            if (cached != null)
            {
                return cached;
            }

            var vertices = new List<Vector3>();
            var normals = new List<Vector3>();
            var uvs = new List<Vector2>();
            var triangles = new List<int>();

            int row = segX + 1;
            for (int y = 0; y <= segY; y++)
            {
                float v = (float)y / segY;
                for (int x = 0; x <= segX; x++)
                {
                    float u = (float)x / segX;
                    vertices.Add(new Vector3(u * width, v * height, 0f));
                    normals.Add(new Vector3(0f, 0f, 1f));
                    uvs.Add(new Vector2(u, v));
                }
            }

            for (int y = 0; y < segY; y++)
            {
                for (int x = 0; x < segX; x++)
                {
                    int a = y * row + x;
                    int b = a + row;
                    // 绕序与 HighPolySphere 保持一致（Cross(v1-v0, v2-v0) 指向 +Z 法线）
                    triangles.Add(a);
                    triangles.Add(a + 1);
                    triangles.Add(b);

                    triangles.Add(a + 1);
                    triangles.Add(b + 1);
                    triangles.Add(b);
                }
            }

            var mesh = new Mesh { name = "FlagMesh" };
            mesh.SetVertices(vertices);
            mesh.SetNormals(normals);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateBounds();
            mesh.UploadMeshData(false);

            AssetDatabase.CreateAsset(mesh, FlagMeshPath);
            return mesh;
        }

        private const string WaterPlaneMeshPath = "Assets/Meshes/WaterPlane.asset";

        /// <summary>
        /// 卡通水面网格：中心密、四周疏的变形网格（边长 size，XZ 平面）。
        /// 近处顶点足够密才能看清顶点波浪，远处稀疏一些节省面数。
        /// </summary>
        public static Mesh GetWaterPlane(float size = 160f, int segments = 320, float warp = 1.8f)
        {
            var cached = AssetDatabase.LoadAssetAtPath<Mesh>(WaterPlaneMeshPath);
            if (cached != null)
            {
                return cached;
            }

            Directory.CreateDirectory(Path.GetDirectoryName(WaterPlaneMeshPath));

            var vertices = new List<Vector3>();
            var normals = new List<Vector3>();
            var uvs = new List<Vector2>();
            var triangles = new List<int>();

            int row = segments + 1;
            for (int z = 0; z <= segments; z++)
            {
                float v = (float)z / segments * 2f - 1f;
                float pz = Mathf.Sign(v) * Mathf.Pow(Mathf.Abs(v), warp) * (size * 0.5f);

                for (int x = 0; x <= segments; x++)
                {
                    float u = (float)x / segments * 2f - 1f;
                    float px = Mathf.Sign(u) * Mathf.Pow(Mathf.Abs(u), warp) * (size * 0.5f);

                    vertices.Add(new Vector3(px, 0f, pz));
                    normals.Add(Vector3.up);
                    uvs.Add(new Vector2((float)x / segments, (float)z / segments));
                }
            }

            for (int z = 0; z < segments; z++)
            {
                for (int x = 0; x < segments; x++)
                {
                    int a = z * row + x;
                    int b = a + row;

                    // 面朝上（+Y）
                    // 绕序必须与顶点法线同向（逆时针为正面），否则 Cull Back 会剔掉外表面，
                    // 反向外扩描边也会把整颗球涂成描边色
                    triangles.Add(a);
                    triangles.Add(a + 1);
                    triangles.Add(b);

                    triangles.Add(a + 1);
                    triangles.Add(b + 1);
                    triangles.Add(b);
                }
            }

            // 顶点数超过 65535（321×321），必须用 32 位索引，否则远处三角形索引会回绕、水面缺块
            var mesh = new Mesh { name = "WaterPlane", indexFormat = IndexFormat.UInt32 };
            mesh.SetVertices(vertices);
            mesh.SetNormals(normals);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateBounds();
            mesh.UploadMeshData(false);

            AssetDatabase.CreateAsset(mesh, WaterPlaneMeshPath);
            return mesh;
        }
    }
}

