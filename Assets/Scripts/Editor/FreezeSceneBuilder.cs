using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using ShaderGallery.CameraOrbit;
using ShaderGallery.Freeze;
using ShaderGallery.ParameterPanel;

namespace ShaderGallery.EditorTools
{
    /// <summary>
    /// 一键生成冰冻 / 石化渐变演示场景：冰球 + 石球 + 底座 + Bloom。
    /// 菜单：ShaderGallery/构建冰冻石化场景
    /// </summary>
    public static class FreezeSceneBuilder
    {
        private const string ShaderPath = "Assets/Shaders/Freeze.shader";
        private const string IceMaterialPath = "Assets/Materials/FreezeIce.mat";
        private const string StoneMaterialPath = "Assets/Materials/FreezeStone.mat";
        private const string ScenePath = "Assets/Demo/Scenes/Freeze.unity";
        private const string VolumePath = "Assets/Settings/FreezeVolumeProfile.asset";

        public static void BuildAll()
        {
            BuildMaterial(IceMaterialPath, "FreezeIce", true);
            BuildMaterial(StoneMaterialPath, "FreezeStone", false);
            BuildScene();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[FreezeSceneBuilder] 冰冻 / 石化场景构建完成: " + ScenePath);
        }

        [MenuItem("ShaderGallery/构建冰冻石化场景", false, 9)]
        public static void BuildAllFromMenu()
        {
            BuildAll();
            if (EditorUtility.DisplayDialog("完成", "冰冻 / 石化演示场景已生成，是否立即打开？", "打开", "稍后"))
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

        public static Material BuildMaterial(string materialPath, string name, bool isIce)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(materialPath));

            var shader = LoadShader();
            var material = AssetDatabase.LoadAssetAtPath<Material>(materialPath);
            if (material == null)
            {
                material = new Material(shader) { name = name };
                AssetDatabase.CreateAsset(material, materialPath);
            }
            else
            {
                material.shader = shader;
            }

            material.SetFloat("_Progress", 0.55f);
            material.SetFloat("_HeightWeight", 0.55f);
            material.SetFloat("_NoiseScale", 4.5f);
            material.SetFloat("_NoiseDetail", 0.7f);
            material.SetFloat("_ScrollSpeed", 0.08f);

            if (isIce)
            {
                material.SetColor("_BaseColor", new Color(0.42f, 0.5f, 0.62f, 1f));
                material.SetFloat("_Metallic", 0.05f);
                material.SetFloat("_Smoothness", 0.32f);
                material.SetColor("_FrozenColor", new Color(0.35f, 0.62f, 0.9f, 1f));
                material.SetFloat("_FrozenSmoothness", 0.88f);
                material.SetFloat("_FrozenMetallic", 0.1f);
                material.SetFloat("_PatternScale", 9f);
                material.SetFloat("_PatternStrength", 0.85f);
                material.SetFloat("_CrackStrength", 0.5f);
                material.SetColor("_CrackColor", new Color(0.08f, 0.18f, 0.32f, 1f));
                material.SetColor("_RimColor", new Color(0.6f, 0.9f, 1f, 1f));
                material.SetFloat("_RimPower", 2.4f);
                material.SetFloat("_RimIntensity", 0.9f);
                material.SetColor("_EdgeColor", new Color(0.65f, 0.94f, 1f, 1f));
                material.SetFloat("_EdgeWidth", 0.06f);
                material.SetFloat("_EdgeIntensity", 2.2f);
            }
            else
            {
                material.SetColor("_BaseColor", new Color(0.58f, 0.52f, 0.42f, 1f));
                material.SetFloat("_Metallic", 0.02f);
                material.SetFloat("_Smoothness", 0.28f);
                material.SetColor("_FrozenColor", new Color(0.36f, 0.36f, 0.39f, 1f));
                material.SetFloat("_FrozenSmoothness", 0.12f);
                material.SetFloat("_FrozenMetallic", 0.0f);
                material.SetFloat("_PatternScale", 7f);
                material.SetFloat("_PatternStrength", 0.5f);
                material.SetFloat("_CrackStrength", 0.95f);
                material.SetColor("_CrackColor", new Color(0.08f, 0.08f, 0.1f, 1f));
                material.SetColor("_RimColor", new Color(0.85f, 0.78f, 0.66f, 1f));
                material.SetFloat("_RimPower", 3.2f);
                material.SetFloat("_RimIntensity", 0.35f);
                material.SetColor("_EdgeColor", new Color(1f, 0.7f, 0.32f, 1f));
                material.SetFloat("_EdgeWidth", 0.045f);
                material.SetFloat("_EdgeIntensity", 1.6f);
            }

