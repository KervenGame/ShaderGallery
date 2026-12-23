using UnityEditor;
using UnityEngine;
using ShaderGallery.FlagWave;
using ShaderGallery.ParameterPanel;

namespace ShaderGallery.EditorTools
{
    /// <summary>
    /// 一键构建红旗飘飘场景：UV.x 旗根固定权重的顶点位移布料波 + 五角金星徽章 +
    /// 位移同步的 ShadowCaster 动态旗影投射到后方墙面与地面。
    /// 菜单：ShaderGallery/构建红旗飘飘场景
    /// </summary>
    public static class FlagWaveSceneBuilder
    {
        private const string ShaderPath = "Assets/Shaders/FlagWave.shader";
        private const string MaterialPath = "Assets/Materials/FlagWave.mat";
        private const string ScenePath = "Assets/Demo/Scenes/FlagWave.unity";
        private const string VolumePath = "Assets/Settings/FlagWaveVolumeProfile.asset";

        public static void BuildAll()
        {
            BuildMaterial();
            BuildScene();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[FlagWaveSceneBuilder] 红旗飘飘场景构建完成: " + ScenePath);
        }

        [MenuItem("ShaderGallery/构建红旗飘飘场景", false, 30)]
        public static void BuildAllFromMenu()
        {
            BuildAll();
            if (EditorUtility.DisplayDialog("完成", "红旗飘飘场景已生成，是否立即打开？", "打开", "稍后"))
            {
                UnityEditor.SceneManagement.EditorSceneManager.OpenScene(ScenePath);
            }
        }

        public static Material BuildMaterial()
        {
            var shader = StageBuilderUtil.LoadShader(ShaderPath);
            var mat = StageBuilderUtil.GetOrCreateMaterial(MaterialPath, "FlagWave", shader);
            mat.SetColor("_BaseColor", new Color(0.82f, 0.09f, 0.07f, 1f));
            mat.SetColor("_EmblemColor", new Color(1f, 0.78f, 0.2f, 1f));
            mat.SetFloat("_Smoothness", 0.28f);
            mat.SetFloat("_WaveAmplitude", 0.3f);
            mat.SetFloat("_WaveFrequency", 4.5f);
            mat.SetFloat("_WindSpeed", 2.4f);
            mat.SetFloat("_NoiseScale", 3f);
            mat.SetFloat("_NoiseStrength", 0.35f);
            mat.SetFloat("_RootPinPower", 1.2f);
            mat.SetFloat("_EmblemRadius", 0.16f);
            mat.SetVector("_MeshSize", new Vector4(2.4f, 1.5f, 0f, 0f));
            EditorUtility.SetDirty(mat);
            return mat;
        }

