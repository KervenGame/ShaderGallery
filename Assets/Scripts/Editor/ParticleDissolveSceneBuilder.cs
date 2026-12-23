using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using ShaderGallery.ParameterPanel;
using ShaderGallery.ParticleDissolve;

namespace ShaderGallery.EditorTools
{
    /// <summary>
    /// 一键构建粒子系统溶解演示场景：持续涌出的魔法粒子流在上升过程中被噪声+边缘发光逐层蚀灭。
    /// 菜单：ShaderGallery/构建粒子溶解场景
    /// </summary>
    public static class ParticleDissolveSceneBuilder
    {
        private const string ShaderPath = "Assets/Shaders/ParticleDissolve.shader";
        private const string MaterialPath = "Assets/Materials/ParticleDissolve.mat";
        private const string ScenePath = "Assets/Demo/Scenes/ParticleDissolve.unity";
        private const string VolumePath = "Assets/Settings/ParticleDissolveVolumeProfile.asset";

        public static void BuildAll()
        {
            BuildMaterial();
            BuildScene();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[ParticleDissolveSceneBuilder] 粒子溶解场景构建完成: " + ScenePath);
        }

        [MenuItem("ShaderGallery/构建粒子溶解场景", false, 26)]
        public static void BuildAllFromMenu()
        {
            BuildAll();
            if (EditorUtility.DisplayDialog("完成", "粒子溶解演示场景已生成，是否立即打开？", "打开", "稍后"))
            {
                UnityEditor.SceneManagement.EditorSceneManager.OpenScene(ScenePath);
            }
        }

        public static Material BuildMaterial()
        {
            var shader = StageBuilderUtil.LoadShader(ShaderPath);
            var mat = StageBuilderUtil.GetOrCreateMaterial(MaterialPath, "ParticleDissolve", shader);
            mat.SetFloat("_DissolveProgress", 0.38f);
            mat.SetFloat("_NoiseScale", 9f);
            mat.SetFloat("_SeedSpread", 0.35f);
            mat.SetColor("_EdgeColor", new Color(1f, 0.62f, 0.12f, 1f));
            mat.SetFloat("_EdgeWidth", 0.08f);
            mat.SetFloat("_EdgeIntensity", 7f);
            mat.SetColor("_ColorMain", new Color(0.15f, 0.8f, 1f, 1f));
            mat.SetColor("_ColorCore", new Color(0.5f, 0.92f, 1f, 1f));
            mat.SetFloat("_Intensity", 1.35f);
            mat.SetFloat("_Opacity", 1f);
            mat.SetFloat("_SizeScale", 1f);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        public static void BuildScene()
        {
            var material = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
            if (material == null) material = BuildMaterial();

            var scene = StageBuilderUtil.NewStageScene(
                new Color(0.1f, 0.14f, 0.24f),
                new Color(0.06f, 0.08f, 0.15f),
                new Color(0.03f, 0.03f, 0.06f),
                Color.black);

            StageBuilderUtil.CreateDirectionalLight("Key Light", new Color(0.85f, 0.92f, 1f), 1.2f,
                new Vector3(40f, -32f, 0f), LightShadows.Soft, 0.65f);

            var groundMat = StageBuilderUtil.GetOrCreateLitMaterial("Assets/Materials/ParticleGround.mat",
                "ParticleGround", new Color(0.08f, 0.09f, 0.14f), 0.25f);
            var stoneMat = StageBuilderUtil.GetOrCreateLitMaterial("Assets/Materials/ParticleBasin.mat",
                "ParticleBasin", new Color(0.2f, 0.22f, 0.3f), 0.35f);
            var coreMat = StageBuilderUtil.GetOrCreateLitMaterial("Assets/Materials/ParticleCoreGlow.mat",
                "ParticleCoreGlow", new Color(0.2f, 0.85f, 1f), 0.8f, 0f, new Color(0.3f, 3.2f, 5f));

            var ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.name = "Ground";
            ground.transform.localScale = new Vector3(5f, 1f, 5f);
            ground.GetComponent<Renderer>().sharedMaterial = groundMat;

            var root = new GameObject("ParticleDissolveRoot");

            // 喷泉底座与发光核心
            StageBuilderUtil.CreatePrimitive(PrimitiveType.Cylinder, "BasinOuter", root.transform,
                new Vector3(0f, 0.25f, 0f), new Vector3(2.2f, 0.25f, 2.2f), Quaternion.identity, stoneMat);
            StageBuilderUtil.CreatePrimitive(PrimitiveType.Cylinder, "BasinInner", root.transform,
                new Vector3(0f, 0.42f, 0f), new Vector3(1.6f, 0.08f, 1.6f), Quaternion.identity, groundMat);
            StageBuilderUtil.CreateMeshObject("CoreCrystal", root.transform, MeshFactory.GetHighPolySphere(),
                new Vector3(0f, 0.68f, 0f), Vector3.one * 0.48f, Quaternion.identity, coreMat);
            StageBuilderUtil.CreatePointLight("CoreLight", root.transform, new Vector3(0f, 1.4f, 0f),
                new Color(0.3f, 0.85f, 1f), 10f, 9f);

            // 粒子发射器：默认 Cone 朝本地 +Z 发射，旋转 X=-90 让本地 +Z 指向世界上方 +Y
            var emitterGo = new GameObject("MagicFountainEmitter");
            emitterGo.transform.SetParent(root.transform, false);
            emitterGo.transform.localPosition = new Vector3(0f, 0.72f, 0f);
            emitterGo.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);

            var ps = emitterGo.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.duration = 5f;
            main.loop = true;
            main.playOnAwake = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(2.1f, 2.9f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(2.5f, 3.7f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.2f, 0.36f);
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            // 把随机 Alpha 当作每颗粒子固定的随机种子使用（Shader 不用它做透明度），实现每粒子独特图案与错峰溶解
            var startGrad = new ParticleSystem.MinMaxGradient(
                new Color(1f, 1f, 1f, 0.08f), new Color(1f, 1f, 1f, 1f));
            startGrad.mode = ParticleSystemGradientMode.TwoColors;
            main.startColor = startGrad;
            main.maxParticles = 600;
            main.simulationSpace = ParticleSystemSimulationSpace.Local;
            main.gravityModifier = 0.12f;

            ps.useAutoRandomSeed = false;
            ps.randomSeed = 2026;

            var emission = ps.emission;
            emission.enabled = true;
            emission.rateOverTime = 95f;

            var shape = ps.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 34f;
            shape.radius = 0.28f;

            // 关闭随生命周期改色的模块，防止覆盖作为随机种子的 Color.a
            var colOverLife = ps.colorOverLifetime;
            colOverLife.enabled = false;

            var sizeOverLife = ps.sizeOverLifetime;
            sizeOverLife.enabled = true;
            sizeOverLife.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 0.75f, 1f, 1.2f));

