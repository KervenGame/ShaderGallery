using UnityEditor;
using UnityEngine;
using ShaderGallery.Lightning;
using ShaderGallery.ParameterPanel;

namespace ShaderGallery.EditorTools
{
    /// <summary>
    /// 一键构建无贴图闪电演示场景：夜景石柱群 + 闪电主面片（Y-Billboard）+ 闪击频闪点光。
    /// 菜单：ShaderGallery/构建无贴图闪电场景
    /// </summary>
    public static class LightningSceneBuilder
    {
        private const string ShaderPath = "Assets/Shaders/Lightning.shader";
        private const string MaterialPath = "Assets/Materials/Lightning.mat";
        private const string ScenePath = "Assets/Demo/Scenes/Lightning.unity";
        private const string VolumePath = "Assets/Settings/LightningVolumeProfile.asset";

        public static void BuildAll()
        {
            BuildMaterial();
            BuildScene();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[LightningSceneBuilder] 无贴图闪电场景构建完成: " + ScenePath);
        }

        [MenuItem("ShaderGallery/构建无贴图闪电场景", false, 17)]
        public static void BuildAllFromMenu()
        {
            BuildAll();
            if (EditorUtility.DisplayDialog("完成", "无贴图闪电演示场景已生成，是否立即打开？", "打开", "稍后"))
            {
                UnityEditor.SceneManagement.EditorSceneManager.OpenScene(ScenePath);
            }
        }

        public static Material BuildMaterial()
        {
            var shader = StageBuilderUtil.LoadShader(ShaderPath);
            var mat = StageBuilderUtil.GetOrCreateMaterial(MaterialPath, "Lightning", shader);

            mat.SetFloat("_Intensity", 4f);
            mat.SetFloat("_Strike", 1f);
            mat.SetFloat("_CoreWidth", 0.0045f);
            mat.SetFloat("_GlowWidth", 0.05f);
            mat.SetFloat("_JaggedAmp", 0.18f);
            mat.SetFloat("_JaggedFreq", 1f);
            mat.SetFloat("_Branches", 0.85f);
            mat.SetFloat("_Seed", 12.4f);
            mat.SetColor("_BoltColor", new Color(0.85f, 0.94f, 1f, 1f));
            mat.SetColor("_GlowColor", new Color(0.22f, 0.42f, 1f, 1f));

            EditorUtility.SetDirty(mat);
            return mat;
        }

