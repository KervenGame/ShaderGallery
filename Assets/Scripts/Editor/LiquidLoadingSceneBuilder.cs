using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using ShaderGallery.LiquidLoading;
using ShaderGallery.ParameterPanel;

namespace ShaderGallery.EditorTools
{
    /// <summary>
    /// 一键构建 2D Loading 水球演示场景：左侧 3D Quad + 右侧 World Space UGUI Image 同步演示。
    /// 菜单：ShaderGallery/构建Loading水球场景
    /// </summary>
    public static class LiquidLoadingSceneBuilder
    {
        private const string ShaderPath = "Assets/Shaders/LiquidLoading.shader";
        private const string QuadMaterialPath = "Assets/Materials/LiquidLoading.mat";
        private const string UiMaterialPath = "Assets/Materials/LiquidLoading_UI.mat";
        private const string ScenePath = "Assets/Demo/Scenes/LiquidLoading.unity";
        private const string VolumePath = "Assets/Settings/LiquidLoadingVolumeProfile.asset";

        public static void BuildAll()
        {
            BuildMaterials();
            BuildScene();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[LiquidLoadingSceneBuilder] Loading 水球场景构建完成: " + ScenePath);
        }

        [MenuItem("ShaderGallery/构建Loading水球场景", false, 18)]
        public static void BuildAllFromMenu()
        {
            BuildAll();
            if (EditorUtility.DisplayDialog("完成", "Loading 水球演示场景已生成，是否立即打开？", "打开", "稍后"))
            {
                UnityEditor.SceneManagement.EditorSceneManager.OpenScene(ScenePath);
            }
        }

        public static Material BuildMaterial() => BuildMaterials();

        public static Material BuildMaterials()
        {
            var shader = StageBuilderUtil.LoadShader(ShaderPath);
            var quadMat = ApplyDefaults(StageBuilderUtil.GetOrCreateMaterial(QuadMaterialPath, "LiquidLoading", shader));
            var uiMat = ApplyDefaults(StageBuilderUtil.GetOrCreateMaterial(UiMaterialPath, "LiquidLoading_UI", shader));
            return quadMat;
        }

