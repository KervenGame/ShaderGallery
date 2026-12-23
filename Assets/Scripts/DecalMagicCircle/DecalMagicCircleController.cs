using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace ShaderGallery.DecalMagicCircle
{
    /// <summary>
    /// URP Decal 法阵投影控制器：驱动 DecalProjector 绕竖直轴旋转与呼吸淡入淡出、缓慢缩放，
    /// 不碰任何材质 Float 参数（外圈光环滑条由 MaterialParameterPanel 独立控制）。
    /// </summary>
    [DisallowMultipleComponent]
    public class DecalMagicCircleController : MonoBehaviour
    {
        [Header("URP Decal 投影器")]
        public DecalProjector projector;

        [Header("旋转与呼吸")]
        public bool autoPlay = true;
        public float spinSpeed = 18f;
        public float breatheSpeed = 1.6f;
        [Range(0f, 1f)]
        public float minFade = 0.55f;
        public float baseSizeXZ = 4.2f;
        public float sizeWave = 0.25f;
        public float depthSize = 6f;

        public KeyCode toggleKey = KeyCode.Space;

        private float _time;

        private void Start()
        {
            ApplyPose(0f);
        }

        private void Update()
        {
            if (Input.GetKeyDown(toggleKey))
            {
                autoPlay = !autoPlay;
            }

            if (autoPlay)
            {
                _time += Time.deltaTime;
                ApplyPose(_time);
            }
        }

        /// <summary>按指定秒数摆放法阵（Play、预览、GIF 共用确定性公式）。</summary>
        public void ApplyPose(float seconds)
        {
            if (projector == null)
            {
                return;
            }

            float t = seconds;
            // URP Decal 内部含 Euler(-90,0,0) 基变换，故本地基础俯仰需设 X=90 抵消，使 U/V 平铺在 XZ 地面；
            // 绕世界 Y（欧拉 y 分量）旋转即可让法阵在原地旋转
            projector.transform.rotation = Quaternion.Euler(90f, t * spinSpeed, 0f);
            float wave = Mathf.Sin(t * breatheSpeed);
            projector.fadeFactor = Mathf.Lerp(minFade, 1f, wave * 0.5f + 0.5f);
            float s = baseSizeXZ + Mathf.Sin(t * breatheSpeed * 0.8f) * sizeWave;
            projector.size = new Vector3(s, s, depthSize);
        }
    }
}