            EditorUtility.SetDirty(material);
            return material;
        }

        public static void BuildScene()
        {
            var iceMat = AssetDatabase.LoadAssetAtPath<Material>(IceMaterialPath);
            if (iceMat == null)
            {
                iceMat = BuildMaterial(IceMaterialPath, "FreezeIce", true);
            }
            var stoneMat = AssetDatabase.LoadAssetAtPath<Material>(StoneMaterialPath);
            if (stoneMat == null)
            {
                stoneMat = BuildMaterial(StoneMaterialPath, "FreezeStone", false);
            }

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            RenderSettings.skybox = null;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.12f, 0.15f, 0.22f);
            RenderSettings.ambientEquatorColor = new Color(0.07f, 0.09f, 0.13f);
            RenderSettings.ambientGroundColor = new Color(0.03f, 0.03f, 0.05f);
            RenderSettings.fog = false;

            // ---- 灯光：暖色主光 + 冷色补光 + 背后轮廓光 ----
            var keyGo = new GameObject("Key Light");
            var key = keyGo.AddComponent<Light>();
            key.type = LightType.Directional;
            key.color = new Color(1f, 0.96f, 0.9f);
            key.intensity = 1.5f;
            key.shadows = LightShadows.Soft;
            key.shadowStrength = 0.65f;
            keyGo.transform.rotation = Quaternion.Euler(40f, -32f, 0f);

            var fillGo = new GameObject("Fill Light");
            var fill = fillGo.AddComponent<Light>();
            fill.type = LightType.Directional;
            fill.color = new Color(0.45f, 0.62f, 1f);
            fill.intensity = 0.55f;
            fill.shadows = LightShadows.None;
            fillGo.transform.rotation = Quaternion.Euler(18f, 145f, 0f);

            var rimGo = new GameObject("Rim Light");
            var rim = rimGo.AddComponent<Light>();
            rim.type = LightType.Directional;
            rim.color = new Color(0.6f, 0.8f, 1f);
            rim.intensity = 0.7f;
            rim.shadows = LightShadows.None;
            rimGo.transform.rotation = Quaternion.Euler(14f, 200f, 0f);

            // ---- 材质 ----
            var groundMat = GetOrCreateLitMaterial("Assets/Materials/FreezeGround.mat", "FreezeGround",
                new Color(0.07f, 0.08f, 0.11f), 0.2f);
            var pedestalMat = GetOrCreateLitMaterial("Assets/Materials/FreezePedestal.mat", "FreezePedestal",
                new Color(0.2f, 0.22f, 0.28f), 0.3f);

            // ---- 地面 ----
            var ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.name = "Ground";
            ground.transform.position = Vector3.zero;
            ground.transform.localScale = new Vector3(4f, 1f, 4f);
            ground.GetComponent<Renderer>().sharedMaterial = groundMat;

            // ---- 底座 ----
            var pedestals = new GameObject("Pedestals");
            CreatePedestal("PedestalLeft", pedestals.transform, new Vector3(-1.25f, 0.25f, 0f), pedestalMat);
            CreatePedestal("PedestalRight", pedestals.transform, new Vector3(1.25f, 0.25f, 0f), pedestalMat);

            // ---- 冰球与石球 ----
            var sphereMesh = MeshFactory.GetHighPolySphere();
            var subject = new GameObject("FreezeSubject");

            var iceSphere = CreateSphere("IceSphere", subject.transform, sphereMesh, iceMat,
                new Vector3(-1.25f, 1.25f, 0f), new Vector3(1.5f, 1.5f, 1.5f));
            var stoneSphere = CreateSphere("StoneSphere", subject.transform, sphereMesh, stoneMat,
                new Vector3(1.25f, 1.25f, 0f), new Vector3(1.5f, 1.5f, 1.5f));

