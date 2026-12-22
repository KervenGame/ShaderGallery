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
    /// 一键生成描边 + 卡渲（Cel Shading）演示场景：
    /// 一个展台角色（球头 + 胶囊身体 + 手臂 / 腿）+ 几个不同几何体，
    /// 全部使用反向外扩描边 + N·L 色阶卡渲。
    /// 菜单：ShaderGallery/构建描边卡渲场景
    /// </summary>
    public static class ToonCelSceneBuilder
    {
        private const string ShaderPath = "Assets/Shaders/ToonCel.shader";
        private const string MaterialPath = "Assets/Materials/ToonCel.mat";
        private const string ScenePath = "Assets/Demo/Scenes/ToonCel.unity";
        private const string VolumePath = "Assets/Settings/ToonCelVolumeProfile.asset";

        public static void BuildAll()
        {
            BuildMaterial();
            BuildScene();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[ToonCelSceneBuilder] 描边卡渲场景构建完成: " + ScenePath);
        }

        [MenuItem("ShaderGallery/构建描边卡渲场景", false, 11)]
        public static void BuildAllFromMenu()
        {
            BuildAll();
            if (EditorUtility.DisplayDialog("完成", "描边卡渲演示场景已生成，是否立即打开？", "打开", "稍后"))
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
                material = new Material(shader) { name = "ToonCel" };
                AssetDatabase.CreateAsset(material, MaterialPath);
            }
            else
            {
                material.shader = shader;
            }

            ApplyPalette(material, new Color(1.00f, 0.62f, 0.36f), new Color(0.34f, 0.16f, 0.38f));
            material.SetFloat("_RampSteps", 2f);
            material.SetFloat("_RampBlend", 1f);
            material.SetFloat("_ShadowStrength", 0.85f);
            material.SetFloat("_AmbientStrength", 1f);
            material.SetColor("_SpecColor", Color.white);
            material.SetFloat("_SpecPower", 96f);
            material.SetFloat("_SpecSize", 0.5f);
            material.SetFloat("_SpecIntensity", 1f);
            material.SetColor("_RimColor", new Color(0.55f, 0.90f, 1f));
            material.SetFloat("_RimPower", 3f);
            material.SetFloat("_RimIntensity", 0.7f);
            material.SetColor("_OutlineColor", new Color(0.05f, 0.04f, 0.09f));
            material.SetFloat("_OutlineWidth", 2.6f);

            EditorUtility.SetDirty(material);
            return material;
        }

        private static void ApplyPalette(Material material, Color baseColor, Color shadowColor)
        {
            material.SetColor("_BaseColor", baseColor);
            material.SetColor("_ShadowColor", shadowColor);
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
            RenderSettings.ambientSkyColor = new Color(0.28f, 0.36f, 0.52f);
            RenderSettings.ambientEquatorColor = new Color(0.16f, 0.19f, 0.28f);
            RenderSettings.ambientGroundColor = new Color(0.07f, 0.07f, 0.10f);
            RenderSettings.fog = false;

            // ---- 主光：从右上方照下来，让色阶分界落在角色脸部 ----
            var keyGo = new GameObject("Key Light");
            var key = keyGo.AddComponent<Light>();
            key.type = LightType.Directional;
            key.color = new Color(1f, 0.94f, 0.84f);
            key.intensity = 1.9f;
            key.shadows = LightShadows.Soft;
            key.shadowStrength = 0.9f;
            key.shadowBias = 0.04f;
            key.shadowNormalBias = 0.25f;
            keyGo.transform.rotation = Quaternion.Euler(38f, -46f, 0f);

            // ---- 冷色轮廓光：从背后偏左打，配合 shader 的 rim 形成亮边 ----
            var rimGo = new GameObject("Rim Light");
            var rim = rimGo.AddComponent<Light>();
            rim.type = LightType.Directional;
            rim.color = new Color(0.42f, 0.66f, 1f);
            rim.intensity = 1.1f;
            rim.shadows = LightShadows.None;
            rimGo.transform.rotation = Quaternion.Euler(16f, 148f, 0f);

            // ---- 地面：低饱和，避免抢色阶 ----
            var groundMat = GetOrCreateLitMaterial("Assets/Materials/ToonCel_Ground.mat", "ToonCel_Ground",
                new Color(0.20f, 0.22f, 0.30f), 0.1f);

            var ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.name = "Ground";
            ground.transform.position = Vector3.zero;
            ground.transform.localScale = new Vector3(8f, 1f, 8f);
            ground.GetComponent<Renderer>().sharedMaterial = groundMat;

            // ---- 展台：圆形台座 ----
            var pedestalMat = GetOrCreateLitMaterial("Assets/Materials/ToonCel_Pedestal.mat", "ToonCel_Pedestal",
                new Color(0.34f, 0.36f, 0.46f), 0.25f);

            var pedestal = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            pedestal.name = "Pedestal";
            Object.DestroyImmediate(pedestal.GetComponent<Collider>());
            pedestal.transform.position = new Vector3(0f, 0.15f, 0.6f);
            pedestal.transform.localScale = new Vector3(2.3f, 0.15f, 2.3f);
            var pedestalRenderer = pedestal.GetComponent<Renderer>();
            pedestalRenderer.sharedMaterial = pedestalMat;
            pedestalRenderer.shadowCastingMode = ShadowCastingMode.Off;
            pedestalRenderer.receiveShadows = true;

            // ---- 角色：球头 + 胶囊身体 + 四肢，全部用同一个卡渲材质 ----
            var character = new GameObject("ToonCharacter");
            character.transform.position = new Vector3(0f, 0.30f, 0.6f);

            var body = AddPart(character.transform, "Body", PrimitiveType.Capsule, material,
                new Vector3(0f, 1.25f, 0f), new Vector3(1.05f, 1.0f, 0.85f), Vector3.zero);
            var head = AddPart(character.transform, "Head", PrimitiveType.Sphere, material,
                new Vector3(0f, 2.45f, 0f), Vector3.one * 1.25f, Vector3.zero);
            head.GetComponent<MeshFilter>().sharedMesh = MeshFactory.GetHighPolySphere();

            // 手臂：向外斜伸，能清楚看到描边在细长几何体上的粗细
            AddPart(character.transform, "ArmL", PrimitiveType.Capsule, material,
                new Vector3(-0.82f, 1.55f, 0f), new Vector3(0.34f, 0.62f, 0.34f), new Vector3(0f, 0f, 26f));
            AddPart(character.transform, "ArmR", PrimitiveType.Capsule, material,
                new Vector3(0.82f, 1.55f, 0f), new Vector3(0.34f, 0.62f, 0.34f), new Vector3(0f, 0f, -26f));

            // 腿：短胶囊，站在台座上
            AddPart(character.transform, "LegL", PrimitiveType.Capsule, material,
                new Vector3(-0.3f, 0.5f, 0f), new Vector3(0.36f, 0.44f, 0.36f), Vector3.zero);
            AddPart(character.transform, "LegR", PrimitiveType.Capsule, material,
                new Vector3(0.3f, 0.5f, 0f), new Vector3(0.36f, 0.44f, 0.36f), Vector3.zero);

            // 眼睛：极简两块深色，让"看的方向"明确，也能验证描边在平面上的效果
            var eyeMat = GetOrCreateUnlitMaterial("Assets/Materials/ToonCel_Eye.mat", "ToonCel_Eye",
                new Color(0.04f, 0.04f, 0.08f));
            AddPart(character.transform, "EyeL", PrimitiveType.Sphere, eyeMat,
                new Vector3(-0.235f, 2.52f, 0.655f), Vector3.one * 0.17f, Vector3.zero);
            AddPart(character.transform, "EyeR", PrimitiveType.Sphere, eyeMat,
                new Vector3(0.235f, 2.52f, 0.655f), Vector3.one * 0.17f, Vector3.zero);

            var turntable = character.AddComponent<ShaderGallery.ToonCel.ToonCelTurntable>();
            turntable.spinSpeed = 16f;
            turntable.breatheAmount = 0.02f;
            turntable.breatheSpeed = 1.6f;

            // ---- 左右两个对照几何体：方块 + 高模球，验证不同几何上的色阶与描边 ----
            var cubeMat = GetOrCreateToonMaterial("Assets/Materials/ToonCel_Cube.mat", "ToonCel_Cube",
                new Color(0.42f, 0.86f, 0.92f), new Color(0.10f, 0.24f, 0.40f));
            var sphereMat = GetOrCreateToonMaterial("Assets/Materials/ToonCel_Sphere.mat", "ToonCel_Sphere",
                new Color(0.72f, 0.95f, 0.46f), new Color(0.16f, 0.34f, 0.16f));

            var propCube = AddPart(null, "PropCube", PrimitiveType.Cube, cubeMat,
                new Vector3(2.85f, 1.0f, 0.9f), new Vector3(1.6f, 1.6f, 1.6f), new Vector3(0f, 28f, 0f));
            var cubeSpin = propCube.AddComponent<ShaderGallery.ToonCel.ToonCelTurntable>();
            cubeSpin.spinSpeed = 20f;
            cubeSpin.breatheAmount = 0f;

            var propSphere = AddPart(null, "PropSphere", PrimitiveType.Sphere, sphereMat,
                new Vector3(-2.85f, 1.15f, 0.9f), Vector3.one * 2.1f, Vector3.zero);
            propSphere.GetComponent<MeshFilter>().sharedMesh = MeshFactory.GetHighPolySphere();
            var sphereSpin = propSphere.AddComponent<ShaderGallery.ToonCel.ToonCelTurntable>();
            sphereSpin.spinSpeed = -24f;
            sphereSpin.breatheAmount = 0.03f;

            // ---- 背景：一片低饱和的远景板，让描边与前景形成层次 ----
            var backdropMat = GetOrCreateUnlitMaterial("Assets/Materials/ToonCel_Backdrop.mat", "ToonCel_Backdrop",
                new Color(0.11f, 0.13f, 0.20f));

            var backdrop = GameObject.CreatePrimitive(PrimitiveType.Cube);
            backdrop.name = "Backdrop";
            backdrop.transform.position = new Vector3(0f, 6f, 10f);
            backdrop.transform.localScale = new Vector3(40f, 14f, 0.4f);
            backdrop.GetComponent<Renderer>().sharedMaterial = backdropMat;
            Object.DestroyImmediate(backdrop.GetComponent<Collider>());

            // ---- 相机 ----
            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            var cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.035f, 0.045f, 0.070f);
            cam.fieldOfView = 42f;
            cam.nearClipPlane = 0.1f;
            cam.farClipPlane = 100f;
            camGo.transform.position = new Vector3(0f, 2.7f, -8.6f);
            camGo.transform.LookAt(new Vector3(0f, 1.55f, 0.6f));
            camGo.AddComponent<AudioListener>();

            var target = new GameObject("CameraTarget");
            target.transform.position = new Vector3(0f, 1.7f, 0.6f);

            var orbit = camGo.AddComponent<ShaderGallery.CameraOrbit.CameraOrbitController>();
            orbit.target = target.transform;
            orbit.rotationSpeed = 70f;
            orbit.zoomSpeed = 6f;
            orbit.minDistance = 4.5f;
            orbit.maxDistance = 16f;
            orbit.initialPitch = 9f;

            var camData = camGo.GetComponent<UniversalAdditionalCameraData>();
            if (camData == null)
            {
                camData = camGo.AddComponent<UniversalAdditionalCameraData>();
            }
            camData.renderPostProcessing = true;

            BuildBloomVolume();

            // ---- 调参面板：挂在角色主体上 ----
            var panel = body.AddComponent<MaterialParameterPanel>();
            panel.targetMaterial = material;
            panel.floatParameters = new[]
            {
                new MaterialParameterPanel.FloatParameter { displayName = "色阶数量", propertyName = "_RampSteps", min = 1f, max = 6f, value = 2f },
                new MaterialParameterPanel.FloatParameter { displayName = "色阶混合", propertyName = "_RampBlend", min = 0f, max = 1f, value = 1f },
                new MaterialParameterPanel.FloatParameter { displayName = "阴影强度", propertyName = "_ShadowStrength", min = 0f, max = 1f, value = 0.85f },
                new MaterialParameterPanel.FloatParameter { displayName = "环境光强度", propertyName = "_AmbientStrength", min = 0f, max = 4f, value = 1f },
                new MaterialParameterPanel.FloatParameter { displayName = "高光强度", propertyName = "_SpecIntensity", min = 0f, max = 4f, value = 1f },
                new MaterialParameterPanel.FloatParameter { displayName = "高光锐度", propertyName = "_SpecPower", min = 4f, max = 512f, value = 96f },
                new MaterialParameterPanel.FloatParameter { displayName = "高光大小", propertyName = "_SpecSize", min = 0f, max = 1f, value = 0.5f },
                new MaterialParameterPanel.FloatParameter { displayName = "边缘光强度", propertyName = "_RimIntensity", min = 0f, max = 4f, value = 0.7f },
                new MaterialParameterPanel.FloatParameter { displayName = "边缘光宽度", propertyName = "_RimPower", min = 1f, max = 8f, value = 3f },
                new MaterialParameterPanel.FloatParameter { displayName = "描边宽度（像素）", propertyName = "_OutlineWidth", min = 0f, max = 12f, value = 2.6f }
            };
            panel.colorPropertyName = "_BaseColor";
            panel.colorValue = new Color(1f, 0.62f, 0.36f, 1f);
            panel.showRuntimePanel = true;

            Directory.CreateDirectory(Path.GetDirectoryName(ScenePath));
            EditorSceneManager.SaveScene(scene, ScenePath);

            AddToBuildSettings(ScenePath);
        }

        /// <summary>
        /// 创建一个卡渲零件：去碰撞体、关阴影投射（反向外扩描边会投出放大的黑边阴影）。
        /// parent 为 null 时作为场景根节点。
        /// </summary>
        private static GameObject AddPart(Transform parent, string name, PrimitiveType type, Material material,
            Vector3 position, Vector3 scale, Vector3 euler)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            if (parent != null)
            {
                go.transform.SetParent(parent, false);
            }

            go.transform.position = position;
            go.transform.localScale = scale;
            go.transform.rotation = Quaternion.Euler(euler);

            Object.DestroyImmediate(go.GetComponent<Collider>());

            var renderer = go.GetComponent<Renderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = true;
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

            // 卡渲的亮部是纯色块，Bloom 只给边缘光一点点溢出，阈值调高避免整屏发灰
            bloom.active = true;
            bloom.intensity.Override(0.18f);
            bloom.threshold.Override(1.15f);
            bloom.scatter.Override(0.6f);
            bloom.tint.Override(new Color(0.9f, 0.95f, 1f));
            bloom.highQualityFiltering.Override(true);

            EditorUtility.SetDirty(profile);

            var volumeGo = new GameObject("PostProcessVolume");
            var volume = volumeGo.AddComponent<Volume>();
            volume.isGlobal = true;
            volume.priority = 1f;
            volume.sharedProfile = profile;
        }

        private static Material GetOrCreateToonMaterial(string path, string name, Color baseColor, Color shadowColor)
        {
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                var shader = LoadShader();
                mat = new Material(shader) { name = name };
                AssetDatabase.CreateAsset(mat, path);
            }

            ApplyPalette(mat, baseColor, shadowColor);
            mat.SetFloat("_RampSteps", 2f);
            mat.SetFloat("_RampBlend", 1f);
            mat.SetFloat("_ShadowStrength", 0.85f);
            mat.SetFloat("_AmbientStrength", 1f);
            mat.SetColor("_SpecColor", Color.white);
            mat.SetFloat("_SpecPower", 96f);
            mat.SetFloat("_SpecSize", 0.5f);
            mat.SetFloat("_SpecIntensity", 1f);
            mat.SetColor("_RimColor", new Color(0.55f, 0.90f, 1f));
            mat.SetFloat("_RimPower", 3f);
            mat.SetFloat("_RimIntensity", 0.7f);
            mat.SetColor("_OutlineColor", new Color(0.05f, 0.04f, 0.09f));
            mat.SetFloat("_OutlineWidth", 2.6f);

            EditorUtility.SetDirty(mat);
            return mat;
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




