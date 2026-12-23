using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace ShaderGallery.EditorTools
{
    /// <summary>批量模式下渲染场景预览图，用于检查效果。</summary>
    public static class ScenePreviewRenderer
    {
        public static void RenderHologram() =>
            Render("Assets/Demo/Scenes/Hologram.unity", "Hologram_Preview.png", "Hologram");

        public static void RenderEnergyOrb() =>
            Render("Assets/Demo/Scenes/EnergyOrb.unity", "EnergyOrb_Preview.png", "EnergyOrb");

        /// <summary>重渲受双 Pass LightMode 修复影响的两张主预览图与溶解过程对照图。</summary>
        public static void RenderDissolveAndEnergyOrbPreviews()
        {
            RenderDissolve();
            RenderDissolveSequence();
            RenderEnergyOrb();
        }

        /// <summary>主预览图：停在中途进度，突出烧灼边缘。</summary>
        public static void RenderDissolve() =>
            Render("Assets/Demo/Scenes/Dissolve.unity", "Dissolve_Preview.png", "Dissolve", 0.5f);

        /// <summary>卡通水面预览图。</summary>
        public static void RenderToonWater() =>
            Render("Assets/Demo/Scenes/ToonWater.unity", "ToonWater_Preview.png", "ToonWater");

        /// <summary>屏幕后处理预览图（开启马赛克 / 色调分离 / 水波纹，并推进时间到波纹清晰的相位）。</summary>
        public static void RenderScreenFX() =>
            Render("Assets/Demo/Scenes/ScreenFX.unity", "ScreenFX_Preview.png", "ScreenFX", -1f, -1f, -1f, 4.2f);

        /// <summary>局部溶解预览图：侵蚀核心贴在球体左前侧，蚀出深月牙缺口。</summary>
        public static void RenderProximityDissolve()
        {
            EditorSceneManager.OpenScene("Assets/Demo/Scenes/ProximityDissolve.unity");
            var controller = Object.FindAnyObjectByType<ShaderGallery.ProximityDissolve.ProximityDissolveController>();
            if (controller == null)
            {
                Debug.LogError("[ScenePreviewRenderer] 场景中没有 ProximityDissolveController");
                return;
            }

            controller.enabled = false;
            controller.SetCenterPosition(new Vector3(-0.95f, 1.5f, -0.2f));
            CaptureCamera("ProximityDissolve_Preview.png", "ProximityDissolve", 2.6f);
        }

        /// <summary>模型裁切预览图：斜切到约 46% 进度，露出激光切缘与网格断面。</summary>
        public static void RenderModelSlice()
        {
            EditorSceneManager.OpenScene("Assets/Demo/Scenes/ModelSlice.unity");
            var controller = Object.FindAnyObjectByType<ShaderGallery.ModelSlice.ModelSliceController>();
            if (controller == null)
            {
                Debug.LogError("[ScenePreviewRenderer] 场景中没有 ModelSliceController");
                return;
            }

            controller.enabled = false;
            controller.SetProgress(0.38f);
            CaptureCamera("ModelSlice_Preview.png", "ModelSlice", 3.2f);
        }

        /// <summary>积雪覆盖预览图：约 62% 进度，平顶厚雪、斜坡覆雪、竖壁露岩。</summary>
        public static void RenderSnowCover()
        {
            EditorSceneManager.OpenScene("Assets/Demo/Scenes/SnowCover.unity");
            var controller = Object.FindAnyObjectByType<ShaderGallery.SnowCover.SnowCoverController>();
            if (controller == null)
            {
                Debug.LogError("[ScenePreviewRenderer] 场景中没有 SnowCoverController");
                return;
            }

            controller.enabled = false;
            controller.SetProgress(0.62f);
            CaptureCamera("SnowCover_Preview.png", "SnowCover", 2f);
        }

        /// <summary>无贴图火焰预览图：固定时间相位与火光强度。</summary>
        public static void RenderFire()
        {
            EditorSceneManager.OpenScene("Assets/Demo/Scenes/Fire.unity");
            var controller = Object.FindAnyObjectByType<ShaderGallery.Fire.FireController>();
            if (controller != null)
            {
                controller.enabled = false;
                controller.ApplyPose(3.4f);
            }
            CaptureCamera("Fire_Preview.png", "Fire", 3.4f);
        }

        /// <summary>无贴图闪电预览图：停在主回击最亮时刻，固定种子保证可复现。</summary>
        public static void RenderLightning() => RenderLightning(12.4f);

        public static void RenderLightning(float seed)
        {
            EditorSceneManager.OpenScene("Assets/Demo/Scenes/Lightning.unity");
            var controller = Object.FindAnyObjectByType<ShaderGallery.Lightning.LightningController>();
            if (controller == null)
            {
                Debug.LogError("[ScenePreviewRenderer] 场景中没有 LightningController");
                return;
            }

            controller.enabled = false;
            controller.SetStrike(1f, seed);
            CaptureCamera("Lightning_Preview.png", "Lightning", 5f);
        }

        /// <summary>Loading 水球预览图：停在 62% 水位，双载体同步。</summary>
        public static void RenderLiquidLoading()
        {
            EditorSceneManager.OpenScene("Assets/Demo/Scenes/LiquidLoading.unity");
            var controller = Object.FindAnyObjectByType<ShaderGallery.LiquidLoading.LiquidLoadingController>();
            if (controller == null)
            {
                Debug.LogError("[ScenePreviewRenderer] 场景中没有 LiquidLoadingController");
                return;
            }

            controller.enabled = false;
            controller.SetFill(0.62f);
            CaptureCamera("LiquidLoading_Preview.png", "LiquidLoading", 2.15f);
        }

        // ==================== 第四阶段第二批预览（9 个效果） ====================

        public static void RenderDecalMagicCircle()
        {
            EditorSceneManager.OpenScene("Assets/Demo/Scenes/DecalMagicCircle.unity");
            var controller = Object.FindAnyObjectByType<ShaderGallery.DecalMagicCircle.DecalMagicCircleController>();
            if (controller != null)
            {
                controller.enabled = false;
                controller.ApplyPose(1.8f);
            }
            CaptureCamera("DecalMagicCircle_Preview.png", "DecalMagicCircle", 2.2f);
        }

        public static void RenderModelGraffiti()
        {
            EditorSceneManager.OpenScene("Assets/Demo/Scenes/ModelGraffiti.unity");
            var controller = Object.FindAnyObjectByType<ShaderGallery.Graffiti.ModelGraffitiController>();
            if (controller == null)
            {
                Debug.LogError("[ScenePreviewRenderer] 未找到 ModelGraffitiController");
                return;
            }
            controller.enabled = false;
            controller.ApplyOfflinePaint(6.8f);
            CaptureCamera("ModelGraffiti_Preview.png", "ModelGraffiti", 2.5f);
        }

        public static void RenderScratchCard()
        {
            EditorSceneManager.OpenScene("Assets/Demo/Scenes/ScratchCard.unity");
            var controller = Object.FindAnyObjectByType<ShaderGallery.ScratchCard.ScratchCardController>();
            if (controller == null)
            {
                Debug.LogError("[ScenePreviewRenderer] 未找到 ScratchCardController");
                return;
            }
            controller.enabled = false;
            controller.ApplyOfflineScratch(3.4f);
            CaptureCamera("ScratchCard_Preview.png", "ScratchCard", 2f);
        }

        public static void RenderBulletTrail()
        {
            EditorSceneManager.OpenScene("Assets/Demo/Scenes/BulletTrail.unity");
            var controller = Object.FindAnyObjectByType<ShaderGallery.BulletTrail.BulletTrailController>();
            if (controller == null)
            {
                Debug.LogError("[ScenePreviewRenderer] 未找到 BulletTrailController");
                return;
            }
            controller.enabled = false;
            controller.ApplyPose(1.75f);
            CaptureCamera("BulletTrail_Preview.png", "BulletTrail", 2.5f);
        }

        public static void RenderParticleDissolve()
        {
            EditorSceneManager.OpenScene("Assets/Demo/Scenes/ParticleDissolve.unity");
            var controller = Object.FindAnyObjectByType<ShaderGallery.ParticleDissolve.ParticleDissolveController>();
            if (controller == null)
            {
                Debug.LogError("[ScenePreviewRenderer] 未找到 ParticleDissolveController");
                return;
            }
            controller.enabled = false;
            controller.ApplyOfflinePose(3.4f, 0.45f);
            CaptureCamera("ParticleDissolve_Preview.png", "ParticleDissolve", 3.4f);
        }

        public static void RenderSpriteOutline2D()
        {
            EditorSceneManager.OpenScene("Assets/Demo/Scenes/SpriteOutline2D.unity");
            var controller = Object.FindAnyObjectByType<ShaderGallery.SpriteOutline2D.SpriteOutline2DController>();
            if (controller != null)
            {
                controller.enabled = false;
                controller.ApplyOfflinePose(0.4f);
            }
            CaptureCamera("SpriteOutline2D_Preview.png", "SpriteOutline2D", 1.4f);
        }

        public static void RenderUITransition()
        {
            EditorSceneManager.OpenScene("Assets/Demo/Scenes/UITransition.unity");
            var controller = Object.FindAnyObjectByType<ShaderGallery.UITransition.UITransitionController>();
            if (controller != null)
            {
                controller.enabled = false;
                controller.ApplyOfflinePose(0.46f, 0f);
            }
            CaptureCamera("UITransition_Preview.png", "UITransition", 2f);
        }

        public static void RenderMetalIce()
        {
            EditorSceneManager.OpenScene("Assets/Demo/Scenes/MetalIce.unity");
            var controller = Object.FindAnyObjectByType<ShaderGallery.MetalIce.MetalIceController>();
            if (controller != null)
            {
                controller.enabled = false;
                controller.ApplyOfflinePose(1.6f);
            }
            CaptureCamera("MetalIce_Preview.png", "MetalIce", 1.2f);
        }

        public static void RenderFlagWave() =>
            Render("Assets/Demo/Scenes/FlagWave.unity", "FlagWave_Preview.png", "FlagWave", -1f, -1f, -1f, 3.6f);

        public static void RenderPhase4Batch2()
        {
            RenderDecalMagicCircle();
            RenderModelGraffiti();
            RenderScratchCard();
            RenderBulletTrail();
            RenderParticleDissolve();
            RenderSpriteOutline2D();
            RenderUITransition();
            RenderMetalIce();
            RenderFlagWave();
        }

        /// <summary>一次渲染第四阶段全部 6 张新效果预览图。</summary>
        public static void RenderPhase4Batch1()
        {
            RenderProximityDissolve();
            RenderModelSlice();
            RenderSnowCover();
            RenderFire();
            RenderLightning();
            RenderLiquidLoading();
        }

        /// <summary>技能范围指示圈预览图：停在充能 62% 的进度。</summary>
        public static void RenderSkillRange() =>
            Render("Assets/Demo/Scenes/SkillRange.unity", "SkillRange_Preview.png", "SkillRange", -1f, 0.62f);

        /// <summary>流光材质预览图。</summary>
        public static void RenderFlowMap() =>
            Render("Assets/Demo/Scenes/FlowMap.unity", "FlowMap_Preview.png", "FlowMap");

        /// <summary>传送门预览图。</summary>
        public static void RenderPortal() =>
            Render("Assets/Demo/Scenes/Portal.unity", "Portal_Preview.png", "Portal");

        /// <summary>冰冻 / 石化预览图：停在渐变 55% 的进度。</summary>
        public static void RenderFreeze() =>
            Render("Assets/Demo/Scenes/Freeze.unity", "Freeze_Preview.png", "Freeze", -1f, -1f, 0.55f);

        /// <summary>体积光预览图。</summary>
        public static void RenderVolumetricLight() =>
            Render("Assets/Demo/Scenes/VolumetricLight.unity", "VolumetricLight_Preview.png", "VolumetricLight");

        /// <summary>屏幕空间折射预览图。</summary>
        public static void RenderScreenRefraction() =>
            Render("Assets/Demo/Scenes/ScreenRefraction.unity", "ScreenRefraction_Preview.png", "ScreenRefraction");

        /// <summary>描边 + 卡渲预览图。</summary>
        public static void RenderToonCel() =>
            Render("Assets/Demo/Scenes/ToonCel.unity", "ToonCel_Preview.png", "ToonCel");

        /// <summary>自定义光照模型预览图。</summary>
        public static void RenderCustomLighting() =>
            Render("Assets/Demo/Scenes/CustomLighting.unity", "CustomLighting_Preview.png", "CustomLighting");

        /// <summary>渲染溶解过程的多个进度，拼成一张对照图。</summary>
        public static void RenderDissolveSequence()
        {
            const string scenePath = "Assets/Demo/Scenes/Dissolve.unity";
            EditorSceneManager.OpenScene(scenePath);

            var controller = Object.FindAnyObjectByType<ShaderGallery.Dissolve.DissolveController>();
            if (controller == null)
            {
                Debug.LogError("[ScenePreviewRenderer] 场景中没有 DissolveController");
                return;
            }

            controller.enabled = false; // 关掉自动播放，手动控制进度
            controller.ApplyHeightBounds(); // 按包围盒重算世界高度范围

            var cam = Camera.main;
            if (cam == null)
            {
                Debug.LogError("[ScenePreviewRenderer] 未找到主相机");
                return;
            }

            const int width = 480;
            const int height = 300;
            float[] thresholds = { 0f, 0.25f, 0.5f, 0.75f, 0.92f };

            var rt = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
            rt.Create();
            cam.targetTexture = rt;

            var sheet = new Texture2D(width * thresholds.Length, height, TextureFormat.RGB24, false);

            for (int i = 0; i < thresholds.Length; i++)
            {
                controller.SetThreshold(thresholds[i]);
                for (int f = 0; f < 4; f++)
                {
                    cam.Render();
                }

                RenderTexture.active = rt;
                var tex = new Texture2D(width, height, TextureFormat.RGB24, false);
                tex.ReadPixels(new Rect(0, 0, width, height), 0, 0);
                tex.Apply();
                RenderTexture.active = null;

                sheet.SetPixels(i * width, 0, width, height, tex.GetPixels());
                Object.DestroyImmediate(tex);
            }

            sheet.Apply();

            var outDir = Path.Combine(Application.dataPath, "../Screenshots");
            Directory.CreateDirectory(outDir);
            var outPath = Path.Combine(outDir, "Dissolve_Sequence.png");
            File.WriteAllBytes(outPath, sheet.EncodeToPNG());

            Object.DestroyImmediate(sheet);
            cam.targetTexture = null;
            rt.Release();

            controller.SetThreshold(0f);
            Debug.Log("[ScenePreviewRenderer] 溶解过程对照图已输出: " + outPath);
        }

        private static void Render(string scenePath, string fileName, string label, float dissolveThreshold = -1f, float skillFill = -1f, float freezeProgress = -1f, float baseTime = -1f)
        {
            EditorSceneManager.OpenScene(scenePath);

            // 溶解类效果需要在打开场景后再设定进度
            if (dissolveThreshold >= 0f)
            {
                var controller = Object.FindAnyObjectByType<ShaderGallery.Dissolve.DissolveController>();
                if (controller != null)
                {
                    controller.enabled = false;
                    controller.ApplyHeightBounds();
                    controller.SetThreshold(dissolveThreshold);
                }
            }

            // 技能指示圈：停止自动充能，停在指定进度
            if (skillFill >= 0f)
            {
                var controller = Object.FindAnyObjectByType<ShaderGallery.SkillRange.SkillRangeController>();
                if (controller != null)
                {
                    controller.SetFill(skillFill);
                }
            }

            // 冰冻 / 石化：停止自动播放，停在指定进度
            if (freezeProgress >= 0f)
            {
                var controller = Object.FindAnyObjectByType<ShaderGallery.Freeze.FreezeController>();
                if (controller != null)
                {
                    controller.enabled = false;
                    controller.ApplyHeightBounds();
                    controller.SetProgress(freezeProgress);
                }
            }

            CaptureCamera(fileName, label, baseTime);
        }

        private static void CaptureCamera(string fileName, string label, float baseTime = -1f)
        {
            var cam = Camera.main;
            if (cam == null)
            {
                Debug.LogError("[ScenePreviewRenderer] 未找到主相机: " + label);
                return;
            }

            const int width = 960;
            const int height = 600;
            var rt = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32)
            {
                antiAliasing = 4
            };
            rt.Create();

            cam.targetTexture = rt;

            // 动画类效果：多渲染几帧；baseTime >= 0 时显式推进全局 _Time，确保批量离线渲染也处在有代表性的相位
            for (int i = 0; i < 6; i++)
            {
                if (baseTime >= 0f)
                {
                    float t = baseTime + i * 0.06f;
                    Shader.SetGlobalVector("_Time", new Vector4(t, t, t * 2f, t * 3f));
                }
                cam.Render();
            }

            RenderTexture.active = rt;
            var tex = new Texture2D(width, height, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, width, height), 0, 0);
            tex.Apply();
            RenderTexture.active = null;

            var outDir = Path.Combine(Application.dataPath, "../Screenshots");
            Directory.CreateDirectory(outDir);
            var outPath = Path.Combine(outDir, fileName);
            File.WriteAllBytes(outPath, tex.EncodeToPNG());
            Debug.Log("[ScenePreviewRenderer] " + label + " 预览图已输出: " + outPath);

            cam.targetTexture = null;
            rt.Release();
            Object.DestroyImmediate(rt);
            Object.DestroyImmediate(tex);
        }
    }
}