            // ---- 控制器与调参面板（面板绑定冰球材质，进度由控制器同步给石球）----
            var controller = subject.AddComponent<FreezeController>();
            controller.iceMaterial = iceMat;
            controller.stoneMaterial = stoneMat;
            controller.iceRenderer = iceSphere.GetComponent<Renderer>();
            controller.stoneRenderer = stoneSphere.GetComponent<Renderer>();
            controller.speed = 0.3f;
            controller.holdTime = 1.2f;
            controller.pingPong = true;
            controller.autoPlay = true;
            controller.initialProgress = 0f;
            controller.triggerKey = KeyCode.Space;

            var panel = iceSphere.AddComponent<MaterialParameterPanel>();
            panel.targetMaterial = iceMat;
            panel.floatParameters = new[]
            {
                new MaterialParameterPanel.FloatParameter { displayName = "渐变进度（双球同步）", propertyName = "_Progress", min = 0f, max = 1f, value = 0.55f },
                new MaterialParameterPanel.FloatParameter { displayName = "高度权重", propertyName = "_HeightWeight", min = 0f, max = 1f, value = 0.55f },
                new MaterialParameterPanel.FloatParameter { displayName = "噪声缩放", propertyName = "_NoiseScale", min = 0.5f, max = 30f, value = 4.5f },
                new MaterialParameterPanel.FloatParameter { displayName = "噪声细节", propertyName = "_NoiseDetail", min = 0f, max = 1f, value = 0.7f },
                new MaterialParameterPanel.FloatParameter { displayName = "翻滚速度", propertyName = "_ScrollSpeed", min = -2f, max = 2f, value = 0.08f },
                new MaterialParameterPanel.FloatParameter { displayName = "结晶缩放", propertyName = "_PatternScale", min = 1f, max = 40f, value = 9f },
                new MaterialParameterPanel.FloatParameter { displayName = "结晶面强度", propertyName = "_PatternStrength", min = 0f, max = 1f, value = 0.85f },
                new MaterialParameterPanel.FloatParameter { displayName = "裂纹强度", propertyName = "_CrackStrength", min = 0f, max = 1f, value = 0.5f },
                new MaterialParameterPanel.FloatParameter { displayName = "冻结光滑度", propertyName = "_FrozenSmoothness", min = 0f, max = 1f, value = 0.88f },
                new MaterialParameterPanel.FloatParameter { displayName = "边缘光强度", propertyName = "_RimIntensity", min = 0f, max = 6f, value = 0.9f },
                new MaterialParameterPanel.FloatParameter { displayName = "前沿宽度", propertyName = "_EdgeWidth", min = 0.005f, max = 0.25f, value = 0.06f },
                new MaterialParameterPanel.FloatParameter { displayName = "前沿亮度", propertyName = "_EdgeIntensity", min = 0f, max = 20f, value = 2.2f }
            };
            panel.colorPropertyName = "_FrozenColor";
            panel.colorValue = new Color(0.35f, 0.62f, 0.9f, 1f);
            panel.showRuntimePanel = true;

            // ---- 相机与环绕控制 ----
            var focus = new GameObject("CameraFocus");
            focus.transform.position = new Vector3(0f, 1.2f, 0f);

            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            var cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.02f, 0.025f, 0.045f);
            cam.fieldOfView = 38f;
            cam.nearClipPlane = 0.1f;
            cam.farClipPlane = 100f;

            const float initialPitch = 10f;
            const float initialDistance = 5.8f;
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
            orbit.minDistance = 3f;
            orbit.maxDistance = 10f;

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

        private static void CreatePedestal(string name, Transform parent, Vector3 position, Material material)
        {
            var pedestal = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            pedestal.name = name;
            pedestal.transform.SetParent(parent, false);
            pedestal.transform.localPosition = position;
            pedestal.transform.localScale = new Vector3(1.1f, 0.25f, 1.1f);
            pedestal.GetComponent<Renderer>().sharedMaterial = material;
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
            bloom.intensity.Override(0.45f);
            bloom.threshold.Override(1.0f);
            bloom.scatter.Override(0.7f);
            bloom.tint.Override(new Color(0.72f, 0.88f, 1f));
            bloom.highQualityFiltering.Override(true);

            EditorUtility.SetDirty(profile);

            var volumeGo = new GameObject("PostProcessVolume");
            var volume = volumeGo.AddComponent<Volume>();
            volume.isGlobal = true;
            volume.priority = 1f;
            volume.sharedProfile = profile;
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