        public static void BuildScene()
        {
            var material = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
            if (material == null) material = BuildMaterial();

            var scene = StageBuilderUtil.NewStageScene(
                new Color(0.38f, 0.48f, 0.66f),
                new Color(0.26f, 0.32f, 0.44f),
                new Color(0.14f, 0.16f, 0.22f),
                Color.black);

            // 主光从前方斜射向墙体：把随风飘动的旗影清晰投在后方浅色石墙上
            StageBuilderUtil.CreateDirectionalLight("Key Light", new Color(1f, 0.95f, 0.86f), 1.85f,
                new Vector3(30f, 25f, 0f), LightShadows.Soft, 0.78f);
            StageBuilderUtil.CreateDirectionalLight("Fill Light", new Color(0.6f, 0.72f, 1f), 0.5f,
                new Vector3(28f, -20f, 0f), LightShadows.None);

            var groundMat = StageBuilderUtil.GetOrCreateLitMaterial("Assets/Materials/FlagGround.mat",
                "FlagGround", new Color(0.24f, 0.25f, 0.28f), 0.2f);
            var wallMat = StageBuilderUtil.GetOrCreateLitMaterial("Assets/Materials/FlagWall.mat",
                "FlagWall", new Color(0.68f, 0.65f, 0.6f), 0.18f);
            var poleMat = StageBuilderUtil.GetOrCreateLitMaterial("Assets/Materials/FlagPole.mat",
                "FlagPole", new Color(0.72f, 0.74f, 0.8f), 0.8f, 0.85f);
            var goldMat = StageBuilderUtil.GetOrCreateLitMaterial("Assets/Materials/FlagFinial.mat",
                "FlagFinial", new Color(1f, 0.78f, 0.2f), 0.75f, 0.85f);

            var ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.name = "Ground";
            ground.transform.localScale = new Vector3(5f, 1f, 5f);
            ground.GetComponent<Renderer>().sharedMaterial = groundMat;

            // 后方承接旗影的浅色石墙
            var wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
            wall.name = "ShadowWall";
            wall.transform.position = new Vector3(0f, 2.3f, 2.4f);
            wall.transform.localScale = new Vector3(8f, 4.6f, 0.24f);
            wall.GetComponent<Renderer>().sharedMaterial = wallMat;

            var root = new GameObject("FlagWaveRoot");
            // 石质旗座
            StageBuilderUtil.CreatePrimitive(PrimitiveType.Cube, "StoneBase", root.transform,
                new Vector3(-1.5f, 0.2f, 0f), new Vector3(1.1f, 0.4f, 1.1f), Quaternion.identity, wallMat);

            // FlagPoleRoot 的枢轴放在旗杆中轴线上，方便做迎风微转向
            var poleRoot = new GameObject("FlagPoleRoot");
            poleRoot.transform.SetParent(root.transform, false);
            poleRoot.transform.position = new Vector3(-1.5f, 0f, 0f);

            StageBuilderUtil.CreatePrimitive(PrimitiveType.Cylinder, "Pole", poleRoot.transform,
                new Vector3(0f, 2.35f, 0f), new Vector3(0.09f, 1.95f, 0.09f), Quaternion.identity, poleMat);
            StageBuilderUtil.CreateMeshObject("Finial", poleRoot.transform, MeshFactory.GetHighPolySphere(),
                new Vector3(0f, 4.33f, 0f), Vector3.one * 0.22f, Quaternion.identity, goldMat);

            // 旗面：本地 x ∈ [0, 2.4]、y ∈ [0, 1.5]，左边缘 UV.x=0 紧贴旗杆
            var flagMesh = MeshFactory.GetFlagMesh(2.4f, 1.5f, 80, 48);
            StageBuilderUtil.CreateMeshObject("RedFlag", poleRoot.transform, flagMesh,
                new Vector3(0.055f, 2.55f, 0f), Vector3.one, Quaternion.identity, material);

            var controller = root.AddComponent<FlagWaveController>();
            controller.flagPoleRoot = poleRoot.transform;
            controller.swayAngle = 7f;
            controller.swaySpeed = 0.7f;

            var panel = root.AddComponent<MaterialParameterPanel>();
            panel.targetMaterial = material;
            panel.floatParameters = new[]
            {
                new MaterialParameterPanel.FloatParameter { displayName = "波浪幅度", propertyName = "_WaveAmplitude", min = 0f, max = 0.5f, value = 0.3f },
                new MaterialParameterPanel.FloatParameter { displayName = "波浪频率", propertyName = "_WaveFrequency", min = 1f, max = 15f, value = 4.5f },
                new MaterialParameterPanel.FloatParameter { displayName = "风速", propertyName = "_WindSpeed", min = 0f, max = 8f, value = 2.4f },
                new MaterialParameterPanel.FloatParameter { displayName = "噪声缩放", propertyName = "_NoiseScale", min = 0.5f, max = 12f, value = 3f },
                new MaterialParameterPanel.FloatParameter { displayName = "噪声扰动", propertyName = "_NoiseStrength", min = 0f, max = 1f, value = 0.35f },
                new MaterialParameterPanel.FloatParameter { displayName = "旗根固定指数", propertyName = "_RootPinPower", min = 0.5f, max = 3f, value = 1.2f },
                new MaterialParameterPanel.FloatParameter { displayName = "布料光滑度", propertyName = "_Smoothness", min = 0f, max = 1f, value = 0.28f },
                new MaterialParameterPanel.FloatParameter { displayName = "徽章半径", propertyName = "_EmblemRadius", min = 0.06f, max = 0.35f, value = 0.16f }
            };
            panel.colorPropertyName = "_BaseColor";
            panel.colorValue = new Color(0.82f, 0.09f, 0.07f, 1f);
            panel.showRuntimePanel = true;

            StageBuilderUtil.CreateCamera(new Vector3(-0.35f, 2.4f, 0f), 8f, 6.6f, 44f,
                new Color(0.36f, 0.46f, 0.64f), 3f, 14f);
            StageBuilderUtil.CreateBloomVolume(VolumePath, 0.35f, 1.05f, 0.6f, Color.white);
            StageBuilderUtil.SaveAndRegister(scene, ScenePath);
        }
    }
}
