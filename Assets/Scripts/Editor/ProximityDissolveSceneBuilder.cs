using System.IO;
using UnityEditor;
using UnityEngine;
using ShaderGallery.ParameterPanel;
using ShaderGallery.ProximityDissolve;

namespace ShaderGallery.EditorTools
{
    /// <summary>
    /// 一键构建局部溶解（物体靠近局部溶解）演示场景。
    /// 菜单：ShaderGallery/构建局部溶解场景
    /// </summary>
    public static class ProximityDissolveSceneBuilder
    {
        private const string ShaderPath = "Assets/Shaders/ProximityDissolve.shader";
        private const string MaterialPath = "Assets/Materials/ProximityDissolve.mat";
        private const string ScenePath = "Assets/Demo/Scenes/ProximityDissolve.unity";
        private const string VolumePath = "Assets/Settings/ProximityDissolveVolumeProfile.asset";

        private static readonly Color EdgeColor = new Color(0.1f, 0.72f, 1f, 1f);

        public static void BuildAll()
        {
            BuildMaterial();
            BuildScene();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[ProximityDissolveSceneBuilder] 局部溶解场景构建完成: " + ScenePath);
        }

        [MenuItem("ShaderGallery/构建局部溶解场景", false, 13)]
        public static void BuildAllFromMenu()
        {
            BuildAll();
            if (EditorUtility.DisplayDialog("完成", "局部溶解演示场景已生成，是否立即打开？", "打开", "稍后"))
            {
                UnityEditor.SceneManagement.EditorSceneManager.OpenScene(ScenePath);
            }
        }

        public static Material BuildMaterial()
        {
            var shader = StageBuilderUtil.LoadShader(ShaderPath);
            var mat = StageBuilderUtil.GetOrCreateMaterial(MaterialPath, "ProximityDissolve", shader);

            mat.SetColor("_BaseColor", new Color(0.42f, 0.6f, 0.82f, 1f));
            mat.SetFloat("_Metallic", 0.35f);
            mat.SetFloat("_Smoothness", 0.55f);
            mat.SetFloat("_DissolveThreshold", 0.95f);
            mat.SetFloat("_InfluenceRadius", 1.25f);
            mat.SetVector("_DissolveCenter", new Vector4(0f, 1.6f, 0.85f, 0f));
            mat.SetFloat("_NoiseScale", 3.2f);
            mat.SetFloat("_NoiseStrength", 0.85f);
            mat.SetFloat("_ScrollSpeed", 0.45f);
            mat.SetColor("_EdgeColor", EdgeColor);
            mat.SetFloat("_EdgeWidth", 0.05f);
            mat.SetFloat("_EdgeIntensity", 5.5f);

            EditorUtility.SetDirty(mat);
            return mat;
        }

