using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using ShaderGallery.ParameterPanel;

namespace ShaderGallery.EditorTools
{
    /// <summary>
    /// 一键生成体积光（God Rays）演示场景：
    /// 低角度平行光穿过柱林与拱门，形成可见的光柱。
    /// 菜单：ShaderGallery/构建体积光场景
    /// </summary>
    public static class VolumetricLightSceneBuilder
    {
        private const string ShaderPath = "Assets/Shaders/VolumetricLight.shader";
        private const string MaterialPath = "Assets/Materials/VolumetricLight.mat";
        private const string ScenePath = "Assets/Demo/Scenes/VolumetricLight.unity";
        private const string VolumePath = "Assets/Settings/VolumetricLightVolumeProfile.asset";

        public static void BuildAll()
        {
            BuildMaterial();
            BuildScene();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[VolumetricLightSceneBuilder] 体积光场景构建完成: " + ScenePath);
        }

        [MenuItem("ShaderGallery/构建体积光场景", false, 9)]
        public static void BuildAllFromMenu()
        {
            BuildAll();
            if (EditorUtility.DisplayDialog("完成", "体积光演示场景已生成，是否立即打开？", "打开", "稍后"))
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
                material = new Material(shader) { name = "VolumetricLight" };
                AssetDatabase.CreateAsset(material, MaterialPath);
            }
            else
            {
                material.shader = shader;
            }

            material.SetFloat("_RaySteps", 200f);
            material.SetFloat("_MaxDistance", 38f);
            material.SetFloat("_Density", 0.06f);
            material.SetFloat("_ScatterIntensity", 0.14f);
            material.SetColor("_ScatterColor", new Color(1f, 0.86f, 0.62f, 1f));
            material.SetFloat("_Anisotropy", 0.62f);
            material.SetFloat("_NoiseScale", 0.06f);
            material.SetFloat("_NoiseSpeed", 0.18f);
            material.SetFloat("_NoiseStrength", 0.35f);
            material.SetFloat("_HeightFalloff", 0.06f);
            material.SetFloat("_HeightBase", 0f);
            material.SetFloat("_DistanceFade", 0.8f);
            material.SetFloat("_Jitter", 0.3f);
            material.SetFloat("_VolShadowBias", 0.08f);
            material.SetFloat("_Floor", 0.006f);
            material.SetFloat("_Contrast", 5f);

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

            // 深色环境：体积光需要暗背景才有对比
            RenderSettings.skybox = null;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.010f, 0.012f, 0.018f);
            RenderSettings.ambientEquatorColor = new Color(0.007f, 0.008f, 0.013f);
            RenderSettings.ambientGroundColor = new Color(0.004f, 0.005f, 0.007f);
            RenderSettings.fog = false;

            // ---- 主光：从远端窗口射向相机（-Z 方向略向下）----
            var sunGo = new GameObject("Sun");
            var sun = sunGo.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = new Color(1f, 0.90f, 0.72f);
            sun.intensity = 3.0f;
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = 1f;
            sun.shadowBias = 0.5f;
            sun.shadowNormalBias = 0.6f;
            sunGo.transform.rotation = Quaternion.Euler(26f, 180f, 0f); // 从窗口外侧射入，朝 -Z 略向下

            // ---- 材质 ----
            var groundMat = GetOrCreateLitMaterial("Assets/Materials/Volumetric_Ground.mat", "Volumetric_Ground",
                new Color(0.040f, 0.042f, 0.052f), 0.10f);

            var wallMat = GetOrCreateLitMaterial("Assets/Materials/Volumetric_Pillar.mat", "Volumetric_Pillar",
                new Color(0.030f, 0.032f, 0.040f), 0.10f);

            // ---- 地面 ----
            var ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.name = "Ground";
            ground.transform.position = Vector3.zero;
            ground.transform.localScale = new Vector3(6f, 1f, 6f);
            ground.GetComponent<Renderer>().sharedMaterial = groundMat;

