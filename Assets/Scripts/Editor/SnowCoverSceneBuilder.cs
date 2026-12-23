using UnityEditor;
using UnityEngine;
using ShaderGallery.ParameterPanel;
using ShaderGallery.SnowCover;

namespace ShaderGallery.EditorTools
{
    /// <summary>
    /// 一键构建积雪覆盖演示场景（N·Up 法线朝向阈值 + 噪声侵蚀雪线）。
    /// 菜单：ShaderGallery/构建积雪覆盖场景
    /// </summary>
    public static class SnowCoverSceneBuilder
    {
        private const string ShaderPath = "Assets/Shaders/SnowCover.shader";
        private const string MaterialPath = "Assets/Materials/SnowCover.mat";
        private const string ScenePath = "Assets/Demo/Scenes/SnowCover.unity";
        private const string VolumePath = "Assets/Settings/SnowCoverVolumeProfile.asset";

        public static void BuildAll()
        {
            BuildMaterial();
            BuildScene();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[SnowCoverSceneBuilder] 积雪覆盖场景构建完成: " + ScenePath);
        }

        [MenuItem("ShaderGallery/构建积雪覆盖场景", false, 15)]
        public static void BuildAllFromMenu()
        {
            BuildAll();
            if (EditorUtility.DisplayDialog("完成", "积雪覆盖演示场景已生成，是否立即打开？", "打开", "稍后"))
            {
                UnityEditor.SceneManagement.EditorSceneManager.OpenScene(ScenePath);
            }
        }

        public static Material BuildMaterial()
        {
            var shader = StageBuilderUtil.LoadShader(ShaderPath);
            var mat = StageBuilderUtil.GetOrCreateMaterial(MaterialPath, "SnowCover", shader);

            mat.SetColor("_BaseColor", new Color(0.22f, 0.23f, 0.27f, 1f));
            mat.SetFloat("_Metallic", 0.06f);
            mat.SetFloat("_Smoothness", 0.3f);
            mat.SetFloat("_Progress", 0.58f);
            mat.SetFloat("_NoiseScale", 4.5f);
            mat.SetFloat("_NoiseWeight", 0.36f);
            mat.SetFloat("_SnowNormalMin", 0.18f);
            mat.SetFloat("_EdgeSoftness", 0.055f);
            mat.SetColor("_SnowColor", new Color(0.93f, 0.96f, 1f, 1f));
            mat.SetFloat("_SnowSmoothness", 0.16f);
            mat.SetFloat("_SparkleIntensity", 0.85f);
            mat.SetColor("_RimColor", new Color(0.62f, 0.82f, 1f, 1f));
            mat.SetFloat("_RimPower", 3.5f);
            mat.SetFloat("_RimIntensity", 0.2f);

            EditorUtility.SetDirty(mat);
            return mat;
        }

