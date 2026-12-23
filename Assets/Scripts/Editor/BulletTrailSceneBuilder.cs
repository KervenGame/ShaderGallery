using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using ShaderGallery.BulletTrail;
using ShaderGallery.ParameterPanel;

namespace ShaderGallery.EditorTools
{
    /// <summary>
    /// 一键构建子弹拖尾演示场景：3 枚带不同配色发光拖尾的弹丸沿交错螺旋弹道穿梭于光环之间。
    /// 菜单：ShaderGallery/构建子弹拖尾场景
    /// </summary>
    public static class BulletTrailSceneBuilder
    {
        private const string ShaderPath = "Assets/Shaders/BulletTrail.shader";
        private const string TrailMatPath = "Assets/Materials/BulletTrail.mat";
        private const string ScenePath = "Assets/Demo/Scenes/BulletTrail.unity";
        private const string VolumePath = "Assets/Settings/BulletTrailVolumeProfile.asset";

        private static readonly Color[] MidColors =
        {
            new Color(0.15f, 0.78f, 1f, 1f),
            new Color(1f, 0.28f, 0.68f, 1f),
            new Color(0.25f, 1f, 0.48f, 1f)
        };

        private static readonly Color[] TailColors =
        {
            new Color(0.28f, 0.22f, 0.95f, 1f),
            new Color(0.45f, 0.12f, 0.9f, 1f),
            new Color(0.05f, 0.45f, 0.35f, 1f)
        };

        private static readonly Color[] HeadColors =
        {
            new Color(1f, 0.96f, 0.85f, 1f),
            new Color(1f, 0.92f, 0.98f, 1f),
            new Color(0.92f, 1f, 0.88f, 1f)
        };

        public static void BuildAll()
        {
            BuildMaterials();
            BuildScene();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[BulletTrailSceneBuilder] 子弹拖尾场景构建完成: " + ScenePath);
        }

        [MenuItem("ShaderGallery/构建子弹拖尾场景", false, 25)]
        public static void BuildAllFromMenu()
        {
            BuildAll();
            if (EditorUtility.DisplayDialog("完成", "子弹拖尾演示场景已生成，是否立即打开？", "打开", "稍后"))
            {
                UnityEditor.SceneManagement.EditorSceneManager.OpenScene(ScenePath);
            }
        }

        public static Material BuildMaterial() => BuildMaterials();

        private static Material BuildMaterials()
        {
            var shader = StageBuilderUtil.LoadShader(ShaderPath);
            Material first = null;

            for (int i = 0; i < 3; i++)
            {
                string path = i == 0 ? TrailMatPath : $"Assets/Materials/BulletTrail_{(char)('A' + i)}.mat";
                var mat = StageBuilderUtil.GetOrCreateMaterial(path, i == 0 ? "BulletTrail" : $"BulletTrail_{(char)('A' + i)}", shader);
                mat.SetColor("_ColorHead", HeadColors[i]);
                mat.SetColor("_ColorMid", MidColors[i]);
                mat.SetColor("_ColorTail", TailColors[i]);
                mat.SetFloat("_CoreWidth", 0.42f);
                mat.SetFloat("_EdgeSoftness", 1.6f);
                mat.SetFloat("_TailFalloff", 1.5f);
                mat.SetFloat("_InvertUV", 0f);
                mat.SetFloat("_NoiseScale", 14f);
                mat.SetFloat("_FlowSpeed", 8f);
                mat.SetFloat("_Intensity", 2.4f);
                EditorUtility.SetDirty(mat);
                if (i == 0) first = mat;
            }

            return first;
        }

