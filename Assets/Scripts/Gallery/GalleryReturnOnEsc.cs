using UnityEngine;

namespace ShaderGallery.Gallery
{
    /// <summary>
    /// 挂在每个效果场景里：按 ESC 返回主展厅。
    /// 只在"从展厅进入"时响应；在编辑器里直接打开效果场景按 ESC 不会跳走。
    /// </summary>
    public class GalleryReturnOnEsc : MonoBehaviour
    {
        public KeyCode returnKey = KeyCode.Escape;

        private void Update()
        {
            if (!Input.GetKeyDown(returnKey))
            {
                return;
            }

            var nav = GalleryNavigator.Instance;
            if (nav == null || !nav.InDemo)
            {
                return;
            }

            nav.BackToHub();
        }
    }
}
