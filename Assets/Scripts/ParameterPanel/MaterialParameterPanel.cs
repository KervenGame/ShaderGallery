using UnityEngine;

namespace ShaderGallery.ParameterPanel
{
    /// <summary>
    /// 运行时材质调参面板：通过滑条实时修改材质的 Float 参数。
    /// 用法：挂到场景中，指定材质与参数名，运行时拖动滑条即可实时预览。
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
        }

        [Header("目标材质")]
        public Material targetMaterial;

        [Header("Float 参数列表")]
        public FloatParameter[] floatParameters = new FloatParameter[0];

        [Header("Color 参数（可选）")]
        public string colorPropertyName = "_FresnelColor";
        public Color colorValue = Color.cyan;

        private void Start()
        {
            if (targetMaterial == null)
            {
                Debug.LogWarning("[ParameterPanel] 未设置 targetMaterial");
                return;
            }

            ApplyAll();
        }

        /// <summary>
        /// 应用所有参数到材质（Inspector 按钮可调用）。
        /// </summary>
        public void ApplyAll()
        {
            if (targetMaterial == null) return;

            foreach (var p in floatParameters)
            {
                if (!string.IsNullOrEmpty(p.propertyName))
                    targetMaterial.SetFloat(p.propertyName, p.value);
            }

            if (!string.IsNullOrEmpty(colorPropertyName))
                targetMaterial.SetColor(colorPropertyName, colorValue);
        }

        /// <summary>
        /// 单个参数变化时调用（供 UI Slider 的 OnValueChanged 绑定）。
        /// </summary>
        public void OnFloatChanged(int index, float value)
        {
            if (targetMaterial == null || index < 0 || index >= floatParameters.Length) return;

            floatParameters[index].value = value;
            targetMaterial.SetFloat(floatParameters[index].propertyName, value);
        }
    }
}
