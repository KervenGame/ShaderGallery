using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using ShaderGallery.CameraOrbit;
using ShaderGallery.ParameterPanel;

namespace ShaderGallery.EditorTools
{
    /// <summary>
    /// 一键生成流光材质演示场景：程序化生成流向图 + 流光平面 + 辉光后处理。
    /// 菜单：ShaderGallery/构建流光材质场景
    /// </summary>
    public static class FlowMapSceneBuilder
    {
        private const string ShaderPath = "Assets/Shaders/FlowMap.shader";
        private const string MaterialPath = "Assets/Materials/FlowMap.mat";
        private const string ScenePath = "Assets/Demo/Scenes/FlowMap.unity";
        private const string FlowMapPath = "Assets/Textures/FlowMap.png";
        private const string VolumePath = "Assets/Settings/FlowMapVolumeProfile.asset";

        public static void BuildAll()
        {
            EnsureFlowMap();
            BuildMaterial();
            BuildScene();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[FlowMapSceneBuilder] 流光材质场景构建完成: " + ScenePath);
        }

        [MenuItem("ShaderGallery/构建流光材质场景", false, 7)]
        public static void BuildAllFromMenu()
        {
            BuildAll();
            if (EditorUtility.DisplayDialog("完成", "流光材质演示场景已生成，是否立即打开？", "打开", "稍后"))
            {
                EditorSceneManager.OpenScene(ScenePath);
            }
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

        private static Vector2 Vortex(Vector2 p, Vector2 center, float radius, float strength, float dir)
        {
            Vector2 d = p - center;
            float falloff = Mathf.Exp(-d.sqrMagnitude / (radius * radius));
            Vector2 tangent = new Vector2(-d.y, d.x);
            return tangent * (dir * strength * falloff);
        }

        /// <summary>
        /// 程序化生成流向图：整体向右的流动 + 三个涡旋，RG 通道编码方向，长度编码流速。
        /// 生成后关闭 sRGB，避免导入时被 gamma 校正破坏方向数据。
        /// </summary>
        private static Texture2D EnsureFlowMap()
        {
            Directory.CreateDirectory(Path.GetDirectoryName(FlowMapPath));

            if (!File.Exists(FlowMapPath))
            {
                const int size = 128;
                var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
                var pixels = new Color32[size * size];

                for (int y = 0; y < size; y++)
                {
                    for (int x = 0; x < size; x++)
                    {
                        float u = (x + 0.5f) / size;
                        float v = (y + 0.5f) / size;

                        var vel = new Vector2(1.0f, 0.30f * Mathf.Sin(u * 6.2831853f + 0.4f) +
                                                    0.20f * Mathf.Sin(v * 6.2831853f * 2f));
                        vel += Vortex(new Vector2(u, v), new Vector2(0.30f, 0.66f), 0.26f, 1.7f, 1f);
                        vel += Vortex(new Vector2(u, v), new Vector2(0.70f, 0.32f), 0.28f, 1.7f, -1f);
                        vel += Vortex(new Vector2(u, v), new Vector2(0.52f, 0.84f), 0.16f, 1.0f, 1f);

                        float mag = vel.magnitude;
                        Vector2 dir = mag > 0.0001f ? vel / mag : Vector2.right;
                        float speed = Mathf.Clamp01(0.55f + 0.45f * Mathf.Clamp01(mag * 0.6f));
                        dir *= speed;

                        pixels[y * size + x] = new Color32(
                            (byte)Mathf.RoundToInt((dir.x * 0.5f + 0.5f) * 255f),
                            (byte)Mathf.RoundToInt((dir.y * 0.5f + 0.5f) * 255f),
                            128, 255);
                    }
                }

                tex.SetPixels32(pixels);
                tex.Apply();
                File.WriteAllBytes(FlowMapPath, tex.EncodeToPNG());
                Object.DestroyImmediate(tex);
            }

            AssetDatabase.ImportAsset(FlowMapPath, ImportAssetOptions.ForceUpdate);
            var importer = AssetImporter.GetAtPath(FlowMapPath) as TextureImporter;
            if (importer != null)
            {
                importer.sRGBTexture = false;
                importer.wrapMode = TextureWrapMode.Clamp;
                importer.filterMode = FilterMode.Bilinear;
                importer.mipmapEnabled = false;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.SaveAndReimport();
            }

            return AssetDatabase.LoadAssetAtPath<Texture2D>(FlowMapPath);
        }

        public static Material BuildMaterial()
        {
            Directory.CreateDirectory(Path.GetDirectoryName(MaterialPath));

            var shader = LoadShader();
            var flowMap = EnsureFlowMap();
            var material = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
            if (material == null)
            {
                material = new Material(shader) { name = "FlowMap" };
                AssetDatabase.CreateAsset(material, MaterialPath);
            }
            else
            {
                material.shader = shader;
            }

            material.SetTexture("_FlowMap", flowMap);
            material.SetFloat("_FlowSpeed", 0.55f);
            material.SetFloat("_FlowStrength", 0.32f);
            material.SetFloat("_FlowPhaseOffset", 0.5f);
            material.SetFloat("_PatternScale", 5.0f);
            material.SetFloat("_Detail", 0.7f);
            material.SetFloat("_Sparkle", 0.5f);
            material.SetColor("_ColorDark", new Color(0.015f, 0.04f, 0.14f, 1f));
            material.SetColor("_ColorMain", new Color(0.05f, 0.55f, 1f, 1f));
            material.SetColor("_ColorHot", new Color(0.75f, 0.97f, 1f, 1f));
            material.SetFloat("_Intensity", 2.4f);
            material.SetFloat("_EdgeFade", 0.14f);
            material.SetFloat("_EdgeGlow", 0.5f);

            EditorUtility.SetDirty(material);
            return material;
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
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.08f, 0.11f, 0.2f);
            RenderSettings.ambientEquatorColor = new Color(0.05f, 0.07f, 0.12f);
            RenderSettings.ambientGroundColor = new Color(0.02f, 0.02f, 0.04f);
            RenderSettings.fog = false;

            // ---- 灯光（环境偏暗，突出流光自发光）----
            var keyGo = new GameObject("Key Light");
            var key = keyGo.AddComponent<Light>();
            key.type = LightType.Directional;
            key.color = new Color(0.6f, 0.75f, 1f);
            key.intensity = 0.9f;
            key.shadows = LightShadows.Soft;
            key.shadowStrength = 0.6f;
            keyGo.transform.rotation = Quaternion.Euler(46f, -40f, 0f);

            var fillGo = new GameObject("Fill Light");
            var fill = fillGo.AddComponent<Light>();
            fill.type = LightType.Directional;
            fill.color = new Color(0.45f, 0.55f, 1f);
            fill.intensity = 0.35f;
            fill.shadows = LightShadows.None;
            fillGo.transform.rotation = Quaternion.Euler(20f, 150f, 0f);

            // ---- 材质 ----
            var groundMat = GetOrCreateLitMaterial("Assets/Materials/FlowGround.mat", "FlowGround",
                new Color(0.04f, 0.05f, 0.09f), 0.3f);
            var rockMat = GetOrCreateLitMaterial("Assets/Materials/FlowRock.mat", "FlowRock",
                new Color(0.12f, 0.14f, 0.2f), 0.25f);
            var sourceMat = GetOrCreateLitMaterial("Assets/Materials/FlowSource.mat", "FlowSource",
                new Color(0.1f, 0.5f, 1f), 0.5f);
            sourceMat.EnableKeyword("_EMISSION");
            sourceMat.SetColor("_EmissionColor", new Color(0.2f, 1.4f, 3.0f));
            EditorUtility.SetDirty(sourceMat);

            // ---- 地面 ----
            var ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.name = "Ground";
            ground.transform.position = Vector3.zero;
            ground.transform.localScale = new Vector3(6f, 1f, 6f);
            ground.GetComponent<Renderer>().sharedMaterial = groundMat;

            // ---- 流光平面（12m × 5.5m）----
            var flowGo = GameObject.CreatePrimitive(PrimitiveType.Plane);
            flowGo.name = "FlowSurface";
            Object.DestroyImmediate(flowGo.GetComponent<Collider>());
            flowGo.transform.position = new Vector3(0f, 0.04f, 0f);
            flowGo.transform.localScale = new Vector3(1.2f, 1f, 0.55f);
            var flowRenderer = flowGo.GetComponent<MeshRenderer>();
            flowRenderer.sharedMaterial = material;
            flowRenderer.shadowCastingMode = ShadowCastingMode.Off;
            flowRenderer.receiveShadows = false;

            // ---- 两端能量源 / 出口：解释流向 ----
            var sphereMesh = MeshFactory.GetHighPolySphere();
            var nodes = new GameObject("EnergyNodes");
            CreateSphere("Source", nodes.transform, sphereMesh, sourceMat,
                new Vector3(-5.75f, 0.35f, 0f), new Vector3(0.6f, 0.75f, 0.6f));
            CreateSphere("Sink", nodes.transform, sphereMesh, sourceMat,
                new Vector3(5.75f, 0.28f, 0f), new Vector3(0.42f, 0.55f, 0.42f));

            // ---- 周围礁石：给平面一点场景纵深 ----
            var rocks = new GameObject("Rocks");
            Vector3[] rockPositions =
            {
                new Vector3(-6.7f, 0.15f, 3.5f),
                new Vector3(-5.6f, 0.1f, -3.6f),
                new Vector3(6.5f, 0.15f, 3.6f),
                new Vector3(6.8f, 0.1f, -3.3f),
                new Vector3(0.8f, 0.05f, 3.9f)
            };
            Vector3[] rockScales =
            {
                new Vector3(1.1f, 1.3f, 1.0f),
                new Vector3(0.8f, 0.9f, 0.9f),
                new Vector3(1.3f, 1.5f, 1.2f),
                new Vector3(0.9f, 1.0f, 0.8f),
                new Vector3(0.6f, 0.7f, 0.6f)
            };
            for (int i = 0; i < rockPositions.Length; i++)
            {
                CreateSphere("Rock" + (i + 1), rocks.transform, sphereMesh, rockMat, rockPositions[i], rockScales[i]);
            }

            // ---- 调参面板 ----
            var panel = flowGo.AddComponent<MaterialParameterPanel>();
            panel.targetMaterial = material;
            panel.floatParameters = new[]
            {
                new MaterialParameterPanel.FloatParameter { displayName = "流动速度", propertyName = "_FlowSpeed", min = 0f, max = 3f, value = 0.55f },
                new MaterialParameterPanel.FloatParameter { displayName = "流动强度", propertyName = "_FlowStrength", min = 0f, max = 1f, value = 0.32f },
                new MaterialParameterPanel.FloatParameter { displayName = "纹理缩放", propertyName = "_PatternScale", min = 0.5f, max = 12f, value = 5.0f },
                new MaterialParameterPanel.FloatParameter { displayName = "细节层次", propertyName = "_Detail", min = 0f, max = 1f, value = 0.7f },
                new MaterialParameterPanel.FloatParameter { displayName = "闪烁强度", propertyName = "_Sparkle", min = 0f, max = 2f, value = 0.5f },
                new MaterialParameterPanel.FloatParameter { displayName = "发光强度", propertyName = "_Intensity", min = 0.5f, max = 12f, value = 2.4f },
                new MaterialParameterPanel.FloatParameter { displayName = "边缘淡出", propertyName = "_EdgeFade", min = 0.01f, max = 0.5f, value = 0.14f },
                new MaterialParameterPanel.FloatParameter { displayName = "边缘辉光", propertyName = "_EdgeGlow", min = 0f, max = 2f, value = 0.5f }
            };
            panel.colorPropertyName = "_ColorMain";
            panel.colorValue = new Color(0.05f, 0.55f, 1f, 1f);
            panel.showRuntimePanel = true;

            // ---- 相机与环绕控制 ----
            var focus = new GameObject("CameraFocus");
            focus.transform.position = new Vector3(0f, 0.2f, 0f);

            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            var cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.015f, 0.02f, 0.04f);
            cam.fieldOfView = 42f;
            cam.nearClipPlane = 0.1f;
            cam.farClipPlane = 200f;

