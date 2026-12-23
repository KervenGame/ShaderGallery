using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using ShaderGallery.DecalMagicCircle;
using ShaderGallery.ParameterPanel;

namespace ShaderGallery.EditorTools
{
    /// <summary>
    /// 一键构建 URP Decal 法阵投影场景：程序化生成多层符文法阵贴图，通过 DecalProjector 投射到
    /// 高低错落的石块、台阶与地面之上（自动贴合凹凸表面），外围配手写 HLSL 能量光环。
    /// 菜单：ShaderGallery/构建Decal法阵投影场景
    /// </summary>
    public static class DecalMagicCircleSceneBuilder
    {
        private const string HaloShaderPath = "Assets/Shaders/DecalMagicCircle.shader";
        private const string HaloMatPath = "Assets/Materials/DecalMagicCircle.mat";
        private const string DecalMatPath = "Assets/Materials/MagicCircleDecal.mat";
        private const string MagicTexPath = "Assets/Textures/MagicCircle.png";
        private const string ScenePath = "Assets/Demo/Scenes/DecalMagicCircle.unity";
        private const string VolumePath = "Assets/Settings/DecalMagicCircleVolumeProfile.asset";
        private const string PCRendererPath = "Assets/Settings/PC_Renderer.asset";

        public static void BuildAll()
        {
            EnsureDecalRendererFeature();
            var tex = BuildMagicCircleTexture();
            BuildMaterials(tex);
            BuildScene();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[DecalMagicCircleSceneBuilder] Decal 法阵投影场景构建完成: " + ScenePath);
        }

        [MenuItem("ShaderGallery/构建Decal法阵投影场景", false, 21)]
        public static void BuildAllFromMenu()
        {
            BuildAll();
            if (EditorUtility.DisplayDialog("完成", "Decal 法阵投影场景已生成，是否立即打开？", "打开", "稍后"))
            {
                UnityEditor.SceneManagement.EditorSceneManager.OpenScene(ScenePath);
            }
        }

        public static Material BuildMaterial() => BuildHaloMaterial();

