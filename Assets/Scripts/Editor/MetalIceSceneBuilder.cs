using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using ShaderGallery.MetalIce;
using ShaderGallery.ParameterPanel;

namespace ShaderGallery.EditorTools
{
    /// <summary>
    /// 一键构建不锈钢 / 冰晶效果演示场景：左组不锈钢、右组冰晶预设并排对照，主滑条可让左组在两者之间连续变形。
    /// 菜单：ShaderGallery/构建不锈钢冰晶场景
    /// </summary>
    public static class MetalIceSceneBuilder
    {
        private const string ShaderPath = "Assets/Shaders/MetalIce.shader";
        private const string SteelMatPath = "Assets/Materials/MetalIce.mat";
        private const string IceMatPath = "Assets/Materials/MetalIce_Crystal.mat";
        private const string ScenePath = "Assets/Demo/Scenes/MetalIce.unity";
        private const string VolumePath = "Assets/Settings/MetalIceVolumeProfile.asset";

        public static void BuildAll()
        {
            BuildMaterials();
            BuildScene();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[MetalIceSceneBuilder] 不锈钢/冰晶场景构建完成: " + ScenePath);
        }

        [MenuItem("ShaderGallery/构建不锈钢冰晶场景", false, 29)]
        public static void BuildAllFromMenu()
        {
            BuildAll();
            if (EditorUtility.DisplayDialog("完成", "不锈钢/冰晶场景已生成，是否立即打开？", "打开", "稍后"))
            {
                UnityEditor.SceneManagement.EditorSceneManager.OpenScene(ScenePath);
            }
        }

        public static Material BuildMaterial() => BuildMaterials();

        private static Material BuildMaterials()
        {
            var shader = StageBuilderUtil.LoadShader(ShaderPath);
            var steel = StageBuilderUtil.GetOrCreateMaterial(SteelMatPath, "MetalIce", shader);
            ApplyPreset(steel, 0f);

            var ice = StageBuilderUtil.GetOrCreateMaterial(IceMatPath, "MetalIce_Crystal", shader);
            ApplyPreset(ice, 1f);
            return steel;
        }

        private static void ApplyPreset(Material mat, float iceMix)
        {
            mat.SetColor("_BaseColor", Color.white);
            mat.SetFloat("_Metallic", 0.95f);
            mat.SetFloat("_Smoothness", 0.92f);
            mat.SetFloat("_IceMix", iceMix);
            mat.SetFloat("_ViewShift", 0.35f);
            mat.SetFloat("_Tiling", 2f);
            mat.SetFloat("_BandFrequency", 22f);
            mat.SetFloat("_FlowSpeed", 0.15f);
            mat.SetFloat("_EnvReflectionStrength", 0.7f);
            mat.SetFloat("_CrystalGlow", 0.85f);
            mat.SetColor("_EdgeColor", new Color(0.3f, 0.85f, 1f, 1f));
            mat.SetFloat("_EdgeRim", 0.45f);
            EditorUtility.SetDirty(mat);
        }