        public static void BuildScene()
        {
            var material = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
            if (material == null) material = BuildMaterial();

            var scene = StageBuilderUtil.NewStageScene(
                new Color(0.035f, 0.045f, 0.09f),
                new Color(0.025f, 0.03f, 0.06f),
                new Color(0.015f, 0.018f, 0.035f),
                new Color(0.015f, 0.02f, 0.045f));

            // 微弱冷色环境光保证未闪击时石柱剪影可见，闪击主要靠点光提亮
            StageBuilderUtil.CreateDirectionalLight("Night Light", new Color(0.35f, 0.48f, 0.85f), 0.32f,
                new Vector3(35f, 120f, 0f), LightShadows.None);

            var groundMat = StageBuilderUtil.GetOrCreateLitMaterial("Assets/Materials/LightningGround.mat",
                "LightningGround", new Color(0.09f, 0.1f, 0.14f), 0.42f, 0.05f);
            var rockMat = StageBuilderUtil.GetOrCreateLitMaterial("Assets/Materials/LightningRock.mat",
                "LightningRock", new Color(0.14f, 0.16f, 0.22f), 0.55f, 0.08f);

            var ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.name = "Ground";
            ground.transform.localScale = new Vector3(6f, 1f, 6f);
            ground.GetComponent<Renderer>().sharedMaterial = groundMat;

            var root = new GameObject("LightningRig");

            // 中央避雷方尖碑：碑顶高度 y = 2.4，闪电底端精确落在碑顶中心
            StageBuilderUtil.CreatePrimitive(PrimitiveType.Cube, "Monolith", root.transform,
                new Vector3(0f, 1.2f, 0f), new Vector3(0.85f, 2.4f, 0.85f), Quaternion.Euler(0f, 18f, 0f), rockMat);
            StageBuilderUtil.CreatePrimitive(PrimitiveType.Cube, "MonolithBase", root.transform,
                new Vector3(0f, 0.18f, 0f), new Vector3(1.6f, 0.36f, 1.6f), Quaternion.Euler(0f, 18f, 0f), groundMat);

            // 后方与两侧的碎石尖塔（避开前方视线走廊）
            float[] angles = { 22f, 52f, 88f, 122f, 156f, -15f, 195f };
            for (int i = 0; i < angles.Length; i++)
            {
                float rad = angles[i] * Mathf.Deg2Rad;
                float dist = 3.1f + 0.6f * Mathf.Sin(i * 1.9f);
                float h = 1.6f + 1.1f * Mathf.Abs(Mathf.Sin(i * 2.3f + 0.7f));
                Vector3 pos = new Vector3(Mathf.Cos(rad) * dist, h * 0.5f, Mathf.Sin(rad) * dist);
                StageBuilderUtil.CreatePrimitive(PrimitiveType.Cube, "RockSpire" + i, root.transform,
                    pos, new Vector3(0.75f + 0.2f * (i % 2), h, 0.75f), Quaternion.Euler(0f, angles[i] + 20f, (i % 3 - 1) * 6f), rockMat);
            }

            // 闪电竖直面片：底端在 y=2.4，高度 5.0 → 中心 y=4.9，顶端 y=7.4
            var boltQuad = StageBuilderUtil.CreateQuad("LightningBolt", root.transform,
                new Vector3(0f, 4.9f, 0f), new Vector3(3.6f, 5.0f, 1f), material);

            // 闪击点光：放在方尖碑前方上空，闪击瞬间把石柱和湿地照成蓝白色
            var flashLight = StageBuilderUtil.CreatePointLight("FlashLight", root.transform,
                new Vector3(0f, 4.8f, -1.6f), new Color(0.6f, 0.78f, 1f), 85f, 24f);

            var controller = root.AddComponent<LightningController>();
            controller.targetMaterial = material;
            controller.boltVisual = boltQuad.transform;
            controller.flashLight = flashLight;
            controller.autoStrike = true;
            controller.intervalMin = 1.5f;
            controller.intervalMax = 2.8f;
            controller.strikeDuration = 0.55f;
            controller.baseLightIntensity = 85f;
            controller.triggerKey = KeyCode.Space;

            var panel = boltQuad.AddComponent<MaterialParameterPanel>();
            panel.targetMaterial = material;
            panel.floatParameters = new[]
            {
                new MaterialParameterPanel.FloatParameter { displayName = "闪电亮度", propertyName = "_Intensity", min = 0f, max = 30f, value = 4f },
                new MaterialParameterPanel.FloatParameter { displayName = "闪击强度", propertyName = "_Strike", min = 0f, max = 1f, value = 1f },
                new MaterialParameterPanel.FloatParameter { displayName = "主干宽度", propertyName = "_CoreWidth", min = 0.0008f, max = 0.03f, value = 0.0045f },
                new MaterialParameterPanel.FloatParameter { displayName = "辉光宽度", propertyName = "_GlowWidth", min = 0.005f, max = 0.2f, value = 0.05f },
                new MaterialParameterPanel.FloatParameter { displayName = "折线幅度", propertyName = "_JaggedAmp", min = 0f, max = 0.35f, value = 0.18f },
                new MaterialParameterPanel.FloatParameter { displayName = "细节幅度倍率", propertyName = "_JaggedFreq", min = 0.5f, max = 1f, value = 1f },
                new MaterialParameterPanel.FloatParameter { displayName = "分叉强度", propertyName = "_Branches", min = 0f, max = 1f, value = 0.85f }
            };
            panel.colorPropertyName = "_GlowColor";
            panel.colorValue = new Color(0.22f, 0.42f, 1f, 1f);
            panel.showRuntimePanel = true;

            StageBuilderUtil.CreateCamera(new Vector3(0f, 3.75f, 0f), 6f, 10.4f, 44f,
                new Color(0.012f, 0.016f, 0.035f), 4.5f, 18f);
            StageBuilderUtil.CreateBloomVolume(VolumePath, 0.8f, 0.88f, 0.66f, new Color(0.7f, 0.86f, 1f));

            StageBuilderUtil.SaveAndRegister(scene, ScenePath);
        }
    }
}