        public static void BuildScene()
        {
            var trailMats = new Material[3];
            for (int i = 0; i < 3; i++)
            {
                string path = i == 0 ? TrailMatPath : $"Assets/Materials/BulletTrail_{(char)('A' + i)}.mat";
                trailMats[i] = AssetDatabase.LoadAssetAtPath<Material>(path);
            }
            if (trailMats[0] == null) trailMats[0] = BuildMaterials();

            var scene = StageBuilderUtil.NewStageScene(
                new Color(0.08f, 0.12f, 0.22f),
                new Color(0.05f, 0.08f, 0.14f),
                new Color(0.02f, 0.03f, 0.06f),
                Color.black);

            StageBuilderUtil.CreateDirectionalLight("Key Light", new Color(0.85f, 0.92f, 1f), 1.1f,
                new Vector3(40f, -30f, 0f), LightShadows.Soft, 0.65f);
            StageBuilderUtil.CreateDirectionalLight("Fill Light", new Color(0.5f, 0.6f, 1f), 0.5f,
                new Vector3(20f, 140f, 0f), LightShadows.None);

            var groundMat = StageBuilderUtil.GetOrCreateLitMaterial("Assets/Materials/BulletTrailGround.mat",
                "BulletTrailGround", new Color(0.08f, 0.09f, 0.14f), 0.25f);
            var frameMat = StageBuilderUtil.GetOrCreateLitMaterial("Assets/Materials/BulletTrailRing.mat",
                "BulletTrailRing", new Color(0.22f, 0.28f, 0.4f), 0.5f, 0.5f, new Color(0.15f, 0.7f, 1.3f));

            var ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.name = "Ground";
            ground.transform.localScale = new Vector3(5f, 1f, 5f);
            ground.GetComponent<Renderer>().sharedMaterial = groundMat;

            var root = new GameObject("BulletTrailRoot");

            // 背景中三组竖立的细霓虹光环靶门：弹丸从其间交错穿梭
            Vector3[] ringPos =
            {
                new Vector3(-2.3f, 1.55f, 0.9f),
                new Vector3(0f, 1.85f, 1.3f),
                new Vector3(2.3f, 1.5f, 0.9f)
            };
            var neonRingMat = StageBuilderUtil.GetOrCreateLitMaterial("Assets/Materials/BulletHoopNeon.mat",
                "BulletHoopNeon", new Color(0.2f, 0.7f, 1f), 0.7f, 0.2f, new Color(0.2f, 1.3f, 2.6f));
            for (int i = 0; i < ringPos.Length; i++)
            {
                StageBuilderUtil.CreateMeshObject("TargetHoop" + i, root.transform, MeshFactory.GetThinRingMesh(),
                    ringPos[i], Vector3.one * 1.5f, Quaternion.Euler(90f, 0f, 0f), neonRingMat);
            }

            // 地面中央发射台
            StageBuilderUtil.CreatePrimitive(PrimitiveType.Cylinder, "EmitterBase", root.transform,
                new Vector3(0f, 0.18f, 0f), new Vector3(1.4f, 0.18f, 1.4f), Quaternion.identity, groundMat);
            StageBuilderUtil.CreatePrimitive(PrimitiveType.Cylinder, "EmitterCore", root.transform,
                new Vector3(0f, 0.42f, 0f), new Vector3(0.7f, 0.1f, 0.7f), Quaternion.identity, frameMat);

            // 3 枚发光弹丸 + 3 条由控制器程序化写入顶点的条带网格（Play 与编辑态离线预览一致）
            var sphereMesh = MeshFactory.GetHighPolySphere();
            var bullets = new Transform[3];
            var trailFilters = new MeshFilter[3];
            float initialTime = 0.6f;

            for (int i = 0; i < 3; i++)
            {
                var headMat = StageBuilderUtil.GetOrCreateLitMaterial(
                    $"Assets/Materials/BulletHead_{(char)('A' + i)}.mat", $"BulletHead_{(char)('A' + i)}",
                    HeadColors[i], 0.8f, 0f, MidColors[i] * 2.2f);

                var bulletGo = new GameObject("Bullet" + i, typeof(MeshFilter), typeof(MeshRenderer));
                bulletGo.transform.SetParent(root.transform, false);
                bulletGo.GetComponent<MeshFilter>().sharedMesh = sphereMesh;
                bulletGo.transform.localScale = Vector3.one * 0.24f;
                bulletGo.GetComponent<MeshRenderer>().sharedMaterial = headMat;
                bulletGo.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;

                if (i == 0)
                {
                    StageBuilderUtil.CreatePointLight("BulletLight", bulletGo.transform, Vector3.zero,
                        MidColors[i], 6f, 6f);
                }

                string meshPath = $"Assets/Meshes/BulletTrailMesh_{i}.asset";
                var ribbonMesh = AssetDatabase.LoadAssetAtPath<Mesh>(meshPath);
                if (ribbonMesh == null)
                {
                    ribbonMesh = new Mesh { name = $"BulletTrailMesh_{i}" };
                    AssetDatabase.CreateAsset(ribbonMesh, meshPath);
                }

                var trailGo = new GameObject("TrailRibbon" + i, typeof(MeshFilter), typeof(MeshRenderer));
                trailGo.transform.SetParent(root.transform, false);
                var mf = trailGo.GetComponent<MeshFilter>();
                mf.sharedMesh = ribbonMesh;
                var mr = trailGo.GetComponent<MeshRenderer>();
                mr.sharedMaterial = trailMats[i];
                mr.shadowCastingMode = ShadowCastingMode.Off;
                mr.receiveShadows = false;

                bullets[i] = bulletGo.transform;
                trailFilters[i] = mf;
            }

            var controller = root.AddComponent<BulletTrailController>();
            controller.bullets = bullets;
            controller.trailMeshes = trailFilters;
            controller.headWidth = 0.36f;
            controller.orbitRadiusX = 2.3f;
            controller.orbitRadiusZ = 1.3f;
            controller.orbitHeightCenter = 1.45f;
            controller.orbitHeightAmp = 0.85f;
            controller.orbitSpeed = 1.6f;
            controller.trailDuration = 0.85f;
            controller.autoPlay = true;

            // 预先写入初始姿态的条带网格，让编辑态刚打开场景就能看到完整拖尾
            controller.ApplyPose(initialTime);

            var panel = root.AddComponent<MaterialParameterPanel>();
            panel.targetMaterial = trailMats[0];
            panel.floatParameters = new[]
            {
                new MaterialParameterPanel.FloatParameter { displayName = "发光亮度", propertyName = "_Intensity", min = 0.2f, max = 12f, value = 2.4f },
                new MaterialParameterPanel.FloatParameter { displayName = "亮核相对宽度", propertyName = "_CoreWidth", min = 0.05f, max = 1f, value = 0.42f },
                new MaterialParameterPanel.FloatParameter { displayName = "边缘羽化锐度", propertyName = "_EdgeSoftness", min = 0.5f, max = 4f, value = 1.6f },
                new MaterialParameterPanel.FloatParameter { displayName = "尾部消散锐度", propertyName = "_TailFalloff", min = 0.5f, max = 4f, value = 1.5f },
                new MaterialParameterPanel.FloatParameter { displayName = "流光纹理密度", propertyName = "_NoiseScale", min = 1f, max = 40f, value = 14f },
                new MaterialParameterPanel.FloatParameter { displayName = "流光滚动速度", propertyName = "_FlowSpeed", min = -20f, max = 20f, value = 8f },
                new MaterialParameterPanel.FloatParameter { displayName = "翻转UV头尾", propertyName = "_InvertUV", min = 0f, max = 1f, value = 0f }
            };
            panel.colorPropertyName = "_ColorMid";
            panel.colorValue = MidColors[0];
            panel.showRuntimePanel = true;

            StageBuilderUtil.CreateCamera(new Vector3(0f, 1.45f, 0f), 14f, 7.4f, 44f,
                new Color(0.015f, 0.025f, 0.05f), 3f, 14f);
            StageBuilderUtil.CreateBloomVolume(VolumePath, 0.85f, 0.88f, 0.7f, new Color(0.85f, 0.95f, 1f));
            StageBuilderUtil.SaveAndRegister(scene, ScenePath);
        }
    }
}
