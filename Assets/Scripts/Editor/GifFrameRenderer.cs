using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace ShaderGallery.EditorTools
{
    /// <summary>
    /// 离线逐帧渲染 GIF 素材。
    /// batchmode 下无法进入 Play 模式，所以这里手动驱动动画：
    /// - Shader 的 _Time 用 Shader.SetGlobalVector 覆盖（顶点/噪声动画随之推进）
    /// - Transform 动画按运行时的同一套公式直接算
    /// - 材质进度类（溶解 / 冰冻 / 技能圈）调用各自 Controller 的 Set 方法
    /// 输出 PNG 序列到 Logs/gif_frames/&lt;name&gt;/，再由 ffmpeg 合成 GIF。
    /// </summary>
    public static class GifFrameRenderer
    {
        private const int Width = 640;
        private const int Height = 400;

        [MenuItem("ShaderGallery/渲染 GIF 帧序列", false, 30)]
        public static void RenderAll()
        {
            // 主展厅 UI 在 Start 中构建，批量模式无法直接渲染，
            // README 顶部展示图使用 Gallery_Preview.png，这里只渲染各效果场景。
            Render("Hologram", "Assets/Demo/Scenes/Hologram.unity", 28, TimePose);
            Render("EnergyOrb", "Assets/Demo/Scenes/EnergyOrb.unity", 28, OrbPose);
            Render("Dissolve", "Assets/Demo/Scenes/Dissolve.unity", 32, DissolvePose);
            Render("ToonWater", "Assets/Demo/Scenes/ToonWater.unity", 28, TimePose);
            Render("ScreenFX", "Assets/Demo/Scenes/ScreenFX.unity", 28, TimePose);
            Render("SkillRange", "Assets/Demo/Scenes/SkillRange.unity", 32, SkillRangePose);
            Render("FlowMap", "Assets/Demo/Scenes/FlowMap.unity", 28, TimePose);
            Render("Portal", "Assets/Demo/Scenes/Portal.unity", 28, TimePose);
            Render("Freeze", "Assets/Demo/Scenes/Freeze.unity", 32, FreezePose);
            Render("VolumetricLight", "Assets/Demo/Scenes/VolumetricLight.unity", 24, TimePose);
            Render("ScreenRefraction", "Assets/Demo/Scenes/ScreenRefraction.unity", 28, RefractionPose);
            Render("ToonCel", "Assets/Demo/Scenes/ToonCel.unity", 32, ToonCelPose);
            Render("CustomLighting", "Assets/Demo/Scenes/CustomLighting.unity", 36, CustomLightingPose);

            Debug.Log("[GifFrameRenderer] 全部帧渲染完成");
        }

        public static void Render(string name, string scenePath, int frameCount, Action<float> pose)
        {
            EditorSceneManager.OpenScene(scenePath);

            var cam = Camera.main;
            if (cam == null)
            {
                Debug.LogError("[GifFrameRenderer] 未找到主相机: " + scenePath);
                return;
            }

            var outDir = Path.Combine(Application.dataPath, "../Logs/gif_frames/" + name);
            Directory.CreateDirectory(outDir);
            foreach (var stale in Directory.GetFiles(outDir, "*.png"))
            {
                File.Delete(stale);
            }

            // 记录初始状态，供 pose 函数相对计算
            BeginScene();

            var rt = new RenderTexture(Width, Height, 24, RenderTextureFormat.ARGB32) { antiAliasing = 1 };
            rt.Create();
            cam.targetTexture = rt;

            for (int i = 0; i < frameCount; i++)
            {
                float t = frameCount <= 1 ? 0f : (float)i / frameCount;

                Shader.SetGlobalVector("_Time", new Vector4(t * 8f, t * 8f, t * 16f, t * 24f));
                pose(t);

                // 同一帧渲两次：第一帧让 TemporalAA / Bloom 之类的历史缓冲稳定下来
                cam.Render();
                cam.Render();

                RenderTexture.active = rt;
                var tex = new Texture2D(Width, Height, TextureFormat.RGB24, false);
                tex.ReadPixels(new Rect(0, 0, Width, Height), 0, 0);
                tex.Apply();
                RenderTexture.active = null;

                File.WriteAllBytes(Path.Combine(outDir, string.Format("frame_{0:D3}.png", i)), tex.EncodeToPNG());
                UnityEngine.Object.DestroyImmediate(tex);
            }

            EndScene();
            cam.targetTexture = null;
            rt.Release();
            UnityEngine.Object.DestroyImmediate(rt);

            Debug.Log("[GifFrameRenderer] " + name + " 输出 " + frameCount + " 帧 -> " + outDir);
        }

        // ------------------------------------------------------------------
        // 场景状态快照
        // ------------------------------------------------------------------

        private static readonly List<(Transform t, Vector3 pos, Quaternion rot, Vector3 scale)> Snapshot =
            new List<(Transform, Vector3, Quaternion, Vector3)>();

        private static void BeginScene()
        {
            Snapshot.Clear();
            foreach (var root in UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects())
            {
                foreach (var tr in root.GetComponentsInChildren<Transform>(true))
                {
                    Snapshot.Add((tr, tr.position, tr.rotation, tr.localScale));
                }
            }
        }

        private static void EndScene()
        {
            Snapshot.Clear();
        }

        private static bool TryGetBase(Transform t, out Vector3 pos, out Quaternion rot, out Vector3 scale)
        {
            foreach (var s in Snapshot)
            {
                if (s.t == t)
                {
                    pos = s.pos;
                    rot = s.rot;
                    scale = s.scale;
                    return true;
                }
            }

            pos = t.position;
            rot = t.rotation;
            scale = t.localScale;
            return false;
        }

        // ------------------------------------------------------------------
        // 各效果的姿态函数（t ∈ [0,1)）
        // ------------------------------------------------------------------

        /// <summary>纯 _Time 驱动的效果：噪声 / 流动 / 体积光。</summary>
        private static void TimePose(float t)
        {
        }

        /// <summary>能量球：自转 20°/s + 浮动 + 呼吸（周期 8s，与公式一致）。</summary>
        private static void OrbPose(float t)
        {
            var orb = GameObject.Find("EnergyOrb");
            if (orb == null)
            {
                return;
            }

            if (!TryGetBase(orb.transform, out var pos, out var rot, out var scale))
            {
                return;
            }

            // t 映射到 0..4 秒（GIF 的 4 个循环长度），速度与脚本一致
            float time = t * 4.8f;
            orb.transform.rotation = Quaternion.Euler(0f, 20f * time, 0f) * rot;
            orb.transform.position = pos + Vector3.up * (Mathf.Sin(time * 1.2f) * 0.12f);
            orb.transform.localScale = scale * (1f + Mathf.Sin(time * 1.6f) * 0.05f);
        }

        /// <summary>溶解：0→1→0 往返，往返之间不留空白，循环首尾相接。</summary>
        private static void DissolvePose(float t)
        {
            var controller = UnityEngine.Object.FindAnyObjectByType<ShaderGallery.Dissolve.DissolveController>();
            if (controller == null)
            {
                return;
            }

            controller.SetThreshold(TriangleWave(t));
        }

        /// <summary>技能范围：充能 0→1，末尾直接回到 0（技能圈的充能就是瞬回）。</summary>
        private static void SkillRangePose(float t)
        {
            var controller = UnityEngine.Object.FindAnyObjectByType<ShaderGallery.SkillRange.SkillRangeController>();
            if (controller == null)
            {
                return;
            }

            controller.SetFill(t);
        }

        /// <summary>冰冻 / 石化：0→1→0 往返。</summary>
        private static void FreezePose(float t)
        {
            var controller = UnityEngine.Object.FindAnyObjectByType<ShaderGallery.Freeze.FreezeController>();
            if (controller == null)
            {
                return;
            }

            controller.SetProgress(TriangleWave(t));
        }

        /// <summary>屏幕空间折射：方块 / 圆环自转 + 浮动。</summary>
        private static void RefractionPose(float t)
        {
            var controller = UnityEngine.Object.FindAnyObjectByType<ShaderGallery.ScreenRefraction.ScreenRefractionController>();
            if (controller == null)
            {
                return;
            }

            float time = t * 6f;

            if (controller.spinTargets != null)
            {
                for (int i = 0; i < controller.spinTargets.Length; i++)
                {
                    var target = controller.spinTargets[i];
                    if (target == null || !TryGetBase(target, out _, out var rot, out _))
                    {
                        continue;
                    }

                    target.rotation = Quaternion.Euler(0f, controller.spinSpeed * time, 0f) * rot;
                }
            }

            if (controller.bobTargets == null)
            {
                return;
            }

            for (int i = 0; i < controller.bobTargets.Length; i++)
            {
                var target = controller.bobTargets[i];
                if (target == null || !TryGetBase(target, out var pos, out _, out _))
                {
                    continue;
                }

                target.position = pos + Vector3.up *
                    (Mathf.Sin(time * controller.bobSpeed + i * controller.bobPhaseStep) * controller.bobAmplitude);
            }
        }

        /// <summary>描边卡渲：三件道具自转 + 呼吸。</summary>
        private static void ToonCelPose(float t)
        {
            var turntables = UnityEngine.Object.FindObjectsByType<ShaderGallery.ToonCel.ToonCelTurntable>(
                FindObjectsSortMode.None);

            float time = t * 8f;
            foreach (var turntable in turntables)
            {
                if (turntable == null)
                {
                    continue;
                }

                if (!TryGetBase(turntable.transform, out _, out var rot, out var scale))
                {
                    continue;
                }

                turntable.transform.rotation = Quaternion.Euler(0f, turntable.spinSpeed * time, 0f) * rot;

                if (turntable.breatheAmount > 0f)
                {
                    float k = 1f + Mathf.Sin(time * turntable.breatheSpeed) * turntable.breatheAmount;
                    turntable.transform.localScale = new Vector3(
                        scale.x / Mathf.Sqrt(k), scale.y * k, scale.z / Mathf.Sqrt(k));
                }
            }
        }

        /// <summary>自定义光照：主光 + 两个点光环绕。</summary>
        private static void CustomLightingPose(float t)
        {
            var rig = UnityEngine.Object.FindAnyObjectByType<ShaderGallery.CustomLighting.LightRigOrbit>();
            if (rig == null)
            {
                return;
            }

            float time = t * 12f; // 12 秒内主光转 168°、点光转 312°，覆盖正面到背光
            if (rig.keyLight != null && TryGetBase(rig.keyLight, out _, out _, out _))
            {
                float yaw = rig.keyLight.eulerAngles.y;
                rig.keyLight.rotation = Quaternion.Euler(rig.keyPitch, yaw + rig.keySpinSpeed * time, 0f);
            }

            if (rig.pointLights == null)
            {
                return;
            }

            for (int i = 0; i < rig.pointLights.Length; i++)
            {
                var light = rig.pointLights[i];
                if (light == null || !TryGetBase(light, out var pos, out _, out _))
                {
                    continue;
                }

                float angle = rig.pointSpinSpeed * time + i * (360f / rig.pointLights.Length);
                float rad = angle * Mathf.Deg2Rad;
                light.position = pos + new Vector3(
                    Mathf.Cos(rad) * rig.pointRadius,
                    Mathf.Sin(rad * 2f) * 0.35f,
                    Mathf.Sin(rad) * rig.pointRadius);
            }
        }

        private static float TriangleWave(float t)
        {
            // 0→1→0，两端速度一致，循环时没有跳变
            return 1f - Mathf.Abs(t * 2f - 1f);
        }
    }
}
