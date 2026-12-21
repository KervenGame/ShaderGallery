using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using ShaderGallery.CameraOrbit;
using ShaderGallery.Dissolve;
using ShaderGallery.ParameterPanel;

namespace ShaderGallery.EditorTools
{
    /// <summary>
    /// 一键生成溶解演示场景：材质 + 场景 + 挂载脚本。
    /// 菜单：ShaderGallery/构建溶解场景
    /// </summary>
    public static class DissolveSceneBuilder
    {
        private const string ShaderPath = "Assets/Shaders/Dissolve.shader";
        private const string MaterialPath = "Assets/Materials/Dissolve.mat";
        private const string ScenePath = "Assets/Demo/Scenes/Dissolve.unity";
        private const string VolumePath = "Assets/Settings/DissolveVolumeProfile.asset";

        public static void BuildAll()
        {
            BuildMaterial();
            BuildScene();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[DissolveSceneBuilder] 溶解场景构建完成: " + ScenePath);
        }

        [MenuItem("ShaderGallery/构建溶解场景", false, 3)]
        public static void BuildAllFromMenu()
        {
            BuildAll();
            if (EditorUtility.DisplayDialog("完成", "溶解演示场景已生成，是否立即打开？", "打开", "稍后"))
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

        public static Material BuildMaterial()
        {
            Directory.CreateDirectory(Path.GetDirectoryName(MaterialPath));

            var shader = LoadShader();
            var material = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
            if (material == null)
            {
                material = new Material(shader) { name = "Dissolve" };
                AssetDatabase.CreateAsset(material, MaterialPath);
            }
            else
            {
                material.shader = shader;
            }

            material.SetColor("_BaseColor", new Color(0.55f, 0.62f, 0.72f, 1f));
            material.SetFloat("_Metallic", 0.1f);
            material.SetFloat("_Smoothness", 0.35f);
            material.SetFloat("_DissolveThreshold", 0f);
            material.SetFloat("_HeightWeight", 0.55f);

            material.SetFloat("_NoiseScale", 6f);
            material.SetFloat("_NoiseDetail", 1f);
            material.SetFloat("_ScrollSpeed", 0.15f);
            material.SetColor("_EdgeColor", new Color(1f, 0.55f, 0.15f, 1f));
            material.SetFloat("_EdgeWidth", 0.06f);
            material.SetFloat("_EdgeIntensity", 6f);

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
            RenderSettings.ambientSkyColor = new Color(0.12f, 0.15f, 0.2f);
            RenderSettings.ambientEquatorColor = new Color(0.08f, 0.09f, 0.12f);
            RenderSettings.ambientGroundColor = new Color(0.03f, 0.03f, 0.04f);
            RenderSettings.fog = false;

            // ---- 主光源 + 补光，让 PBR 材质有体积感 ----
            var keyLightGo = new GameObject("Key Light");
            var keyLight = keyLightGo.AddComponent<Light>();
            keyLight.type = LightType.Directional;
            keyLight.color = new Color(1f, 0.96f, 0.9f);
            keyLight.intensity = 1.6f;
            keyLight.shadows = LightShadows.Soft;
            keyLight.shadowStrength = 0.7f;
            keyLightGo.transform.rotation = Quaternion.Euler(42f, -35f, 0f);

            var fillLightGo = new GameObject("Fill Light");
            var fillLight = fillLightGo.AddComponent<Light>();
            fillLight.type = LightType.Directional;
            fillLight.color = new Color(0.4f, 0.6f, 1f);
            fillLight.intensity = 0.55f;
            fillLight.shadows = LightShadows.None;
            fillLightGo.transform.rotation = Quaternion.Euler(15f, 150f, 0f);

            // ---- 溶解主体：圆环（内外壁都能看到，烧穿效果最直观）----
            var subjectRoot = new GameObject("DissolveSubject");
            subjectRoot.transform.position = new Vector3(0f, 0.78f, 0f);
            subjectRoot.transform.rotation = Quaternion.Euler(0f, 0f, 0f);

            var torus = new GameObject("Torus", typeof(MeshFilter), typeof(MeshRenderer));
            torus.transform.SetParent(subjectRoot.transform, false);
            torus.transform.localRotation = Quaternion.Euler(90f, 25f, 0f);
            torus.GetComponent<MeshFilter>().sharedMesh = MeshFactory.GetTorus();
            torus.GetComponent<MeshRenderer>().sharedMaterial = material;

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
                AssetDatabase.CreateAsset(groundMat, groundMatPath);
            }
            groundMat.SetColor("_BaseColor", new Color(0.05f, 0.055f, 0.07f));
            groundMat.SetFloat("_Smoothness", 0.15f);
            groundMat.SetFloat("_Metallic", 0f);
            EditorUtility.SetDirty(groundMat);
            ground.GetComponent<Renderer>().sharedMaterial = groundMat;

            // ---- 脚本 ----
            var controller = subjectRoot.AddComponent<DissolveController>();
            controller.targetMaterial = material;
            controller.speed = 0.3f;
            controller.holdTime = 1.4f;
            controller.pingPong = true;
            controller.autoPlay = true;
            controller.triggerKey = KeyCode.Space;

            var panel = subjectRoot.AddComponent<MaterialParameterPanel>();
            panel.targetMaterial = material;
            panel.floatParameters = new[]
            {
                new MaterialParameterPanel.FloatParameter { displayName = "溶解进度", propertyName = "_DissolveThreshold", min = 0f, max = 1f, value = 0f },
                new MaterialParameterPanel.FloatParameter { displayName = "高度权重", propertyName = "_HeightWeight", min = 0f, max = 1f, value = 0.55f },
                new MaterialParameterPanel.FloatParameter { displayName = "噪声缩放", propertyName = "_NoiseScale", min = 0.5f, max = 30f, value = 6f },
                new MaterialParameterPanel.FloatParameter { displayName = "噪声细节", propertyName = "_NoiseDetail", min = 0f, max = 1f, value = 1f },
                new MaterialParameterPanel.FloatParameter { displayName = "翻滚速度", propertyName = "_ScrollSpeed", min = -2f, max = 2f, value = 0.15f },
                new MaterialParameterPanel.FloatParameter { displayName = "边缘宽度", propertyName = "_EdgeWidth", min = 0.001f, max = 0.3f, value = 0.06f },
                new MaterialParameterPanel.FloatParameter { displayName = "边缘亮度", propertyName = "_EdgeIntensity", min = 0f, max = 20f, value = 6f },
                new MaterialParameterPanel.FloatParameter { displayName = "金属度", propertyName = "_Metallic", min = 0f, max = 1f, value = 0.1f },
                new MaterialParameterPanel.FloatParameter { displayName = "光滑度", propertyName = "_Smoothness", min = 0f, max = 1f, value = 0.35f }
            };
            panel.colorPropertyName = "_EdgeColor";
            panel.colorValue = new Color(1f, 0.55f, 0.15f, 1f);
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
            camGo.transform.position = new Vector3(0f, 1.15f, -3.4f);
            camGo.transform.LookAt(new Vector3(0f, 0.8f, 0f));
            camGo.AddComponent<AudioListener>();

            var orbit = camGo.AddComponent<CameraOrbitController>();
            orbit.target = subjectRoot.transform;
            orbit.rotationSpeed = 120f;
            orbit.zoomSpeed = 5f;
            orbit.minDistance = 1.6f;
            orbit.maxDistance = 8f;

            // 开启后处理，让边缘发光出辉光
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
            bloom.intensity.Override(0.75f);
            bloom.threshold.Override(0.95f);
            bloom.scatter.Override(0.72f);
            bloom.tint.Override(new Color(1f, 0.8f, 0.6f));
            bloom.highQualityFiltering.Override(true);

            EditorUtility.SetDirty(profile);

            var volumeGo = new GameObject("PostProcessVolume");
            var volume = volumeGo.AddComponent<Volume>();
            volume.isGlobal = true;
            volume.priority = 1f;
            volume.sharedProfile = profile;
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






