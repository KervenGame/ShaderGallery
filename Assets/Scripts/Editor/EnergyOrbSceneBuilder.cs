using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using ShaderGallery.CameraOrbit;
using ShaderGallery.EnergyOrb;
using ShaderGallery.ParameterPanel;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace ShaderGallery.EditorTools
{
    /// <summary>
    /// 一键生成能量球演示场景：材质 + 场景 + 挂载脚本。
    /// 菜单：ShaderGallery/构建能量球场景
    /// </summary>
    public static class EnergyOrbSceneBuilder
    {
        private const string ShaderPath = "Assets/Shaders/EnergyOrb.shader";
        private const string MaterialPath = "Assets/Materials/EnergyOrb.mat";
        private const string ScenePath = "Assets/Demo/Scenes/EnergyOrb.unity";

        public static void BuildAll()
        {
            BuildMaterial();
            BuildScene();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[EnergyOrbSceneBuilder] 能量球场景构建完成: " + ScenePath);
        }

        [MenuItem("ShaderGallery/构建能量球场景")]
        public static void BuildAllFromMenu()
        {
            BuildAll();
            EditorUtility.DisplayDialog("完成", "能量球演示场景已生成，正在打开。", "好的");
            EditorSceneManager.OpenScene(ScenePath);
        }

        private static Shader LoadShader()
        {
            var shader = AssetDatabase.LoadAssetAtPath<Shader>(ShaderPath);
            if (shader == null)
            {
                throw new FileNotFoundException("找不到 Shader: " + ShaderPath);
            }
            return shader;
        }

        public static Material BuildMaterial()
        {
            Directory.CreateDirectory(Path.GetDirectoryName(MaterialPath));

            var shader = LoadShader();
            var material = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
            if (material == null)
            {
                material = new Material(shader) { name = "EnergyOrb" };
                AssetDatabase.CreateAsset(material, MaterialPath);
            }
            else
            {
                material.shader = shader;
            }

            material.SetColor("_BaseColor", new Color(0.1f, 0.5f, 1f, 1f));
            material.SetColor("_EdgeColor", new Color(0.6f, 0.95f, 1f, 1f));
            material.SetColor("_CoreColor", new Color(0.45f, 0.85f, 1f, 1f));
            material.SetFloat("_Intensity", 3.2f);
            material.SetFloat("_Alpha", 1f);
            material.SetFloat("_WaveHeight", 0.014f);
            material.SetFloat("_WaveSpeed", 1.6f);
            material.SetFloat("_WaveFrequency", 5.5f);
            material.SetFloat("_NoiseScale", 5f);
            material.SetFloat("_FlowSpeed1", 0.32f);
            material.SetFloat("_FlowSpeed2", -0.21f);
            material.SetFloat("_FlowStrength", 0.6f);
            material.SetFloat("_FresnelPower", 2f);
            material.SetFloat("_PulseSpeed", 1.8f);
            material.SetFloat("_PulseAmount", 0.18f);

            EditorUtility.SetDirty(material);
            return material;
        }

        private const string SphereMeshPath = "Assets/Meshes/HighPolySphere.asset";

        /// <summary>
        /// 生成一张高精度球体网格并缓存为资源。
        /// 顶点波动需要足够的顶点密度，Unity 自带的 Sphere 面数太少，会显得棱角明显。
        /// </summary>
        private static Mesh GetHighPolySphereMesh(int longitude, int latitude)
        {
            var cached = AssetDatabase.LoadAssetAtPath<Mesh>(SphereMeshPath);
            if (cached != null)
            {
                return cached;
            }

            Directory.CreateDirectory(Path.GetDirectoryName(SphereMeshPath));

            var vertices = new System.Collections.Generic.List<Vector3>();
            var normals = new System.Collections.Generic.List<Vector3>();
            var uvs = new System.Collections.Generic.List<Vector2>();
            var triangles = new System.Collections.Generic.List<int>();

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

        /// <summary>创建全局 Volume，开启 Bloom 让能量球边缘发光。</summary>
        private static void BuildBloomVolume()
        {
            const string volumePath = "Assets/Settings/EnergyOrbVolumeProfile.asset";

            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(volumePath);
            if (profile == null)
            {
                profile = ScriptableObject.CreateInstance<VolumeProfile>();
                AssetDatabase.CreateAsset(profile, volumePath);
            }

            if (!profile.TryGet<Bloom>(out var bloom))
            {
                bloom = profile.Add<Bloom>(true);
                bloom.name = "Bloom";
                bloom.hideFlags = HideFlags.HideInHierarchy;
                AssetDatabase.AddObjectToAsset(bloom, profile);
            }

            bloom.active = true;
            bloom.intensity.Override(0.55f);
            bloom.threshold.Override(1.05f);
            bloom.scatter.Override(0.7f);
            bloom.tint.Override(new Color(0.6f, 0.9f, 1f));
            bloom.highQualityFiltering.Override(true);

            EditorUtility.SetDirty(profile);

            var volumeGo = new GameObject("PostProcessVolume");
            var volume = volumeGo.AddComponent<Volume>();
            volume.isGlobal = true;
            volume.priority = 1f;
            volume.sharedProfile = profile;
        }

        public static void BuildScene()
        {
            var material = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
            if (material == null)
            {
                material = BuildMaterial();
            }

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            RenderSettings.skybox = null;
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.06f, 0.07f, 0.1f);
            RenderSettings.fog = false;
            RenderSettings.defaultReflectionMode = UnityEngine.Rendering.DefaultReflectionMode.Custom;
            RenderSettings.customReflectionTexture = null;

            // ---- 主光源（能量球以自发光为主，灯光只做一点点塑形）----
            var lightGo = new GameObject("Directional Light");
            var light = lightGo.AddComponent<Light>();
            light.type = LightType.Directional;
            light.color = new Color(0.8f, 0.9f, 1f);
            light.intensity = 0.9f;
            lightGo.transform.rotation = Quaternion.Euler(45f, -35f, 0f);

            // ---- 能量球本体 ----
            var orbRoot = new GameObject("EnergyOrb");
            orbRoot.transform.position = new Vector3(0f, 1.25f, 0f);

            var orb = new GameObject("OrbCore",
                typeof(MeshFilter), typeof(MeshRenderer));
            orb.transform.SetParent(orbRoot.transform, false);
            orb.transform.localScale = Vector3.one * 1.1f;
            orb.GetComponent<MeshFilter>().sharedMesh = GetHighPolySphereMesh(96, 64);
            orb.GetComponent<Renderer>().sharedMaterial = material;

            // 注意：不再额外套一层球壳。材质本身用「背面 + 正面」双 Pass 的加法混合
            // 已经能产生体积感，再套壳会形成一圈生硬的暗环。

            // ---- 承托光晕的地面圆台 ----
            var pedestal = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            pedestal.name = "Pedestal";
            pedestal.transform.position = new Vector3(0f, 0.03f, 0f);
            pedestal.transform.localScale = new Vector3(0.9f, 0.03f, 0.9f);
            var pedestalMatPath = "Assets/Materials/Pedestal.mat";
            var pedestalMat = AssetDatabase.LoadAssetAtPath<Material>(pedestalMatPath);
            if (pedestalMat == null)
            {
                var litShader = Shader.Find("Universal Render Pipeline/Lit");
                pedestalMat = new Material(litShader) { name = "Pedestal" };
                AssetDatabase.CreateAsset(pedestalMat, pedestalMatPath);
            }
            pedestalMat.SetColor("_BaseColor", new Color(0.03f, 0.1f, 0.16f));
            pedestalMat.SetFloat("_Smoothness", 0.92f);
            pedestalMat.SetFloat("_Metallic", 0.5f);
            pedestalMat.EnableKeyword("_EMISSION");
            pedestalMat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            pedestalMat.SetColor("_EmissionColor", new Color(0.05f, 0.3f, 0.5f));
            EditorUtility.SetDirty(pedestalMat);
            pedestal.GetComponent<Renderer>().sharedMaterial = pedestalMat;

            // ---- 地面 ----
            var ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.name = "Ground";
            ground.transform.position = Vector3.zero;
            ground.transform.localScale = new Vector3(4f, 1f, 4f);
            var groundMatPath = "Assets/Materials/Ground.mat";
            var groundMat = AssetDatabase.LoadAssetAtPath<Material>(groundMatPath);
            if (groundMat == null)
            {
                var litShader = Shader.Find("Universal Render Pipeline/Lit");
                groundMat = new Material(litShader) { name = "Ground" };
                groundMat.SetColor("_BaseColor", new Color(0.06f, 0.07f, 0.09f));
                groundMat.SetFloat("_Smoothness", 0.75f);
                AssetDatabase.CreateAsset(groundMat, groundMatPath);
            }
            ground.GetComponent<Renderer>().sharedMaterial = groundMat;

            // ---- 脚本 ----
            var motion = orbRoot.AddComponent<EnergyOrbMotion>();
            motion.rotateSpeed = 20f;
            motion.floatAmplitude = 0.12f;
            motion.floatSpeed = 1.2f;
            motion.breathAmplitude = 0.05f;
            motion.breathSpeed = 1.6f;

            var panel = orbRoot.AddComponent<MaterialParameterPanel>();
            panel.targetMaterial = material;
            panel.floatParameters = new[]
            {
                new MaterialParameterPanel.FloatParameter { displayName = "波动幅度", propertyName = "_WaveHeight", min = 0f, max = 0.2f, value = 0.014f },
                new MaterialParameterPanel.FloatParameter { displayName = "波动速度", propertyName = "_WaveSpeed", min = 0f, max = 10f, value = 1.6f },
                new MaterialParameterPanel.FloatParameter { displayName = "波动频率", propertyName = "_WaveFrequency", min = 0.5f, max = 20f, value = 5.5f },
                new MaterialParameterPanel.FloatParameter { displayName = "噪声缩放", propertyName = "_NoiseScale", min = 0.5f, max = 40f, value = 5f },
                new MaterialParameterPanel.FloatParameter { displayName = "菲涅尔指数", propertyName = "_FresnelPower", min = 0.5f, max = 8f, value = 2f },
                new MaterialParameterPanel.FloatParameter { displayName = "整体亮度", propertyName = "_Intensity", min = 0f, max = 8f, value = 3.2f },
                new MaterialParameterPanel.FloatParameter { displayName = "脉冲强度", propertyName = "_PulseAmount", min = 0f, max = 1f, value = 0.18f },
                new MaterialParameterPanel.FloatParameter { displayName = "流动强度", propertyName = "_FlowStrength", min = 0f, max = 1f, value = 0.6f }
            };
            panel.colorPropertyName = "_EdgeColor";
            panel.colorValue = new Color(0.55f, 0.95f, 1f, 1f);
            panel.showRuntimePanel = true;

            // ---- 相机 ----
            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            var cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.02f, 0.03f, 0.05f);
            cam.fieldOfView = 45f;
            cam.nearClipPlane = 0.1f;
            cam.farClipPlane = 100f;
            camGo.transform.position = new Vector3(0f, 1.5f, -4.2f);
            camGo.transform.LookAt(new Vector3(0f, 1.25f, 0f));
            camGo.AddComponent<AudioListener>();

            var orbit = camGo.AddComponent<CameraOrbitController>();
            orbit.target = orbRoot.transform;
            orbit.rotationSpeed = 120f;
            orbit.zoomSpeed = 5f;
            orbit.minDistance = 2f;
            orbit.maxDistance = 10f;

            // 相机开启后处理，能量球靠 Bloom 出辉光
            var camData = camGo.GetComponent<UniversalAdditionalCameraData>();
            if (camData == null)
            {
                camData = camGo.AddComponent<UniversalAdditionalCameraData>();
            }
            camData.renderPostProcessing = true;

            BuildBloomVolume();

            Directory.CreateDirectory(Path.GetDirectoryName(ScenePath));
            EditorSceneManager.SaveScene(scene, ScenePath);

            var buildScenes = EditorBuildSettings.scenes;
            bool exists = false;
            foreach (var s in buildScenes)
            {
                if (s.path == ScenePath) { exists = true; break; }
            }
            if (!exists)
            {
                var list = new EditorBuildSettingsScene[buildScenes.Length + 1];
                System.Array.Copy(buildScenes, list, buildScenes.Length);
                list[buildScenes.Length] = new EditorBuildSettingsScene(ScenePath, true);
                EditorBuildSettings.scenes = list;
            }
        }
    }
}









