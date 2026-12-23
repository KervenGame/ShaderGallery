using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using ShaderGallery.ParameterPanel;
using ShaderGallery.ScreenFX;

namespace ShaderGallery.EditorTools
{
    /// <summary>
    /// 一键生成屏幕后处理演示场景：彩色方块墙 + 前景球 + 火盆 + 全屏后处理 Quad。
    /// 菜单：ShaderGallery/构建屏幕后处理场景
    /// </summary>
    public static class ScreenFXSceneBuilder
    {
        private const string ShaderPath = "Assets/Shaders/ScreenFX.shader";
        private const string MaterialPath = "Assets/Materials/ScreenFX.mat";
        private const string ScenePath = "Assets/Demo/Scenes/ScreenFX.unity";

        private static readonly Color[] Palette =
        {
            new Color(0.95f, 0.33f, 0.34f),
            new Color(0.98f, 0.62f, 0.22f),
            new Color(0.96f, 0.86f, 0.28f),
            new Color(0.30f, 0.82f, 0.44f),
            new Color(0.22f, 0.70f, 0.95f),
            new Color(0.60f, 0.40f, 0.95f)
        };

        public static void BuildAll()
        {
            BuildMaterial();
            BuildScene();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[ScreenFXSceneBuilder] 屏幕后处理场景构建完成: " + ScenePath);
        }

        [MenuItem("ShaderGallery/构建屏幕后处理场景", false, 5)]
        public static void BuildAllFromMenu()
        {
            BuildAll();
            if (EditorUtility.DisplayDialog("完成", "屏幕后处理演示场景已生成，是否立即打开？", "打开", "稍后"))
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
                material = new Material(shader) { name = "ScreenFX" };
                AssetDatabase.CreateAsset(material, MaterialPath);
            }
            else
            {
                material.shader = shader;
            }

            material.SetFloat("_BlurRadius", 0f);
            material.SetFloat("_DistortStrength", 0.004f);
            material.SetFloat("_DistortScale", 8f);
            material.SetFloat("_DistortSpeed", 1f);
            material.SetFloat("_HeatStrength", 0.012f);
            material.SetFloat("_HeatScale", 18f);
            material.SetFloat("_HeatSpeed", 2.2f);
            material.SetFloat("_HeatHeight", 0.45f);
            material.SetFloat("_PixelSize", 5f);
            material.SetFloat("_PosterizeSteps", 18f);
            material.SetFloat("_RippleStrength", 0.016f);
            material.SetFloat("_RippleFrequency", 38f);
            material.SetFloat("_RippleSpeed", 7f);
            material.SetFloat("_RippleDecay", 2.4f);
            material.SetVector("_RippleCenter", new Vector4(0.42f, 0.56f, 0f, 0f));
            material.SetColor("_Tint", Color.white);
            material.SetFloat("_Vignette", 0.22f);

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
            RenderSettings.ambientSkyColor = new Color(0.18f, 0.22f, 0.32f);
            RenderSettings.ambientEquatorColor = new Color(0.12f, 0.14f, 0.20f);
            RenderSettings.ambientGroundColor = new Color(0.05f, 0.05f, 0.08f);
            RenderSettings.fog = false;

            // ---- 灯光 ----
            var keyGo = new GameObject("Key Light");
            var key = keyGo.AddComponent<Light>();
            key.type = LightType.Directional;
            key.color = new Color(1f, 0.96f, 0.9f);
            key.intensity = 1.25f;
            key.shadows = LightShadows.Soft;
            keyGo.transform.rotation = Quaternion.Euler(38f, -30f, 0f);

            var fillGo = new GameObject("Fill Light");
            var fill = fillGo.AddComponent<Light>();
            fill.type = LightType.Directional;
            fill.color = new Color(0.55f, 0.72f, 1f);
            fill.intensity = 0.5f;
            fill.shadows = LightShadows.None;
            fillGo.transform.rotation = Quaternion.Euler(20f, 150f, 0f);