        public static void BuildScene()
        {
            BuildMaterials();
            var steelMat = AssetDatabase.LoadAssetAtPath<Material>(SteelMatPath);
            var iceMat = AssetDatabase.LoadAssetAtPath<Material>(IceMatPath);

            var scene = StageBuilderUtil.NewStageScene(
                new Color(0.16f, 0.19f, 0.26f),
                new Color(0.11f, 0.13f, 0.19f),
                new Color(0.05f, 0.06f, 0.09f),
                Color.black);

            StageBuilderUtil.CreateDirectionalLight("Key Light", new Color(1f, 0.96f, 0.9f), 1.5f,
                new Vector3(40f, -32f, 0f), LightShadows.Soft, 0.7f);
            StageBuilderUtil.CreateDirectionalLight("Rim Light", new Color(0.5f, 0.75f, 1f), 0.65f,
                new Vector3(22f, 150f, 0f), LightShadows.None);

            var groundMat = StageBuilderUtil.GetOrCreateLitMaterial("Assets/Materials/MetalIceGround.mat",
                "MetalIceGround", new Color(0.09f, 0.1f, 0.14f), 0.3f);
            var plinthMat = StageBuilderUtil.GetOrCreateLitMaterial("Assets/Materials/MetalIcePlinth.mat",
                "MetalIcePlinth", new Color(0.2f, 0.22f, 0.28f), 0.4f, 0.4f);

            var ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.name = "Ground";
            ground.transform.localScale = new Vector3(5f, 1f, 5f);
            ground.GetComponent<Renderer>().sharedMaterial = groundMat;

            var root = new GameObject("MetalIceRoot");
            var spinTargets = new System.Collections.Generic.List<Transform>();

            for (int side = 0; side < 2; side++)
            {
                float centerX = side == 0 ? -2.15f : 2.15f;
                var mat = side == 0 ? steelMat : iceMat;

                StageBuilderUtil.CreatePrimitive(PrimitiveType.Cube, side == 0 ? "SteelPedestal" : "IcePedestal", root.transform,
                    new Vector3(centerX, 0.16f, 0f), new Vector3(3.5f, 0.32f, 3.2f), Quaternion.identity, plinthMat);

                // 每组三件互不重叠的雕塑：左球、右环、后方倾斜胶囊，检验切线空间视角 UV 偏移在不同曲面上的效果
                var sphere = StageBuilderUtil.CreateMeshObject("SculptSphere" + side, root.transform,
                    MeshFactory.GetHighPolySphere(), new Vector3(centerX - 0.88f, 0.32f + 0.6f, 0.3f),
                    Vector3.one * 1.2f, Quaternion.identity, mat);
                var torus = StageBuilderUtil.CreateMeshObject("SculptTorus" + side, root.transform,
                    MeshFactory.GetTorus(), new Vector3(centerX + 0.88f, 0.32f + 0.8f, 0.15f),
                    Vector3.one * 1.15f, Quaternion.Euler(72f, 20f, 0f), mat);
                var capsule = StageBuilderUtil.CreatePrimitive(PrimitiveType.Capsule, "SculptCapsule" + side, root.transform,
                    new Vector3(centerX, 0.32f + 0.75f, -0.85f), new Vector3(0.62f, 0.72f, 0.62f),
                    Quaternion.Euler(0f, 0f, -16f), mat);

                spinTargets.Add(sphere.transform);
                spinTargets.Add(torus.transform);
                spinTargets.Add(capsule.transform);
            }

            var controller = root.AddComponent<MetalIceController>();
            controller.spinTargets = spinTargets.ToArray();
            controller.spinSpeed = 26f;

            // 下方说明标签
            var labelCanvasGo = new GameObject("LabelsCanvas", typeof(RectTransform), typeof(Canvas));
            labelCanvasGo.transform.SetParent(root.transform, false);
            var labelCanvas = labelCanvasGo.GetComponent<Canvas>();
            labelCanvas.renderMode = RenderMode.WorldSpace;
            var lrt = (RectTransform)labelCanvasGo.transform;
            lrt.sizeDelta = new Vector2(800f, 60f);
            lrt.localScale = new Vector3(0.01f, 0.01f, 1f);
            lrt.position = new Vector3(0f, 0.42f, -2.1f);

            CreateLabel(lrt, "SteelLabel", "左组：不锈钢（滑条可调冰晶化）", new Vector2(-210f, 0f));
            CreateLabel(lrt, "IceLabel", "右组：冰晶预设", new Vector2(210f, 0f));

            var panel = root.AddComponent<MaterialParameterPanel>();
            panel.targetMaterial = steelMat;
            panel.floatParameters = new[]
            {
                new MaterialParameterPanel.FloatParameter { displayName = "冰晶化比例", propertyName = "_IceMix", min = 0f, max = 1f, value = 0f },
                new MaterialParameterPanel.FloatParameter { displayName = "视角UV偏移强度", propertyName = "_ViewShift", min = -1f, max = 1f, value = 0.35f },
                new MaterialParameterPanel.FloatParameter { displayName = "UV平铺缩放", propertyName = "_Tiling", min = 0.5f, max = 10f, value = 2f },
                new MaterialParameterPanel.FloatParameter { displayName = "拉丝/晶纹密度", propertyName = "_BandFrequency", min = 4f, max = 60f, value = 22f },
                new MaterialParameterPanel.FloatParameter { displayName = "UV流动速度", propertyName = "_FlowSpeed", min = -3f, max = 3f, value = 0.15f },
                new MaterialParameterPanel.FloatParameter { displayName = "棚灯反射强度", propertyName = "_EnvReflectionStrength", min = 0f, max = 2f, value = 0.7f },
                new MaterialParameterPanel.FloatParameter { displayName = "冰晶棱线发光", propertyName = "_CrystalGlow", min = 0f, max = 3f, value = 0.85f },
                new MaterialParameterPanel.FloatParameter { displayName = "不锈钢金属度", propertyName = "_Metallic", min = 0f, max = 1f, value = 0.95f },
                new MaterialParameterPanel.FloatParameter { displayName = "不锈钢光滑度", propertyName = "_Smoothness", min = 0f, max = 1f, value = 0.92f }
            };
            panel.colorPropertyName = "_EdgeColor";
            panel.colorValue = new Color(0.3f, 0.85f, 1f, 1f);
            panel.showRuntimePanel = true;

            var cam = StageBuilderUtil.CreateCamera(new Vector3(0f, 1.25f, 0f), 14f, 8.4f, 44f,
                new Color(0.03f, 0.04f, 0.07f), 3f, 16f);
            labelCanvas.worldCamera = cam;

            StageBuilderUtil.CreateBloomVolume(VolumePath, 0.55f, 0.95f, 0.68f, new Color(0.8f, 0.95f, 1f));
            StageBuilderUtil.SaveAndRegister(scene, ScenePath);
        }

        private static void CreateLabel(RectTransform parent, string name, string content, Vector2 pos)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Text));
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = new Vector2(360f, 50f);
            var text = go.GetComponent<Text>();
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.text = content;
            text.fontSize = 24;
            text.fontStyle = FontStyle.Bold;
            text.alignment = TextAnchor.MiddleCenter;
            text.color = new Color(0.82f, 0.92f, 1f);
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.raycastTarget = false;
        }
    }
}
