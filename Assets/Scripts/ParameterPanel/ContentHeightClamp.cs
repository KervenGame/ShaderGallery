using UnityEngine;

namespace ShaderGallery.ParameterPanel
{
    /// <summary>
    /// 让面板高度跟随内容自适应，同时不超过父级可用高度。
    /// 放在面板根节点上，内容高度变化时会自动校正（例如窗口尺寸改变）。
    /// </summary>
    [RequireComponent(typeof(RectTransform))]
    public class ContentHeightClamp : MonoBehaviour
    {
        [Tooltip("内容根节点（用于测量内容高度）")]
        public RectTransform content;

        [Tooltip("面板上下内边距之和")]
        public float verticalPadding = 24f;

        [Tooltip("面板最小高度")]
        public float minHeight = 120f;

        private RectTransform _rt;
        private RectTransform _parentRt;

        private void Awake()
        {
            CacheRefs();
        }

        private void LateUpdate()
        {
            Apply();
        }

        private void CacheRefs()
        {
            if (_rt == null)
            {
                _rt = (RectTransform)transform;
            }
            if (_parentRt == null)
            {
                _parentRt = _rt.parent as RectTransform;
            }
        }

        /// <summary>立即校正一次高度。</summary>
        public void Apply()
        {
            CacheRefs();
            if (content == null || _parentRt == null)
            {
                return;
            }

            float parentHeight = _parentRt.rect.height;
            float desired = content.rect.height + verticalPadding;
            float clamped = Mathf.Clamp(desired, minHeight, Mathf.Max(minHeight, parentHeight - 32f));

            if (Mathf.Abs(_rt.sizeDelta.y - clamped) > 0.5f)
            {
                _rt.sizeDelta = new Vector2(_rt.sizeDelta.x, clamped);
            }
        }
    }
}

