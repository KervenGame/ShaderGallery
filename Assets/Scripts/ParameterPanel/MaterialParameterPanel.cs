using UnityEngine;

namespace ShaderGallery.ParameterPanel
{
    /// <summary>
    /// 材质调参面板基类：保存参数列表，并负责把数值写进材质。
    /// 编辑模式与运行时都会实时生效（见 OnValidate）。
    /// </summary>
    public class MaterialParameterPanel : MonoBehaviour
    {
        [System.Serializable]
        public class FloatParameter
        {
            public string displayName = "强度";
            public string propertyName = "_Intensity";
            public float min = 0f;
            public float max = 1f;
            public float value = 0.5f;
            [Tooltip("滑条是否使用对数刻度（适合跨越数量级的参数）")]
            public bool logarithmic = false;
        }

        [Header("目标材质")]
        [Tooltip("留空时自动使用本物体或子物体上的 Renderer 材质")]
        public Material targetMaterial;

        [Header("Float 参数列表")]
        public FloatParameter[] floatParameters = new FloatParameter[0];

        [Header("Color 参数（可选）")]
        public string colorPropertyName = "";
        public Color colorValue = Color.cyan;

        [Header("运行时 UI")]
        [Tooltip("运行时是否自动生成滑条面板（可拖动实时调参）")]
        public bool showRuntimePanel = true;

        private void Start()
        {
            if (targetMaterial == null)
            {
                targetMaterial = ResolveMaterial();
            }

            if (targetMaterial == null)
            {
                Debug.LogWarning("[ParameterPanel] 未找到可调材质，请手动指定 targetMaterial");
                return;
            }

            ApplyAll();

            if (showRuntimePanel)
            {
                RuntimeParameterUI.Create(this);
            }
        }

        /// <summary>兜底：从自身或子物体的 Renderer 上找材质。</summary>
        public Material ResolveMaterial()
        {
            if (targetMaterial != null)
            {
                return targetMaterial;
            }

            var renderer = GetComponentInChildren<Renderer>();
            return renderer != null ? renderer.sharedMaterial : null;
        }

        /// <summary>把当前面板数值全部写入材质。</summary>
        public void ApplyAll()
        {
            if (targetMaterial == null)
            {
                return;
            }

            foreach (var p in floatParameters)
            {
                if (!string.IsNullOrEmpty(p.propertyName) && targetMaterial.HasProperty(p.propertyName))
                {
                    targetMaterial.SetFloat(p.propertyName, p.value);
                }
            }

            if (!string.IsNullOrEmpty(colorPropertyName) && targetMaterial.HasProperty(colorPropertyName))
            {
                targetMaterial.SetColor(colorPropertyName, colorValue);
            }
        }

        /// <summary>按索引写入单个参数（运行时滑条回调使用）。</summary>
        public void SetParameterValue(int index, float value)
        {
            if (index < 0 || index >= floatParameters.Length)
            {
                return;
            }

            floatParameters[index].value = value;
            var p = floatParameters[index];
            if (targetMaterial != null && !string.IsNullOrEmpty(p.propertyName))
            {
                targetMaterial.SetFloat(p.propertyName, value);
            }
        }

        /// <summary>兼容旧接口。</summary>
        public void OnFloatChanged(int index, float value) => SetParameterValue(index, value);

        private void OnValidate()
        {
            // 在 Inspector 里拖动数值时立刻生效；编辑模式下支持 Undo
            if (targetMaterial == null)
            {
                return;
            }

#if UNITY_EDITOR
            if (!Application.isPlaying)
            {
                UnityEditor.Undo.RecordObject(targetMaterial, "修改着色器参数");
            }
#endif

            ApplyAll();

#if UNITY_EDITOR
            if (!Application.isPlaying)
            {
                UnityEditor.EditorUtility.SetDirty(targetMaterial);
            }
#endif
        }

        [ContextMenu("从材质读取当前数值")]
        private void CaptureFromMaterial()
        {
            if (targetMaterial == null)
            {
                return;
            }

            foreach (var p in floatParameters)
            {
                if (!string.IsNullOrEmpty(p.propertyName) && targetMaterial.HasProperty(p.propertyName))
                {
                    p.value = targetMaterial.GetFloat(p.propertyName);
                }
            }

            if (!string.IsNullOrEmpty(colorPropertyName) && targetMaterial.HasProperty(colorPropertyName))
            {
                colorValue = targetMaterial.GetColor(colorPropertyName);
            }
        }
    }
}




