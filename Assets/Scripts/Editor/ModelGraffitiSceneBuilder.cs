using UnityEditor;
using UnityEngine;
using ShaderGallery.Graffiti;
using ShaderGallery.ParameterPanel;

namespace ShaderGallery.EditorTools
{
    /// <summary>
    /// 一键构建模型涂鸦演示场景：CPU 画笔在可读写 Texture2D 上喷涂，经 UV 映射到带 MeshCollider 的环面雕塑上。
    /// 菜单：ShaderGallery/构建模型涂鸦场景
    /// </summary>
    public static class ModelGraffitiSceneBuilder
    {
        private const string ShaderPath = "Assets/Shaders/Graffiti.shader";
        private const string MaterialPath = "Assets/Materials/Graffiti.mat";
        private const string PaintTexPath = "Assets/Textures/GraffitiPaint.asset";
        private const string ScenePath = "Assets/Demo/Scenes/ModelGraffiti.unity";
        private const string VolumePath = "Assets/Settings/GraffitiVolumeProfile.asset";

        public static void BuildAll()
        {
            BuildMaterial();
            BuildScene();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[ModelGraffitiSceneBuilder] 模型涂鸦场景构建完成: " + ScenePath);
        }

        [MenuItem("ShaderGallery/构建模型涂鸦场景", false, 22)]
        public static void BuildAllFromMenu()
        {
            BuildAll();
            if (EditorUtility.DisplayDialog("完成", "模型涂鸦场景已生成，是否立即打开？", "打开", "稍后"))
            {
                UnityEditor.SceneManagement.EditorSceneManager.OpenScene(ScenePath);
            }
        }

