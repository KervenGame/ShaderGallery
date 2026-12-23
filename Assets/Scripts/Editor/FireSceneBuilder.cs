using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using ShaderGallery.Fire;
using ShaderGallery.ParameterPanel;

namespace ShaderGallery.EditorTools
{
    /// <summary>
    /// 一键构建无贴图火焰（营火）演示场景：3 片 60° 星形交叉 Quad + 石圈柴堆 + 闪烁火光。
    /// 菜单：ShaderGallery/构建无贴图火焰场景
    /// </summary>
    public static class FireSceneBuilder
    {
        private const string ShaderPath = "Assets/Shaders/Fire.shader";
        private const string MaterialPath = "Assets/Materials/Fire.mat";
        private const string ScenePath = "Assets/Demo/Scenes/Fire.unity";
        private const string VolumePath = "Assets/Settings/FireVolumeProfile.asset";

        public static void BuildAll()
        {
            BuildMaterial();
            BuildScene();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[FireSceneBuilder] 无贴图火焰场景构建完成: " + ScenePath);
        }

        [MenuItem("ShaderGallery/构建无贴图火焰场景", false, 16)]
        public static void BuildAllFromMenu()
        {
            BuildAll();
            if (EditorUtility.DisplayDialog("完成", "无贴图火焰演示场景已生成，是否立即打开？", "打开", "稍后"))
            {
                UnityEditor.SceneManagement.EditorSceneManager.OpenScene(ScenePath);
            }
        }

        public static Material BuildMaterial()
        {
            var shader = StageBuilderUtil.LoadShader(ShaderPath);
            var mat = StageBuilderUtil.GetOrCreateMaterial(MaterialPath, "Fire", shader);

            mat.SetFloat("_BaseWidth", 0.68f);
            mat.SetFloat("_FlameHeight", 0.88f);
            mat.SetFloat("_Sway", 0.11f);
            mat.SetFloat("_NoiseScale", 6.5f);
            mat.SetFloat("_FlowSpeed", 2.8f);
            mat.SetFloat("_VoronoiBlend", 0.45f);
            mat.SetFloat("_Erosion", 1.05f);
            mat.SetFloat("_Softness", 0.12f);
            mat.SetFloat("_CoreRadius", 0.22f);
            mat.SetColor("_ColorOuter", new Color(1f, 0.14f, 0.015f, 1f));
            mat.SetColor("_ColorMid", new Color(1f, 0.45f, 0.04f, 1f));
            mat.SetColor("_ColorCore", new Color(1f, 0.92f, 0.55f, 1f));
            mat.SetFloat("_Intensity", 1.4f);
            mat.SetFloat("_Alpha", 1f);

            EditorUtility.SetDirty(mat);
            return mat;
        }