            // ---- 材质 ----
            var paletteMats = new Material[Palette.Length];
            for (int i = 0; i < Palette.Length; i++)
            {
                paletteMats[i] = GetOrCreateLitMaterial(
                    "Assets/Materials/ScreenFX_Palette" + i + ".mat", "ScreenFX_Palette" + i, Palette[i], 0.35f);
            }

            var groundMat = GetOrCreateLitMaterial("Assets/Materials/ScreenFX_Ground.mat", "ScreenFX_Ground",
                new Color(0.10f, 0.11f, 0.15f), 0.2f);

            // ---- 背景彩色方块墙（11 列 × 7 行，颜色循环排列，铺满画面）----
            var wall = new GameObject("ColorWall");
            for (int row = 0; row < 7; row++)
            {
                for (int col = 0; col < 11; col++)
                {
                    var cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    cube.name = "Tile_" + row + "_" + col;
                    cube.transform.SetParent(wall.transform, false);
                    cube.transform.position = new Vector3((col - 5) * 1.32f, 0.72f + row * 1.28f, 7f);
                    cube.transform.localScale = new Vector3(0.98f, 0.98f, 0.3f);
                    cube.GetComponent<Renderer>().sharedMaterial = paletteMats[(col + row * 2) % Palette.Length];
                }
            }

            // ---- 地面 ----
            var ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.name = "Ground";
            ground.transform.position = new Vector3(0f, 0f, 2f);
            ground.transform.localScale = new Vector3(4f, 1f, 4f);
            ground.GetComponent<Renderer>().sharedMaterial = groundMat;

            // ---- 前景漂浮球：模糊后形成柔和色块，也让扭曲更容易看出来 ----
            var sphereMesh = MeshFactory.GetHighPolySphere();
            var floaters = new GameObject("FloatingSpheres");
            CreateSphere("Sphere1", floaters.transform, sphereMesh, paletteMats[4],
                new Vector3(-3.0f, 1.5f, -1.2f), new Vector3(1.1f, 1.1f, 1.1f));
            CreateSphere("Sphere2", floaters.transform, sphereMesh, paletteMats[0],
                new Vector3(2.9f, 2.3f, -0.6f), new Vector3(0.95f, 0.95f, 0.95f));
            CreateSphere("Sphere3", floaters.transform, sphereMesh, paletteMats[3],
                new Vector3(1.4f, 0.85f, -2.2f), new Vector3(0.7f, 0.7f, 0.7f));
            CreateSphere("Sphere4", floaters.transform, sphereMesh, paletteMats[5],
                new Vector3(-1.6f, 3.7f, 0.8f), new Vector3(0.8f, 0.8f, 0.8f));

            // ---- 底部火盆：为热浪提供视觉来源 ----
            var brazier = new GameObject("Brazier");
            brazier.transform.position = new Vector3(0f, 0f, -1.2f);
            var baseGo = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            baseGo.name = "Base";
            baseGo.transform.SetParent(brazier.transform, false);
            baseGo.transform.localPosition = new Vector3(0f, 0.35f, 0f);
            baseGo.transform.localScale = new Vector3(0.6f, 0.35f, 0.6f);
            baseGo.GetComponent<Renderer>().sharedMaterial = groundMat;

            var fireMat = GetOrCreateLitMaterial("Assets/Materials/ScreenFX_Fire.mat", "ScreenFX_Fire",
                new Color(1f, 0.45f, 0.1f), 0.1f);
            fireMat.EnableKeyword("_EMISSION");
            fireMat.SetColor("_EmissionColor", new Color(3.2f, 1.1f, 0.2f));
            EditorUtility.SetDirty(fireMat);

            CreateSphere("Fire", brazier.transform, sphereMesh, fireMat,
                new Vector3(0f, 0.95f, 0f), new Vector3(0.72f, 0.95f, 0.72f));

            // ---- 相机（静态，屏幕后处理场景不需要环绕）----
            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            var cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.02f, 0.03f, 0.06f);
            cam.fieldOfView = 42f;
            cam.nearClipPlane = 0.1f;
            cam.farClipPlane = 100f;
            camGo.transform.position = new Vector3(0f, 2.7f, -6.6f);
            camGo.transform.LookAt(new Vector3(0f, 2.9f, 7f));
            camGo.AddComponent<AudioListener>();

