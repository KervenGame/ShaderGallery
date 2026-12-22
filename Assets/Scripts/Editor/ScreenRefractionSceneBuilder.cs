using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using ShaderGallery.ParameterPanel;
using ShaderGallery.ScreenRefraction;

namespace ShaderGallery.EditorTools
{
    /// <summary>
    /// 一键生成屏幕空间折射演示场景：
    /// 透明玻璃球 / 方块 / 圆环采样 _CameraOpaqueTexture，
    /// 背景用高对比彩色条纹墙 + 棋盘地面，方便观察折射、色散与菲涅尔。
    /// 菜单：ShaderGallery/构建屏幕空间折射场景
    /// </summary>
    public static class ScreenRefractionSceneBuilder
    {
        private const string ShaderPath = "Assets/Shaders/ScreenRefraction.shader";
        private const string MaterialPath = "Assets/Materials/ScreenRefraction.mat";
        private const string ScenePath = "Assets/Demo/Scenes/ScreenRefraction.unity";
        private const string CheckerPath = "Assets/Textures/RefractionChecker.png";
        private const string VolumePath = "Assets/Settings/ScreenRefractionVolumeProfile.asset";

        public static void BuildAll()
        {
            EnsureCheckerTexture();
            BuildMaterial();
            BuildScene();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[ScreenRefractionSceneBuilder] 屏幕空间折射场景构建完成: " + ScenePath);
        }

