using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using ShaderGallery.ParameterPanel;
using ShaderGallery.SpriteOutline2D;

namespace ShaderGallery.EditorTools
{
    /// <summary>
    /// 一键构建 2D 描边演示场景：程序化生成可爱的圆耳史莱姆透明精灵贴图，
    /// 左：规则细白描边；中：主可调展台；右：彩虹流光 + 不规则宽度描边。
    /// 菜单：ShaderGallery/构建2D描边场景
    /// </summary>
    public static class SpriteOutline2DSceneBuilder
    {
        private const string ShaderPath = "Assets/Shaders/SpriteOutline2D.shader";
        private const string MainMatPath = "Assets/Materials/SpriteOutline2D.mat";
        private const string CleanMatPath = "Assets/Materials/SpriteOutline2D_Clean.mat";
        private const string RainbowMatPath = "Assets/Materials/SpriteOutline2D_Rainbow.mat";
        private const string SpritePath = "Assets/Textures/SlimeSprite.png";
        private const string ScenePath = "Assets/Demo/Scenes/SpriteOutline2D.unity";
        private const string VolumePath = "Assets/Settings/SpriteOutline2DVolumeProfile.asset";

        public static void BuildAll()
        {
            var spriteTex = BuildSlimeSprite();
            BuildMaterials(spriteTex);
            BuildScene();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[SpriteOutline2DSceneBuilder] 2D 描边场景构建完成: " + ScenePath);
        }

        [MenuItem("ShaderGallery/构建2D描边场景", false, 27)]
        public static void BuildAllFromMenu()
        {
            BuildAll();
            if (EditorUtility.DisplayDialog("完成", "2D 描边场景已生成，是否立即打开？", "打开", "稍后"))
            {
                UnityEditor.SceneManagement.EditorSceneManager.OpenScene(ScenePath);
            }
        }

        public static Material BuildMaterial()
        {
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(SpritePath);
            if (tex == null) tex = BuildSlimeSprite();
            return BuildMaterials(tex);
        }

        private static Material BuildMaterials(Texture2D spriteTex)
        {
            var shader = StageBuilderUtil.LoadShader(ShaderPath);

            var main = StageBuilderUtil.GetOrCreateMaterial(MainMatPath, "SpriteOutline2D", shader);
            ApplyMainPreset(main, spriteTex);

            var clean = StageBuilderUtil.GetOrCreateMaterial(CleanMatPath, "SpriteOutline2D_Clean", shader);
            clean.SetTexture("_MainTex", spriteTex);
            clean.SetColor("_OutlineColor", new Color(0.95f, 0.97f, 1f, 1f));
            clean.SetFloat("_OutlineWidth", 4f);
            clean.SetFloat("_GlowRadius", 10f);
            clean.SetFloat("_GlowIntensity", 0.35f);
            clean.SetFloat("_RainbowStrength", 0f);
            clean.SetFloat("_NoiseStrength", 0f);
            clean.SetFloat("_NoiseFreq", 8f);
            EditorUtility.SetDirty(clean);

            var rainbow = StageBuilderUtil.GetOrCreateMaterial(RainbowMatPath, "SpriteOutline2D_Rainbow", shader);
            rainbow.SetTexture("_MainTex", spriteTex);
            rainbow.SetColor("_OutlineColor", new Color(1f, 0.4f, 0.8f, 1f));
            rainbow.SetFloat("_OutlineWidth", 10f);
            rainbow.SetFloat("_GlowRadius", 24f);
            rainbow.SetFloat("_GlowIntensity", 0.7f);
            rainbow.SetFloat("_RainbowStrength", 1f);
            rainbow.SetFloat("_RainbowSpeed", 0.7f);
            rainbow.SetFloat("_NoiseStrength", 0.6f);
            rainbow.SetFloat("_NoiseFreq", 9f);
            EditorUtility.SetDirty(rainbow);
            return main;
        }

