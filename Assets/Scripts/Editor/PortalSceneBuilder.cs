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
    /// 一键生成传送门演示场景：能量漩涡面片 + 环形石阵 + 紫色点光 + Bloom。
    /// 菜单：ShaderGallery/构建传送门场景
    /// </summary>
    public static class PortalSceneBuilder
    {
        private const string ShaderPath = "Assets/Shaders/Portal.shader";
        private const string MaterialPath = "Assets/Materials/Portal.mat";
        private const string ScenePath = "Assets/Demo/Scenes/Portal.unity";
        private const string VolumePath = "Assets/Settings/PortalVolumeProfile.asset";

        private static readonly Vector3 PortalCenter = new Vector3(0f, 2.55f, 0f);
        private const float PortalQuadSize = 4.0f;
        private const float FrameRadius = 1.98f;
        private const int FrameBlockCount = 18;

        public static void BuildAll()
        {
            BuildMaterial();
            BuildScene();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[PortalSceneBuilder] 传送门场景构建完成: " + ScenePath);
        }

        [MenuItem("ShaderGallery/构建传送门场景", false, 8)]
        public static void BuildAllFromMenu()
        {
            BuildAll();
            if (EditorUtility.DisplayDialog("完成", "传送门演示场景已生成，是否立即打开？", "打开", "稍后"))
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
                material = new Material(shader) { name = "Portal" };
                AssetDatabase.CreateAsset(material, MaterialPath);
            }
            else
            {
                material.shader = shader;
            }

            material.SetFloat("_Radius", 0.86f);
            material.SetFloat("_Swirl", 1.6f);
            material.SetFloat("_SwirlSpeed", 1.1f);
            material.SetFloat("_SpiralArms", 3f);
            material.SetFloat("_NoiseScale", 4f);
            material.SetFloat("_NoiseSpeed", 0.8f);
            material.SetFloat("_Detail", 0.7f);
            material.SetColor("_ColorDeep", new Color(0.16f, 0.03f, 0.42f, 1f));
            material.SetColor("_ColorMain", new Color(0.45f, 0.2f, 1f, 1f));
            material.SetColor("_ColorHot", new Color(0.55f, 0.95f, 1f, 1f));
            material.SetColor("_RimColor", new Color(0.75f, 0.5f, 1f, 1f));
            material.SetFloat("_Intensity", 3.2f);
            material.SetFloat("_RimWidth", 0.09f);
            material.SetFloat("_RimPulse", 2.2f);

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
            RenderSettings.ambientSkyColor = new Color(0.09f, 0.09f, 0.18f);
            RenderSettings.ambientEquatorColor = new Color(0.05f, 0.05f, 0.11f);
            RenderSettings.ambientGroundColor = new Color(0.02f, 0.02f, 0.04f);
            RenderSettings.fog = false;

            // ---- 灯光：冷色主光 + 传送门紫色点光 ----
            var keyGo = new GameObject("Key Light");
            var key = keyGo.AddComponent<Light>();
            key.type = LightType.Directional;
            key.color = new Color(0.7f, 0.76f, 1f);
            key.intensity = 0.85f;
            key.shadows = LightShadows.Soft;
            key.shadowStrength = 0.65f;
            keyGo.transform.rotation = Quaternion.Euler(42f, -38f, 0f);

            var portalLightGo = new GameObject("Portal Light");
            portalLightGo.transform.position = PortalCenter + new Vector3(0f, 0f, -1.1f);
            var portalLight = portalLightGo.AddComponent<Light>();
            portalLight.type = LightType.Point;
            portalLight.color = new Color(0.62f, 0.42f, 1f);
            portalLight.intensity = 16f;
            portalLight.range = 12f;

            // ---- 材质 ----
            var groundMat = GetOrCreateLitMaterial("Assets/Materials/PortalGround.mat", "PortalGround",
                new Color(0.08f, 0.085f, 0.12f), 0.22f);
            var stoneMat = GetOrCreateLitMaterial("Assets/Materials/PortalStone.mat", "PortalStone",
                new Color(0.38f, 0.36f, 0.44f), 0.18f);

            // ---- 地面 ----
            var ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.name = "Ground";
            ground.transform.position = Vector3.zero;
            ground.transform.localScale = new Vector3(5f, 1f, 5f);
            ground.GetComponent<Renderer>().sharedMaterial = groundMat;

            // ---- 环形石阵：18 块带随机抖动的石块围成门框 ----
            var frame = new GameObject("PortalFrame");
            frame.transform.position = PortalCenter;

            for (int i = 0; i < FrameBlockCount; i++)
            {
                float a = (i / (float)FrameBlockCount) * Mathf.PI * 2f;
                float radius = FrameRadius + 0.05f * Mathf.Sin(i * 2.3f);

                var block = GameObject.CreatePrimitive(PrimitiveType.Cube);
                block.name = "Block" + (i + 1);
                block.transform.SetParent(frame.transform, false);
                block.transform.localPosition = new Vector3(Mathf.Cos(a) * radius, Mathf.Sin(a) * radius,
                    0.04f * Mathf.Cos(i * 1.9f));
                block.transform.localRotation = Quaternion.Euler(
                    0f, 0f, a * Mathf.Rad2Deg + 90f + 7f * Mathf.Sin(i * 1.7f));
                block.transform.localScale = new Vector3(
                    0.56f + 0.10f * Mathf.Sin(i * 1.3f + 0.5f),
                    0.46f + 0.08f * Mathf.Cos(i * 2.1f),
                    0.58f + 0.14f * Mathf.Sin(i * 3.1f));
                block.GetComponent<Renderer>().sharedMaterial = stoneMat;
            }

            // ---- 两侧断柱 ----
            var pillars = new GameObject("Pillars");
            CreatePillar("PillarLeft", pillars.transform, new Vector3(-3.15f, 1.05f, 0.35f), 1.05f, 0.62f, stoneMat);
            CreatePillar("PillarRight", pillars.transform, new Vector3(3.15f, 0.8f, 0.35f), 0.8f, 0.62f, stoneMat);

            // ---- 传送门面片 ----
            var portalGo = GameObject.CreatePrimitive(PrimitiveType.Quad);
            portalGo.name = "Portal";
            Object.DestroyImmediate(portalGo.GetComponent<Collider>());
            portalGo.transform.position = PortalCenter + new Vector3(0f, 0f, 0.06f);
            portalGo.transform.rotation = Quaternion.identity;
            portalGo.transform.localScale = new Vector3(PortalQuadSize, PortalQuadSize, 1f);
            var portalRenderer = portalGo.GetComponent<MeshRenderer>();
            portalRenderer.sharedMaterial = material;
            portalRenderer.shadowCastingMode = ShadowCastingMode.Off;
            portalRenderer.receiveShadows = false;

            // ---- 调参面板 ----
            var panel = portalGo.AddComponent<MaterialParameterPanel>();
            panel.targetMaterial = material;
            panel.floatParameters = new[]
            {
                new MaterialParameterPanel.FloatParameter { displayName = "传送门半径", propertyName = "_Radius", min = 0.4f, max = 1f, value = 0.86f },
                new MaterialParameterPanel.FloatParameter { displayName = "漩涡扭曲", propertyName = "_Swirl", min = 0f, max = 4f, value = 1.6f },
                new MaterialParameterPanel.FloatParameter { displayName = "漩涡转速", propertyName = "_SwirlSpeed", min = -4f, max = 4f, value = 1.1f },
                new MaterialParameterPanel.FloatParameter { displayName = "螺旋臂数量", propertyName = "_SpiralArms", min = 1f, max = 8f, value = 3f },
                new MaterialParameterPanel.FloatParameter { displayName = "噪声缩放", propertyName = "_NoiseScale", min = 1f, max = 20f, value = 4f },
                new MaterialParameterPanel.FloatParameter { displayName = "噪声流速", propertyName = "_NoiseSpeed", min = -4f, max = 4f, value = 0.8f },
                new MaterialParameterPanel.FloatParameter { displayName = "细节层次", propertyName = "_Detail", min = 0f, max = 1f, value = 0.7f },
                new MaterialParameterPanel.FloatParameter { displayName = "发光强度", propertyName = "_Intensity", min = 0.5f, max = 12f, value = 3.2f },
                new MaterialParameterPanel.FloatParameter { displayName = "光环宽度", propertyName = "_RimWidth", min = 0.01f, max = 0.3f, value = 0.09f },
                new MaterialParameterPanel.FloatParameter { displayName = "光环脉冲速度", propertyName = "_RimPulse", min = 0f, max = 8f, value = 2.2f }
            };
            panel.colorPropertyName = "_ColorMain";
            panel.colorValue = new Color(0.45f, 0.2f, 1f, 1f);
            panel.showRuntimePanel = true;

            // ---- 相机与环绕控制 ----
            var focus = new GameObject("CameraFocus");
            focus.transform.position = new Vector3(0f, 2.45f, 0f);

            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            var cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.02f, 0.02f, 0.045f);
            cam.fieldOfView = 42f;
            cam.nearClipPlane = 0.1f;
            cam.farClipPlane = 200f;

            const float initialPitch = 6f;
            const float initialDistance = 8.0f;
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
            orbit.minDistance = 4.5f;
            orbit.maxDistance = 13f;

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

        private static void CreatePillar(string name, Transform parent, Vector3 position, float halfHeight, float radius,
                                         Material material)
        {
            var pillar = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            pillar.name = name;
            pillar.transform.SetParent(parent, false);
            pillar.transform.localPosition = position;
            pillar.transform.localScale = new Vector3(radius, halfHeight, radius);
            pillar.GetComponent<Renderer>().sharedMaterial = material;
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
            bloom.intensity.Override(0.9f);
            bloom.threshold.Override(0.85f);
            bloom.scatter.Override(0.74f);
            bloom.tint.Override(new Color(0.78f, 0.62f, 1f));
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