        [MenuItem("ShaderGallery/构建屏幕空间折射场景", false, 10)]
        public static void BuildAllFromMenu()
        {
            BuildAll();
            if (EditorUtility.DisplayDialog("完成", "屏幕空间折射演示场景已生成，是否立即打开？", "打开", "稍后"))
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
        // 1. 程序化棋盘贴图：高对比 + 彩色网格线，让折射偏移和色散看得更清楚
        // ------------------------------------------------------------------

        private static Texture2D EnsureCheckerTexture()
        {
            Directory.CreateDirectory(Path.GetDirectoryName(CheckerPath));

            if (!File.Exists(CheckerPath))
            {
                const int size = 512;
                const int cells = 8;
                const int cell = size / cells;
                const int lineWidth = 2;

                var lightCell = new Color(0.26f, 0.28f, 0.33f);
                var darkCell = new Color(0.020f, 0.024f, 0.034f);
                var lineA = new Color(0.62f, 0.20f, 0.10f);
                var lineB = new Color(0.06f, 0.42f, 0.52f);

                var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
                var pixels = new Color32[size * size];

                for (int y = 0; y < size; y++)
                {
                    for (int x = 0; x < size; x++)
                    {
                        int cx = x / cell;
                        int cy = y / cell;

                        Color c = ((cx + cy) & 1) == 0 ? lightCell : darkCell;

                        int lx = x % cell;
                        int ly = y % cell;

                        if (lx < lineWidth)
                        {
                            c = lineA;
                        }
                        else if (ly < lineWidth)
                        {
                            c = lineB;
                        }

                        pixels[y * size + x] = c;
                    }
                }

                tex.SetPixels32(pixels);
                tex.Apply();
                File.WriteAllBytes(CheckerPath, tex.EncodeToPNG());
                Object.DestroyImmediate(tex);
            }

            AssetDatabase.ImportAsset(CheckerPath, ImportAssetOptions.ForceUpdate);

            var importer = AssetImporter.GetAtPath(CheckerPath) as TextureImporter;
            if (importer != null)
            {
                importer.textureType = TextureImporterType.Default;
                importer.sRGBTexture = true;
                importer.wrapMode = TextureWrapMode.Repeat;
                importer.filterMode = FilterMode.Trilinear;
                importer.mipmapEnabled = true;
                importer.anisoLevel = 4;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.maxTextureSize = 512;
                importer.SaveAndReimport();
            }

            return AssetDatabase.LoadAssetAtPath<Texture2D>(CheckerPath);
        }

        // ------------------------------------------------------------------
        // 2. 材质
        // ------------------------------------------------------------------

        public static Material BuildMaterial()
        {
            Directory.CreateDirectory(Path.GetDirectoryName(MaterialPath));

            var shader = LoadShader();
            var material = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
            if (material == null)
            {
                material = new Material(shader) { name = "ScreenRefraction" };
                AssetDatabase.CreateAsset(material, MaterialPath);
            }
            else
            {
                material.shader = shader;
            }

            material.SetFloat("_IOR", 1.45f);
            material.SetFloat("_RefractionStrength", 1.0f);
            material.SetFloat("_Thickness", 0.28f);
            material.SetFloat("_Dispersion", 0.025f);
            material.SetFloat("_Roughness", 0.04f);
            material.SetFloat("_BlurRadius", 6f);
            material.SetColor("_Tint", new Color(0.85f, 0.94f, 1.0f, 1f));
            material.SetFloat("_Absorption", 0.35f);
            material.SetColor("_ReflectionColor", new Color(0.82f, 0.92f, 1.0f, 1f));
            material.SetFloat("_ReflectionStrength", 0.35f);
            material.SetFloat("_FresnelPower", 4.5f);
            material.SetFloat("_ScreenReflection", 0.18f);
            material.SetColor("_EnvSkyColor", new Color(0.10f, 0.13f, 0.20f, 1f));
            material.SetColor("_EnvGroundColor", new Color(0.04f, 0.045f, 0.06f, 1f));
            material.SetColor("_SpecularColor", new Color(1f, 0.96f, 0.9f, 1f));
            material.SetFloat("_SpecularIntensity", 2.0f);
            material.SetFloat("_SpecularSmoothness", 90f);
            material.SetColor("_RimColor", new Color(0.60f, 0.90f, 1.0f, 1f));
            material.SetFloat("_RimIntensity", 0.35f);
            material.SetFloat("_RimPower", 5f);
            material.SetFloat("_Opacity", 1f);

            EditorUtility.SetDirty(material);
            return material;
        }

        // ------------------------------------------------------------------
        // 3. 场景
        // ------------------------------------------------------------------

        public static void BuildScene()
        {
            var material = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
            if (material == null)
            {
                material = BuildMaterial();
            }

            var checker = EnsureCheckerTexture();
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            RenderSettings.skybox = null;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.060f, 0.075f, 0.100f);
            RenderSettings.ambientEquatorColor = new Color(0.035f, 0.040f, 0.055f);
            RenderSettings.ambientGroundColor = new Color(0.015f, 0.018f, 0.025f);
            RenderSettings.fog = false;

            // ---- 灯光 ----
            var keyGo = new GameObject("Key Light");
            var key = keyGo.AddComponent<Light>();
            key.type = LightType.Directional;
            key.color = new Color(1f, 0.95f, 0.90f);
            key.intensity = 2.4f;
            key.shadows = LightShadows.Soft;
            key.shadowStrength = 1f;
            keyGo.transform.rotation = Quaternion.Euler(40f, -35f, 0f);

            var fillGo = new GameObject("Fill Light");
            var fill = fillGo.AddComponent<Light>();
            fill.type = LightType.Directional;
            fill.color = new Color(0.45f, 0.65f, 1f);
            fill.intensity = 0.8f;
            fill.shadows = LightShadows.None;
            fillGo.transform.rotation = Quaternion.Euler(10f, 150f, 0f);

            var warmGo = new GameObject("Warm Point");
            var warm = warmGo.AddComponent<Light>();
            warm.type = LightType.Point;
            warm.color = new Color(1f, 0.72f, 0.45f);
            warm.intensity = 30f;
            warm.range = 22f;
            warmGo.transform.position = new Vector3(0f, 4.5f, 8f);

            var coolGo = new GameObject("Cool Point");
            var cool = coolGo.AddComponent<Light>();
            cool.type = LightType.Point;
            cool.color = new Color(0.35f, 0.60f, 1f);
            cool.intensity = 22f;
            cool.range = 20f;
            coolGo.transform.position = new Vector3(-7f, 3.5f, 3f);

            // ---- 地面：棋盘贴图，折射偏移会直接体现在格子上 ----
            var groundMat = GetOrCreateLitMaterial("Assets/Materials/ScreenRefraction_Ground.mat", "ScreenRefraction_Ground",
                new Color(1f, 1f, 1f), 0.22f);
            groundMat.SetTexture("_BaseMap", checker);
            groundMat.SetTextureScale("_BaseMap", new Vector2(20f, 20f));

            var ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.name = "Ground";
            ground.transform.position = Vector3.zero;
            ground.transform.localScale = new Vector3(10f, 1f, 10f);
            ground.GetComponent<Renderer>().sharedMaterial = groundMat;

            // ---- 背景墙：挡住纯黑天空，让画面更完整 ----
            var backWallMat = GetOrCreateLitMaterial("Assets/Materials/ScreenRefraction_BackWall.mat", "ScreenRefraction_BackWall",
                new Color(0.018f, 0.022f, 0.034f), 0.15f);

            var backWall = GameObject.CreatePrimitive(PrimitiveType.Cube);
            backWall.name = "BackWall";
            backWall.transform.position = new Vector3(0f, 7f, 13f);
            backWall.transform.localScale = new Vector3(46f, 16f, 0.5f);
            backWall.GetComponent<Renderer>().sharedMaterial = backWallMat;
            Object.DestroyImmediate(backWall.GetComponent<Collider>());

            // ---- 彩色条纹背景墙 ----
            var backdrop = new GameObject("Backdrop");
            var palette = new[]
            {
                GetOrCreateUnlitMaterial("Assets/Materials/ScreenRefraction_Palette0.mat", "ScreenRefraction_Palette0", new Color(1.15f, 0.20f, 0.55f)),
                GetOrCreateUnlitMaterial("Assets/Materials/ScreenRefraction_Palette1.mat", "ScreenRefraction_Palette1", new Color(1.20f, 0.62f, 0.12f)),
                GetOrCreateUnlitMaterial("Assets/Materials/ScreenRefraction_Palette2.mat", "ScreenRefraction_Palette2", new Color(0.10f, 1.05f, 0.95f)),
                GetOrCreateUnlitMaterial("Assets/Materials/ScreenRefraction_Palette3.mat", "ScreenRefraction_Palette3", new Color(0.55f, 0.95f, 0.20f)),
                GetOrCreateUnlitMaterial("Assets/Materials/ScreenRefraction_Palette4.mat", "ScreenRefraction_Palette4", new Color(0.35f, 0.45f, 1.15f)),
                GetOrCreateUnlitMaterial("Assets/Materials/ScreenRefraction_Palette5.mat", "ScreenRefraction_Palette5", new Color(1.05f, 0.92f, 0.30f))
            };

            float[] barHeights = { 6.0f, 9.0f, 7.0f, 10.0f, 6.5f, 8.5f, 9.5f, 7.0f, 10.0f, 6.5f, 8.0f, 9.0f, 7.0f };
            const int barCount = 13;
            const float barSpacing = 1.75f;
            const float barStartX = -10.5f;

            for (int i = 0; i < barCount; i++)
            {
                float h = barHeights[i];
                var bar = GameObject.CreatePrimitive(PrimitiveType.Cube);
                bar.name = "ColorBar_" + i;
                bar.transform.SetParent(backdrop.transform, false);
                bar.transform.position = new Vector3(barStartX + i * barSpacing, h * 0.5f, 11f + (i % 2) * 0.4f);
                bar.transform.localScale = new Vector3(1.55f, h, 0.35f);
                bar.GetComponent<Renderer>().sharedMaterial = palette[i % palette.Length];
                Object.DestroyImmediate(bar.GetComponent<Collider>());
            }

            // ---- 中央细条纹：正好位于玻璃球背后，密集色带让折射弯折一目了然 ----
            var fineStripes = new GameObject("FineStripes");
            for (int i = 0; i < 15; i++)
            {
                float x = -3.85f + i * 0.55f;
                var stripe = GameObject.CreatePrimitive(PrimitiveType.Cube);
                stripe.name = "FineStripe_" + i;
                stripe.transform.SetParent(fineStripes.transform, false);
                stripe.transform.position = new Vector3(x, 3.4f, 10.3f);
                stripe.transform.localScale = new Vector3(0.38f, 6.8f, 0.18f);
                stripe.GetComponent<Renderer>().sharedMaterial = palette[(i + 1) % palette.Length];
                Object.DestroyImmediate(stripe.GetComponent<Collider>());
            }

            // ---- 玻璃后面的悬浮方块：提供前后层次，被折射时能看出位移 ----
            var floaters = new GameObject("Floaters");
            for (int i = 0; i < 8; i++)
            {
                var block = GameObject.CreatePrimitive(PrimitiveType.Cube);
                block.name = "Floater_" + i;
                block.transform.SetParent(floaters.transform, false);
                block.transform.position = new Vector3(-6.6f + i * 1.9f, 1.3f + ((i * 7) % 5) * 0.55f, 5.5f + (i % 2) * 1.5f);
                float s = 0.7f + (i % 3) * 0.18f;
                block.transform.localScale = new Vector3(s, s, s);
                block.transform.rotation = Quaternion.Euler(12f * i, 37f * i, 9f * i);
                block.GetComponent<Renderer>().sharedMaterial = palette[(i + 2) % palette.Length];
                Object.DestroyImmediate(block.GetComponent<Collider>());
            }

            // ---- 玻璃球内部的发光小球：透过玻璃能看到它们被放大 / 扭曲 ----
            var interior = new GameObject("InteriorOrbs");
            CreateInteriorOrb(interior.transform, "InteriorOrb_A", new Vector3(0.50f, 1.90f, 0.50f), 0.45f,
                new Color(2.2f, 0.45f, 1.2f));
            CreateInteriorOrb(interior.transform, "InteriorOrb_B", new Vector3(-0.50f, 1.30f, 0.90f), 0.34f,
                new Color(2.4f, 1.35f, 0.35f));
            CreateInteriorOrb(interior.transform, "InteriorOrb_C", new Vector3(0.10f, 1.10f, 1.20f), 0.26f,
                new Color(0.35f, 1.9f, 2.2f));

            // ---- 玻璃物体 ----
            var glassSphere = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            glassSphere.name = "GlassSphere";
            glassSphere.transform.position = new Vector3(0f, 1.6f, 0.6f);
            glassSphere.transform.localScale = new Vector3(3.2f, 3.2f, 3.2f);
            glassSphere.GetComponent<MeshFilter>().sharedMesh = MeshFactory.GetHighPolySphere();
            Object.DestroyImmediate(glassSphere.GetComponent<Collider>());
            var sphereRenderer = glassSphere.GetComponent<Renderer>();
            sphereRenderer.sharedMaterial = material;
            sphereRenderer.shadowCastingMode = ShadowCastingMode.Off;
            sphereRenderer.receiveShadows = false;

            var glassCube = GameObject.CreatePrimitive(PrimitiveType.Cube);
            glassCube.name = "GlassCube";
            glassCube.transform.position = new Vector3(3.4f, 2.0f, 2.0f);
            glassCube.transform.localScale = new Vector3(2.3f, 2.3f, 2.3f);
            glassCube.transform.rotation = Quaternion.Euler(0f, 32f, 18f);
            Object.DestroyImmediate(glassCube.GetComponent<Collider>());
            var cubeRenderer = glassCube.GetComponent<Renderer>();
            cubeRenderer.sharedMaterial = material;
            cubeRenderer.shadowCastingMode = ShadowCastingMode.Off;
            cubeRenderer.receiveShadows = false;

            var glassTorus = new GameObject("GlassTorus");
            glassTorus.transform.position = new Vector3(-4.6f, 2.0f, 1.2f);
            glassTorus.transform.localScale = new Vector3(2.6f, 2.6f, 2.6f);
            glassTorus.transform.rotation = Quaternion.Euler(78f, 0f, 18f);
            var torusFilter = glassTorus.AddComponent<MeshFilter>();
            torusFilter.sharedMesh = MeshFactory.GetTorus();
            var torusRenderer = glassTorus.AddComponent<MeshRenderer>();
            torusRenderer.sharedMaterial = material;
            torusRenderer.shadowCastingMode = ShadowCastingMode.Off;
            torusRenderer.receiveShadows = false;

            // ---- 动画：旋转方块 / 圆环，上下浮动 ----
            var motionGo = new GameObject("GlassMotion");
            var motion = motionGo.AddComponent<ScreenRefractionController>();
            motion.spinTargets = new[] { glassCube.transform, glassTorus.transform };
            motion.spinSpeed = 18f;
            motion.bobTargets = new[] { glassCube.transform, glassTorus.transform };
            motion.bobAmplitude = 0.08f;
            motion.bobSpeed = 0.8f;
            motion.bobPhaseStep = 1.3f;

            // ---- 相机 ----
            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            var cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.015f, 0.020f, 0.032f);
            cam.fieldOfView = 45f;
            cam.nearClipPlane = 0.1f;
            cam.farClipPlane = 120f;
            camGo.transform.position = new Vector3(0f, 2.8f, -10f);
            camGo.transform.LookAt(new Vector3(0f, 1.7f, 0.8f));
            camGo.AddComponent<AudioListener>();