        private static void ApplyMainPreset(Material main, Texture2D spriteTex)
        {
            main.SetTexture("_MainTex", spriteTex);
            main.SetColor("_OutlineColor", new Color(0.15f, 0.95f, 1f, 1f));
            main.SetFloat("_OutlineWidth", 9f);
            main.SetFloat("_GlowRadius", 22f);
            main.SetFloat("_GlowIntensity", 0.65f);
            main.SetFloat("_RainbowStrength", 0f);
            main.SetFloat("_RainbowSpeed", 0.6f);
            main.SetFloat("_NoiseStrength", 0f);
            main.SetFloat("_NoiseFreq", 8f);
            EditorUtility.SetDirty(main);
        }

        private static Texture2D BuildSlimeSprite()
        {
            const int size = 512;
            var pixels = new Color[size * size];
            for (int i = 0; i < pixels.Length; i++) pixels[i] = new Color(0.42f, 0.3f, 0.9f, 0f);

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float u = (x + 0.5f) / size - 0.5f;
                    float v = (y + 0.5f) / size - 0.5f;
                    Vector2 p = new Vector2(u, v);

                    // 平滑并集 SDF：圆身体 + 两只圆耳凸起，得到有机圆润且轮廓不规则的史莱姆剪影
                    float dBody = Vector2.Distance(p, new Vector2(0f, -0.06f)) - 0.27f;
                    float dEarL = Vector2.Distance(p, new Vector2(-0.18f, 0.13f)) - 0.11f;
                    float dEarR = Vector2.Distance(p, new Vector2(0.18f, 0.13f)) - 0.11f;
                    float d = SmoothMin(SmoothMin(dBody, dEarL, 0.1f), dEarR, 0.1f);
                    float alpha = Mathf.Clamp01(0.5f - d * size * 1.4f);
                    if (alpha <= 0.0001f) continue;

                    // 身体上下渐变：顶薄荷青 -> 底紫罗兰
                    float g = Mathf.Clamp01((v + 0.32f) / 0.58f);
                    Color body = Color.Lerp(new Color(0.45f, 0.3f, 0.92f), new Color(0.35f, 0.95f, 0.86f), g);

                    // 腮红
                    float blushL = Mathf.Clamp01(1f - Vector2.Distance(p, new Vector2(-0.12f, -0.07f)) / 0.055f);
                    float blushR = Mathf.Clamp01(1f - Vector2.Distance(p, new Vector2(0.12f, -0.07f)) / 0.055f);
                    body = Color.Lerp(body, new Color(1f, 0.5f, 0.7f), Mathf.Max(blushL, blushR) * 0.55f);

                    // 双眼：白底 + 深色瞳孔 + 高光点
                    Vector2 eyeL = new Vector2(-0.088f, 0.015f);
                    Vector2 eyeR = new Vector2(0.088f, 0.015f);
                    float eyeMask = Mathf.Max(
                        Mathf.Clamp01((0.044f - Vector2.Distance(p, eyeL)) * size * 1.5f),
                        Mathf.Clamp01((0.044f - Vector2.Distance(p, eyeR)) * size * 1.5f));
                    body = Color.Lerp(body, Color.white, eyeMask);

                    Vector2 pupilL = new Vector2(-0.082f, 0.014f);
                    Vector2 pupilR = new Vector2(0.094f, 0.014f);
                    float pupilMask = Mathf.Max(
                        Mathf.Clamp01((0.026f - Vector2.Distance(p, pupilL)) * size * 1.8f),
                        Mathf.Clamp01((0.026f - Vector2.Distance(p, pupilR)) * size * 1.8f));
                    body = Color.Lerp(body, new Color(0.12f, 0.1f, 0.22f), pupilMask);

                    float shineMask = Mathf.Max(
                        Mathf.Clamp01((0.01f - Vector2.Distance(p, pupilL + new Vector2(-0.008f, 0.012f))) * size * 2f),
                        Mathf.Clamp01((0.01f - Vector2.Distance(p, pupilR + new Vector2(-0.008f, 0.012f))) * size * 2f));
                    body = Color.Lerp(body, Color.white, shineMask);

                    pixels[y * size + x] = new Color(body.r, body.g, body.b, alpha);
                }
            }

