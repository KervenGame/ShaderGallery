using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using ShaderGallery.CameraOrbit;
using ShaderGallery.ParameterPanel;

namespace ShaderGallery.EditorTools
{
    /// <summary>
    /// 一键生成卡通水面演示场景：材质 + 场景 + 挂载脚本。
    /// 菜单：ShaderGallery/构建卡通水面场景
    /// </summary>
    public static class ToonWaterSceneBuilder
    {
        private const string ShaderPath = "Assets/Shaders/ToonWater.shader";
        private const string MaterialPath = "Assets/Materials/ToonWater.mat";
        private const string ScenePath = "Assets/Demo/Scenes/ToonWater.unity";

        private static readonly Color ShallowColor = new Color(0.42f, 0.86f, 0.80f, 1f);
        private static readonly Color DeepColor = new Color(0.05f, 0.36f, 0.56f, 1f);

        public static void BuildAll()
        {
            BuildMaterial();
            BuildScene();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[ToonWaterSceneBuilder] 卡通水面场景构建完成: " + ScenePath);
        }

        [MenuItem("ShaderGallery/构建卡通水面场景", false, 4)]
        public static void BuildAllFromMenu()
        {
            BuildAll();
            if (EditorUtility.DisplayDialog("完成", "卡通水面演示场景已生成，是否立即打开？", "打开", "稍后"))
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
                material = new Material(shader) { name = "ToonWater" };
                AssetDatabase.CreateAsset(material, MaterialPath);
            }
            else
            {
                material.shader = shader;
            }

            material.SetFloat("_WaveSpeed", 0.6f);
            material.SetFloat("_WaveHeight", 0.08f);
            material.SetFloat("_WaveFrequency", 0.7f);
            material.SetFloat("_FlowScale", 1.6f);
            material.SetFloat("_FlowSpeed1", 0.15f);
            material.SetFloat("_FlowSpeed2", -0.11f);
            material.SetFloat("_RippleStrength", 0.1f);
            material.SetColor("_WaterColor1", ShallowColor);
            material.SetColor("_WaterColor2", DeepColor);
            material.SetFloat("_DepthFade", 2.4f);
            material.SetFloat("_Opacity", 0.86f);
            material.SetFloat("_FresnelPower", 3f);
            material.SetColor("_SpecColor", Color.white);
            material.SetFloat("_SpecSize", 0.5f);
            material.SetFloat("_SpecPower", 420f);
            material.SetColor("_FoamColor", Color.white);
            material.SetFloat("_FoamWidth", 0.6f);
            material.SetFloat("_FoamNoiseScale", 5f);
            material.SetFloat("_FoamSpeed", 0.25f);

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
            RenderSettings.ambientSkyColor = new Color(0.42f, 0.55f, 0.68f);
            RenderSettings.ambientEquatorColor = new Color(0.30f, 0.38f, 0.45f);
            RenderSettings.ambientGroundColor = new Color(0.12f, 0.18f, 0.20f);
            RenderSettings.fog = false;

            // ---- 主光：低角度暖色阳光（逆光方向，水面才有高光带）----
            var sunGo = new GameObject("Sun Light");
            var sun = sunGo.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = new Color(1f, 0.93f, 0.82f);
            sun.intensity = 1.4f;
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = 0.6f;
            sunGo.transform.rotation = Quaternion.Euler(27f, 196f, 0f);

            // ---- 补光：照亮朝向相机的一面，避免逆光下主体发黑 ----
            var fillGo = new GameObject("Fill Light");
            var fill = fillGo.AddComponent<Light>();
            fill.type = LightType.Directional;
            fill.color = new Color(0.75f, 0.85f, 1f);
            fill.intensity = 0.55f;
            fill.shadows = LightShadows.None;
            fillGo.transform.rotation = Quaternion.Euler(35f, 25f, 0f);

            // ---- 材质 ----
            var lakebedMat = GetOrCreateLitMaterial("Assets/Materials/Lakebed.mat", "Lakebed",
                new Color(0.72f, 0.64f, 0.44f), 0.05f);
            var sandMat = GetOrCreateLitMaterial("Assets/Materials/ToonSand.mat", "ToonSand",
                new Color(0.86f, 0.76f, 0.52f), 0.06f);
            var grassMat = GetOrCreateLitMaterial("Assets/Materials/ToonGrass.mat", "ToonGrass",
                new Color(0.32f, 0.66f, 0.28f), 0.08f);
            var rockMat = GetOrCreateLitMaterial("Assets/Materials/ToonRock.mat", "ToonRock",
                new Color(0.50f, 0.55f, 0.62f), 0.12f);
            var woodMat = GetOrCreateLitMaterial("Assets/Materials/ToonWood.mat", "ToonWood",
                new Color(0.56f, 0.37f, 0.22f), 0.08f);

