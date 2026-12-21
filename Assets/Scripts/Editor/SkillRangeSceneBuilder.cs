using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using ShaderGallery.CameraOrbit;
using ShaderGallery.ParameterPanel;
using ShaderGallery.SkillRange;

namespace ShaderGallery.EditorTools
{
    /// <summary>
    /// 一键生成技能范围指示圈演示场景：施法者 + 目标假人 + 贴地指示圈。
    /// 菜单：ShaderGallery/构建技能范围指示圈场景
    /// </summary>
    public static class SkillRangeSceneBuilder
    {
        private const string ShaderPath = "Assets/Shaders/SkillRange.shader";
        private const string MaterialPath = "Assets/Materials/SkillRange.mat";
        private const string ScenePath = "Assets/Demo/Scenes/SkillRange.unity";
        private const string VolumePath = "Assets/Settings/SkillRangeVolumeProfile.asset";

        public static void BuildAll()
        {
            BuildMaterial();
            BuildScene();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[SkillRangeSceneBuilder] 技能范围指示圈场景构建完成: " + ScenePath);
        }

        [MenuItem("ShaderGallery/构建技能范围指示圈场景", false, 6)]
        public static void BuildAllFromMenu()
        {
            BuildAll();
            if (EditorUtility.DisplayDialog("完成", "技能范围指示圈演示场景已生成，是否立即打开？", "打开", "稍后"))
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
                material = new Material(shader) { name = "SkillRange" };
                AssetDatabase.CreateAsset(material, MaterialPath);
            }
            else
            {
                material.shader = shader;
            }

            material.SetFloat("_OuterRadius", 0.94f);
            material.SetFloat("_InnerRing", 0.42f);
            material.SetFloat("_Fill", 0.62f);
            material.SetFloat("_CastFlash", 0f);
            material.SetColor("_BaseColor", new Color(0.2f, 0.72f, 1f, 1f));
            material.SetColor("_FillColor", new Color(1f, 0.52f, 0.12f, 1f));
            material.SetColor("_EdgeColor", new Color(1f, 0.95f, 0.78f, 1f));
            material.SetFloat("_Speed", 0.8f);
            material.SetFloat("_DashCount", 24f);
            material.SetFloat("_DashRatio", 0.55f);
            material.SetFloat("_GridScale", 10f);
            material.SetFloat("_PulseSpeed", 2f);
            material.SetFloat("_Intensity", 1.9f);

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
            RenderSettings.ambientSkyColor = new Color(0.12f, 0.16f, 0.26f);
            RenderSettings.ambientEquatorColor = new Color(0.08f, 0.10f, 0.16f);
            RenderSettings.ambientGroundColor = new Color(0.03f, 0.04f, 0.06f);
            RenderSettings.fog = false;

            // ---- 灯光 ----
            var keyGo = new GameObject("Key Light");
            var key = keyGo.AddComponent<Light>();
            key.type = LightType.Directional;
            key.color = new Color(0.85f, 0.92f, 1f);
            key.intensity = 1.15f;
            key.shadows = LightShadows.Soft;
            key.shadowStrength = 0.65f;
            keyGo.transform.rotation = Quaternion.Euler(52f, -35f, 0f);

            var fillGo = new GameObject("Fill Light");
            var fill = fillGo.AddComponent<Light>();
            fill.type = LightType.Directional;
            fill.color = new Color(0.5f, 0.62f, 1f);
            fill.intensity = 0.4f;
            fill.shadows = LightShadows.None;
            fillGo.transform.rotation = Quaternion.Euler(30f, 140f, 0f);

