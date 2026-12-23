using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using ShaderGallery.ParameterPanel;
using ShaderGallery.UITransition;

namespace ShaderGallery.EditorTools
{
    /// <summary>
    /// 一键构建 UI 过场演示场景：程序化绘制两套 UI 界面贴图（暖色控制台 A / 冷色数据面板 B），
    /// 在同一张大屏幕上通过 4 种手写 HLSL 转场模式切换。
    /// 菜单：ShaderGallery/构建UI过场场景
    /// </summary>
    public static class UITransitionSceneBuilder
    {
        private const string ShaderPath = "Assets/Shaders/UITransition.shader";
        private const string MaterialPath = "Assets/Materials/UITransition.mat";
        private const string PageATexPath = "Assets/Textures/UITransitionPageA.png";
        private const string PageBTexPath = "Assets/Textures/UITransitionPageB.png";
        private const string ScenePath = "Assets/Demo/Scenes/UITransition.unity";
        private const string VolumePath = "Assets/Settings/UITransitionVolumeProfile.asset";

        public static void BuildAll()
        {
            var pageA = BuildPageTexture(PageATexPath, true);
            var pageB = BuildPageTexture(PageBTexPath, false);
            BuildMaterial(pageA, pageB);
            BuildScene();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[UITransitionSceneBuilder] UI 过场场景构建完成: " + ScenePath);
        }

        [MenuItem("ShaderGallery/构建UI过场场景", false, 28)]
        public static void BuildAllFromMenu()
        {
            BuildAll();
            if (EditorUtility.DisplayDialog("完成", "UI 过场场景已生成，是否立即打开？", "打开", "稍后"))
            {
                UnityEditor.SceneManagement.EditorSceneManager.OpenScene(ScenePath);
            }
        }

        public static Material BuildMaterial() =>
            BuildMaterial(AssetDatabase.LoadAssetAtPath<Texture2D>(PageATexPath), AssetDatabase.LoadAssetAtPath<Texture2D>(PageBTexPath));