            var sphereMesh = MeshFactory.GetHighPolySphere();

            // ---- 水底（让水深有渐变、浅水区透出沙色）----
            var lakebed = GameObject.CreatePrimitive(PrimitiveType.Plane);
            lakebed.name = "Lakebed";
            lakebed.transform.position = new Vector3(0f, -1.5f, 0f);
            lakebed.transform.localScale = new Vector3(12f, 1f, 12f);
            lakebed.GetComponent<Renderer>().sharedMaterial = lakebedMat;

            // ---- 小岛：沙丘 + 草顶 + 两棵树 ----
            var island = new GameObject("Island");
            island.transform.position = new Vector3(-2.0f, 0f, 2.4f);

            CreateSphere("Sand", island.transform, sphereMesh, sandMat,
                new Vector3(0f, -0.5f, 0f), new Vector3(5.0f, 1.9f, 4.0f), Quaternion.identity);
            CreateSphere("Grass", island.transform, sphereMesh, grassMat,
                new Vector3(0f, -0.15f, 0f), new Vector3(3.8f, 1.5f, 3.0f), Quaternion.identity);

            CreateTree("Tree1", island.transform, new Vector3(0f, 0.6f, -0.1f), 1.0f, woodMat, grassMat);
            CreateTree("Tree2", island.transform, new Vector3(0.75f, 0.48f, 0.55f), 0.72f, woodMat, grassMat);

            // ---- 木栈桥：从岛边伸向水面，桥桩穿过水面产生一圈泡沫 ----
            var dock = new GameObject("Dock");
            dock.transform.position = new Vector3(-1.1f, 0f, -0.2f);

            CreatePrimitive(PrimitiveType.Cube, "Deck", dock.transform, woodMat,
                new Vector3(0f, 0.14f, 0.15f), new Vector3(0.55f, 0.08f, 2.3f));
            CreatePrimitive(PrimitiveType.Cylinder, "Post1", dock.transform, woodMat,
                new Vector3(-0.22f, -0.05f, -0.9f), new Vector3(0.12f, 0.4f, 0.12f));
            CreatePrimitive(PrimitiveType.Cylinder, "Post2", dock.transform, woodMat,
                new Vector3(0.22f, -0.05f, -0.9f), new Vector3(0.12f, 0.4f, 0.12f));

            // ---- 礁石：大半截沉在水下，露出水面的部分周围有泡沫 ----
            var rocks = new GameObject("Rocks");
            CreateSphere("Rock1", rocks.transform, sphereMesh, rockMat,
                new Vector3(1.5f, -0.35f, -1.5f), new Vector3(1.5f, 2.2f, 1.3f), Quaternion.Euler(0f, 25f, 8f));
            CreateSphere("Rock2", rocks.transform, sphereMesh, rockMat,
                new Vector3(3.1f, -0.4f, 1.6f), new Vector3(2.0f, 2.4f, 1.7f), Quaternion.Euler(0f, -40f, -6f));
            CreateSphere("Rock3", rocks.transform, sphereMesh, rockMat,
                new Vector3(-4.0f, -0.3f, -0.9f), new Vector3(1.6f, 2.0f, 1.5f), Quaternion.Euler(0f, 60f, 10f));
            CreateSphere("Rock4", rocks.transform, sphereMesh, rockMat,
                new Vector3(2.3f, -0.25f, 5.2f), new Vector3(1.3f, 1.8f, 1.2f), Quaternion.Euler(0f, 10f, -5f));
            CreateSphere("Rock5", rocks.transform, sphereMesh, rockMat,
                new Vector3(0.4f, -0.2f, 2.9f), new Vector3(0.9f, 1.4f, 0.8f), Quaternion.Euler(0f, -15f, 4f));

            // ---- 水面 ----
            var water = new GameObject("Water", typeof(MeshFilter), typeof(MeshRenderer));
            water.transform.position = Vector3.zero;
            water.GetComponent<MeshFilter>().sharedMesh = MeshFactory.GetWaterPlane();
            var waterRenderer = water.GetComponent<MeshRenderer>();
            waterRenderer.sharedMaterial = material;
            waterRenderer.shadowCastingMode = ShadowCastingMode.Off;
            waterRenderer.receiveShadows = false;