            // ---- 材质 ----
            var groundMat = GetOrCreateLitMaterial("Assets/Materials/SkillGround.mat", "SkillGround",
                new Color(0.07f, 0.085f, 0.12f), 0.18f);
            var casterMat = GetOrCreateLitMaterial("Assets/Materials/SkillCaster.mat", "SkillCaster",
                new Color(0.36f, 0.28f, 0.62f), 0.3f);
            var dummyMat = GetOrCreateLitMaterial("Assets/Materials/SkillDummy.mat", "SkillDummy",
                new Color(0.72f, 0.22f, 0.24f), 0.25f);
            var crystalMat = GetOrCreateLitMaterial("Assets/Materials/SkillCrystal.mat", "SkillCrystal",
                new Color(0.2f, 0.85f, 1f), 0.6f);
            crystalMat.EnableKeyword("_EMISSION");
            crystalMat.SetColor("_EmissionColor", new Color(0.5f, 2.2f, 3.0f));
            EditorUtility.SetDirty(crystalMat);

            // ---- 地面 ----
            var ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.name = "Ground";
            ground.transform.position = Vector3.zero;
            ground.transform.localScale = new Vector3(5f, 1f, 5f);
            ground.GetComponent<Renderer>().sharedMaterial = groundMat;

            // ---- 贴地指示圈（Quad 放平，图案全部由 Shader 用极坐标绘制）----
            var ringGo = GameObject.CreatePrimitive(PrimitiveType.Quad);
            ringGo.name = "SkillRange";
            Object.DestroyImmediate(ringGo.GetComponent<Collider>());
            ringGo.transform.position = new Vector3(0f, 0.035f, 0f);
            ringGo.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            ringGo.transform.localScale = new Vector3(12f, 12f, 1f);
            var ringRenderer = ringGo.GetComponent<MeshRenderer>();
            ringRenderer.sharedMaterial = material;
            ringRenderer.shadowCastingMode = ShadowCastingMode.Off;
            ringRenderer.receiveShadows = false;

            // ---- 施法者：身体 + 头 + 悬浮水晶 ----
            var caster = new GameObject("Caster");
            caster.transform.position = Vector3.zero;

            var body = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            body.name = "Body";
            body.transform.SetParent(caster.transform, false);
            body.transform.localPosition = new Vector3(0f, 0.75f, 0f);
            body.transform.localScale = new Vector3(0.62f, 0.75f, 0.62f);
            body.GetComponent<Renderer>().sharedMaterial = casterMat;

            var sphereMesh = MeshFactory.GetHighPolySphere();
            CreateSphere("Head", caster.transform, sphereMesh, casterMat,
                new Vector3(0f, 1.85f, 0f), new Vector3(0.62f, 0.62f, 0.62f));
            CreateSphere("Crystal", caster.transform, sphereMesh, crystalMat,
                new Vector3(0f, 2.62f, 0f), new Vector3(0.34f, 0.5f, 0.34f));

            var casterLightGo = new GameObject("Caster Light");
            casterLightGo.transform.SetParent(caster.transform, false);
            casterLightGo.transform.localPosition = new Vector3(0f, 2.4f, 0f);
            var casterLight = casterLightGo.AddComponent<Light>();
            casterLight.type = LightType.Point;
            casterLight.color = new Color(0.35f, 0.85f, 1f);
            casterLight.intensity = 9f;
            casterLight.range = 9f;

            // ---- 目标假人：圈内 3 个、圈外 2 个（指示圈半径约 5.6m）----
            var dummies = new GameObject("Dummies");
            Vector3[] dummyPositions =
            {
                new Vector3(2.3f, 0f, 0.9f),
                new Vector3(-1.8f, 0f, 2.0f),
                new Vector3(0.8f, 0f, -2.5f),
                new Vector3(5.9f, 0f, 4.3f),
                new Vector3(-6.4f, 0f, -2.6f)
            };

            for (int i = 0; i < dummyPositions.Length; i++)
            {
                var dummy = GameObject.CreatePrimitive(PrimitiveType.Capsule);
                dummy.name = "Dummy" + (i + 1);
                dummy.transform.SetParent(dummies.transform, false);
                dummy.transform.localPosition = dummyPositions[i] + new Vector3(0f, 0.85f, 0f);
                dummy.transform.localScale = new Vector3(0.62f, 0.85f, 0.62f);
                dummy.GetComponent<Renderer>().sharedMaterial = dummyMat;
            }