            var target = new GameObject("CameraTarget");
            target.transform.position = new Vector3(0f, 1.7f, 0.8f);

            var orbit = camGo.AddComponent<ShaderGallery.CameraOrbit.CameraOrbitController>();
            orbit.target = target.transform;
            orbit.rotationSpeed = 70f;
            orbit.zoomSpeed = 6f;
            orbit.minDistance = 6f;
            orbit.maxDistance = 17f;
            orbit.initialPitch = 8f;

            var camData = camGo.GetComponent<UniversalAdditionalCameraData>();
            if (camData == null)
            {
                camData = camGo.AddComponent<UniversalAdditionalCameraData>();
            }
            camData.renderPostProcessing = true;

            BuildBloomVolume();

            // ---- 调参面板 ----
            var panel = glassSphere.AddComponent<MaterialParameterPanel>();
            panel.targetMaterial = material;
            panel.floatParameters = new[]
            {
                new MaterialParameterPanel.FloatParameter { displayName = "折射率", propertyName = "_IOR", min = 1f, max = 2.2f, value = 1.45f },
                new MaterialParameterPanel.FloatParameter { displayName = "折射强度", propertyName = "_RefractionStrength", min = 0f, max = 4f, value = 1f },
                new MaterialParameterPanel.FloatParameter { displayName = "折射厚度", propertyName = "_Thickness", min = 0f, max = 2f, value = 0.28f },
                new MaterialParameterPanel.FloatParameter { displayName = "色散强度", propertyName = "_Dispersion", min = 0f, max = 0.12f, value = 0.025f },
                new MaterialParameterPanel.FloatParameter { displayName = "磨砂程度", propertyName = "_Roughness", min = 0f, max = 1f, value = 0.04f },
                new MaterialParameterPanel.FloatParameter { displayName = "磨砂半径", propertyName = "_BlurRadius", min = 0f, max = 24f, value = 6f },
                new MaterialParameterPanel.FloatParameter { displayName = "吸收强度", propertyName = "_Absorption", min = 0f, max = 4f, value = 0.35f },
                new MaterialParameterPanel.FloatParameter { displayName = "反射强度", propertyName = "_ReflectionStrength", min = 0f, max = 2f, value = 0.35f },
                new MaterialParameterPanel.FloatParameter { displayName = "菲涅尔指数", propertyName = "_FresnelPower", min = 1f, max = 8f, value = 4.5f },
                new MaterialParameterPanel.FloatParameter { displayName = "屏幕空间反射", propertyName = "_ScreenReflection", min = 0f, max = 1f, value = 0.18f },
                new MaterialParameterPanel.FloatParameter { displayName = "高光强度", propertyName = "_SpecularIntensity", min = 0f, max = 8f, value = 2.0f },
                new MaterialParameterPanel.FloatParameter { displayName = "高光锐度", propertyName = "_SpecularSmoothness", min = 1f, max = 256f, value = 90f },
                new MaterialParameterPanel.FloatParameter { displayName = "边缘光强度", propertyName = "_RimIntensity", min = 0f, max = 4f, value = 0.35f },
                new MaterialParameterPanel.FloatParameter { displayName = "边缘光宽度", propertyName = "_RimPower", min = 1f, max = 8f, value = 5f },
                new MaterialParameterPanel.FloatParameter { displayName = "不透明度", propertyName = "_Opacity", min = 0f, max = 1f, value = 1f }
            };
            panel.colorPropertyName = "_Tint";
            panel.colorValue = new Color(0.85f, 0.94f, 1f, 1f);
            panel.showRuntimePanel = true;

            Directory.CreateDirectory(Path.GetDirectoryName(ScenePath));
            EditorSceneManager.SaveScene(scene, ScenePath);

            AddToBuildSettings(ScenePath);
        }

        private static void CreateInteriorOrb(Transform parent, string name, Vector3 position, float diameter, Color color)
        {
            var orb = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            orb.name = name;
            orb.transform.SetParent(parent, false);
            orb.transform.position = position;
            orb.transform.localScale = Vector3.one * diameter;
            orb.GetComponent<MeshFilter>().sharedMesh = MeshFactory.GetHighPolySphere();
            Object.DestroyImmediate(orb.GetComponent<Collider>());

            var mat = GetOrCreateUnlitMaterial(
                "Assets/Materials/ScreenRefraction_" + name + ".mat", "ScreenRefraction_" + name, color);
            orb.GetComponent<Renderer>().sharedMaterial = mat;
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
            bloom.intensity.Override(0.35f);
            bloom.threshold.Override(1.0f);
            bloom.scatter.Override(0.7f);
            bloom.tint.Override(new Color(1f, 0.95f, 0.9f));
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










