using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace ShaderGallery.ParameterPanel
{
    /// <summary>
    /// 运行时自动生成的调参 UI：一组滑条 + 数值标签，拖动即时改变材质。
    /// 由 MaterialParameterPanel 在 Start 时创建，无需手工搭 UI。
    /// </summary>
    public class RuntimeParameterUI : MonoBehaviour
    {
        private MaterialParameterPanel _panel;
        private readonly List<Text> _valueLabels = new List<Text>();

        public static RuntimeParameterUI Create(MaterialParameterPanel panel)
        {
            var go = new GameObject("RuntimeParameterUI");
            var ui = go.AddComponent<RuntimeParameterUI>();
            ui._panel = panel;
            ui.Build();
            return ui;
        }

        private void Build()
        {
            var canvasGo = new GameObject("ParameterCanvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasGo.transform.SetParent(transform, false);

            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 100;

            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);

            // 需要 EventSystem 才能响应拖拽
            if (FindAnyObjectByType<UnityEngine.EventSystems.EventSystem>() == null)
            {
                var es = new GameObject("EventSystem",
                    typeof(UnityEngine.EventSystems.EventSystem),
                    typeof(UnityEngine.EventSystems.StandaloneInputModule));
                es.transform.SetParent(canvasGo.transform, false);
            }

            var root = CreatePanelRect(canvasGo.transform);

            var title = CreateText(root, "标题", 26, TextAnchor.UpperLeft);
            title.rectTransform.anchorMin = new Vector2(0f, 1f);
            title.rectTransform.anchorMax = new Vector2(1f, 1f);
            title.rectTransform.pivot = new Vector2(0.5f, 1f);
            title.rectTransform.anchoredPosition = new Vector2(0f, -8f);
            title.rectTransform.sizeDelta = new Vector2(-32f, 36f);
            title.text = "材质调参  ·  " + (_panel.targetMaterial != null ? _panel.targetMaterial.name : "未指定材质");

            float y = -52f;
            for (int i = 0; i < _panel.floatParameters.Length; i++)
            {
                BuildSliderRow(root, i, ref y);
            }

            // 自适应高度
            var rt = root.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(rt.sizeDelta.x, Mathf.Abs(y) + 16f);
        }

        private void BuildSliderRow(RectTransform root, int index, ref float y)
        {
            var p = _panel.floatParameters[index];

            var label = CreateText(root, "参数名", 18, TextAnchor.MiddleLeft);
            label.rectTransform.anchorMin = new Vector2(0f, 1f);
            label.rectTransform.anchorMax = new Vector2(1f, 1f);
            label.rectTransform.pivot = new Vector2(0.5f, 1f);
            label.rectTransform.anchoredPosition = new Vector2(0f, y);
            label.rectTransform.sizeDelta = new Vector2(-120f, 24f);
            label.text = p.displayName;

            var valueLabel = CreateText(root, "参数值", 18, TextAnchor.MiddleRight);
            valueLabel.rectTransform.anchorMin = new Vector2(1f, 1f);
            valueLabel.rectTransform.anchorMax = new Vector2(1f, 1f);
            valueLabel.rectTransform.pivot = new Vector2(1f, 1f);
            valueLabel.rectTransform.anchoredPosition = new Vector2(-16f, y);
            valueLabel.rectTransform.sizeDelta = new Vector2(100f, 24f);
            valueLabel.text = FormatValue(p.value);
            _valueLabels.Add(valueLabel);

            y -= 28f;

            var sliderGo = new GameObject("Slider_" + p.propertyName,
                typeof(RectTransform), typeof(Slider), typeof(Image));
            var sliderRt = sliderGo.GetComponent<RectTransform>();
            sliderRt.SetParent(root, false);
            sliderRt.anchorMin = new Vector2(0f, 1f);
            sliderRt.anchorMax = new Vector2(1f, 1f);
            sliderRt.pivot = new Vector2(0.5f, 1f);
            sliderRt.anchoredPosition = new Vector2(0f, y);
            sliderRt.sizeDelta = new Vector2(-32f, 18f);

            // 滑条背景
            var bg = sliderGo.GetComponent<Image>();
            bg.color = new Color(1f, 1f, 1f, 0.12f);
            bg.raycastTarget = true;

            var fillArea = new GameObject("Fill Area", typeof(RectTransform));
            var fillAreaRt = fillArea.GetComponent<RectTransform>();
            fillAreaRt.SetParent(sliderRt, false);
            fillAreaRt.anchorMin = new Vector2(0f, 0.25f);
            fillAreaRt.anchorMax = new Vector2(1f, 0.75f);
            fillAreaRt.offsetMin = Vector2.zero;
            fillAreaRt.offsetMax = Vector2.zero;

            var fill = new GameObject("Fill", typeof(RectTransform), typeof(Image));
            var fillRt = fill.GetComponent<RectTransform>();
            fillRt.SetParent(fillAreaRt, false);
            fillRt.anchorMin = Vector2.zero;
            fillRt.anchorMax = Vector2.one;
            fillRt.offsetMin = Vector2.zero;
            fillRt.offsetMax = Vector2.zero;
            fill.GetComponent<Image>().color = new Color(0.35f, 0.85f, 1f, 0.9f);
            fill.GetComponent<Image>().raycastTarget = false;

            var handleArea = new GameObject("Handle Slide Area", typeof(RectTransform));
            var handleAreaRt = handleArea.GetComponent<RectTransform>();
            handleAreaRt.SetParent(sliderRt, false);
            handleAreaRt.anchorMin = Vector2.zero;
            handleAreaRt.anchorMax = Vector2.one;
            handleAreaRt.offsetMin = new Vector2(9f, 0f);
            handleAreaRt.offsetMax = new Vector2(-9f, 0f);

            var handle = new GameObject("Handle", typeof(RectTransform), typeof(Image));
            var handleRt = handle.GetComponent<RectTransform>();
            handleRt.SetParent(handleAreaRt, false);
            handleRt.sizeDelta = new Vector2(18f, 0f);
            handle.GetComponent<Image>().color = Color.white;

            var slider = sliderGo.GetComponent<Slider>();
            slider.fillRect = fillRt;
            slider.handleRect = handleRt;
            slider.targetGraphic = handle.GetComponent<Image>();
            slider.direction = Slider.Direction.LeftToRight;
            slider.minValue = p.min;
            slider.maxValue = p.max;
            slider.SetValueWithoutNotify(p.value);

            _valueLabels[_valueLabels.Count - 1] = valueLabel;

            int capturedIndex = index;
            slider.onValueChanged.AddListener(v =>
            {
                _panel.SetParameterValue(capturedIndex, v);
                _valueLabels[capturedIndex].text = FormatValue(v);
            });

            y -= 34f;
        }

        private static string FormatValue(float v)
        {
            return Mathf.Abs(v) >= 100f ? v.ToString("0") : v.ToString("0.00");
        }

        private static RectTransform CreatePanelRect(Transform parent)
        {
            var go = new GameObject("Panel", typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);

            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0f, 0f);
            rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0f, 0.5f);
            rt.anchoredPosition = new Vector2(16f, 0f);
            rt.sizeDelta = new Vector2(360f, -32f);

            var img = go.GetComponent<Image>();
            img.color = new Color(0.05f, 0.07f, 0.1f, 0.85f);
            img.raycastTarget = true;

            return rt;
        }

        private static Text CreateText(Transform parent, string name, int size, TextAnchor anchor)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, false);

            var text = go.GetComponent<Text>();
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.fontSize = size;
            text.alignment = anchor;
            text.color = new Color(0.9f, 0.95f, 1f, 1f);
            text.raycastTarget = false;

            return text;
        }
    }
}