        public static void BuildScene()
        {
            var material = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
            if (material == null) material = BuildMaterial();

            var scene = StageBuilderUtil.NewStageScene(
                new Color(0.05f, 0.06f, 0.1f),
                new Color(0.035f, 0.04f, 0.07f),
                new Color(0.02f, 0.02f, 0.035f),
                Color.black);

            // 冷色月光勾勒石圈轮廓，主色由火光点光源提供
            StageBuilderUtil.CreateDirectionalLight("Moon Light", new Color(0.45f, 0.6f, 1f), 0.4f,
                new Vector3(38f, 135f, 0f), LightShadows.None);

            var groundMat = StageBuilderUtil.GetOrCreateLitMaterial("Assets/Materials/FireGround.mat",
                "FireGround", new Color(0.08f, 0.075f, 0.085f), 0.15f);
            var stoneMat = StageBuilderUtil.GetOrCreateLitMaterial("Assets/Materials/FireStone.mat",
                "FireStone", new Color(0.34f, 0.32f, 0.3f), 0.2f);
            var woodMat = StageBuilderUtil.GetOrCreateLitMaterial("Assets/Materials/FireWood.mat",
                "FireWood", new Color(0.16f, 0.095f, 0.055f), 0.2f);
            var emberMat = StageBuilderUtil.GetOrCreateLitMaterial("Assets/Materials/FireEmber.mat",
                "FireEmber", new Color(0.35f, 0.08f, 0.02f), 0.15f, 0f, new Color(2.8f, 0.48f, 0.05f));

            var ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.name = "Ground";
            ground.transform.localScale = new Vector3(4.5f, 1f, 4.5f);
            ground.GetComponent<Renderer>().sharedMaterial = groundMat;

            var campfire = new GameObject("Campfire");

            // 余烬炭床
            StageBuilderUtil.CreatePrimitive(PrimitiveType.Cylinder, "EmberBed", campfire.transform,
                new Vector3(0f, 0.035f, 0f), new Vector3(1.3f, 0.035f, 1.3f), Quaternion.identity, emberMat);

            // 14 块石头围成火塘
            var sphereMesh = MeshFactory.GetHighPolySphere();
            for (int i = 0; i < 14; i++)
            {
                float a = i * Mathf.PI * 2f / 14f;
                Vector3 pos = new Vector3(Mathf.Cos(a) * 1.1f, 0.1f, Mathf.Sin(a) * 1.1f);
                Vector3 scale = new Vector3(
                    0.46f + 0.06f * Mathf.Sin(i * 2.3f),
                    0.28f + 0.04f * Mathf.Cos(i * 1.7f),
                    0.38f + 0.05f * Mathf.Sin(i * 3.1f));
                StageBuilderUtil.CreateMeshObject("Stone" + i, campfire.transform, sphereMesh,
                    pos, scale, Quaternion.Euler(0f, i * 37f, 0f), stoneMat);
            }

            // 7 根柴火搭成锥形柴堆：从外圈地面指向内圈上方，精确首尾相接
            for (int i = 0; i < 7; i++)
            {
                float a = i * Mathf.PI * 2f / 7f;
                Vector3 dirOut = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                Vector3 outerBase = dirOut * 0.74f + Vector3.up * 0.06f;
                Vector3 innerTop = dirOut * 0.09f + Vector3.up * 1.05f;
                Vector3 axis = innerTop - outerBase;
                Quaternion rot = Quaternion.FromToRotation(Vector3.up, axis.normalized);
                StageBuilderUtil.CreatePrimitive(PrimitiveType.Cylinder, "Log" + i, campfire.transform,
                    (outerBase + innerTop) * 0.5f, new Vector3(0.22f, axis.magnitude * 0.5f, 0.22f),
                    rot, woodMat, true);
            }

            // 3 片相隔 60° 的交叉面片组成火焰体，环绕任意角度都是立体火焰
            var flameRoot = new GameObject("Flames");
            flameRoot.transform.SetParent(campfire.transform, false);
            for (int i = 0; i < 3; i++)
            {
                var quad = StageBuilderUtil.CreateQuad("FlameQuad" + i, flameRoot.transform,
                    new Vector3(0f, 1.28f, 0f), new Vector3(2.25f, 2.35f, 1f), material);
                quad.transform.localRotation = Quaternion.Euler(0f, i * 60f, 0f);
            }

            // 闪烁火光
            var fireLight = StageBuilderUtil.CreatePointLight("FireLight", campfire.transform,
                new Vector3(0f, 1.05f, 0f), new Color(1f, 0.56f, 0.18f), 24f, 12f);

            var controller = campfire.AddComponent<FireController>();
            controller.fireLight = fireLight;
            controller.baseIntensity = 24f;
            controller.flickerAmount = 0.3f;
            controller.flickerSpeed = 6.5f;

            var panel = flameRoot.AddComponent<MaterialParameterPanel>();
            panel.targetMaterial = material;
            panel.floatParameters = new[]
            {
                new MaterialParameterPanel.FloatParameter { displayName = "发光强度", propertyName = "_Intensity", min = 0.5f, max = 12f, value = 1.4f },
                new MaterialParameterPanel.FloatParameter { displayName = "整体透明度", propertyName = "_Alpha", min = 0f, max = 1f, value = 1f },
                new MaterialParameterPanel.FloatParameter { displayName = "底部宽度", propertyName = "_BaseWidth", min = 0.2f, max = 0.95f, value = 0.68f },
                new MaterialParameterPanel.FloatParameter { displayName = "火焰高度", propertyName = "_FlameHeight", min = 0.4f, max = 1.05f, value = 0.88f },
                new MaterialParameterPanel.FloatParameter { displayName = "火柱摆动", propertyName = "_Sway", min = 0f, max = 0.35f, value = 0.11f },
                new MaterialParameterPanel.FloatParameter { displayName = "Voronoi 缩放", propertyName = "_NoiseScale", min = 2f, max = 20f, value = 6.5f },
                new MaterialParameterPanel.FloatParameter { displayName = "向上流速", propertyName = "_FlowSpeed", min = 0.2f, max = 10f, value = 2.8f },
                new MaterialParameterPanel.FloatParameter { displayName = "双层融合", propertyName = "_VoronoiBlend", min = 0f, max = 1f, value = 0.45f },
                new MaterialParameterPanel.FloatParameter { displayName = "火舌侵蚀", propertyName = "_Erosion", min = 0f, max = 1.5f, value = 1.05f },
                new MaterialParameterPanel.FloatParameter { displayName = "边缘柔和度", propertyName = "_Softness", min = 0.02f, max = 0.4f, value = 0.12f },
                new MaterialParameterPanel.FloatParameter { displayName = "焰心半径", propertyName = "_CoreRadius", min = 0.05f, max = 0.5f, value = 0.22f }
            };
            panel.colorPropertyName = "_ColorMid";
            panel.colorValue = new Color(1f, 0.45f, 0.04f, 1f);
            panel.showRuntimePanel = true;

            StageBuilderUtil.CreateCamera(new Vector3(0f, 1.05f, 0f), 12f, 6.2f, 42f,
                new Color(0.015f, 0.02f, 0.04f), 2.8f, 13f);
            StageBuilderUtil.CreateBloomVolume(VolumePath, 0.85f, 0.88f, 0.74f, new Color(1f, 0.82f, 0.58f));

            StageBuilderUtil.SaveAndRegister(scene, ScenePath);
        }
    }
}