            // ---- 四周石柱：增加场景纵深 ----
            var pillars = new GameObject("Pillars");
            Vector3[] pillarPositions =
            {
                new Vector3(-8.5f, 0f, 6.5f),
                new Vector3(8.5f, 0f, 6.5f),
                new Vector3(-8.5f, 0f, -5.5f),
                new Vector3(8.5f, 0f, -5.5f)
            };
            for (int i = 0; i < pillarPositions.Length; i++)
            {
                var pillar = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                pillar.name = "Pillar" + (i + 1);
                pillar.transform.SetParent(pillars.transform, false);
                pillar.transform.localPosition = pillarPositions[i] + new Vector3(0f, 1.5f, 0f);
                pillar.transform.localScale = new Vector3(0.8f, 1.5f, 0.8f);
                pillar.GetComponent<Renderer>().sharedMaterial = groundMat;
            }

            // ---- 控制器与调参面板 ----
            var controller = ringGo.AddComponent<SkillRangeController>();
            controller.targetMaterial = material;
            controller.fillSpeed = 0.45f;
            controller.holdTime = 0.9f;
            controller.autoPlay = true;
            controller.triggerKey = KeyCode.Space;

            var panel = ringGo.AddComponent<MaterialParameterPanel>();
            panel.targetMaterial = material;
            panel.floatParameters = new[]
            {
                new MaterialParameterPanel.FloatParameter { displayName = "填充进度", propertyName = "_Fill", min = 0f, max = 1f, value = 0.62f },
                new MaterialParameterPanel.FloatParameter { displayName = "外圈半径", propertyName = "_OuterRadius", min = 0.3f, max = 0.98f, value = 0.94f },
                new MaterialParameterPanel.FloatParameter { displayName = "内圈半径", propertyName = "_InnerRing", min = 0.1f, max = 0.9f, value = 0.42f },
                new MaterialParameterPanel.FloatParameter { displayName = "旋转速度", propertyName = "_Speed", min = -5f, max = 5f, value = 0.8f },
                new MaterialParameterPanel.FloatParameter { displayName = "虚线数量", propertyName = "_DashCount", min = 4f, max = 64f, value = 24f },
                new MaterialParameterPanel.FloatParameter { displayName = "虚线占比", propertyName = "_DashRatio", min = 0.1f, max = 0.9f, value = 0.55f },
                new MaterialParameterPanel.FloatParameter { displayName = "内部纹理密度", propertyName = "_GridScale", min = 2f, max = 40f, value = 10f },
                new MaterialParameterPanel.FloatParameter { displayName = "脉冲速度", propertyName = "_PulseSpeed", min = 0f, max = 10f, value = 2f },
                new MaterialParameterPanel.FloatParameter { displayName = "整体亮度", propertyName = "_Intensity", min = 0.5f, max = 8f, value = 1.9f },
                new MaterialParameterPanel.FloatParameter { displayName = "施法闪光", propertyName = "_CastFlash", min = 0f, max = 1f, value = 0f }
            };
            panel.colorPropertyName = "_FillColor";
            panel.colorValue = new Color(1f, 0.52f, 0.12f, 1f);
            panel.showRuntimePanel = true;

            // ---- 相机与环绕控制 ----
            var focus = new GameObject("CameraFocus");
            focus.transform.position = new Vector3(0f, 0.6f, 0f);

            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            var cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.03f, 0.04f, 0.075f);
            cam.fieldOfView = 45f;
            cam.nearClipPlane = 0.1f;
            cam.farClipPlane = 200f;

            const float initialPitch = 44f;
            const float initialDistance = 13.5f;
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
            orbit.minDistance = 7f;
            orbit.maxDistance = 22f;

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
            bloom.intensity.Override(0.15f);
            bloom.threshold.Override(1.1f);
            bloom.scatter.Override(0.6f);
            bloom.tint.Override(new Color(0.6f, 0.85f, 1f));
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