            // ---- 终点墙 + 三个竖窗：光从窗缝射入，形成竖直光柱 ----
            var wallRoot = new GameObject("WindowWall");
            wallRoot.transform.position = new Vector3(0f, 0f, 10f);

            // 墙宽 24、高 9，中间挖 3 个竖窗
            float[] windowCenters = { -4.5f, 0f, 4.5f };
            const float windowWidth = 1.2f;
            const float wallHalf = 12f;
            const float wallHeight = 9f;

            float cursor = -wallHalf;
            for (int i = 0; i <= windowCenters.Length; i++)
            {
                float end = i < windowCenters.Length ? windowCenters[i] - windowWidth * 0.5f : wallHalf;
                float width = end - cursor;

                if (width > 0.05f)
                {
                    var seg = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    seg.name = "WallSeg_" + i;
                    seg.transform.SetParent(wallRoot.transform, false);
                    seg.transform.localPosition = new Vector3(cursor + width * 0.5f, wallHeight * 0.5f, 0f);
                    seg.transform.localScale = new Vector3(width, wallHeight, 0.6f);
                    seg.GetComponent<Renderer>().sharedMaterial = wallMat;
                }

                // 窗洞上的过梁与窗台，让开口是"窗"而不是"缝"
                if (i < windowCenters.Length)
                {
                    var lintel = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    lintel.name = "Lintel_" + i;
                    lintel.transform.SetParent(wallRoot.transform, false);
                    lintel.transform.localPosition = new Vector3(windowCenters[i], wallHeight - 1.1f, 0f);
                    lintel.transform.localScale = new Vector3(windowWidth + 0.2f, 2.2f, 0.6f);
                    lintel.GetComponent<Renderer>().sharedMaterial = wallMat;

                    var sill = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    sill.name = "Sill_" + i;
                    sill.transform.SetParent(wallRoot.transform, false);
                    sill.transform.localPosition = new Vector3(windowCenters[i], 0.9f, 0f);
                    sill.transform.localScale = new Vector3(windowWidth + 0.2f, 1.8f, 0.6f);
                    sill.GetComponent<Renderer>().sharedMaterial = wallMat;
                }

                if (i < windowCenters.Length)
                {
                    cursor = windowCenters[i] + windowWidth * 0.5f;
                }
            }

            // ---- 两侧墙与顶棚：把杂光挡在外面 ----
            for (int side = -1; side <= 1; side += 2)
            {
                var wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
                wall.name = side < 0 ? "WallLeft" : "WallRight";
                wall.transform.position = new Vector3(side * 12f, 4.5f, 0f);
                wall.transform.localScale = new Vector3(0.6f, 9f, 22f);
                wall.GetComponent<Renderer>().sharedMaterial = wallMat;
            }

            var ceiling = GameObject.CreatePrimitive(PrimitiveType.Cube);
            ceiling.name = "Ceiling";
            ceiling.transform.position = new Vector3(0f, 9f, 0f);
            ceiling.transform.localScale = new Vector3(24.6f, 0.6f, 22f);
            ceiling.GetComponent<Renderer>().sharedMaterial = wallMat;

            // ---- 柱林：让光柱被切割成多段 ----
            var pillars = new GameObject("PillarForest");
            for (int i = 0; i < 6; i++)
            {
                float x = -8f + i * 3.2f;
                float z = -2f + (i % 2 == 0 ? 0f : 2.4f);

                var pillar = GameObject.CreatePrimitive(PrimitiveType.Cube);
                pillar.name = "Pillar_" + i;
                pillar.transform.SetParent(pillars.transform, false);
                pillar.transform.position = new Vector3(x, 3.2f, z);
                pillar.transform.localScale = new Vector3(0.7f, 6.4f, 0.7f);
                pillar.GetComponent<Renderer>().sharedMaterial = wallMat;
            }