        public static void BuildScene()
        {
            var material = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
            if (material == null) material = BuildMaterial();

            var scene = StageBuilderUtil.NewStageScene(
                new Color(0.12f, 0.16f, 0.24f),
                new Color(0.08f, 0.1f, 0.15f),
                new Color(0.03f, 0.04f, 0.06f),
                Color.black);

            StageBuilderUtil.CreateDirectionalLight("Key Light", new Color(1f, 0.96f, 0.9f), 1.5f,
                new Vector3(42f, -35f, 0f), LightShadows.Soft, 0.7f);
            StageBuilderUtil.CreateDirectionalLight("Fill Light", new Color(0.45f, 0.65f, 1f), 0.55f,
                new Vector3(20f, 145f, 0f), LightShadows.None);

            var groundMat = StageBuilderUtil.GetOrCreateLitMaterial("Assets/Materials/ProximityGround.mat",
                "ProximityGround", new Color(0.07f, 0.08f, 0.11f), 0.2f);
            var plinthMat = StageBuilderUtil.GetOrCreateLitMaterial("Assets/Materials/ProximityPlinth.mat",
                "ProximityPlinth", new Color(0.18f, 0.2f, 0.26f), 0.3f);
            var coreMat = StageBuilderUtil.GetOrCreateLitMaterial("Assets/Materials/ProximityCore.mat",
                "ProximityCore", new Color(0.1f, 0.8f, 1f), 0.8f, 0f, new Color(0.15f, 2.2f, 3.5f));

            var ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.name = "Ground";
            ground.transform.position = Vector3.zero;
            ground.transform.localScale = new Vector3(4.5f, 1f, 4.5f);
            ground.GetComponent<Renderer>().sharedMaterial = groundMat;

            // ---- 三个共用同一材质的受侵蚀主体：绕进核心影响范围的位置就会被局部蚀穿 ----
            var root = new GameObject("ProximityDissolveRoot");
            var subjects = new GameObject("Subjects");
            subjects.transform.SetParent(root.transform, false);

            Vector3[] bases =
            {
                new Vector3(-2.1f, 0f, 0.2f),
                new Vector3(0f, 0f, -0.1f),
                new Vector3(2.1f, 0f, 0.2f)
            };
            foreach (var b in bases)
            {
                StageBuilderUtil.CreatePrimitive(PrimitiveType.Cylinder, "Plinth", subjects.transform,
                    b + new Vector3(0f, 0.11f, 0f), new Vector3(1.5f, 0.11f, 1.5f), Quaternion.identity, plinthMat);
            }

            var torus = StageBuilderUtil.CreateMeshObject("Torus", subjects.transform, MeshFactory.GetTorus(),
                new Vector3(-2.1f, 1.32f, 0.2f), Vector3.one * 1.55f, Quaternion.Euler(88f, 0f, 10f), material);

            var sphere = StageBuilderUtil.CreateMeshObject("Sphere", subjects.transform, MeshFactory.GetHighPolySphere(),
                new Vector3(0f, 1.1f, -0.1f), Vector3.one * 1.72f, Quaternion.identity, material);

            var capsule = StageBuilderUtil.CreatePrimitive(PrimitiveType.Capsule, "Capsule", subjects.transform,
                new Vector3(2.1f, 1.25f, 0.2f), new Vector3(1.15f, 1.03f, 1.15f), Quaternion.Euler(0f, -20f, -8f), material);

            // ---- 可见的侵蚀核心小球 + 随身点光 ----
            var coreOrb = StageBuilderUtil.CreateMeshObject("ErosionCore", null, MeshFactory.GetHighPolySphere(),
                Vector3.zero, Vector3.one * 0.34f, Quaternion.identity, coreMat);
            var coreLight = StageBuilderUtil.CreatePointLight("CoreLight", coreOrb.transform, Vector3.zero,
                new Color(0.35f, 0.88f, 1f), 10f, 7f);

            // ---- 控制器与调参面板 ----
            var controller = root.AddComponent<ProximityDissolveController>();
            controller.targetMaterial = material;
            controller.sourceOrb = coreOrb.transform;
            controller.coreLight = coreLight;
            controller.autoMove = true;
            controller.orbitSpeed = 0.62f;
            controller.orbitCenter = new Vector3(0f, 1.25f, 0f);
            controller.orbitAmplitude = new Vector3(2.45f, 0.75f, 0.85f);

            Vector3 startPos = controller.EvaluateOrbitPosition(0f);
            coreOrb.transform.position = startPos;
            material.SetVector("_DissolveCenter", new Vector4(startPos.x, startPos.y, startPos.z, 0f));

            var panel = root.AddComponent<MaterialParameterPanel>();
            panel.targetMaterial = material;
            panel.floatParameters = new[]
            {
                new MaterialParameterPanel.FloatParameter { displayName = "侵蚀强度", propertyName = "_DissolveThreshold", min = 0f, max = 2f, value = 0.95f },
                new MaterialParameterPanel.FloatParameter { displayName = "基础影响半径", propertyName = "_InfluenceRadius", min = 0.2f, max = 4f, value = 1.25f },
                new MaterialParameterPanel.FloatParameter { displayName = "噪声缩放", propertyName = "_NoiseScale", min = 0.5f, max = 20f, value = 3.2f },
                new MaterialParameterPanel.FloatParameter { displayName = "噪声扭曲强度", propertyName = "_NoiseStrength", min = 0f, max = 1.5f, value = 0.85f },
                new MaterialParameterPanel.FloatParameter { displayName = "噪声流动速度", propertyName = "_ScrollSpeed", min = -3f, max = 3f, value = 0.45f },
                new MaterialParameterPanel.FloatParameter { displayName = "边缘宽度", propertyName = "_EdgeWidth", min = 0.005f, max = 0.3f, value = 0.05f },
                new MaterialParameterPanel.FloatParameter { displayName = "边缘亮度", propertyName = "_EdgeIntensity", min = 0f, max = 20f, value = 5.5f },
                new MaterialParameterPanel.FloatParameter { displayName = "金属度", propertyName = "_Metallic", min = 0f, max = 1f, value = 0.35f },
                new MaterialParameterPanel.FloatParameter { displayName = "光滑度", propertyName = "_Smoothness", min = 0f, max = 1f, value = 0.55f }
            };
            panel.colorPropertyName = "_EdgeColor";
            panel.colorValue = EdgeColor;
            panel.showRuntimePanel = true;

            StageBuilderUtil.CreateCamera(new Vector3(0f, 1.3f, 0f), 11f, 7.4f, 42f,
                new Color(0.02f, 0.03f, 0.055f), 3.5f, 14f);
            StageBuilderUtil.CreateBloomVolume(VolumePath, 0.85f, 0.92f, 0.72f, new Color(0.75f, 0.95f, 1f));

            StageBuilderUtil.SaveAndRegister(scene, ScenePath);
        }
    }
}