            const float initialPitch = 40f;
            const float initialDistance = 10.0f;
            float pitchRad = initialPitch * Mathf.Deg2Rad;
            camGo.transform.position = focus.transform.position +
                new Vector3(0f, Mathf.Sin(pitchRad) * initialDistance, -Mathf.Cos(pitchRad) * initialDistance);
            camGo.transform.LookAt(focus.transform.position);
            camGo.AddComponent<AudioListener>();

            var orbit = camGo.AddComponent<CameraOrbitController>();
            orbit.target = focus.transform;
            orbit.initialPitch = initialPitch;
            orbit.rotationSpeed = 100f;
            orbit.zoomSpeed = 5f;
            orbit.minDistance = 6f;
            orbit.maxDistance = 18f;

            var camData = camGo.GetComponent<UniversalAdditionalCameraData>();
            if (camData == null)
            {
                camData = camGo.AddComponent<UniversalAdditionalCameraData>();
            }
            camData.renderPostProcessing = true;

            BuildBloomVolume();

            Directory.CreateDirectory(Path.GetDirectoryName(ScenePath));
            EditorSceneManager.SaveScene(scene, ScenePath);

            AddToBuildSettings(ScenePath);
        }

        private static void BuildBloomVolume()
        {
            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(VolumePath);
            if (profile == null)
            {
                profile = ScriptableObject.CreateInstance<VolumeProfile>();
                AssetDatabase.CreateAsset(profile, VolumePath);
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
            bloom.threshold.Override(1.0f);
            bloom.scatter.Override(0.7f);
            bloom.tint.Override(new Color(0.55f, 0.8f, 1f));
            bloom.highQualityFiltering.Override(true);

            EditorUtility.SetDirty(profile);

            var volumeGo = new GameObject("PostProcessVolume");
            var volume = volumeGo.AddComponent<Volume>();
            volume.isGlobal = true;
            volume.priority = 1f;
            volume.sharedProfile = profile;
        }

        private static GameObject CreateSphere(string name, Transform parent, Mesh mesh, Material material,
                                               Vector3 position, Vector3 scale)
        {
            var go = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.SetParent(parent, false);
            go.transform.localPosition = position;
            go.transform.localScale = scale;
            go.GetComponent<MeshFilter>().sharedMesh = mesh;
            go.GetComponent<MeshRenderer>().sharedMaterial = material;
            return go;
        }

        private static Material GetOrCreateLitMaterial(string path, string name, Color color, float smoothness)
        {
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                var litShader = Shader.Find("Universal Render Pipeline/Lit");
                mat = new Material(litShader) { name = name };
                AssetDatabase.CreateAsset(mat, path);
            }

            mat.SetColor("_BaseColor", color);
            mat.SetFloat("_Smoothness", smoothness);
            mat.SetFloat("_Metallic", 0f);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static void AddToBuildSettings(string scenePath)
        {
            var buildScenes = EditorBuildSettings.scenes;
            foreach (var s in buildScenes)
            {
                if (s.path == scenePath)
                {
                    return;
                }
            }

            var list = new EditorBuildSettingsScene[buildScenes.Length + 1];
            System.Array.Copy(buildScenes, list, buildScenes.Length);
            list[buildScenes.Length] = new EditorBuildSettingsScene(scenePath, true);
            EditorBuildSettings.scenes = list;
        }
    }
}