            // ---- 地面碎块 ----
            var debris = new GameObject("Debris");
            var rng = new System.Random(20240621);
            for (int i = 0; i < 10; i++)
            {
                var block = GameObject.CreatePrimitive(PrimitiveType.Cube);
                block.name = "Debris_" + i;
                block.transform.SetParent(debris.transform, false);

                float x = -9f + (float)rng.NextDouble() * 18f;
                float z = -4f + (float)rng.NextDouble() * 12f;
                float h = 0.35f + (float)rng.NextDouble() * 1.1f;

                block.transform.position = new Vector3(x, h * 0.5f, z);
                block.transform.localScale = new Vector3(
                    0.6f + (float)rng.NextDouble() * 0.8f, h, 0.6f + (float)rng.NextDouble() * 0.8f);
                block.transform.rotation = Quaternion.Euler(0f, (float)rng.NextDouble() * 90f, 0f);
                block.GetComponent<Renderer>().sharedMaterial = wallMat;
            }

            // ---- 相机：站在暗处，朝窗口方向看，光柱迎面而来 ----
            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            var cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.015f, 0.020f, 0.032f);
            cam.fieldOfView = 46f;
            cam.nearClipPlane = 0.1f;
            cam.farClipPlane = 200f;
            camGo.transform.position = new Vector3(0f, 2.0f, -14.0f);
            camGo.transform.LookAt(new Vector3(0f, 3.2f, 8f));
            camGo.AddComponent<AudioListener>();

            var target = new GameObject("CameraTarget");
            target.transform.position = new Vector3(0f, 3.2f, 3f);

            var orbit = camGo.AddComponent<ShaderGallery.CameraOrbit.CameraOrbitController>();
            orbit.target = target.transform;
            orbit.rotationSpeed = 70f;
            orbit.zoomSpeed = 6f;
            orbit.minDistance = 3f;
            orbit.maxDistance = 18f;
            orbit.initialPitch = 6f;

            // ---- 全屏体积光 Quad ----
            var fxGo = GameObject.CreatePrimitive(PrimitiveType.Quad);
            fxGo.name = "VolumetricLight";
            Object.DestroyImmediate(fxGo.GetComponent<Collider>());
            fxGo.transform.SetParent(camGo.transform, false);
            fxGo.transform.localPosition = new Vector3(0f, 0f, 0.5f);
            fxGo.transform.localRotation = Quaternion.identity;
            fxGo.transform.localScale = Vector3.one;

            var fxRenderer = fxGo.GetComponent<MeshRenderer>();
            fxRenderer.sharedMaterial = material;
            fxRenderer.shadowCastingMode = ShadowCastingMode.Off;
            fxRenderer.receiveShadows = false;

            var camData = camGo.GetComponent<UniversalAdditionalCameraData>();
            if (camData == null)
            {
                camData = camGo.AddComponent<UniversalAdditionalCameraData>();
            }
            camData.renderPostProcessing = true;

            BuildBloomVolume();

            // ---- 调参面板 ----
            var panel = fxGo.AddComponent<MaterialParameterPanel>();
            panel.targetMaterial = material;
            panel.floatParameters = new[]
            {
                new MaterialParameterPanel.FloatParameter { displayName = "步进次数", propertyName = "_RaySteps", min = 8f, max = 256f, value = 200f },
                new MaterialParameterPanel.FloatParameter { displayName = "最大距离", propertyName = "_MaxDistance", min = 5f, max = 120f, value = 38f },
                new MaterialParameterPanel.FloatParameter { displayName = "介质密度", propertyName = "_Density", min = 0f, max = 3f, value = 0.06f },
                new MaterialParameterPanel.FloatParameter { displayName = "散射强度", propertyName = "_ScatterIntensity", min = 0f, max = 8f, value = 0.14f },
                new MaterialParameterPanel.FloatParameter { displayName = "前向散射", propertyName = "_Anisotropy", min = -0.9f, max = 0.9f, value = 0.62f },
                new MaterialParameterPanel.FloatParameter { displayName = "雾基线", propertyName = "_Floor", min = 0f, max = 0.3f, value = 0.006f },
                new MaterialParameterPanel.FloatParameter { displayName = "光柱增益", propertyName = "_Contrast", min = 1f, max = 60f, value = 5f },
                new MaterialParameterPanel.FloatParameter { displayName = "噪声缩放", propertyName = "_NoiseScale", min = 0.01f, max = 1.5f, value = 0.06f },
                new MaterialParameterPanel.FloatParameter { displayName = "噪声流速", propertyName = "_NoiseSpeed", min = -2f, max = 2f, value = 0.18f },
                new MaterialParameterPanel.FloatParameter { displayName = "噪声强度", propertyName = "_NoiseStrength", min = 0f, max = 1f, value = 0.35f },
                new MaterialParameterPanel.FloatParameter { displayName = "高度衰减", propertyName = "_HeightFalloff", min = 0f, max = 1f, value = 0.06f },
                new MaterialParameterPanel.FloatParameter { displayName = "距离衰减", propertyName = "_DistanceFade", min = 0f, max = 1f, value = 0.8f },
                new MaterialParameterPanel.FloatParameter { displayName = "抖动强度", propertyName = "_Jitter", min = 0f, max = 1f, value = 0.3f },
                new MaterialParameterPanel.FloatParameter { displayName = "体积阴影偏置", propertyName = "_VolShadowBias", min = 0f, max = 0.5f, value = 0.08f }
            };
            panel.colorPropertyName = "_ScatterColor";
            panel.colorValue = new Color(1f, 0.90f, 0.72f, 1f);
            panel.showRuntimePanel = true;

            Directory.CreateDirectory(Path.GetDirectoryName(ScenePath));
            EditorSceneManager.SaveScene(scene, ScenePath);

            AddToBuildSettings(ScenePath);
        }
        private static void BuildArch(Transform parent, Material material, Vector3 position, float width, float height)
        {
            var root = new GameObject("Arch");
            root.transform.SetParent(parent, false);
            root.transform.position = position;

            float halfW = width * 0.5f;
            float pillarH = height * 0.62f;
            float thickness = 0.5f;

            // 两根立柱
            for (int i = -1; i <= 1; i += 2)
            {
                var leg = GameObject.CreatePrimitive(PrimitiveType.Cube);
                leg.name = "Leg_" + (i < 0 ? "L" : "R");
                leg.transform.SetParent(root.transform, false);
                leg.transform.localPosition = new Vector3(i * (halfW - thickness * 0.5f), pillarH * 0.5f, 0f);
                leg.transform.localScale = new Vector3(thickness, pillarH, thickness);
                leg.GetComponent<Renderer>().sharedMaterial = material;
            }

            // 横梁
            var beam = GameObject.CreatePrimitive(PrimitiveType.Cube);
            beam.name = "Beam";
            beam.transform.SetParent(root.transform, false);
            beam.transform.localPosition = new Vector3(0f, pillarH + thickness * 0.5f, 0f);
            beam.transform.localScale = new Vector3(width, thickness, thickness);
            beam.GetComponent<Renderer>().sharedMaterial = material;

            // 顶盖（模拟拱顶，让光柱边缘更有层次）
            var cap = GameObject.CreatePrimitive(PrimitiveType.Cube);
            cap.name = "Cap";
            cap.transform.SetParent(root.transform, false);
            cap.transform.localPosition = new Vector3(0f, pillarH + thickness * 1.6f, 0f);
            cap.transform.localScale = new Vector3(width * 0.86f, thickness * 0.7f, thickness * 1.4f);
            cap.GetComponent<Renderer>().sharedMaterial = material;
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
            bloom.intensity.Override(0.22f);
            bloom.threshold.Override(1.4f);
            bloom.scatter.Override(0.65f);
            bloom.tint.Override(new Color(1f, 0.9f, 0.75f));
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









