            // ---- 运行时调参面板 ----
            var panel = water.AddComponent<MaterialParameterPanel>();
            panel.targetMaterial = material;
            panel.floatParameters = new[]
            {
                new MaterialParameterPanel.FloatParameter { displayName = "波浪速度", propertyName = "_WaveSpeed", min = 0f, max = 3f, value = 0.6f },
                new MaterialParameterPanel.FloatParameter { displayName = "波浪幅度", propertyName = "_WaveHeight", min = 0f, max = 0.4f, value = 0.08f },
                new MaterialParameterPanel.FloatParameter { displayName = "波浪频率", propertyName = "_WaveFrequency", min = 0.1f, max = 3f, value = 0.7f },
                new MaterialParameterPanel.FloatParameter { displayName = "水纹流速A", propertyName = "_FlowSpeed1", min = -2f, max = 2f, value = 0.15f },
                new MaterialParameterPanel.FloatParameter { displayName = "水纹流速B", propertyName = "_FlowSpeed2", min = -2f, max = 2f, value = -0.11f },
                new MaterialParameterPanel.FloatParameter { displayName = "细波强度", propertyName = "_RippleStrength", min = 0f, max = 0.6f, value = 0.1f },
                new MaterialParameterPanel.FloatParameter { displayName = "深浅过渡", propertyName = "_DepthFade", min = 0.2f, max = 8f, value = 2.4f },
                new MaterialParameterPanel.FloatParameter { displayName = "整体不透明", propertyName = "_Opacity", min = 0f, max = 1f, value = 0.86f },
                new MaterialParameterPanel.FloatParameter { displayName = "菲涅尔指数", propertyName = "_FresnelPower", min = 0.5f, max = 8f, value = 3f },
                new MaterialParameterPanel.FloatParameter { displayName = "高光大小", propertyName = "_SpecSize", min = 0f, max = 1f, value = 0.5f },
                new MaterialParameterPanel.FloatParameter { displayName = "泡沫宽度", propertyName = "_FoamWidth", min = 0f, max = 1.5f, value = 0.6f },
                new MaterialParameterPanel.FloatParameter { displayName = "泡沫流速", propertyName = "_FoamSpeed", min = -2f, max = 2f, value = 0.25f }
            };
            panel.colorPropertyName = "_WaterColor1";
            panel.colorValue = ShallowColor;
            panel.showRuntimePanel = true;

            // ---- 相机与环绕控制 ----
            var focus = new GameObject("CameraFocus");
            focus.transform.position = new Vector3(0f, 0.25f, 0.7f);

            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            var cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.62f, 0.82f, 0.95f);
            cam.fieldOfView = 40f;
            cam.nearClipPlane = 0.1f;
            cam.farClipPlane = 400f;
            // 俯视 32°、距离 9.8m：整屏都是水面，不会拍到水底平面的边缘
            const float initialPitch = 32f;
            const float initialDistance = 9.8f;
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
            orbit.minDistance = 4f;
            orbit.maxDistance = 14f;

            Directory.CreateDirectory(Path.GetDirectoryName(ScenePath));
            EditorSceneManager.SaveScene(scene, ScenePath);

            AddToBuildSettings(ScenePath);
        }

        private static void CreateTree(string name, Transform parent, Vector3 basePos, float scale,
                                       Material woodMat, Material grassMat)
        {
            var tree = new GameObject(name);
            tree.transform.SetParent(parent, false);
            tree.transform.localPosition = basePos;

            var trunk = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            trunk.name = "Trunk";
            trunk.transform.SetParent(tree.transform, false);
            trunk.transform.localPosition = new Vector3(0f, 0.5f * scale, 0f);
            trunk.transform.localScale = new Vector3(0.12f, 0.5f * scale, 0.12f);
            trunk.GetComponent<Renderer>().sharedMaterial = woodMat;

            CreateSphere("Foliage", tree.transform, MeshFactory.GetHighPolySphere(), grassMat,
                new Vector3(0f, 1.3f * scale, 0f), new Vector3(1.3f, 1.25f, 1.3f) * scale, Quaternion.identity);
        }

        private static GameObject CreateSphere(string name, Transform parent, Mesh mesh, Material material,
                                               Vector3 position, Vector3 scale, Quaternion rotation)
        {
            var go = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.SetParent(parent, false);
            go.transform.localPosition = position;
            go.transform.localRotation = rotation;
            go.transform.localScale = scale;
            go.GetComponent<MeshFilter>().sharedMesh = mesh;
            go.GetComponent<MeshRenderer>().sharedMaterial = material;
            return go;
        }

        private static GameObject CreatePrimitive(PrimitiveType type, string name, Transform parent,
                                                  Material material, Vector3 position, Vector3 scale)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = position;
            go.transform.localScale = scale;
            go.GetComponent<Renderer>().sharedMaterial = material;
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