            // ---- 全屏后处理 Quad：挂在相机下，材质采样 _CameraOpaqueTexture ----
            var fxGo = GameObject.CreatePrimitive(PrimitiveType.Quad);
            fxGo.name = "ScreenFX";
            Object.DestroyImmediate(fxGo.GetComponent<Collider>());
            fxGo.transform.SetParent(camGo.transform, false);
            fxGo.transform.localPosition = new Vector3(0f, 0f, 0.5f);
            fxGo.transform.localRotation = Quaternion.identity;
            fxGo.transform.localScale = Vector3.one;
            var fxRenderer = fxGo.GetComponent<MeshRenderer>();
            fxRenderer.sharedMaterial = material;
            fxRenderer.shadowCastingMode = ShadowCastingMode.Off;
            fxRenderer.receiveShadows = false;

            // ---- 水波纹中心控制器：只写 Vector 属性，不和滑条冲突 ----
            var fxController = fxGo.AddComponent<ScreenFXController>();
            fxController.targetMaterial = material;
            fxController.autoDriftCenter = true;

            // ---- 运行时调参面板 ----
            var panel = fxGo.AddComponent<MaterialParameterPanel>();
            panel.targetMaterial = material;
            panel.floatParameters = new[]
            {
                new MaterialParameterPanel.FloatParameter { displayName = "模糊半径", propertyName = "_BlurRadius", min = 0f, max = 24f, value = 0f },
                new MaterialParameterPanel.FloatParameter { displayName = "马赛克块大小", propertyName = "_PixelSize", min = 0f, max = 64f, value = 5f },
                new MaterialParameterPanel.FloatParameter { displayName = "色调分离色阶", propertyName = "_PosterizeSteps", min = 0f, max = 32f, value = 18f },
                new MaterialParameterPanel.FloatParameter { displayName = "水波纹强度", propertyName = "_RippleStrength", min = 0f, max = 0.08f, value = 0.016f },
                new MaterialParameterPanel.FloatParameter { displayName = "水波纹频率", propertyName = "_RippleFrequency", min = 10f, max = 120f, value = 38f },
                new MaterialParameterPanel.FloatParameter { displayName = "水波纹速度", propertyName = "_RippleSpeed", min = -20f, max = 20f, value = 7f },
                new MaterialParameterPanel.FloatParameter { displayName = "水波纹衰减", propertyName = "_RippleDecay", min = 0.5f, max = 12f, value = 2.4f },
                new MaterialParameterPanel.FloatParameter { displayName = "扭曲强度", propertyName = "_DistortStrength", min = 0f, max = 0.2f, value = 0.004f },
                new MaterialParameterPanel.FloatParameter { displayName = "扭曲缩放", propertyName = "_DistortScale", min = 0.5f, max = 30f, value = 8f },
                new MaterialParameterPanel.FloatParameter { displayName = "扭曲流速", propertyName = "_DistortSpeed", min = -5f, max = 5f, value = 1f },
                new MaterialParameterPanel.FloatParameter { displayName = "热浪强度", propertyName = "_HeatStrength", min = 0f, max = 0.08f, value = 0.012f },
                new MaterialParameterPanel.FloatParameter { displayName = "热浪缩放", propertyName = "_HeatScale", min = 1f, max = 60f, value = 18f },
                new MaterialParameterPanel.FloatParameter { displayName = "热浪上升速度", propertyName = "_HeatSpeed", min = -5f, max = 5f, value = 2.2f },
                new MaterialParameterPanel.FloatParameter { displayName = "热浪影响高度", propertyName = "_HeatHeight", min = 0.05f, max = 1f, value = 0.45f },
                new MaterialParameterPanel.FloatParameter { displayName = "暗角强度", propertyName = "_Vignette", min = 0f, max = 1f, value = 0.22f }
            };
            panel.colorPropertyName = "_Tint";
            panel.colorValue = Color.white;
            panel.showRuntimePanel = true;

            Directory.CreateDirectory(Path.GetDirectoryName(ScenePath));
            EditorSceneManager.SaveScene(scene, ScenePath);

            AddToBuildSettings(ScenePath);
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