        private static Material BuildHaloMaterial()
        {
            var shader = StageBuilderUtil.LoadShader(HaloShaderPath);
            var mat = StageBuilderUtil.GetOrCreateMaterial(HaloMatPath, "DecalMagicCircle", shader);
            mat.SetFloat("_Radius", 0.88f);
            mat.SetFloat("_RingWidth", 0.02f);
            mat.SetFloat("_OuterRingRatio", 1.08f);
            mat.SetFloat("_GlowSoftness", 0.05f);
            mat.SetFloat("_PulseSpeed", 2f);
            mat.SetFloat("_PulseAmount", 0.25f);
            mat.SetFloat("_SpinSpeed", 0.6f);
            mat.SetColor("_BaseColor", new Color(0.25f, 0.85f, 1f, 1f));
            mat.SetFloat("_Intensity", 2.4f);
            mat.SetFloat("_Opacity", 0.9f);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static void BuildMaterials(Texture2D magicTex)
        {
            BuildHaloMaterial();

            // 克隆 URP 默认 Decal 材质，保留官方 shader 关键字与混合设置
            Material baseDecal = null;
            var urpAsset = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
            if (urpAsset != null) baseDecal = urpAsset.decalMaterial;
            Shader decalShader = baseDecal != null ? baseDecal.shader : Shader.Find("Shader Graphs/Decal");

            Material decalMat = AssetDatabase.LoadAssetAtPath<Material>(DecalMatPath);
            if (decalMat == null)
            {
                decalMat = baseDecal != null ? new Material(baseDecal) : new Material(decalShader);
                decalMat.name = "MagicCircleDecal";
                AssetDatabase.CreateAsset(decalMat, DecalMatPath);
            }
            else if (baseDecal != null)
            {
                decalMat.shader = baseDecal.shader;
                decalMat.CopyPropertiesFromMaterial(baseDecal);
            }

            string texProp = FindTextureProperty(decalMat.shader, "base", "normal");
            if (!string.IsNullOrEmpty(texProp)) decalMat.SetTexture(texProp, magicTex);
            string colorProp = FindColorProperty(decalMat.shader);
            if (!string.IsNullOrEmpty(colorProp)) decalMat.SetColor(colorProp, Color.white);
            Debug.Log($"[DecalMagicCircle] Decal 材质属性绑定: tex='{texProp}', color='{colorProp}', shader='{decalMat.shader.name}'");
            EditorUtility.SetDirty(decalMat);
        }

        private static string FindTextureProperty(Shader shader, string prefer, string exclude)
        {
            if (shader == null) return null;
            string fallback = null;
            for (int i = 0; i < shader.GetPropertyCount(); i++)
            {
                if (shader.GetPropertyType(i) != ShaderPropertyType.Texture) continue;
                string n = shader.GetPropertyName(i);
                string low = n.ToLowerInvariant();
                if (!string.IsNullOrEmpty(exclude) && low.Contains(exclude)) continue;
                if (!string.IsNullOrEmpty(prefer) && low.Contains(prefer)) return n;
                if (fallback == null) fallback = n;
            }
            return fallback;
        }

        private static string FindColorProperty(Shader shader)
        {
            if (shader == null) return null;
            for (int i = 0; i < shader.GetPropertyCount(); i++)
            {
                if (shader.GetPropertyType(i) == ShaderPropertyType.Color)
                {
                    string n = shader.GetPropertyName(i).ToLowerInvariant();
                    if (n.Contains("base") || n.Contains("color")) return shader.GetPropertyName(i);
                }
            }
            return null;
        }

        /// <summary>确保 PC_Renderer 上挂载了 DecalRendererFeature（ScreenSpace 技术路线，依赖已开启的深度纹理）。</summary>
        public static void EnsureDecalRendererFeature()
        {
            var rendererData = AssetDatabase.LoadAssetAtPath<ScriptableRendererData>(PCRendererPath);
            if (rendererData == null)
            {
                Debug.LogError("[DecalMagicCircle] 找不到 PC_Renderer: " + PCRendererPath);
                return;
            }

            DecalRendererFeature feature = null;
            foreach (var f in rendererData.rendererFeatures)
            {
                if (f is DecalRendererFeature df) { feature = df; break; }
            }

            if (feature == null)
            {
                feature = ScriptableObject.CreateInstance<DecalRendererFeature>();
                feature.name = "DecalRendererFeature";
                AssetDatabase.AddObjectToAsset(feature, rendererData);
                rendererData.rendererFeatures.Add(feature);

                // DecalTechniqueOption 枚举：0 = Automatic, 1 = DBuffer, 2 = ScreenSpace
                var fSo = new SerializedObject(feature);
                var techProp = fSo.FindProperty("m_Settings.technique");
                if (techProp != null) techProp.intValue = 2;
                fSo.ApplyModifiedPropertiesWithoutUndo();
                Debug.Log("[DecalMagicCircle] 已向 PC_Renderer 添加 DecalRendererFeature（ScreenSpace）");
            }

            // 同步 m_RendererFeatureMap（localFileIdentifier 列表），再调用公开的 SetDirty
            var rSo = new SerializedObject(rendererData);
            var mapProp = rSo.FindProperty("m_RendererFeatureMap");
            if (mapProp != null && mapProp.isArray)
            {
                mapProp.arraySize = rendererData.rendererFeatures.Count;
                for (int i = 0; i < rendererData.rendererFeatures.Count; i++)
                {
                    var f = rendererData.rendererFeatures[i];
                    long localId = 0;
                    if (f != null) AssetDatabase.TryGetGUIDAndLocalFileIdentifier(f, out _, out localId);
                    mapProp.GetArrayElementAtIndex(i).longValue = localId;
                }
                rSo.ApplyModifiedPropertiesWithoutUndo();
            }

            EditorUtility.SetDirty(rendererData);
            rendererData.SetDirty();
            AssetDatabase.SaveAssets();
        }

        private static Texture2D BuildMagicCircleTexture()
        {
            const int size = 1024;
            var pixels = new Color[size * size];
            for (int i = 0; i < pixels.Length; i++) pixels[i] = new Color(0, 0, 0, 0);

            float cx = size * 0.5f, cy = size * 0.5f;
            Color cyan = new Color(0.25f, 0.92f, 1f, 0.95f);
            Color violet = new Color(0.62f, 0.35f, 1f, 0.95f);
            Color gold = new Color(1f, 0.78f, 0.25f, 0.98f);
            Color whiteHot = new Color(1f, 0.96f, 0.85f, 1f);

            // 外层双圆环
            ProceduralTextureFactory.DrawRing(pixels, size, size, cx, cy, 468, 6, cyan);
            ProceduralTextureFactory.DrawRing(pixels, size, size, cx, cy, 448, 3.5f, cyan);

            // 符文刻度环：72 组长短交替刻线与 24 个菱形小符点
            for (int i = 0; i < 72; i++)
            {
                float a = i * Mathf.PI * 2f / 72f;
                float r0 = 374f;
                float r1 = (i % 6 == 0) ? 440f : (i % 3 == 0 ? 420f : 400f);
                Vector2 p0 = new Vector2(cx + Mathf.Cos(a) * r0, cy + Mathf.Sin(a) * r0);
                Vector2 p1 = new Vector2(cx + Mathf.Cos(a) * r1, cy + Mathf.Sin(a) * r1);
                ProceduralTextureFactory.DrawLine(pixels, size, size, p0, p1, i % 6 == 0 ? 5f : 3f, cyan);
            }

            // 内主环与六芒星（两个交叠三角形，直线段精确连接）
            ProceduralTextureFactory.DrawRing(pixels, size, size, cx, cy, 362, 4.5f, violet);
            Vector2[] hex = new Vector2[6];
            for (int i = 0; i < 6; i++)
            {
                float a = Mathf.PI * 0.5f + i * Mathf.PI / 3f;
                hex[i] = new Vector2(cx + Mathf.Cos(a) * 340f, cy + Mathf.Sin(a) * 340f);
            }
            for (int t = 0; t < 2; t++)
            {
                for (int k = 0; k < 3; k++)
                {
                    int i0 = t + k * 2;
                    int i1 = t + ((k + 1) % 3) * 2;
                    ProceduralTextureFactory.DrawLine(pixels, size, size, hex[i0], hex[i1], 6f, violet);
                }
            }

            // 中环与小五芒星（五角星直连顺序 0->2->4->1->3）
            ProceduralTextureFactory.DrawRing(pixels, size, size, cx, cy, 218, 4f, gold);
            ProceduralTextureFactory.DrawRing(pixels, size, size, cx, cy, 132, 3.5f, gold);
            Vector2[] pent = new Vector2[5];
            for (int i = 0; i < 5; i++)
            {
                float a = Mathf.PI * 0.5f + i * Mathf.PI * 2f / 5f;
                pent[i] = new Vector2(cx + Mathf.Cos(a) * 206f, cy + Mathf.Sin(a) * 206f);
            }
            for (int i = 0; i < 5; i++)
            {
                ProceduralTextureFactory.DrawLine(pixels, size, size, pent[i], pent[(i + 2) % 5], 5f, gold);
            }

            // 中心核与四方位装饰圆
            ProceduralTextureFactory.DrawCircle(pixels, size, size, cx, cy, 46, whiteHot, 2f);
            ProceduralTextureFactory.DrawRing(pixels, size, size, cx, cy, 74, 4, gold);
            for (int i = 0; i < 4; i++)
            {
                float a = i * Mathf.PI * 0.5f;
                ProceduralTextureFactory.DrawRing(pixels, size, size,
                    cx + Mathf.Cos(a) * 292f, cy + Mathf.Sin(a) * 292f, 16, 3.5f, cyan);
            }

            var tex = ProceduralTextureFactory.CreateTextureFromPixels(size, size, pixels, "MagicCircle");
            return ProceduralTextureFactory.SavePngTexture(MagicTexPath, tex, true, TextureWrapMode.Clamp);
        }

        public static void BuildScene()
        {
            var magicTex = AssetDatabase.LoadAssetAtPath<Texture2D>(MagicTexPath);
            if (magicTex == null)
            {
                magicTex = BuildMagicCircleTexture();
            }
            BuildMaterials(magicTex);

            var haloMat = AssetDatabase.LoadAssetAtPath<Material>(HaloMatPath);
            var decalMat = AssetDatabase.LoadAssetAtPath<Material>(DecalMatPath);

            var scene = StageBuilderUtil.NewStageScene(
                new Color(0.12f, 0.14f, 0.22f),
                new Color(0.08f, 0.1f, 0.15f),
                new Color(0.03f, 0.04f, 0.06f),
                Color.black);

            StageBuilderUtil.CreateDirectionalLight("Key Light", new Color(1f, 0.95f, 0.88f), 1.35f,
                new Vector3(46f, -35f, 0f), LightShadows.Soft, 0.72f);
            StageBuilderUtil.CreateDirectionalLight("Rim Light", new Color(0.5f, 0.68f, 1f), 0.55f,
                new Vector3(25f, 145f, 0f), LightShadows.None);

            var groundMat = StageBuilderUtil.GetOrCreateLitMaterial("Assets/Materials/DecalGround.mat",
                "DecalGround", new Color(0.16f, 0.17f, 0.21f), 0.25f);
            var rockMat = StageBuilderUtil.GetOrCreateLitMaterial("Assets/Materials/DecalRock.mat",
                "DecalRock", new Color(0.24f, 0.23f, 0.28f), 0.2f);
            var stepMat = StageBuilderUtil.GetOrCreateLitMaterial("Assets/Materials/DecalStep.mat",
                "DecalStep", new Color(0.2f, 0.22f, 0.27f), 0.22f);

            var ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.name = "Ground";
            ground.transform.localScale = new Vector3(5f, 1f, 5f);
            ground.GetComponent<Renderer>().sharedMaterial = groundMat;

            var root = new GameObject("DecalMagicCircleRoot");
            var terrain = new GameObject("SteppedTerrain");
            terrain.transform.SetParent(root.transform, false);

            // 高低错落的石块与斜面台阶：法阵从高处垂直投下，会同时爬上石顶并包覆石块侧面
            StageBuilderUtil.CreatePrimitive(PrimitiveType.Cube, "CenterPlatform", terrain.transform,
                new Vector3(0f, 0.12f, 0f), new Vector3(1.5f, 0.24f, 1.5f), Quaternion.identity, stepMat);

            for (int i = 0; i < 6; i++)
            {
                float a = i * Mathf.PI * 2f / 6f + 0.26f;
                float r = 1.35f;
                float h = 0.22f + (i % 3) * 0.2f;
                Vector3 pos = new Vector3(Mathf.Cos(a) * r, h * 0.5f, Mathf.Sin(a) * r);
                StageBuilderUtil.CreatePrimitive(PrimitiveType.Cube, "StepBlock" + i, terrain.transform,
                    pos, new Vector3(0.95f, h, 0.95f), Quaternion.Euler(0f, a * Mathf.Rad2Deg, 0f), stepMat);
            }

            // 外圈两块斜立岩石与一颗圆石，验证曲面与斜面上的法阵包裹
            StageBuilderUtil.CreatePrimitive(PrimitiveType.Cube, "TiltedSlabA", terrain.transform,
                new Vector3(-1.45f, 0.28f, 1.2f), new Vector3(0.9f, 0.55f, 0.9f), Quaternion.Euler(0f, 24f, 14f), rockMat);
            StageBuilderUtil.CreatePrimitive(PrimitiveType.Cube, "TiltedSlabB", terrain.transform,
                new Vector3(1.5f, 0.26f, -1.1f), new Vector3(0.85f, 0.5f, 0.85f), Quaternion.Euler(12f, -18f, 0f), rockMat);
            StageBuilderUtil.CreatePrimitive(PrimitiveType.Sphere, "Boulder", terrain.transform,
                new Vector3(1.35f, 0.24f, 1.25f), Vector3.one * 0.62f, Quaternion.identity, rockMat);

            // 外圈手写 HLSL 能量光环底盘
            var halo = StageBuilderUtil.CreateQuad("OuterHalo", root.transform,
                new Vector3(0f, 0.02f, 0f), new Vector3(5.6f, 5.6f, 1f), haloMat);
            halo.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);

            // URP DecalProjector：基础旋转 Euler(90, yaw, 0) 与内部 -90° 旋转抵消后垂直向下投影
            var projGo = new GameObject("MagicCircleProjector");
            projGo.transform.SetParent(root.transform, false);
            projGo.transform.position = new Vector3(0f, 2.8f, 0f);
            projGo.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            var projector = projGo.AddComponent<DecalProjector>();
            projector.material = decalMat;
            // pivot 置零：盒子中心就在 pos；size.x=宽(X)、size.y=深(Z)、size.z=高(Y，垂直跨度 size.z)
            projector.pivot = Vector3.zero;
            projector.size = new Vector3(4.4f, 4.4f, 6f);
            projector.fadeFactor = 0.95f;
            projector.drawDistance = 40f;

            var controller = root.AddComponent<DecalMagicCircleController>();
            controller.projector = projector;
            controller.autoPlay = true;
            controller.spinSpeed = 20f;
            controller.breatheSpeed = 1.6f;
            controller.minFade = 0.6f;
            controller.baseSizeXZ = 4.4f;
            controller.sizeWave = 0.2f;
            controller.depthSize = 6f;

            var panel = root.AddComponent<MaterialParameterPanel>();
            panel.targetMaterial = haloMat;
            panel.floatParameters = new[]
            {
                new MaterialParameterPanel.FloatParameter { displayName = "光环中心半径", propertyName = "_Radius", min = 0.3f, max = 1.05f, value = 0.88f },
                new MaterialParameterPanel.FloatParameter { displayName = "光环宽度", propertyName = "_RingWidth", min = 0.004f, max = 0.12f, value = 0.02f },
                new MaterialParameterPanel.FloatParameter { displayName = "外环间距比例", propertyName = "_OuterRingRatio", min = 1.02f, max = 1.25f, value = 1.08f },
                new MaterialParameterPanel.FloatParameter { displayName = "柔光扩散宽度", propertyName = "_GlowSoftness", min = 0.01f, max = 0.2f, value = 0.05f },
                new MaterialParameterPanel.FloatParameter { displayName = "光环亮度", propertyName = "_Intensity", min = 0.2f, max = 10f, value = 2.4f },
                new MaterialParameterPanel.FloatParameter { displayName = "脉冲速度", propertyName = "_PulseSpeed", min = 0f, max = 10f, value = 2f },
                new MaterialParameterPanel.FloatParameter { displayName = "脉冲幅度", propertyName = "_PulseAmount", min = 0f, max = 1f, value = 0.25f },
                new MaterialParameterPanel.FloatParameter { displayName = "符文旋转速度", propertyName = "_SpinSpeed", min = -5f, max = 5f, value = 0.6f },
                new MaterialParameterPanel.FloatParameter { displayName = "整体不透明度", propertyName = "_Opacity", min = 0f, max = 1f, value = 0.9f }
            };
            panel.colorPropertyName = "_BaseColor";
            panel.colorValue = new Color(0.25f, 0.85f, 1f, 1f);
            panel.showRuntimePanel = true;

            StageBuilderUtil.CreateCamera(new Vector3(0f, 0.35f, 0f), 40f, 7.6f, 44f,
                new Color(0.025f, 0.035f, 0.06f), 3.5f, 14f);
            StageBuilderUtil.CreateBloomVolume(VolumePath, 0.7f, 0.88f, 0.68f, new Color(0.8f, 0.92f, 1f));
            StageBuilderUtil.SaveAndRegister(scene, ScenePath);
        }
    }
}