        private static Material BuildMaterial(Texture2D pageA, Texture2D pageB)
        {
            var shader = StageBuilderUtil.LoadShader(ShaderPath);
            var mat = StageBuilderUtil.GetOrCreateMaterial(MaterialPath, "UITransition", shader);
            mat.SetTexture("_PageATex", pageA);
            mat.SetTexture("_PageBTex", pageB);
            mat.SetFloat("_Progress", 0.42f);
            mat.SetFloat("_Mode", 0f);
            mat.SetFloat("_NoiseScale", 14f);
            mat.SetFloat("_Angle", 35f);
            mat.SetFloat("_Aspect", 1.6f);
            mat.SetColor("_EdgeColor", new Color(0.2f, 0.85f, 1f, 1f));
            mat.SetFloat("_EdgeWidth", 0.04f);
            mat.SetFloat("_EdgeIntensity", 3.5f);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Texture2D BuildPageTexture(string path, bool themeA)
        {
            const int w = 960, h = 600;
            var px = new Color[w * h];
            Color bg = themeA ? new Color(0.13f, 0.1f, 0.09f) : new Color(0.06f, 0.1f, 0.2f);
            Color accent = themeA ? new Color(0.98f, 0.56f, 0.14f) : new Color(0.18f, 0.78f, 1f);
            Color accent2 = themeA ? new Color(0.95f, 0.28f, 0.2f) : new Color(0.55f, 0.38f, 1f);
            Color cardBg = themeA ? new Color(0.22f, 0.17f, 0.13f) : new Color(0.1f, 0.18f, 0.3f);
            Color cardBg2 = themeA ? new Color(0.28f, 0.2f, 0.14f) : new Color(0.13f, 0.24f, 0.38f);
            Color textLight = new Color(0.94f, 0.95f, 0.98f);
            Color textMuted = new Color(0.6f, 0.65f, 0.74f);

            for (int i = 0; i < px.Length; i++) px[i] = bg;

            // 顶栏与品牌标识块
            ProceduralTextureFactory.DrawRoundedRect(px, w, h, 18, h - 88, w - 36, 68, 12, cardBg2);
            ProceduralTextureFactory.DrawRoundedRect(px, w, h, 38, h - 74, 42, 40, 8, accent);
            ProceduralTextureFactory.DrawRoundedRect(px, w, h, 100, h - 54, 200, 20, 6, textLight);
            ProceduralTextureFactory.DrawRoundedRect(px, w, h, w - 230, h - 72, 90, 36, 18, accent);
            ProceduralTextureFactory.DrawRoundedRect(px, w, h, w - 126, h - 72, 86, 36, 18, accent2);

            // 左侧导航栏 4 个按钮
            ProceduralTextureFactory.DrawRoundedRect(px, w, h, 18, 18, 168, h - 120, 12, cardBg);
            for (int i = 0; i < 4; i++)
            {
                float by = h - 140 - i * 66;
                Color bc = i == 0 ? accent : new Color(cardBg2.r, cardBg2.g, cardBg2.b, 1f);
                ProceduralTextureFactory.DrawRoundedRect(px, w, h, 32, by, 140, 46, 10, bc);
                ProceduralTextureFactory.DrawCircle(px, w, h, 54, by + 23, 10, i == 0 ? bg : accent);
                ProceduralTextureFactory.DrawRoundedRect(px, w, h, 74, by + 15, 78, 14, 5,
                    i == 0 ? bg : textMuted);
            }

            // 三张数据卡片（图标圆 + 标题条 + 进度条）
            for (int i = 0; i < 3; i++)
            {
                float cx = 206 + i * 242;
                ProceduralTextureFactory.DrawRoundedRect(px, w, h, cx, h - 260, 224, 148, 14, cardBg);
                ProceduralTextureFactory.DrawCircle(px, w, h, cx + 38, h - 150, 20, i == 0 ? accent : accent2);
                ProceduralTextureFactory.DrawRoundedRect(px, w, h, cx + 70, h - 158, 120, 18, 6, textLight);
                ProceduralTextureFactory.DrawRoundedRect(px, w, h, cx + 22, h - 218, 176, 12, 6, textMuted);
                ProceduralTextureFactory.DrawRoundedRect(px, w, h, cx + 22, h - 238, 100 + i * 28, 8, 4, accent);
            }

            // 下方左侧大图表面板 + 右侧圆环仪表板
            ProceduralTextureFactory.DrawRoundedRect(px, w, h, 206, 24, 450, 298, 14, cardBg);
            // 折线柱状图（画多根渐变柱）
            for (int i = 0; i < 9; i++)
            {
                float bh = 50 + Mathf.Abs(Mathf.Sin(i * 1.3f + (themeA ? 0.4f : 1.7f))) * 175f;
                Color bc = Color.Lerp(accent2, accent, i / 8f);
                ProceduralTextureFactory.DrawRoundedRect(px, w, h, 232 + i * 46, 52, 28, bh, 6, bc);
            }

            ProceduralTextureFactory.DrawRoundedRect(px, w, h, 672, 24, 270, 298, 14, cardBg);
            float ringX = 807, ringY = 180;
            ProceduralTextureFactory.DrawRing(px, w, h, ringX, ringY, 92, 18, textMuted);
            // 用多段圆弧近似进度环：画 60 段中前 42 段
            for (int s = 0; s < 44; s++)
            {
                float a0 = s * Mathf.PI * 2f / 60f;
                float a1 = (s + 0.85f) * Mathf.PI * 2f / 60f;
                Vector2 p0 = new Vector2(ringX + Mathf.Cos(a0) * 92f, ringY + Mathf.Sin(a0) * 92f);
                Vector2 p1 = new Vector2(ringX + Mathf.Cos(a1) * 92f, ringY + Mathf.Sin(a1) * 92f);
                ProceduralTextureFactory.DrawLine(px, w, h, p0, p1, 16f, accent);
            }
            ProceduralTextureFactory.DrawCircle(px, w, h, ringX, ringY, 54, cardBg2);
            ProceduralTextureFactory.DrawRoundedRect(px, w, h, ringX - 34, ringY - 8, 68, 16, 5, textLight);
            ProceduralTextureFactory.DrawRoundedRect(px, w, h, ringX - 60, 38, 120, 26, 12, accent2);

            var tex = ProceduralTextureFactory.CreateTextureFromPixels(w, h, px, Path.GetFileNameWithoutExtension(path));
            return ProceduralTextureFactory.SavePngTexture(path, tex, false, TextureWrapMode.Clamp);
        }

        public static void BuildScene()
        {
            var pageA = AssetDatabase.LoadAssetAtPath<Texture2D>(PageATexPath);
            var pageB = AssetDatabase.LoadAssetAtPath<Texture2D>(PageBTexPath);
            if (pageA == null || pageB == null)
            {
                pageA = BuildPageTexture(PageATexPath, true);
                pageB = BuildPageTexture(PageBTexPath, false);
            }
            BuildMaterial(pageA, pageB);
            var mat = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);

            var scene = StageBuilderUtil.NewStageScene(
                new Color(0.12f, 0.15f, 0.22f),
                new Color(0.08f, 0.1f, 0.15f),
                new Color(0.04f, 0.04f, 0.07f),
                Color.black);

            StageBuilderUtil.CreateDirectionalLight("Key Light", new Color(1f, 0.96f, 0.9f), 1.1f,
                new Vector3(32f, -24f, 0f), LightShadows.None);

            var groundMat = StageBuilderUtil.GetOrCreateLitMaterial("Assets/Materials/UITransitionGround.mat",
                "UITransitionGround", new Color(0.07f, 0.08f, 0.12f), 0.2f);
            var frameMat = StageBuilderUtil.GetOrCreateLitMaterial("Assets/Materials/UITransitionFrame.mat",
                "UITransitionFrame", new Color(0.16f, 0.18f, 0.24f), 0.45f, 0.4f);

            var ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.name = "Ground";
            ground.transform.localScale = new Vector3(4f, 1f, 4f);
            ground.GetComponent<Renderer>().sharedMaterial = groundMat;

            var root = new GameObject("UITransitionRoot");
            // 显示器底座与外框（屏幕 Quad 宽高比 4.8 : 3.0 = 1.6 与贴图一致）
            StageBuilderUtil.CreatePrimitive(PrimitiveType.Cube, "MonitorBase", root.transform,
                new Vector3(0f, 0.12f, 0f), new Vector3(2.4f, 0.24f, 1.4f), Quaternion.identity, frameMat);
            StageBuilderUtil.CreatePrimitive(PrimitiveType.Cube, "MonitorStand", root.transform,
                new Vector3(0f, 0.38f, 0.1f), new Vector3(0.36f, 0.4f, 0.2f), Quaternion.identity, frameMat);
            StageBuilderUtil.CreatePrimitive(PrimitiveType.Cube, "MonitorFrame", root.transform,
                new Vector3(0f, 2.15f, 0.08f), new Vector3(5.06f, 3.26f, 0.14f), Quaternion.identity, frameMat);

            StageBuilderUtil.CreateQuad("Screen", root.transform, new Vector3(0f, 2.15f, 0f),
                new Vector3(4.8f, 3.0f, 1f), mat);

            // 上方模式标签
            var labelCanvasGo = new GameObject("LabelCanvas", typeof(RectTransform), typeof(Canvas));
            labelCanvasGo.transform.SetParent(root.transform, false);
            var canvas = labelCanvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            var canvasRt = (RectTransform)labelCanvasGo.transform;
            canvasRt.sizeDelta = new Vector2(900f, 80f);
            canvasRt.localScale = new Vector3(0.01f, 0.01f, 1f);
            canvasRt.position = new Vector3(0f, 4.15f, 0f);

            var textGo = new GameObject("ModeLabel", typeof(RectTransform), typeof(Text));
            var textRt = (RectTransform)textGo.transform;
            textRt.SetParent(canvasRt, false);
            textRt.anchorMin = textRt.anchorMax = new Vector2(0.5f, 0.5f);
            textRt.sizeDelta = new Vector2(900f, 70f);
            var label = textGo.GetComponent<Text>();
            label.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            label.fontSize = 28;
            label.fontStyle = FontStyle.Bold;
            label.alignment = TextAnchor.MiddleCenter;
            label.color = new Color(0.85f, 0.95f, 1f);
            label.text = "UI 过场模式：噪声溶解   |   进度 42%   |   空格切换模式";
            label.horizontalOverflow = HorizontalWrapMode.Overflow;
            label.raycastTarget = false;

            var controller = root.AddComponent<UITransitionController>();
            controller.targetMaterial = mat;
            controller.modeLabelText = label;
            controller.autoPlay = true;
            controller.autoCycleModes = true;
            controller.progressSpeed = 0.65f;
            controller.holdTime = 0.7f;
            controller.autoModeSeconds = 5.2f;
            controller.ApplyOfflinePose(0.42f, 0f);

            var panel = root.AddComponent<MaterialParameterPanel>();
            panel.targetMaterial = mat;
            panel.floatParameters = new[]
            {
                new MaterialParameterPanel.FloatParameter { displayName = "过场进度", propertyName = "_Progress", min = 0f, max = 1f, value = 0.42f },
                new MaterialParameterPanel.FloatParameter { displayName = "模式(0噪1斜2圆3叶)", propertyName = "_Mode", min = 0f, max = 3f, value = 0f },
                new MaterialParameterPanel.FloatParameter { displayName = "噪声缩放", propertyName = "_NoiseScale", min = 2f, max = 40f, value = 14f },
                new MaterialParameterPanel.FloatParameter { displayName = "扫场方向角", propertyName = "_Angle", min = 0f, max = 360f, value = 35f },
                new MaterialParameterPanel.FloatParameter { displayName = "过渡亮边宽度", propertyName = "_EdgeWidth", min = 0.004f, max = 0.15f, value = 0.04f },
                new MaterialParameterPanel.FloatParameter { displayName = "过渡亮边亮度", propertyName = "_EdgeIntensity", min = 0f, max = 12f, value = 3.5f }
            };
            panel.colorPropertyName = "_EdgeColor";
            panel.colorValue = new Color(0.2f, 0.85f, 1f, 1f);
            panel.showRuntimePanel = true;

            var cam = StageBuilderUtil.CreateCamera(new Vector3(0f, 2.1f, 0f), 7f, 7.4f, 44f,
                new Color(0.02f, 0.03f, 0.06f), 3f, 14f);
            canvas.worldCamera = cam;

            StageBuilderUtil.CreateBloomVolume(VolumePath, 0.55f, 0.95f, 0.65f, new Color(0.8f, 0.95f, 1f));
            StageBuilderUtil.SaveAndRegister(scene, ScenePath);
        }
    }
}
