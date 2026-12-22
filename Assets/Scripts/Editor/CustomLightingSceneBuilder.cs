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
    /// 一键生成自定义光照模型演示场景：
    /// 6 个球体排成一行，分别固定 6 种漫反射 / 高光模型（Lambert / Half-Lambert /
    /// Oren-Nayar / Minnaert / 次表面 / 各向异性），面板绑定 0 号球，
    /// 拖动 _ModelIndex 可以让 0 号球在 6 种模型间切换，与其它球直接对照。
    /// 主光与两个点光持续绕展台旋转，暴露各模型在掠射角与背光下的差异。
    /// 菜单：ShaderGallery/构建自定义光照场景
    /// </summary>
    public static class CustomLightingSceneBuilder
    {
        private const string ShaderPath = "Assets/Shaders/CustomLighting.shader";
        private const string ScenePath = "Assets/Demo/Scenes/CustomLighting.unity";
        private const string MaterialPattern = "Assets/Materials/CustomLighting_{0}.mat";

        // 与 Shader 里 _ModelIndex 的顺序一致
        private static readonly string[] ModelNames =
        {
            "Lambert",
            "Half-Lambert",
            "Oren-Nayar",
            "Minnaert",
            "Subsurface",
            "Anisotropic"
        };

        public static void BuildAll()
        {
            BuildMaterials();
            BuildScene();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[CustomLightingSceneBuilder] 自定义光照场景构建完成: " + ScenePath);
        }

        [MenuItem("ShaderGallery/构建自定义光照场景", false, 12)]
        public static void BuildAllFromMenu()
        {
            BuildAll();
            if (EditorUtility.DisplayDialog("完成", "自定义光照演示场景已生成，是否立即打开？", "打开", "稍后"))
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

        // ------------------------------------------------------------------
        // 材质：6 个模型各一份
        // ------------------------------------------------------------------

        public static Material[] BuildMaterials()
        {
            Directory.CreateDirectory(Path.GetDirectoryName(string.Format(MaterialPattern, 0)));

            var shader = LoadShader();
            var materials = new Material[ModelNames.Length];

            for (int i = 0; i < ModelNames.Length; i++)
            {
                string path = string.Format(MaterialPattern, i);
                var material = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (material == null)
                {
                    material = new Material(shader) { name = "CustomLighting_" + i };
                    AssetDatabase.CreateAsset(material, path);
                }
                else
                {
                    material.shader = shader;
                }

                ApplyCommon(material);
                ApplyModelPreset(material, i);
                EditorUtility.SetDirty(material);
                materials[i] = material;
            }

            return materials;
        }

        /// <summary>所有球共用同一套基础参数，只让模型相关参数不同，方便横向对照。</summary>
        private static void ApplyCommon(Material material)
        {
            material.SetColor("_BaseColor", new Color(0.78f, 0.47f, 0.30f, 1f));
            material.SetFloat("_AmbientStrength", 0.14f);
            material.SetFloat("_Wrap", 0.45f);
            material.SetFloat("_OrenRoughness", 0.7f);
            material.SetFloat("_MinnaertPower", 1.0f);
            material.SetFloat("_Thickness", 0.6f);
            material.SetFloat("_Translucency", 0.9f);
            material.SetColor("_SSSColor", new Color(1.0f, 0.35f, 0.22f, 1f));
            material.SetColor("_SpecColor", Color.white);
            material.SetFloat("_Smoothness", 0.55f);
            material.SetFloat("_SpecIntensity", 0.9f);
            material.SetFloat("_Anisotropy", 0.85f);
            material.SetFloat("_AnisoShift", 0.35f);
            material.SetColor("_RimColor", new Color(0.55f, 0.85f, 1f, 1f));
            material.SetFloat("_RimPower", 3.5f);
            material.SetFloat("_RimIntensity", 0.35f);
        }

        private static void ApplyModelPreset(Material material, int model)
        {
            material.SetFloat("_ModelIndex", model);

            switch (model)
            {
                case 0: // Lambert
                    material.SetFloat("_Smoothness", 0.55f);
                    material.SetFloat("_SpecIntensity", 0.9f);
                    break;

                case 1: // Half-Lambert：明暗交界推过阴影侧
                    material.SetFloat("_Wrap", 0.55f);
                    material.SetFloat("_Smoothness", 0.4f);
                    material.SetFloat("_SpecIntensity", 0.6f);
                    break;

                case 2: // Oren-Nayar：粗糙表面，掠射角更亮，高光很弱
                    material.SetFloat("_OrenRoughness", 0.92f);
                    material.SetFloat("_Smoothness", 0.15f);
                    material.SetFloat("_SpecIntensity", 0.15f);
                    break;

                case 3: // Minnaert：边缘变暗，丝绒质感
                    material.SetFloat("_MinnaertPower", 1.7f);
                    material.SetFloat("_Smoothness", 0.25f);
                    material.SetFloat("_SpecIntensity", 0.35f);
                    break;

                case 4: // 次表面：包裹漫反射 + 背光透射
                    material.SetFloat("_Wrap", 0.62f);
                    material.SetFloat("_Thickness", 0.30f);
                    material.SetFloat("_Translucency", 1.45f);
                    material.SetColor("_SSSColor", new Color(1.0f, 0.32f, 0.20f, 1f));
                    material.SetFloat("_Smoothness", 0.4f);
                    material.SetFloat("_SpecIntensity", 0.5f);
                    break;

                case 5: // 各向异性：Kajiya-Kay 环状高光
                    material.SetFloat("_Anisotropy", 0.95f);
                    material.SetFloat("_AnisoShift", 0.38f);
                    material.SetFloat("_Smoothness", 0.8f);
                    material.SetFloat("_SpecIntensity", 1.6f);
                    break;
            }
        }

        // ------------------------------------------------------------------
        // 场景
        // ------------------------------------------------------------------

        public static void BuildScene()
        {
            var materials = BuildMaterials();

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            RenderSettings.skybox = null;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.10f, 0.13f, 0.20f);
            RenderSettings.ambientEquatorColor = new Color(0.06f, 0.07f, 0.10f);
            RenderSettings.ambientGroundColor = new Color(0.02f, 0.025f, 0.035f);
            RenderSettings.fog = false;

            // ---- 主光：绕着展台转，能扫过正面 / 侧面 / 背面 ----
            var keyGo = new GameObject("Key Light");
            var key = keyGo.AddComponent<Light>();
            key.type = LightType.Directional;
            key.color = new Color(1f, 0.93f, 0.84f);
            key.intensity = 1.55f;
            key.shadows = LightShadows.Soft;
            key.shadowStrength = 0.85f;
            key.shadowBias = 0.05f;
            key.shadowNormalBias = 0.3f;
            keyGo.transform.rotation = Quaternion.Euler(30f, -58f, 0f);

            // ---- 两个互补色点光：验证 shader 里的附加光循环 ----
            var pointA = CreatePointLight("Point Light Warm", new Color(1f, 0.62f, 0.30f), 9f, 9f,
                new Vector3(3.6f, 2.2f, 0f));
            var pointB = CreatePointLight("Point Light Cool", new Color(0.35f, 0.62f, 1f), 9f, 9f,
                new Vector3(-3.6f, 2.2f, 0f));

            // ---- 地面与背板 ----
            var groundMat = GetOrCreateLitMaterial("Assets/Materials/CustomLighting_Ground.mat", "CustomLighting_Ground",
                new Color(0.055f, 0.060f, 0.075f), 0.08f);

            var ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.name = "Ground";
            ground.transform.position = Vector3.zero;
            ground.transform.localScale = new Vector3(7f, 1f, 7f);
            ground.GetComponent<Renderer>().sharedMaterial = groundMat;

            var backdropMat = GetOrCreateUnlitMaterial("Assets/Materials/CustomLighting_Backdrop.mat", "CustomLighting_Backdrop",
                new Color(0.045f, 0.055f, 0.085f));

            var backdrop = GameObject.CreatePrimitive(PrimitiveType.Cube);
            backdrop.name = "Backdrop";
            backdrop.transform.position = new Vector3(0f, 6f, 9f);
            backdrop.transform.localScale = new Vector3(40f, 14f, 0.4f);
            backdrop.GetComponent<Renderer>().sharedMaterial = backdropMat;
            Object.DestroyImmediate(backdrop.GetComponent<Collider>());

            // ---- 6 个对照球 ----
            var sphereMesh = MeshFactory.GetHighPolySphere();
            var spheres = new GameObject[ModelNames.Length];

            for (int i = 0; i < ModelNames.Length; i++)
            {
                float x = -5.75f + i * 2.3f;

                var sphere = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                sphere.name = "Model_" + i + "_" + ModelNames[i];
                sphere.transform.position = new Vector3(x, 1.0f, 0f);
                sphere.transform.localScale = Vector3.one * 1.85f;
                sphere.GetComponent<MeshFilter>().sharedMesh = sphereMesh;
                Object.DestroyImmediate(sphere.GetComponent<Collider>());

                var renderer = sphere.GetComponent<Renderer>();
                renderer.sharedMaterial = materials[i];
                renderer.shadowCastingMode = ShadowCastingMode.On;
                renderer.receiveShadows = true;

                // 每个球下方一个细座，避免"悬空"
                var stand = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                stand.name = "Stand_" + i;
                stand.transform.position = new Vector3(x, 0.06f, 0f);
                stand.transform.localScale = new Vector3(0.75f, 0.06f, 0.75f);
                stand.GetComponent<Renderer>().sharedMaterial = groundMat;
                Object.DestroyImmediate(stand.GetComponent<Collider>());

                spheres[i] = sphere;

                CreateLabel("Label_" + i, ModelNames[i], new Vector3(x, 0.02f, 1.25f));
            }

            // ---- 灯光环绕动画 ----
            var rigGo = new GameObject("LightRig");
            var rig = rigGo.AddComponent<ShaderGallery.CustomLighting.LightRigOrbit>();
            rig.keyLight = keyGo.transform;
            rig.keySpinSpeed = 14f;
            rig.keyPitch = 30f;
            rig.pointLights = new[] { pointA.transform, pointB.transform };
            rig.pointSpinSpeed = 26f;
            rig.pointHeight = 2.2f;
            rig.pointRadius = 3.6f;

            // ---- 相机 ----
            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            var cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.020f, 0.025f, 0.040f);
            cam.fieldOfView = 42f;
            cam.nearClipPlane = 0.1f;
            cam.farClipPlane = 120f;
            camGo.transform.position = new Vector3(0f, 2.25f, -11.6f);
            camGo.transform.LookAt(new Vector3(0f, 1.30f, 0f));
            camGo.AddComponent<AudioListener>();

            var target = new GameObject("CameraTarget");
            target.transform.position = new Vector3(0f, 1.30f, 0f);

            var orbit = camGo.AddComponent<ShaderGallery.CameraOrbit.CameraOrbitController>();
            orbit.target = target.transform;
            orbit.rotationSpeed = 60f;
            orbit.zoomSpeed = 6f;
            orbit.minDistance = 7f;
            orbit.maxDistance = 18f;
            orbit.initialPitch = 8f;

            var camData = camGo.GetComponent<UniversalAdditionalCameraData>();
            if (camData == null)
            {
                camData = camGo.AddComponent<UniversalAdditionalCameraData>();
            }
            camData.renderPostProcessing = false;

            // ---- 调参面板：绑定 0 号球，拖 _ModelIndex 就能让它在 6 种模型间切换 ----
            var panel = spheres[0].AddComponent<MaterialParameterPanel>();
            panel.targetMaterial = materials[0];
            panel.floatParameters = new[]
            {
                new MaterialParameterPanel.FloatParameter { displayName = "光照模型 0-5", propertyName = "_ModelIndex", min = 0f, max = 5f, value = 0f },
                new MaterialParameterPanel.FloatParameter { displayName = "Wrap 包裹", propertyName = "_Wrap", min = 0f, max = 1f, value = 0.55f },
                new MaterialParameterPanel.FloatParameter { displayName = "Oren-Nayar 粗糙度", propertyName = "_OrenRoughness", min = 0f, max = 1f, value = 0.7f },
                new MaterialParameterPanel.FloatParameter { displayName = "Minnaert 指数", propertyName = "_MinnaertPower", min = 0.1f, max = 4f, value = 1f },
                new MaterialParameterPanel.FloatParameter { displayName = "次表面厚度", propertyName = "_Thickness", min = 0f, max = 1f, value = 0.6f },
                new MaterialParameterPanel.FloatParameter { displayName = "次表面透光", propertyName = "_Translucency", min = 0f, max = 2f, value = 0.9f },
                new MaterialParameterPanel.FloatParameter { displayName = "光滑度", propertyName = "_Smoothness", min = 0f, max = 1f, value = 0.55f },
                new MaterialParameterPanel.FloatParameter { displayName = "高光强度", propertyName = "_SpecIntensity", min = 0f, max = 8f, value = 0.9f },
                new MaterialParameterPanel.FloatParameter { displayName = "各向异性强度", propertyName = "_Anisotropy", min = 0f, max = 1f, value = 0.85f },
                new MaterialParameterPanel.FloatParameter { displayName = "各向异性偏移", propertyName = "_AnisoShift", min = -1f, max = 1f, value = 0.35f },
                new MaterialParameterPanel.FloatParameter { displayName = "边缘光强度", propertyName = "_RimIntensity", min = 0f, max = 4f, value = 0.35f },
                new MaterialParameterPanel.FloatParameter { displayName = "边缘光宽度", propertyName = "_RimPower", min = 1f, max = 8f, value = 3.5f },
                new MaterialParameterPanel.FloatParameter { displayName = "环境光强度", propertyName = "_AmbientStrength", min = 0f, max = 1.5f, value = 0.14f }
            };
            panel.colorPropertyName = "_BaseColor";
            panel.colorValue = new Color(0.78f, 0.47f, 0.30f, 1f);
            panel.showRuntimePanel = true;

            Directory.CreateDirectory(Path.GetDirectoryName(ScenePath));
            EditorSceneManager.SaveScene(scene, ScenePath);

            AddToBuildSettings(ScenePath);
        }

        private static GameObject CreatePointLight(string name, Color color, float intensity, float range, Vector3 position)
        {
            var go = new GameObject(name);
            var light = go.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = color;
            light.intensity = intensity;
            light.range = range;
            light.shadows = LightShadows.Soft;
            light.shadowStrength = 0.7f;
            go.transform.position = position;
            return go;
        }

        /// <summary>球体下方的模型名标签：TextMesh 朝向相机，随场景一起保存。</summary>
        private static void CreateLabel(string name, string text, Vector3 position)
        {
            var go = new GameObject(name);
            go.transform.position = position;
            go.transform.rotation = Quaternion.identity;

            var mesh = go.AddComponent<TextMesh>();
            mesh.text = text;
            mesh.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            mesh.fontSize = 48;
            mesh.characterSize = 0.075f;
            mesh.anchor = TextAnchor.MiddleCenter;
            mesh.alignment = TextAlignment.Center;
            mesh.color = new Color(0.72f, 0.78f, 0.90f, 1f);

            var renderer = go.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = mesh.font.material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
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

        private static Material GetOrCreateUnlitMaterial(string path, string name, Color color)
        {
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                var unlitShader = Shader.Find("Universal Render Pipeline/Unlit");
                mat = new Material(unlitShader) { name = name };
                AssetDatabase.CreateAsset(mat, path);
            }

            mat.SetColor("_BaseColor", color);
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