        public static Material BuildMaterial()
        {
            var shader = StageBuilderUtil.LoadShader(ShaderPath);
            var mat = StageBuilderUtil.GetOrCreateMaterial(MaterialPath, "Graffiti", shader);
            mat.SetColor("_BaseColor", new Color(0.18f, 0.2f, 0.25f, 1f));
            mat.SetFloat("_Metallic", 0.15f);
            mat.SetFloat("_Smoothness", 0.3f);
            mat.SetFloat("_BrushSize", 0.042f);
            mat.SetFloat("_PaintGloss", 0.72f);
            mat.SetFloat("_EmissionBoost", 0.55f);
            mat.SetColor("_RimColor", new Color(0.5f, 0.75f, 1f, 1f));
            mat.SetFloat("_RimPower", 3f);
            mat.SetFloat("_RimIntensity", 0.35f);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        public static void BuildScene()
        {
            BuildMaterial();
            var material = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);

            var paintTex = ProceduralTextureFactory.EnsureMutableAssetTexture(
                PaintTexPath, 512, 512, new Color32(0, 0, 0, 0));
            material.SetTexture("_PaintTex", paintTex);
            EditorUtility.SetDirty(material);

            var scene = StageBuilderUtil.NewStageScene(
                new Color(0.12f, 0.14f, 0.22f),
                new Color(0.08f, 0.09f, 0.14f),
                new Color(0.04f, 0.04f, 0.06f),
                Color.black);

            StageBuilderUtil.CreateDirectionalLight("Key Light", new Color(1f, 0.95f, 0.9f), 1.45f,
                new Vector3(38f, -32f, 0f), LightShadows.Soft, 0.68f);
            StageBuilderUtil.CreateDirectionalLight("Fill Light", new Color(0.5f, 0.65f, 1f), 0.5f,
                new Vector3(20f, 145f, 0f), LightShadows.None);

            var groundMat = StageBuilderUtil.GetOrCreateLitMaterial("Assets/Materials/GraffitiGround.mat",
                "GraffitiGround", new Color(0.07f, 0.08f, 0.11f), 0.2f);
            var plinthMat = StageBuilderUtil.GetOrCreateLitMaterial("Assets/Materials/GraffitiPlinth.mat",
                "GraffitiPlinth", new Color(0.2f, 0.21f, 0.26f), 0.35f);

            var ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.name = "Ground";
            ground.transform.localScale = new Vector3(4.5f, 1f, 4.5f);
            ground.GetComponent<Renderer>().sharedMaterial = groundMat;

            // 彩色侧面射灯烘托涂鸦舞台气氛
            StageBuilderUtil.CreatePointLight("PinkRim", null, new Vector3(-3.2f, 2.2f, -1.2f), new Color(1f, 0.3f, 0.7f), 9f, 9f);
            StageBuilderUtil.CreatePointLight("CyanRim", null, new Vector3(3.2f, 2.2f, -1.2f), new Color(0.25f, 0.85f, 1f), 9f, 9f);

            var root = new GameObject("ModelGraffitiRoot");
            StageBuilderUtil.CreatePrimitive(PrimitiveType.Cylinder, "Pedestal", root.transform,
                new Vector3(0f, 0.15f, 0f), new Vector3(2.6f, 0.15f, 2.6f), Quaternion.identity, plinthMat);

            var torusMesh = MeshFactory.GetTorus();
            var torus = StageBuilderUtil.CreateMeshObject("GraffitiSculpture", root.transform, torusMesh,
                new Vector3(0f, 0.3f + 1.82f, 0f), Vector3.one * 2.6f, Quaternion.Euler(90f, 18f, 0f), material);

            // 挂 MeshCollider，保证 RaycastHit.textureCoord 返回精确 UV 供右键涂鸦使用
            var collider = torus.AddComponent<MeshCollider>();
            collider.sharedMesh = torusMesh;

            var controller = root.AddComponent<ModelGraffitiController>();
            controller.paintTexture = paintTex;
            controller.targetMaterial = material;
            controller.paintTarget = torus.GetComponent<Renderer>();
            controller.autoPaint = true;
            controller.patternSpeed = 1.1f;

            // 预先生成一段漂亮的彩虹涂鸦写进画布资产，让编辑态打开场景就已经有涂鸦作品可看
            controller.ApplyOfflinePaint(6.8f);
            EditorUtility.SetDirty(paintTex);

            var panel = root.AddComponent<MaterialParameterPanel>();
            panel.targetMaterial = material;
            panel.floatParameters = new[]
            {
                new MaterialParameterPanel.FloatParameter { displayName = "笔刷半径", propertyName = "_BrushSize", min = 0.01f, max = 0.15f, value = 0.042f },
                new MaterialParameterPanel.FloatParameter { displayName = "荧光涂鸦亮度", propertyName = "_EmissionBoost", min = 0f, max = 3f, value = 0.55f },
                new MaterialParameterPanel.FloatParameter { displayName = "漆面光滑度", propertyName = "_PaintGloss", min = 0f, max = 1f, value = 0.72f },
                new MaterialParameterPanel.FloatParameter { displayName = "基底光滑度", propertyName = "_Smoothness", min = 0f, max = 1f, value = 0.3f },
                new MaterialParameterPanel.FloatParameter { displayName = "基底金属度", propertyName = "_Metallic", min = 0f, max = 1f, value = 0.15f },
                new MaterialParameterPanel.FloatParameter { displayName = "边缘光强度", propertyName = "_RimIntensity", min = 0f, max = 2f, value = 0.35f }
            };
            panel.colorPropertyName = "_BaseColor";
            panel.colorValue = new Color(0.18f, 0.2f, 0.25f, 1f);
            panel.showRuntimePanel = true;

            StageBuilderUtil.CreateCamera(new Vector3(0f, 1.95f, 0f), 11f, 7.4f, 44f,
                new Color(0.02f, 0.03f, 0.05f), 3f, 14f);
            StageBuilderUtil.CreateBloomVolume(VolumePath, 0.6f, 0.95f, 0.68f, new Color(1f, 0.95f, 1f));
            StageBuilderUtil.SaveAndRegister(scene, ScenePath);
        }
    }
}