        public static void BuildScene()
        {
            var material = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
            if (material == null) material = BuildMaterial();

            var scene = StageBuilderUtil.NewStageScene(
                new Color(0.38f, 0.47f, 0.64f),
                new Color(0.24f, 0.31f, 0.44f),
                new Color(0.13f, 0.17f, 0.24f),
                new Color(0.30f, 0.38f, 0.52f));

            // 冬日低空暖阳 + 冷色天光补光 + 薄雾
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = new Color(0.32f, 0.4f, 0.54f);
            RenderSettings.fogDensity = 0.02f;

            StageBuilderUtil.CreateDirectionalLight("Key Light", new Color(1f, 0.93f, 0.84f), 1.75f,
                new Vector3(32f, -38f, 0f), LightShadows.Soft, 0.7f);
            StageBuilderUtil.CreateDirectionalLight("Sky Fill", new Color(0.55f, 0.72f, 1f), 0.5f,
                new Vector3(22f, 150f, 0f), LightShadows.None);

            var root = new GameObject("SnowCoverRoot");

            // 地面与所有道具共享同一材质：平顶与地面一起积雪，竖直侧壁保持玄武岩底色
            var ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.name = "Ground";
            ground.transform.SetParent(root.transform, false);
            ground.transform.localScale = new Vector3(5f, 1f, 5f);
            ground.GetComponent<Renderer>().sharedMaterial = material;

            var props = new GameObject("Props");
            props.transform.SetParent(root.transform, false);

            // 石门框：平顶盖厚雪、竖直柱身不积雪，对比最直观
            StageBuilderUtil.CreatePrimitive(PrimitiveType.Cube, "PillarLeft", props.transform,
                new Vector3(-1.05f, 0.95f, 0.3f), new Vector3(0.68f, 1.9f, 0.68f), Quaternion.identity, material);
            StageBuilderUtil.CreatePrimitive(PrimitiveType.Cube, "PillarRight", props.transform,
                new Vector3(1.05f, 0.95f, 0.3f), new Vector3(0.68f, 1.9f, 0.68f), Quaternion.identity, material);
            StageBuilderUtil.CreatePrimitive(PrimitiveType.Cube, "Lintel", props.transform,
                new Vector3(0f, 2.15f, 0.3f), new Vector3(2.95f, 0.5f, 0.95f), Quaternion.Euler(0f, -8f, 0f), material);

            // 圆润石块：顶部半球积雪，赤道以下露黑岩
            var sphereMesh = MeshFactory.GetHighPolySphere();
            StageBuilderUtil.CreateMeshObject("BoulderLeft", props.transform, sphereMesh,
                new Vector3(-2.85f, 0.62f, 0.5f), Vector3.one * 1.35f, Quaternion.identity, material);
            StageBuilderUtil.CreateMeshObject("BoulderRight", props.transform, sphereMesh,
                new Vector3(2.75f, 0.5f, 0.85f), Vector3.one * 1.1f, Quaternion.Euler(0f, 35f, 0f), material);

            // 倾斜圆柱与斜靠圆环：展示 N·Up 连续变化下的雪线走向
            StageBuilderUtil.CreatePrimitive(PrimitiveType.Cylinder, "TiltedLog", props.transform,
                new Vector3(-2.35f, 0.85f, -1.15f), new Vector3(0.72f, 1.25f, 0.72f),
                Quaternion.Euler(24f, 15f, 38f), material);
            StageBuilderUtil.CreateMeshObject("LeaningTorus", props.transform, MeshFactory.GetTorus(),
                new Vector3(2.5f, 0.95f, -1.05f), Vector3.one * 1.8f,
                Quaternion.Euler(68f, -20f, 12f), material);

            StageBuilderUtil.CreatePrimitive(PrimitiveType.Cube, "SmallCubeA", props.transform,
                new Vector3(0.85f, 0.28f, -1.55f), Vector3.one * 0.56f, Quaternion.Euler(0f, 28f, 16f), material);
            StageBuilderUtil.CreatePrimitive(PrimitiveType.Cube, "SmallCubeB", props.transform,
                new Vector3(1.5f, 0.23f, -1.75f), Vector3.one * 0.46f, Quaternion.Euler(0f, -18f, 0f), material);

            var controller = root.AddComponent<SnowCoverController>();
            controller.targetMaterial = material;
            controller.speed = 0.2f;
            controller.holdTime = 1.2f;
            controller.pingPong = true;
            controller.autoPlay = true;
            controller.initialProgress = 0.58f;
            controller.triggerKey = KeyCode.Space;

            var panel = root.AddComponent<MaterialParameterPanel>();
            panel.targetMaterial = material;
            panel.floatParameters = new[]
            {
                new MaterialParameterPanel.FloatParameter { displayName = "积雪进度", propertyName = "_Progress", min = 0f, max = 1f, value = 0.58f },
                new MaterialParameterPanel.FloatParameter { displayName = "噪声缩放", propertyName = "_NoiseScale", min = 0.5f, max = 20f, value = 4.5f },
                new MaterialParameterPanel.FloatParameter { displayName = "噪声权重", propertyName = "_NoiseWeight", min = 0f, max = 0.65f, value = 0.36f },
                new MaterialParameterPanel.FloatParameter { displayName = "最小朝上分量", propertyName = "_SnowNormalMin", min = -0.2f, max = 0.7f, value = 0.18f },
                new MaterialParameterPanel.FloatParameter { displayName = "雪线柔和度", propertyName = "_EdgeSoftness", min = 0.005f, max = 0.25f, value = 0.055f },
                new MaterialParameterPanel.FloatParameter { displayName = "雪光滑度", propertyName = "_SnowSmoothness", min = 0f, max = 1f, value = 0.16f },
                new MaterialParameterPanel.FloatParameter { displayName = "雪面闪点", propertyName = "_SparkleIntensity", min = 0f, max = 3f, value = 0.85f },
                new MaterialParameterPanel.FloatParameter { displayName = "雪棱冷光", propertyName = "_RimIntensity", min = 0f, max = 2f, value = 0.2f },
                new MaterialParameterPanel.FloatParameter { displayName = "基底光滑度", propertyName = "_Smoothness", min = 0f, max = 1f, value = 0.3f }
            };
            panel.colorPropertyName = "_SnowColor";
            panel.colorValue = new Color(0.93f, 0.96f, 1f, 1f);
            panel.showRuntimePanel = true;

            StageBuilderUtil.CreateCamera(new Vector3(0f, 1.15f, 0.15f), 15f, 8.2f, 42f,
                new Color(0.30f, 0.38f, 0.52f), 3.5f, 16f);
            StageBuilderUtil.CreateBloomVolume(VolumePath, 0.45f, 1.0f, 0.65f, Color.white);

            StageBuilderUtil.SaveAndRegister(scene, ScenePath);
        }
    }
}