        private static Material ApplyDefaults(Material mat)
        {
            mat.SetFloat("_Fill", 0.62f);
            mat.SetFloat("_Radius", 0.44f);
            mat.SetFloat("_WaveAmplitude", 0.022f);
            mat.SetFloat("_WaveFrequency", 16f);
            mat.SetFloat("_WaveSpeed", 2.6f);
            mat.SetFloat("_WaveTilt", 0.05f);
            mat.SetColor("_LiquidColorDeep", new Color(0.03f, 0.28f, 0.85f, 1f));
            mat.SetColor("_LiquidColorTop", new Color(0.2f, 0.82f, 1f, 1f));
            mat.SetColor("_FoamColor", new Color(0.85f, 0.97f, 1f, 1f));
            mat.SetFloat("_FoamWidth", 0.011f);
            mat.SetFloat("_BubbleStrength", 0.7f);
            mat.SetColor("_RimColor", new Color(0.45f, 0.85f, 1f, 1f));
            mat.SetFloat("_RimWidth", 0.014f);
            mat.SetColor("_GlassColor", new Color(0.08f, 0.18f, 0.34f, 1f));
            mat.SetFloat("_GlassAlpha", 0.32f);
            mat.SetFloat("_Intensity", 1.15f);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        public static void BuildScene()
        {
            BuildMaterials();
            var quadMat = AssetDatabase.LoadAssetAtPath<Material>(QuadMaterialPath);
            var uiMat = AssetDatabase.LoadAssetAtPath<Material>(UiMaterialPath);

            var scene = StageBuilderUtil.NewStageScene(
                new Color(0.1f, 0.15f, 0.25f),
                new Color(0.07f, 0.1f, 0.18f),
                new Color(0.03f, 0.04f, 0.08f),
                Color.black);

            StageBuilderUtil.CreateDirectionalLight("Key Light", new Color(0.85f, 0.94f, 1f), 1.1f,
                new Vector3(36f, -28f, 0f), LightShadows.Soft, 0.65f);
            StageBuilderUtil.CreatePointLight("LeftAccent", null, new Vector3(-1.7f, 1.8f, -1.5f),
                new Color(0.25f, 0.75f, 1f), 7f, 6f);
            StageBuilderUtil.CreatePointLight("RightAccent", null, new Vector3(1.7f, 1.8f, -1.5f),
                new Color(0.25f, 0.75f, 1f), 7f, 6f);

            var groundMat = StageBuilderUtil.GetOrCreateLitMaterial("Assets/Materials/LiquidLoadingGround.mat",
                "LiquidLoadingGround", new Color(0.06f, 0.08f, 0.13f), 0.28f);
            var platformMat = StageBuilderUtil.GetOrCreateLitMaterial("Assets/Materials/LiquidLoadingPlatform.mat",
                "LiquidLoadingPlatform", new Color(0.13f, 0.17f, 0.26f), 0.45f, 0.35f);

            var ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.name = "Ground";
            ground.transform.localScale = new Vector3(4.5f, 1f, 4.5f);
            ground.GetComponent<Renderer>().sharedMaterial = groundMat;

            var root = new GameObject("LiquidLoadingRoot");
            StageBuilderUtil.CreatePrimitive(PrimitiveType.Cube, "StagePlatform", root.transform,
                new Vector3(0f, 0.08f, 0f), new Vector3(6.8f, 0.16f, 2.2f), Quaternion.identity, platformMat);

            // ---- 左侧：3D Quad（世界空间面片）----
            var quad = StageBuilderUtil.CreateQuad("LiquidQuad", root.transform,
                new Vector3(-1.7f, 1.68f, 0f), new Vector3(2.4f, 2.4f, 1f), quadMat);

            // ---- 右侧：UGUI Image（World Space Canvas，尺寸同样 2.4m × 2.4m）----
            var uiCanvasGo = new GameObject("LiquidUICanvas", typeof(RectTransform), typeof(Canvas));
            uiCanvasGo.transform.SetParent(root.transform, false);
            var uiCanvas = uiCanvasGo.GetComponent<Canvas>();
            uiCanvas.renderMode = RenderMode.WorldSpace;
            var uiRt = (RectTransform)uiCanvasGo.transform;
            uiRt.sizeDelta = new Vector2(240f, 240f);
            uiRt.localScale = new Vector3(0.01f, 0.01f, 1f);
            uiCanvasGo.transform.position = new Vector3(1.7f, 1.68f, 0f);

            var imageGo = new GameObject("LiquidImage", typeof(RectTransform), typeof(Image));
            var imageRt = (RectTransform)imageGo.transform;
            imageRt.SetParent(uiRt, false);
            imageRt.anchorMin = Vector2.zero;
            imageRt.anchorMax = Vector2.one;
            imageRt.offsetMin = Vector2.zero;
            imageRt.offsetMax = Vector2.zero;
            var img = imageGo.GetComponent<Image>();
            img.sprite = null; // 无 Sprite 时 UGUI 画整张 UV 0~1 的矩形
            img.material = uiMat;
            img.color = Color.white;
            img.raycastTarget = false;

            // ---- 下方标签 Canvas：标明两侧载体 ----
            var labelCanvasGo = new GameObject("LabelsCanvas", typeof(RectTransform), typeof(Canvas));
            labelCanvasGo.transform.SetParent(root.transform, false);
            var labelCanvas = labelCanvasGo.GetComponent<Canvas>();
            labelCanvas.renderMode = RenderMode.WorldSpace;
            var labelRt = (RectTransform)labelCanvasGo.transform;
            labelRt.sizeDelta = new Vector2(800f, 80f);
            labelRt.localScale = new Vector3(0.01f, 0.01f, 1f);
            labelCanvasGo.transform.position = new Vector3(0f, 0.38f, 0f);

            CreateLabel(labelRt, "QuadLabel", "3D Quad  ·  面片材质", new Vector2(-170f, 0f));
            CreateLabel(labelRt, "UiLabel", "UGUI Image  ·  界面材质", new Vector2(170f, 0f));

            // ---- 控制器与调参面板 ----
            var controller = root.AddComponent<LiquidLoadingController>();
            controller.quadMaterial = quadMat;
            controller.uiMaterial = uiMat;
            controller.fillDuration = 4.2f;
            controller.holdFullTime = 0.9f;
            controller.holdEmptyTime = 0.3f;
            controller.autoPlay = true;
            controller.initialFill = 0.62f;
            controller.triggerKey = KeyCode.Space;

            var panel = root.AddComponent<MaterialParameterPanel>();
            panel.targetMaterial = quadMat;
            panel.floatParameters = new[]
            {
                new MaterialParameterPanel.FloatParameter { displayName = "水位进度", propertyName = "_Fill", min = 0f, max = 1f, value = 0.62f },
                new MaterialParameterPanel.FloatParameter { displayName = "球体半径", propertyName = "_Radius", min = 0.2f, max = 0.49f, value = 0.44f },
                new MaterialParameterPanel.FloatParameter { displayName = "波浪幅度", propertyName = "_WaveAmplitude", min = 0f, max = 0.1f, value = 0.022f },
                new MaterialParameterPanel.FloatParameter { displayName = "波浪频率", propertyName = "_WaveFrequency", min = 2f, max = 40f, value = 16f },
                new MaterialParameterPanel.FloatParameter { displayName = "波浪速度", propertyName = "_WaveSpeed", min = -8f, max = 8f, value = 2.6f },
                new MaterialParameterPanel.FloatParameter { displayName = "液面摇晃", propertyName = "_WaveTilt", min = -0.2f, max = 0.2f, value = 0.05f },
                new MaterialParameterPanel.FloatParameter { displayName = "泡沫宽度", propertyName = "_FoamWidth", min = 0.002f, max = 0.05f, value = 0.011f },
                new MaterialParameterPanel.FloatParameter { displayName = "气泡强度", propertyName = "_BubbleStrength", min = 0f, max = 1f, value = 0.7f },
                new MaterialParameterPanel.FloatParameter { displayName = "光环宽度", propertyName = "_RimWidth", min = 0.004f, max = 0.06f, value = 0.014f },
                new MaterialParameterPanel.FloatParameter { displayName = "玻璃底色", propertyName = "_GlassAlpha", min = 0f, max = 0.8f, value = 0.32f },
                new MaterialParameterPanel.FloatParameter { displayName = "发光强度", propertyName = "_Intensity", min = 0.3f, max = 4f, value = 1.15f }
            };
            panel.colorPropertyName = "_LiquidColorTop";
            panel.colorValue = new Color(0.2f, 0.82f, 1f, 1f);
            panel.showRuntimePanel = true;

            var cam = StageBuilderUtil.CreateCamera(new Vector3(0f, 1.42f, 0f), 7f, 6.6f, 42f,
                new Color(0.02f, 0.03f, 0.065f), 3f, 14f);
            uiCanvas.worldCamera = cam;
            labelCanvas.worldCamera = cam;

            StageBuilderUtil.CreateBloomVolume(VolumePath, 0.75f, 0.95f, 0.7f, new Color(0.75f, 0.92f, 1f));
            StageBuilderUtil.SaveAndRegister(scene, ScenePath);
        }

        private static void CreateLabel(RectTransform parent, string name, string content, Vector2 anchoredPos)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Text));
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = new Vector2(340f, 50f);

            var text = go.GetComponent<Text>();
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.text = content;
            text.fontSize = 27;
            text.fontStyle = FontStyle.Bold;
            text.alignment = TextAnchor.MiddleCenter;
            text.color = new Color(0.78f, 0.92f, 1f, 1f);
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.raycastTarget = false;
        }
    }
}
