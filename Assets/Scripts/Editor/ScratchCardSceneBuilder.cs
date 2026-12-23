using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;
using ShaderGallery.ParameterPanel;
using ShaderGallery.ScratchCard;

namespace ShaderGallery.EditorTools
{
    /// <summary>
    /// 一键构建刮刮乐场景：World Space UGUI 奖品卡下层 + ScratchCard Shader 金属涂层上层，
    /// 左键直接刮开涂层（本场景固定机位避免与环绕相机抢左键），显示实时刮开百分比。
    /// 菜单：ShaderGallery/构建刮刮乐场景
    /// </summary>
    public static class ScratchCardSceneBuilder
    {
        private const string ShaderPath = "Assets/Shaders/ScratchCard.shader";
        private const string MaterialPath = "Assets/Materials/ScratchCard.mat";
        private const string MaskTexPath = "Assets/Textures/ScratchMask.asset";
        private const string ScenePath = "Assets/Demo/Scenes/ScratchCard.unity";
        private const string VolumePath = "Assets/Settings/ScratchCardVolumeProfile.asset";

        public static void BuildAll()
        {
            BuildMaterial();
            BuildScene();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[ScratchCardSceneBuilder] 刮刮乐场景构建完成: " + ScenePath);
        }

        [MenuItem("ShaderGallery/构建刮刮乐场景", false, 23)]
        public static void BuildAllFromMenu()
        {
            BuildAll();
            if (EditorUtility.DisplayDialog("完成", "刮刮乐场景已生成，是否立即打开？", "打开", "稍后"))
            {
                UnityEditor.SceneManagement.EditorSceneManager.OpenScene(ScenePath);
            }
        }

