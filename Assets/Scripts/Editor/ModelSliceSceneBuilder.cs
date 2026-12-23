using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using ShaderGallery.ModelSlice;
using ShaderGallery.ParameterPanel;

namespace ShaderGallery.EditorTools
{
    /// <summary>
    /// 一键构建模型裁切演示场景（Position 平面方程裁切 + 激光切缘 + 截面网格）。
    /// 菜单：ShaderGallery/构建模型裁切场景
    /// </summary>
    public static class ModelSliceSceneBuilder
    {
        private const string ShaderPath = "Assets/Shaders/ModelSlice.shader";
        private const string MaterialPath = "Assets/Materials/ModelSlice.mat";
        private const string ScenePath = "Assets/Demo/Scenes/ModelSlice.unity";
        private const string VolumePath = "Assets/Settings/ModelSliceVolumeProfile.asset";

        private static readonly Color EdgeColor = new Color(0.25f, 0.9f, 1f, 1f);

        public static void BuildAll()
        {
            BuildMaterial();
            BuildScene();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[ModelSliceSceneBuilder] 模型裁切场景构建完成: " + ScenePath);
        }

        [MenuItem("ShaderGallery/构建模型裁切场景", false, 14)]
        public static void BuildAllFromMenu()
        {
            BuildAll();
            if (EditorUtility.DisplayDialog("完成", "模型裁切演示场景已生成，是否立即打开？", "打开", "稍后"))
            {
                UnityEditor.SceneManagement.EditorSceneManager.OpenScene(ScenePath);
            }
        }

        public static Material BuildMaterial()
        {
            var shader = StageBuilderUtil.LoadShader(ShaderPath);
            var mat = StageBuilderUtil.GetOrCreateMaterial(MaterialPath, "ModelSlice", shader);

            mat.SetColor("_BaseColor", new Color(0.45f, 0.62f, 0.8f, 1f));
            mat.SetFloat("_Metallic", 0.6f);
            mat.SetFloat("_Smoothness", 0.55f);
            mat.SetFloat("_SliceProgress", 0.38f);
            mat.SetFloat("_SliceTilt", 14f);
            mat.SetFloat("_SliceYaw", 200f);
            mat.SetVector("_SliceOrigin", new Vector4(0f, 1.2f, 0f, 0f));
            mat.SetFloat("_SliceMin", -2f);
            mat.SetFloat("_SliceMax", 2f);
            mat.SetColor("_EdgeColor", EdgeColor);
            mat.SetFloat("_EdgeWidth", 0.02f);
            mat.SetFloat("_EdgeIntensity", 7f);
            mat.SetFloat("_GridScale", 8f);

            EditorUtility.SetDirty(mat);
            return mat;
        }

