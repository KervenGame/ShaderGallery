using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using ShaderGallery.CameraOrbit;
using ShaderGallery.Hologram;
using ShaderGallery.ParameterPanel;

namespace ShaderGallery.EditorTools
{
    /// <summary>
    /// 一键生成全息投影演示场景：材质 + 场景 + 挂载脚本。
    /// 菜单：ShaderGallery/构建全息投影场景
    /// </summary>
    public static class HologramSceneBuilder
    {
        private const string ShaderPath = "Assets/Shaders/Hologram.shader";
        private const string MaterialPath = "Assets/Materials/Hologram.mat";
        private const string ScenePath = "Assets/Demo/Scenes/Hologram.unity";

        /// <summary>供批量模式调用：-executeMethod ShaderGallery.EditorTools.HologramSceneBuilder.BuildAll</summary>
        public static void BuildAll()
        {
            BuildMaterial();
            BuildScene();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[HologramSceneBuilder] 全息投影场景构建完成: " + ScenePath);
        }

        [MenuItem("ShaderGallery/构建全息投影场景")]
        public static void BuildAllFromMenu()
        {
            BuildAll();
            EditorUtility.DisplayDialog("完成", "全息投影演示场景已生成，正在打开。", "好的");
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

        /// <summary>生成（或更新）全息投影材质。</summary>
        public static Material BuildMaterial()
        {
            Directory.CreateDirectory(Path.GetDirectoryName(MaterialPath));

            var shader = LoadShader();
            var material = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
            bool isNew = material == null;
            if (isNew)
            {
                material = new Material(shader) { name = "Hologram" };
                AssetDatabase.CreateAsset(material, MaterialPath);
            }
            else
            {
                material.shader = shader;
            }

            // 默认参数
            material.SetColor("_BaseColor", new Color(0.15f, 0.75f, 1f, 1f));
            material.SetColor("_FresnelColor", new Color(0.45f, 0.95f, 1f, 1f));
            material.SetFloat("_FresnelPower", 3.0f);
            material.SetFloat("_Alpha", 0.8f);
            material.SetFloat("_ScanDensity", 30f);
            material.SetFloat("_ScanSpeed", 3f);
            material.SetFloat("_ScanIntensity", 1.2f);
            material.SetFloat("_NoiseScale", 8f);
            material.SetFloat("_NoiseSpeed", 0.6f);
            material.SetFloat("_NoiseAmount", 0.35f);
            material.SetFloat("_FlickerSpeed", 6f);
            material.SetFloat("_FlickerAmount", 0.15f);

            EditorUtility.SetDirty(material);
            return material;
        }

        /// <summary>生成（或覆盖）全息投影演示场景。</summary>
        public static void BuildScene()
        {
            var material = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
            if (material == null)
            {
                material = BuildMaterial();
            }

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // 环境设置：偏暗的深色背景 + 无环境光，突出投影感
            RenderSettings.skybox = null;
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.05f, 0.06f, 0.08f);
            RenderSettings.fog = false;
            RenderSettings.defaultReflectionMode = UnityEngine.Rendering.DefaultReflectionMode.Custom;
            RenderSettings.customReflectionTexture = null;

            // ---- 主光源 ----
            var lightGo = new GameObject("Directional Light");
            var light = lightGo.AddComponent<Light>();
            light.type = LightType.Directional;
            light.color = new Color(0.85f, 0.92f, 1f);
            light.intensity = 1.2f;
            lightGo.transform.rotation = Quaternion.Euler(50f, -30f, 0f);

            // ---- 展台主体：全息投影的"人形"（胶囊 + 头部球体）----
            var subjectRoot = new GameObject("HologramSubject");
            subjectRoot.transform.position = new Vector3(0f, 0.78f, 0f);

            var body = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            body.name = "Body";
            body.transform.SetParent(subjectRoot.transform, false);
            body.transform.localPosition = Vector3.zero;
            body.transform.localScale = new Vector3(0.55f, 0.72f, 0.38f);

            var head = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            head.name = "Head";
            head.transform.SetParent(subjectRoot.transform, false);
            head.transform.localPosition = new Vector3(0f, 0.95f, 0f);
            head.transform.localScale = new Vector3(0.52f, 0.56f, 0.46f);

            var subjectRenderer = body.GetComponent<Renderer>();
            subjectRenderer.sharedMaterial = material;
            head.GetComponent<Renderer>().sharedMaterial = material;

            // 投影用的"光源/发射底座"
            var basePlate = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            basePlate.name = "ProjectorBase";
            basePlate.transform.position = new Vector3(0f, 0.02f, 0f);
            basePlate.transform.localScale = new Vector3(0.85f, 0.01f, 0.85f);
            var baseMatPath = "Assets/Materials/ProjectorBase.mat";
            var baseMat = AssetDatabase.LoadAssetAtPath<Material>(baseMatPath);
            if (baseMat == null)
            {
                var litShader = Shader.Find("Universal Render Pipeline/Lit");
                baseMat = new Material(litShader) { name = "ProjectorBase" };
                AssetDatabase.CreateAsset(baseMat, baseMatPath);
            }
            baseMat.SetColor("_BaseColor", new Color(0.02f, 0.09f, 0.13f));
            baseMat.SetFloat("_Smoothness", 0.9f);
            baseMat.SetFloat("_Metallic", 0.4f);
            baseMat.EnableKeyword("_EMISSION");
            baseMat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            baseMat.SetColor("_EmissionColor", new Color(0.04f, 0.26f, 0.42f) * 1.0f);
            EditorUtility.SetDirty(baseMat);
            basePlate.GetComponent<Renderer>().sharedMaterial = baseMat;

            // ---- 地面（普通材质，用于承托投影）----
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

            // ---- 脚本挂载 ----
            var spinner = subjectRoot.AddComponent<HologramSpinner>();
            spinner.rotateSpeed = 25f;
            spinner.enableGlitch = true;
            spinner.glitchInterval = 3f;
            spinner.glitchAmplitude = 0.03f;

            var panel = subjectRoot.AddComponent<MaterialParameterPanel>();
            panel.targetMaterial = material;
            panel.floatParameters = new[]
            {
                new MaterialParameterPanel.FloatParameter { displayName = "扫描线密度", propertyName = "_ScanDensity", min = 1f, max = 120f, value = 30f },
                new MaterialParameterPanel.FloatParameter { displayName = "扫描线速度", propertyName = "_ScanSpeed", min = -20f, max = 20f, value = 3f },
                new MaterialParameterPanel.FloatParameter { displayName = "扫描线强度", propertyName = "_ScanIntensity", min = 0f, max = 4f, value = 1.2f },
                new MaterialParameterPanel.FloatParameter { displayName = "菲涅尔指数", propertyName = "_FresnelPower", min = 0.5f, max = 8f, value = 3f },
                new MaterialParameterPanel.FloatParameter { displayName = "整体透明度", propertyName = "_Alpha", min = 0f, max = 1f, value = 0.8f },
                new MaterialParameterPanel.FloatParameter { displayName = "噪声缩放", propertyName = "_NoiseScale", min = 0.1f, max = 40f, value = 8f },
                new MaterialParameterPanel.FloatParameter { displayName = "噪声影响", propertyName = "_NoiseAmount", min = 0f, max = 1f, value = 0.35f },
                new MaterialParameterPanel.FloatParameter { displayName = "闪烁强度", propertyName = "_FlickerAmount", min = 0f, max = 1f, value = 0.15f }
            };
            panel.colorPropertyName = "_FresnelColor";
            panel.colorValue = new Color(0.45f, 0.95f, 1f, 1f);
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
            camGo.transform.position = new Vector3(0f, 1.25f, -3.4f);
            camGo.transform.LookAt(new Vector3(0f, 0.85f, 0f));
            camGo.AddComponent<AudioListener>();

            var orbit = camGo.AddComponent<CameraOrbitController>();
            orbit.target = subjectRoot.transform;
            orbit.rotationSpeed = 120f;
            orbit.zoomSpeed = 5f;
            orbit.minDistance = 1.5f;
            orbit.maxDistance = 9f;

            Directory.CreateDirectory(Path.GetDirectoryName(ScenePath));
            EditorSceneManager.SaveScene(scene, ScenePath);

            // 加入 Build Settings（若尚未加入）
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











