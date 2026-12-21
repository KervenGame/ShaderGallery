using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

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

                    triangles.Add(a);
                    triangles.Add(b);
                    triangles.Add(a + 1);

                    triangles.Add(a + 1);
                    triangles.Add(b);
                    triangles.Add(b + 1);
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
    }
}
