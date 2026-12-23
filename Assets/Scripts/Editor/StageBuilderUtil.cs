using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using ShaderGallery.CameraOrbit;

namespace ShaderGallery.EditorTools
{
    /// <summary>
    /// 场景构建器公共工具：集中处理 URP Lit 材质、透明材质、灯光、Bloom Volume、
    /// 相机环绕（Play 起始视角与编辑态构图严格一致）与 Build Settings 注册。
    /// </summary>
    public static class StageBuilderUtil
    {
        public static Shader LoadShader(string path)
        {
            var shader = AssetDatabase.LoadAssetAtPath<Shader>(path);
            if (shader == null)
            {
                throw new FileNotFoundException("找不到 Shader: " + path);
            }
            return shader;
        }

        public static Material GetOrCreateMaterial(string path, string name, Shader shader)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(shader) { name = name };
                AssetDatabase.CreateAsset(mat, path);
            }
            else
            {
                mat.shader = shader;
            }
            return mat;
        }

        public static Material GetOrCreateLitMaterial(string path, string name, Color color,
            float smoothness, float metallic = 0f, Color emission = default)
        {
            var mat = GetOrCreateMaterial(path, name, Shader.Find("Universal Render Pipeline/Lit"));
            mat.SetColor("_BaseColor", color);
            mat.SetFloat("_Smoothness", smoothness);
            mat.SetFloat("_Metallic", metallic);
            mat.SetFloat("_Surface", 0f);
            mat.DisableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.SetOverrideTag("RenderType", "Opaque");
            mat.renderQueue = (int)RenderQueue.Geometry;

            if (emission.maxColorComponent > 0.0001f)
            {
                mat.EnableKeyword("_EMISSION");
                mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
                mat.SetColor("_EmissionColor", emission);
            }
            else
            {
                mat.DisableKeyword("_EMISSION");
                mat.SetColor("_EmissionColor", Color.black);
                mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.EmissiveIsBlack;
            }

            EditorUtility.SetDirty(mat);
            return mat;
        }

        /// <summary>URP Unlit 加法透明材质（用于激光切面指示面片等）。</summary>
        public static Material GetOrCreateAdditiveMaterial(string path, string name, Color color)
        {
            var mat = GetOrCreateMaterial(path, name, Shader.Find("Universal Render Pipeline/Unlit"));
            mat.SetColor("_BaseColor", color);
            mat.SetFloat("_Surface", 1f);
            mat.SetFloat("_Blend", 2f); // BlendMode.Additive
            mat.SetFloat("_AlphaClip", 0f);
            mat.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            mat.SetFloat("_DstBlend", (float)BlendMode.One);
            mat.SetFloat("_SrcBlendAlpha", (float)BlendMode.One);
            mat.SetFloat("_DstBlendAlpha", (float)BlendMode.One);
            mat.SetFloat("_ZWrite", 0f);
            mat.SetFloat("_Cull", 0f);
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.DisableKeyword("_ALPHATEST_ON");
            mat.DisableKeyword("_ALPHAPREMULTIPLY_ON");
            mat.SetOverrideTag("RenderType", "Transparent");
            mat.renderQueue = (int)RenderQueue.Transparent;
            EditorUtility.SetDirty(mat);
            return mat;
        }

        public static Scene NewStageScene(Color sky, Color equator, Color ground, Color bg)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            RenderSettings.skybox = null;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = sky;
            RenderSettings.ambientEquatorColor = equator;
            RenderSettings.ambientGroundColor = ground;
            RenderSettings.fog = false;
            return scene;
        }

        public static Light CreateDirectionalLight(string name, Color color, float intensity,
            Vector3 eulerAngles, LightShadows shadows = LightShadows.Soft, float shadowStrength = 0.75f)
        {
            var go = new GameObject(name);
            go.transform.rotation = Quaternion.Euler(eulerAngles);
            var light = go.AddComponent<Light>();
            light.type = LightType.Directional;
            light.color = color;
            light.intensity = intensity;
            light.shadows = shadows;
            light.shadowStrength = shadowStrength;
            return light;
        }

        public static Light CreatePointLight(string name, Transform parent, Vector3 localPos,
            Color color, float intensity, float range)
        {
            var go = new GameObject(name);
            if (parent != null) go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            var light = go.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = color;
            light.intensity = intensity;
            light.range = range;
            light.shadows = LightShadows.None;
            return light;
        }

        public static GameObject CreatePrimitive(PrimitiveType type, string name, Transform parent,
            Vector3 localPos, Vector3 localScale, Quaternion localRot, Material material, bool keepCollider = false)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            if (parent != null) go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = localRot;
            go.transform.localScale = localScale;
            if (!keepCollider)
            {
                var col = go.GetComponent<Collider>();
                if (col != null) Object.DestroyImmediate(col);
            }
            if (material != null) go.GetComponent<Renderer>().sharedMaterial = material;
            return go;
        }

        public static GameObject CreateMeshObject(string name, Transform parent, Mesh mesh,
            Vector3 localPos, Vector3 localScale, Quaternion localRot, Material material)
        {
            var go = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
            if (parent != null) go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = localRot;
            go.transform.localScale = localScale;
            go.GetComponent<MeshFilter>().sharedMesh = mesh;
            go.GetComponent<MeshRenderer>().sharedMaterial = material;
            return go;
        }

        public static GameObject CreateQuad(string name, Transform parent, Vector3 localPos,
            Vector3 localScale, Material material)
        {
            var go = CreatePrimitive(PrimitiveType.Quad, name, parent, localPos, localScale,
                Quaternion.identity, material, false);
            var r = go.GetComponent<MeshRenderer>();
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
            return go;
        }

        public static void CreateBloomVolume(string profilePath, float intensity, float threshold = 0.92f,
            float scatter = 0.72f, Color tint = default)
        {
            if (tint == default) tint = Color.white;
            Directory.CreateDirectory(Path.GetDirectoryName(profilePath));
            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(profilePath);
            if (profile == null)
            {
                profile = ScriptableObject.CreateInstance<VolumeProfile>();
                AssetDatabase.CreateAsset(profile, profilePath);
            }

            if (!profile.TryGet<Bloom>(out var bloom))
            {
                bloom = profile.Add<Bloom>(true);
                bloom.name = "Bloom";
                bloom.hideFlags = HideFlags.HideInHierarchy;
                AssetDatabase.AddObjectToAsset(bloom, profile);
            }

            bloom.active = true;
            bloom.intensity.Override(intensity);
            bloom.threshold.Override(threshold);
            bloom.scatter.Override(scatter);
            bloom.tint.Override(tint);
            bloom.highQualityFiltering.Override(true);
            EditorUtility.SetDirty(profile);

            var volumeGo = new GameObject("PostProcessVolume");
            var volume = volumeGo.AddComponent<Volume>();
            volume.isGlobal = true;
            volume.priority = 1f;
            volume.sharedProfile = profile;
        }

        /// <summary>
        /// 相机与环绕控制器：把 CameraFocus 放在 focusPoint，相机按 pitch/distance 摆好后，
        /// Play 模式 Start 计算出的位置与编辑态完全一致（不会切 Play 瞬移）。
        /// </summary>
        public static Camera CreateCamera(Vector3 focusPoint, float pitchDeg, float distance,
            float fov, Color bgColor, float minDistance = 2f, float maxDistance = 14f)
        {
            var focusGo = new GameObject("CameraFocus");
            focusGo.transform.position = focusPoint;

            var camGo = new GameObject("Main Camera") { tag = "MainCamera" };
            var cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = bgColor;
            cam.fieldOfView = fov;
            cam.nearClipPlane = 0.1f;
            cam.farClipPlane = 120f;
            camGo.AddComponent<AudioListener>();

            float pitchRad = pitchDeg * Mathf.Deg2Rad;
            camGo.transform.position = focusPoint +
                new Vector3(0f, Mathf.Sin(pitchRad) * distance, -Mathf.Cos(pitchRad) * distance);
            camGo.transform.LookAt(focusPoint);

            var camData = camGo.GetComponent<UniversalAdditionalCameraData>();
            if (camData == null) camData = camGo.AddComponent<UniversalAdditionalCameraData>();
            camData.renderPostProcessing = true;

            var orbit = camGo.AddComponent<CameraOrbitController>();
            orbit.target = focusGo.transform;
            orbit.rotationSpeed = 110f;
            orbit.zoomSpeed = 5f;
            orbit.initialPitch = pitchDeg;
            orbit.minDistance = minDistance;
            orbit.maxDistance = maxDistance;

            return cam;
        }

        public static void SaveAndRegister(Scene scene, string scenePath)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(scenePath));
            EditorSceneManager.SaveScene(scene, scenePath);
            AddToBuildSettings(scenePath);
        }

        public static void AddToBuildSettings(string scenePath)
        {
            var existing = EditorBuildSettings.scenes;
            foreach (var s in existing)
            {
                if (s.path == scenePath) return;
            }

            var list = new EditorBuildSettingsScene[existing.Length + 1];
            System.Array.Copy(existing, list, existing.Length);
            list[list.Length - 1] = new EditorBuildSettingsScene(scenePath, true);
            EditorBuildSettings.scenes = list;
        }
    }
}