        public static void BuildScene()
        {
            var material = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
            if (material == null) material = BuildMaterial();

            var scene = StageBuilderUtil.NewStageScene(
                new Color(0.12f, 0.15f, 0.22f),
                new Color(0.08f, 0.1f, 0.14f),
                new Color(0.03f, 0.04f, 0.05f),
                Color.black);

            StageBuilderUtil.CreateDirectionalLight("Key Light", new Color(1f, 0.96f, 0.9f), 1.6f,
                new Vector3(40f, -32f, 0f), LightShadows.Soft, 0.7f);
            StageBuilderUtil.CreateDirectionalLight("Fill Light", new Color(0.45f, 0.65f, 1f), 0.6f,
                new Vector3(18f, 145f, 0f), LightShadows.None);

            var groundMat = StageBuilderUtil.GetOrCreateLitMaterial("Assets/Materials/SliceGround.mat",
                "SliceGround", new Color(0.07f, 0.08f, 0.11f), 0.2f);
            var plinthMat = StageBuilderUtil.GetOrCreateLitMaterial("Assets/Materials/SlicePlinth.mat",
                "SlicePlinth", new Color(0.18f, 0.2f, 0.26f), 0.3f);

            var ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.name = "Ground";
            ground.transform.position = Vector3.zero;
            ground.transform.localScale = new Vector3(4.5f, 1f, 4.5f);
            ground.GetComponent<Renderer>().sharedMaterial = groundMat;

            var root = new GameObject("ModelSliceRoot");
            var subjects = new GameObject("Subjects");
            subjects.transform.SetParent(root.transform, false);

            Vector3[] plinths =
            {
                new Vector3(-1.95f, 0.13f, 0f),
                new Vector3(0f, 0.13f, 0f),
                new Vector3(1.95f, 0.13f, 0f)
            };
            foreach (var p in plinths)
            {
                StageBuilderUtil.CreatePrimitive(PrimitiveType.Cube, "Plinth", subjects.transform,
                    p, new Vector3(1.75f, 0.26f, 1.75f), Quaternion.identity, plinthMat);
            }

            // 三个共享材质的物体由同一把切刀裁开（0.26 为底座顶面高度）
            var cube = StageBuilderUtil.CreatePrimitive(PrimitiveType.Cube, "Cube", subjects.transform,
                new Vector3(-1.95f, 0.26f + 0.625f, 0f), Vector3.one * 1.25f, Quaternion.Euler(0f, 22f, 0f), material);

            var capsule = StageBuilderUtil.CreatePrimitive(PrimitiveType.Capsule, "Capsule", subjects.transform,
                new Vector3(0f, 0.26f + 1.05f, 0f), new Vector3(1.15f, 1.05f, 1.15f), Quaternion.identity, material);

            var torus = StageBuilderUtil.CreateMeshObject("Torus", subjects.transform, MeshFactory.GetTorus(),
                new Vector3(1.95f, 0.26f + 1.15f, 0f), Vector3.one * 1.65f, Quaternion.Euler(78f, 15f, 0f), material);

            // ---- 激光切面指示器：半透明发光面片 + 四条发光边框，随控制器同步平面 ----
            var planeVisual = new GameObject("SlicePlaneVisual");
            var sheetMat = StageBuilderUtil.GetOrCreateAdditiveMaterial("Assets/Materials/ModelSlicePlane.mat",
                "ModelSlicePlane", new Color(0.25f, 0.85f, 1f, 0.08f));
            var frameMat = StageBuilderUtil.GetOrCreateLitMaterial("Assets/Materials/ModelSliceFrame.mat",
                "ModelSliceFrame", new Color(0.3f, 0.9f, 1f), 0.8f, 0f, new Color(0.2f, 2.0f, 2.8f));

            // 默认只显示发光边框（避免半透明面片盖住断面网格），Sheet 在层级中保留可手动开启
            var sheet = StageBuilderUtil.CreateQuad("Sheet", planeVisual.transform, Vector3.zero, Vector3.one, sheetMat);
            sheet.SetActive(false);
            StageBuilderUtil.CreatePrimitive(PrimitiveType.Cube, "EdgeTop", planeVisual.transform,
                new Vector3(0f, 0.5f, 0f), new Vector3(1.004f, 0.008f, 0.005f), Quaternion.identity, frameMat);
            StageBuilderUtil.CreatePrimitive(PrimitiveType.Cube, "EdgeBottom", planeVisual.transform,
                new Vector3(0f, -0.5f, 0f), new Vector3(1.004f, 0.008f, 0.005f), Quaternion.identity, frameMat);
            StageBuilderUtil.CreatePrimitive(PrimitiveType.Cube, "EdgeLeft", planeVisual.transform,
                new Vector3(-0.5f, 0f, 0f), new Vector3(0.008f, 1.004f, 0.005f), Quaternion.identity, frameMat);
            StageBuilderUtil.CreatePrimitive(PrimitiveType.Cube, "EdgeRight", planeVisual.transform,
                new Vector3(0.5f, 0f, 0f), new Vector3(0.008f, 1.004f, 0.005f), Quaternion.identity, frameMat);

            foreach (var r in planeVisual.GetComponentsInChildren<Renderer>())
            {
                r.shadowCastingMode = ShadowCastingMode.Off;
                r.receiveShadows = false;
            }

            var controller = root.AddComponent<ModelSliceController>();
            controller.targetMaterial = material;
            controller.targetRenderers = new[]
            {
                cube.GetComponent<Renderer>(),
                capsule.GetComponent<Renderer>(),
                torus.GetComponent<Renderer>()
            };
            controller.planeVisual = planeVisual.transform;
            controller.speed = 0.25f;
            controller.holdTime = 0.8f;
            controller.pingPong = true;
            controller.autoPlay = true;
            controller.initialProgress = 0.38f;
            controller.triggerKey = KeyCode.Space;

            controller.ApplyPlane();

            var panel = root.AddComponent<MaterialParameterPanel>();
            panel.targetMaterial = material;
            panel.floatParameters = new[]
            {
                new MaterialParameterPanel.FloatParameter { displayName = "裁切进度", propertyName = "_SliceProgress", min = 0f, max = 1f, value = 0.38f },
                new MaterialParameterPanel.FloatParameter { displayName = "切面倾斜角", propertyName = "_SliceTilt", min = 0f, max = 65f, value = 14f },
                new MaterialParameterPanel.FloatParameter { displayName = "切面方位角", propertyName = "_SliceYaw", min = 0f, max = 360f, value = 200f },
                new MaterialParameterPanel.FloatParameter { displayName = "切缘宽度", propertyName = "_EdgeWidth", min = 0.002f, max = 0.12f, value = 0.02f },
                new MaterialParameterPanel.FloatParameter { displayName = "切缘亮度", propertyName = "_EdgeIntensity", min = 0f, max = 20f, value = 7f },
                new MaterialParameterPanel.FloatParameter { displayName = "截面网格密度", propertyName = "_GridScale", min = 1f, max = 40f, value = 8f },
                new MaterialParameterPanel.FloatParameter { displayName = "金属度", propertyName = "_Metallic", min = 0f, max = 1f, value = 0.6f },
                new MaterialParameterPanel.FloatParameter { displayName = "光滑度", propertyName = "_Smoothness", min = 0f, max = 1f, value = 0.55f }
            };
            panel.colorPropertyName = "_EdgeColor";
            panel.colorValue = EdgeColor;
            panel.showRuntimePanel = true;

            StageBuilderUtil.CreateCamera(new Vector3(0f, 1.05f, 0f), 28f, 7.8f, 42f,
                new Color(0.02f, 0.03f, 0.05f), 3f, 14f);
            StageBuilderUtil.CreateBloomVolume(VolumePath, 0.8f, 0.95f, 0.7f, new Color(0.8f, 0.95f, 1f));

            StageBuilderUtil.SaveAndRegister(scene, ScenePath);
        }
    }
}