            var noise = ps.noise;
            noise.enabled = true;
            noise.strength = 0.45f;
            noise.frequency = 1.2f;

            var renderer = emitterGo.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = ParticleSystemRenderMode.Billboard;
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.sortMode = ParticleSystemSortMode.None;

            // 默认材质先清掉未播放时的编辑器预模拟残留，运行时 playOnAwake 正常喷出
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            var controller = root.AddComponent<ParticleDissolveController>();
            controller.targetMaterial = material;
            controller.particles = ps;
            controller.speed = 0.36f;
            controller.holdTime = 0.45f;
            controller.autoPlay = true;
            controller.initialProgress = 0.38f;
            controller.replayKey = KeyCode.Space;

            var panel = root.AddComponent<MaterialParameterPanel>();
            panel.targetMaterial = material;
            panel.floatParameters = new[]
            {
                new MaterialParameterPanel.FloatParameter { displayName = "溶解进度", propertyName = "_DissolveProgress", min = 0f, max = 1f, value = 0.38f },
                new MaterialParameterPanel.FloatParameter { displayName = "裁剪噪声缩放", propertyName = "_NoiseScale", min = 1f, max = 40f, value = 9f },
                new MaterialParameterPanel.FloatParameter { displayName = "粒子错峰幅度", propertyName = "_SeedSpread", min = 0f, max = 0.8f, value = 0.35f },
                new MaterialParameterPanel.FloatParameter { displayName = "烧灼边宽度", propertyName = "_EdgeWidth", min = 0.005f, max = 0.4f, value = 0.08f },
                new MaterialParameterPanel.FloatParameter { displayName = "烧灼边亮度", propertyName = "_EdgeIntensity", min = 0f, max = 20f, value = 7f },
                new MaterialParameterPanel.FloatParameter { displayName = "粒子发光强度", propertyName = "_Intensity", min = 0.2f, max = 8f, value = 1.35f },
                new MaterialParameterPanel.FloatParameter { displayName = "整体不透明度", propertyName = "_Opacity", min = 0f, max = 2f, value = 1f },
                new MaterialParameterPanel.FloatParameter { displayName = "粒子尺寸倍率", propertyName = "_SizeScale", min = 0.3f, max = 2.5f, value = 1f }
            };
            panel.colorPropertyName = "_EdgeColor";
            panel.colorValue = new Color(1f, 0.62f, 0.12f, 1f);
            panel.showRuntimePanel = true;

            StageBuilderUtil.CreateCamera(new Vector3(0f, 2.25f, 0f), 14f, 7.8f, 44f,
                new Color(0.015f, 0.025f, 0.05f), 3f, 14f);
            StageBuilderUtil.CreateBloomVolume(VolumePath, 0.85f, 0.88f, 0.7f, new Color(0.9f, 0.95f, 1f));
            StageBuilderUtil.SaveAndRegister(scene, ScenePath);
        }
    }
}