        public static Material BuildMaterial()
        {
            var shader = StageBuilderUtil.LoadShader(ShaderPath);
            var mat = StageBuilderUtil.GetOrCreateMaterial(MaterialPath, "ScratchCard", shader);
            mat.SetFloat("_BrushSize", 0.075f);
            mat.SetColor("_FoilColor", new Color(0.86f, 0.87f, 0.92f, 1f));
            mat.SetColor("_FoilDarkColor", new Color(0.52f, 0.54f, 0.62f, 1f));
            mat.SetFloat("_FoilPatternScale", 28f);
            mat.SetFloat("_FoilShine", 0.85f);
            mat.SetFloat("_EdgeHighlight", 1.5f);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        public static void BuildScene()
        {
            BuildMaterial();
            var mat = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
            var maskTex = ProceduralTextureFactory.EnsureMutableAssetTexture(
                MaskTexPath, 512, 320, new Color32(255, 255, 255, 255));
            mat.SetTexture("_MaskTex", maskTex);
            EditorUtility.SetDirty(mat);

            var scene = StageBuilderUtil.NewStageScene(
                new Color(0.12f, 0.13f, 0.2f),
                new Color(0.08f, 0.08f, 0.14f),
                new Color(0.04f, 0.03f, 0.06f),
                new Color(0.03f, 0.03f, 0.06f));

            StageBuilderUtil.CreateDirectionalLight("Key Light", new Color(1f, 0.96f, 0.9f), 1.2f,
                new Vector3(30f, -20f, 0f), LightShadows.None);
            StageBuilderUtil.CreatePointLight("WarmRim", null, new Vector3(0f, 2.6f, -2.2f),
                new Color(1f, 0.75f, 0.35f), 5f, 8f);

            var groundMat = StageBuilderUtil.GetOrCreateLitMaterial("Assets/Materials/ScratchGround.mat",
                "ScratchGround", new Color(0.09f, 0.08f, 0.13f), 0.3f);
            var ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.name = "Ground";
            ground.transform.position = new Vector3(0f, 0f, 0f);
            ground.transform.localScale = new Vector3(4f, 1f, 4f);
            ground.GetComponent<Renderer>().sharedMaterial = groundMat;

            var root = new GameObject("ScratchCardRoot");

            // ---- 奖品卡片：UGUI 元素均放在涂层下层 ----
            var canvasGo = new GameObject("CardCanvas", typeof(RectTransform), typeof(Canvas));
            canvasGo.transform.SetParent(root.transform, false);
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            var cardRt = (RectTransform)canvasGo.transform;
            cardRt.sizeDelta = new Vector2(460f, 300f);
            cardRt.localScale = new Vector3(0.01f, 0.01f, 1f);
            cardRt.position = new Vector3(0f, 1.7f, 0f);
            cardRt.localRotation = Quaternion.identity;

            CreateImage(cardRt, "GoldFrame", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero,
                new Color(0.92f, 0.72f, 0.22f));
            CreateImage(cardRt, "CrimsonCard", new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(12f, 12f), new Vector2(-12f, -12f),
                new Color(0.55f, 0.08f, 0.14f));

            CreateText(cardRt, "TitleText", "幸 运 刮 刮 卡", 40, new Vector2(0f, 104f), new Vector2(420f, 56f),
                new Color(1f, 0.88f, 0.45f));
            CreateText(cardRt, "SubText", "刮 开 涂 层  ·  惊 喜 立 现", 20, new Vector2(0f, 66f), new Vector2(420f, 30f),
                new Color(1f, 0.85f, 0.65f));

            // 中央金色奖金牌
            var plaque = CreateImage(cardRt, "PrizePlaque", Vector2.zero, Vector2.one, new Vector2(0f, -4f), Vector2.zero,
                new Color(1f, 0.76f, 0.22f));
            var plaqueRt = (RectTransform)plaque.transform;
            plaqueRt.anchorMin = plaqueRt.anchorMax = new Vector2(0.5f, 0.5f);
            plaqueRt.sizeDelta = new Vector2(280f, 92f);
            plaqueRt.anchoredPosition = new Vector2(0f, -4f);
            CreateText(plaqueRt, "PrizeAmount", "¥ 88,888", 50, Vector2.zero, new Vector2(280f, 90f),
                new Color(0.45f, 0.05f, 0.05f));

            CreateText(cardRt, "BottomText", "一等奖  ·  特等奖池 8888", 25, new Vector2(0f, -96f), new Vector2(430f, 36f),
                new Color(1f, 0.92f, 0.72f));

            // 几张喜庆彩色装饰小方块（刮开后才看得到的彩蛋图案）
            Color[] confettiColors =
            {
                new Color(0.2f, 0.9f, 1f), new Color(1f, 0.35f, 0.55f), new Color(0.45f, 1f, 0.45f), new Color(1f, 0.8f, 0.2f)
            };
            Vector2[] confettiPos =
            {
                new Vector2(-175f, 38f), new Vector2(175f, 38f), new Vector2(-175f, -44f), new Vector2(175f, -44f),
                new Vector2(-130f, 98f), new Vector2(130f, 98f)
            };
            for (int i = 0; i < confettiPos.Length; i++)
            {
                var c = CreateImage(cardRt, "Confetti" + i, Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero, confettiColors[i % 4]);
                var crt = (RectTransform)c.transform;
                crt.anchorMin = crt.anchorMax = new Vector2(0.5f, 0.5f);
                crt.sizeDelta = new Vector2(26f, 26f);
                crt.anchoredPosition = confettiPos[i];
                crt.localRotation = Quaternion.Euler(0f, 0f, 20f + i * 23f);
            }

            // ---- 最上层：刮刮乐涂层 Image（层级最后，保证画在奖品之上）----
            var foilImg = CreateImage(cardRt, "FoilOverlay", new Vector2(0f, 0f), new Vector2(1f, 1f),
                new Vector2(10f, 10f), new Vector2(-10f, -10f), Color.white);
            foilImg.material = mat;

            // ---- 卡片上方的独立进度提示（不被涂层遮挡）----
            var progCanvasGo = new GameObject("ProgressCanvas", typeof(RectTransform), typeof(Canvas));
            progCanvasGo.transform.SetParent(root.transform, false);
            var progCanvas = progCanvasGo.GetComponent<Canvas>();
            progCanvas.renderMode = RenderMode.WorldSpace;
            var progRt = (RectTransform)progCanvasGo.transform;
            progRt.sizeDelta = new Vector2(680f, 70f);
            progRt.localScale = new Vector3(0.01f, 0.01f, 1f);
            progRt.position = new Vector3(0f, 3.46f, 0f);
            var progressText = CreateText(progRt, "ProgressLabel", "已刮开 0%  ·  按住左键刮开涂层", 28,
                Vector2.zero, new Vector2(680f, 60f), new Color(0.85f, 0.95f, 1f));

            // 刮刀位置小光标
            var cursorMat = StageBuilderUtil.GetOrCreateLitMaterial("Assets/Materials/ScratchCursor.mat",
                "ScratchCursor", new Color(1f, 0.7f, 0.2f), 0.6f, 0f, new Color(3f, 1.8f, 0.4f));
            var cursor = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            cursor.name = "BrushCursor";
            Object.DestroyImmediate(cursor.GetComponent<Collider>());
            cursor.transform.localScale = Vector3.one * 0.13f;
            cursor.GetComponent<Renderer>().sharedMaterial = cursorMat;
            cursor.SetActive(false);

            var controller = root.AddComponent<ScratchCardController>();
            controller.targetMaterial = mat;
            controller.maskTexture = maskTex;
            controller.overlayImage = foilImg;
            controller.cardRect = foilImg.rectTransform;
            controller.progressText = progressText;
            controller.brushCursor = cursor.transform;
            controller.autoPlay = true;
            controller.demoDuration = 4.2f;
            controller.holdRevealedSeconds = 2.4f;

            // 预刮开约一半面积展示“涂层剥落露奖”的对比（保存进遮罩资产）
            controller.ApplyOfflineScratch(3.4f);
            EditorUtility.SetDirty(maskTex);

            var panel = root.AddComponent<MaterialParameterPanel>();
            panel.targetMaterial = mat;
            panel.floatParameters = new[]
            {
                new MaterialParameterPanel.FloatParameter { displayName = "刮刀半径", propertyName = "_BrushSize", min = 0.02f, max = 0.18f, value = 0.075f },
                new MaterialParameterPanel.FloatParameter { displayName = "涂层暗纹密度", propertyName = "_FoilPatternScale", min = 4f, max = 90f, value = 28f },
                new MaterialParameterPanel.FloatParameter { displayName = "金属反光强度", propertyName = "_FoilShine", min = 0f, max = 2f, value = 0.85f },
                new MaterialParameterPanel.FloatParameter { displayName = "刮痕边缘亮度", propertyName = "_EdgeHighlight", min = 0f, max = 5f, value = 1.5f }
            };
            panel.colorPropertyName = "_FoilColor";
            panel.colorValue = new Color(0.86f, 0.87f, 0.92f, 1f);
            panel.showRuntimePanel = true;

            // 固定机位：左键专门留给刮卡（避免与 CameraOrbit 左键拖拽冲突）
            var camGo = new GameObject("Main Camera") { tag = "MainCamera" };
            var cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.035f, 0.035f, 0.065f);
            cam.fieldOfView = 42f;
            cam.nearClipPlane = 0.1f;
            cam.farClipPlane = 100f;
            camGo.transform.position = new Vector3(0f, 2.05f, -6.4f);
            camGo.transform.LookAt(new Vector3(0f, 1.78f, 0f));
            camGo.AddComponent<AudioListener>();
            var camData = camGo.GetComponent<UniversalAdditionalCameraData>();
            if (camData == null) camData = camGo.AddComponent<UniversalAdditionalCameraData>();
            camData.renderPostProcessing = true;

            canvas.worldCamera = cam;
            progCanvas.worldCamera = cam;

            StageBuilderUtil.CreateBloomVolume(VolumePath, 0.5f, 1.0f, 0.65f, new Color(1f, 0.9f, 0.7f));
            StageBuilderUtil.SaveAndRegister(scene, ScenePath);
        }

        private static Image CreateImage(RectTransform parent, string name, Vector2 anchorMin, Vector2 anchorMax,
            Vector2 offsetMin, Vector2 offsetMax, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.offsetMin = offsetMin;
            rt.offsetMax = offsetMax;
            var img = go.GetComponent<Image>();
            img.color = color;
            img.raycastTarget = false;
            return img;
        }

        private static Text CreateText(RectTransform parent, string name, string content, int fontSize,
            Vector2 anchoredPos, Vector2 size, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Text));
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = size;

            var text = go.GetComponent<Text>();
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.text = content;
            text.fontSize = fontSize;
            text.fontStyle = FontStyle.Bold;
            text.alignment = TextAnchor.MiddleCenter;
            text.color = color;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.raycastTarget = false;
            return text;
        }
    }
}