            var tex = ProceduralTextureFactory.CreateTextureFromPixels(size, size, pixels, "SlimeSprite");
            return ProceduralTextureFactory.SavePngTexture(SpritePath, tex, true, TextureWrapMode.Clamp);
        }

        private static float SmoothMin(float a, float b, float k)
        {
            float h = Mathf.Clamp01(0.5f + 0.5f * (b - a) / k);
            return Mathf.Lerp(b, a, h) - k * h * (1f - h);
        }

        public static void BuildScene()
        {
            var spriteTex = AssetDatabase.LoadAssetAtPath<Texture2D>(SpritePath);
            if (spriteTex == null) spriteTex = BuildSlimeSprite();
            BuildMaterials(spriteTex);

            var mainMat = AssetDatabase.LoadAssetAtPath<Material>(MainMatPath);
            var cleanMat = AssetDatabase.LoadAssetAtPath<Material>(CleanMatPath);
            var rainbowMat = AssetDatabase.LoadAssetAtPath<Material>(RainbowMatPath);

            var scene = StageBuilderUtil.NewStageScene(
                new Color(0.1f, 0.13f, 0.22f),
                new Color(0.07f, 0.09f, 0.15f),
                new Color(0.03f, 0.04f, 0.07f),
                Color.black);

            StageBuilderUtil.CreateDirectionalLight("Key Light", new Color(1f, 0.96f, 0.92f), 1.15f,
                new Vector3(36f, -25f, 0f), LightShadows.Soft, 0.65f);

            var groundMat = StageBuilderUtil.GetOrCreateLitMaterial("Assets/Materials/SpriteOutlineGround.mat",
                "SpriteOutlineGround", new Color(0.08f, 0.09f, 0.14f), 0.25f);
            var plinthMat = StageBuilderUtil.GetOrCreateLitMaterial("Assets/Materials/SpriteOutlinePlinth.mat",
                "SpriteOutlinePlinth", new Color(0.17f, 0.2f, 0.28f), 0.35f);

            var ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.name = "Ground";
            ground.transform.localScale = new Vector3(5f, 1f, 5f);
            ground.GetComponent<Renderer>().sharedMaterial = groundMat;

            var root = new GameObject("SpriteOutline2DRoot");

            // 左：规则白描边；中：主可调；右：彩虹流光 + 不规则描边
            var leftPlinth = StageBuilderUtil.CreatePrimitive(PrimitiveType.Cylinder, "PlinthLeft", root.transform,
                new Vector3(-2.35f, 0.14f, 0.2f), new Vector3(1.7f, 0.14f, 1.7f), Quaternion.identity, plinthMat);
            var midPlinth = StageBuilderUtil.CreatePrimitive(PrimitiveType.Cylinder, "PlinthMid", root.transform,
                new Vector3(0f, 0.18f, 0f), new Vector3(2.4f, 0.18f, 2.4f), Quaternion.identity, plinthMat);
            var rightPlinth = StageBuilderUtil.CreatePrimitive(PrimitiveType.Cylinder, "PlinthRight", root.transform,
                new Vector3(2.35f, 0.14f, 0.2f), new Vector3(1.7f, 0.14f, 1.7f), Quaternion.identity, plinthMat);

            var leftSprite = StageBuilderUtil.CreateQuad("SpriteLeft_Clean", root.transform,
                new Vector3(-2.35f, 1.32f, 0.2f), new Vector3(1.6f, 1.6f, 1f), cleanMat);
            var midSprite = StageBuilderUtil.CreateQuad("SpriteMid_Main", root.transform,
                new Vector3(0f, 1.78f, 0f), new Vector3(2.4f, 2.4f, 1f), mainMat);
            var rightSprite = StageBuilderUtil.CreateQuad("SpriteRight_Rainbow", root.transform,
                new Vector3(2.35f, 1.32f, 0.2f), new Vector3(1.6f, 1.6f, 1f), rainbowMat);

            // 底部标签（World Space UGUI）
            var labelCanvasGo = new GameObject("LabelsCanvas", typeof(RectTransform), typeof(Canvas));
            labelCanvasGo.transform.SetParent(root.transform, false);
            var labelCanvas = labelCanvasGo.GetComponent<Canvas>();
            labelCanvas.renderMode = RenderMode.WorldSpace;
            var lrt = (RectTransform)labelCanvasGo.transform;
            lrt.sizeDelta = new Vector2(800f, 60f);
            lrt.localScale = new Vector3(0.01f, 0.01f, 1f);
            lrt.position = new Vector3(0f, 0.32f, -1.55f);

            CreateLabel(lrt, "LabelLeft", "规则细描边", new Vector2(-235f, 0f));
            CreateLabel(lrt, "LabelMid", "主展台（面板可调）", new Vector2(0f, 0f));
            CreateLabel(lrt, "LabelRight", "彩虹流光 · 不规则", new Vector2(235f, 0f));

            var controller = root.AddComponent<SpriteOutline2DController>();
            controller.floatTargets = new[] { leftSprite.transform, midSprite.transform, rightSprite.transform };
            controller.floatAmplitude = 0.07f;
            controller.floatSpeed = 1.8f;

            var panel = root.AddComponent<MaterialParameterPanel>();
            panel.targetMaterial = mainMat;
            panel.floatParameters = new[]
            {
                new MaterialParameterPanel.FloatParameter { displayName = "描边宽度", propertyName = "_OutlineWidth", min = 0f, max = 32f, value = 9f },
                new MaterialParameterPanel.FloatParameter { displayName = "外发光半径", propertyName = "_GlowRadius", min = 0f, max = 60f, value = 22f },
                new MaterialParameterPanel.FloatParameter { displayName = "外发光强度", propertyName = "_GlowIntensity", min = 0f, max = 3f, value = 0.65f },
                new MaterialParameterPanel.FloatParameter { displayName = "彩虹流光强度", propertyName = "_RainbowStrength", min = 0f, max = 1f, value = 0f },
                new MaterialParameterPanel.FloatParameter { displayName = "彩虹流动速度", propertyName = "_RainbowSpeed", min = -3f, max = 3f, value = 0.6f },
                new MaterialParameterPanel.FloatParameter { displayName = "不规则描边强度", propertyName = "_NoiseStrength", min = 0f, max = 1f, value = 0f },
                new MaterialParameterPanel.FloatParameter { displayName = "不规则频率", propertyName = "_NoiseFreq", min = 1f, max = 30f, value = 8f }
            };
            panel.colorPropertyName = "_OutlineColor";
            panel.colorValue = new Color(0.15f, 0.95f, 1f, 1f);
            panel.showRuntimePanel = true;

            var cam = StageBuilderUtil.CreateCamera(new Vector3(0f, 1.38f, 0.2f), 9f, 7.2f, 44f,
                new Color(0.02f, 0.03f, 0.06f), 3f, 14f);
            labelCanvas.worldCamera = cam;

            StageBuilderUtil.CreateBloomVolume(VolumePath, 0.55f, 0.95f, 0.65f, Color.white);
            StageBuilderUtil.SaveAndRegister(scene, ScenePath);
        }

        private static void CreateLabel(RectTransform parent, string name, string content, Vector2 pos)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Text));
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = new Vector2(300f, 50f);
            var text = go.GetComponent<Text>();
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.text = content;
            text.fontSize = 26;
            text.fontStyle = FontStyle.Bold;
            text.alignment = TextAnchor.MiddleCenter;
            text.color = new Color(0.8f, 0.92f, 1f);
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.raycastTarget = false;
        }
    }
}
