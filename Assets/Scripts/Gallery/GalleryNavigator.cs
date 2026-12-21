using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ShaderGallery.Gallery
{
    /// <summary>
    /// 主展厅导航：加载效果场景、返回展厅。
    /// 通过 DontDestroyOnLoad 跨场景存活，因此"是否从展厅进入"只需存在实例字段里，
    /// 不会像 PlayerPrefs 那样残留到下一次启动。
    /// </summary>
    public class GalleryNavigator : MonoBehaviour
    {
        public static GalleryNavigator Instance { get; private set; }

        /// <summary>true 表示当前效果场景是从展厅进入的，此时 ESC 可以返回。</summary>
        public bool InDemo { get; private set; }

        private bool _loading;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            DontDestroyOnLoad(gameObject);
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }

        /// <summary>打开某个效果场景。</summary>
        public void OpenEntry(GalleryCatalog.Entry entry)
        {
            if (entry == null || _loading)
            {
                return;
            }

            StartCoroutine(LoadRoutine(entry.SceneName, true));
        }

        /// <summary>返回主展厅。</summary>
        public void BackToHub()
        {
            if (_loading)
            {
                return;
            }

            StartCoroutine(LoadRoutine(GalleryCatalog.HubScene, false));
        }

        private IEnumerator LoadRoutine(string sceneName, bool inDemo)
        {
            _loading = true;
            InDemo = inDemo;

            var op = SceneManager.LoadSceneAsync(sceneName, LoadSceneMode.Single);
            if (op == null)
            {
                Debug.LogError("[GalleryNavigator] 场景未加入 Build Settings: " + sceneName);
                InDemo = false;
                _loading = false;
                yield break;
            }

            while (!op.isDone)
            {
                yield return null;
            }

            _loading = false;
        }
    }
}
