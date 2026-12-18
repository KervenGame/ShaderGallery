using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace ShaderGallery.ParameterPanel
{
    /// <summary>
    /// 运行时自动生成的调参 UI：一组滑条 + 数值标签，拖动即时改变材质。
    /// 面板高度自适应内容，超出屏幕时自动滚动，不会溢出。
    /// </summary>
    public class RuntimeParameterUI : MonoBehaviour
    {
        private const float PanelWidth = 380f;
        private const float RowHeight = 54f;
        private const float ScreenPadding = 16f;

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
            var canvasGo = new GameObject("ParameterCanvas",
                typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasGo.transform.SetParent(transform, false);

            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 100;

            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 1f; // 以高度为准，保证纵向始终放得下

            if (FindAnyObjectByType<UnityEngine.EventSystems.EventSystem>() == null)
            {
                var es = new GameObject("EventSystem",
                    typeof(UnityEngine.EventSystems.EventSystem),
                    typeof(UnityEngine.EventSystems.StandaloneInputModule));
                es.transform.SetParent(canvasGo.transform, false);
            }

            var panelRt = CreatePanel(canvasGo.transform);
            var viewportRt = CreateViewport(panelRt);
            var contentRt = CreateContent(viewportRt);

            // 标题
            var title = CreateText(contentRt, "标题", 24, TextAnchor.MiddleLeft);
            title.text = "材质调参  ·  " + (_panel.targetMaterial != null ? _panel.targetMaterial.name : "未指定材质");
            AddLayoutHeight(title.gameObject, 40f);

            // 每个参数一行
            for (int i = 0; i < _panel.floatParameters.Length; i++)
            {
                BuildRow(contentRt, i);
            }

            // 高度交给 ContentHeightClamp 自适应（跟随内容，且不超过屏幕）
            var clamp = panelRt.gameObject.AddComponent<ContentHeightClamp>();
            clamp.content = contentRt;
            clamp.verticalPadding = 24f;
            clamp.minHeight = 120f;

            LayoutRebuilder.ForceRebuildLayoutImmediate(contentRt);
            clamp.Apply();

            var scroll = panelRt.GetComponent<ScrollRect>();
            if (scroll != null)
            {
                scroll.verticalNormalizedPosition = 1f;
            }
        }

        private void BuildRow(RectTransform content, int index)
        {
            var p = _panel.floatParameters[index];

            var row = new GameObject("Row_" + p.propertyName, typeof(RectTransform));
            var rowRt = row.GetComponent<RectTransform>();
            rowRt.SetParent(content, false);
            AddLayoutHeight(row, RowHeight);

            // 名称
            var label = CreateText(rowRt, "Name", 18, TextAnchor.MiddleLeft);
            var labelRt = label.rectTransform;
            labelRt.anchorMin = new Vector2(0f, 1f);
            labelRt.anchorMax = new Vector2(0.68f, 1f);
            labelRt.pivot = new Vector2(0f, 1f);
            labelRt.anchoredPosition = new Vector2(4f, -4f);
            labelRt.sizeDelta = new Vector2(0f, 24f);
            label.text = p.displayName;

            // 数值
            var valueLabel = CreateText(rowRt, "Value", 18, TextAnchor.MiddleRight);
            var valueRt = valueLabel.rectTransform;
            valueRt.anchorMin = new Vector2(0.68f, 1f);
            valueRt.anchorMax = new Vector2(1f, 1f);
            valueRt.pivot = new Vector2(1f, 1f);
            valueRt.anchoredPosition = new Vector2(-4f, -4f);
            valueRt.sizeDelta = new Vector2(0f, 24f);
            valueLabel.text = FormatValue(p.value);
            _valueLabels.Add(valueLabel);

            // 滑条
            var sliderGo = new GameObject("Slider_" + p.propertyName,
                typeof(RectTransform), typeof(Image), typeof(Slider));
            var sliderRt = sliderGo.GetComponent<RectTransform>();
            sliderRt.SetParent(rowRt, false);
            sliderRt.anchorMin = new Vector2(0f, 0f);
            sliderRt.anchorMax = new Vector2(1f, 0f);
            sliderRt.pivot = new Vector2(0.5f, 0f);
            sliderRt.anchoredPosition = new Vector2(0f, 6f);
            sliderRt.sizeDelta = new Vector2(-8f, 10f);

            var bg = sliderGo.GetComponent<Image>();
            bg.color = new Color(1f, 1f, 1f, 0.14f);
            bg.raycastTarget = true;

            var fillArea = new GameObject("Fill Area", typeof(RectTransform));
            var fillAreaRt = fillArea.GetComponent<RectTransform>();
            fillAreaRt.SetParent(sliderRt, false);
            fillAreaRt.anchorMin = Vector2.zero;
            fillAreaRt.anchorMax = Vector2.one;
            fillAreaRt.offsetMin = Vector2.zero;
            fillAreaRt.offsetMax = Vector2.zero;

            var fill = new GameObject("Fill", typeof(RectTransform), typeof(Image));
            var fillRt = fill.GetComponent<RectTransform>();
            fillRt.SetParent(fillAreaRt, false);
            fillRt.anchorMin = Vector2.zero;
            fillRt.anchorMax = Vector2.one;
            fillRt.offsetMin = Vector2.zero;
            fillRt.offsetMax = Vector2.zero;
            var fillImg = fill.GetComponent<Image>();
            fillImg.color = new Color(0.35f, 0.85f, 1f, 0.9f);
            fillImg.raycastTarget = false;

            var handleArea = new GameObject("Handle Slide Area", typeof(RectTransform));
            var handleAreaRt = handleArea.GetComponent<RectTransform>();
            handleAreaRt.SetParent(sliderRt, false);
            handleAreaRt.anchorMin = Vector2.zero;
            handleAreaRt.anchorMax = Vector2.one;
            handleAreaRt.offsetMin = new Vector2(8f, 0f);
            handleAreaRt.offsetMax = new Vector2(-8f, 0f);

            var handle = new GameObject("Handle", typeof(RectTransform), typeof(Image));
            var handleRt = handle.GetComponent<RectTransform>();
            handleRt.SetParent(handleAreaRt, false);
            handleRt.sizeDelta = new Vector2(16f, 0f);
            var handleImg = handle.GetComponent<Image>();
            handleImg.color = Color.white;
            handleImg.raycastTarget = true;

            var slider = sliderGo.GetComponent<Slider>();
            slider.fillRect = fillRt;
            slider.handleRect = handleRt;
            slider.targetGraphic = handleImg;
            slider.direction = Slider.Direction.LeftToRight;
            slider.minValue = p.min;
            slider.maxValue = p.max;
            slider.SetValueWithoutNotify(p.value);

            int capturedIndex = index;
            var capturedLabel = valueLabel;
            slider.onValueChanged.AddListener(v =>
            {
                _panel.SetParameterValue(capturedIndex, v);
                capturedLabel.text = FormatValue(v);
            });
        }

        private static string FormatValue(float v)
        {
            return Mathf.Abs(v) >= 100f ? v.ToString("0") : v.ToString("0.00");
        }

        /// <summary>给 LayoutElement 设置固定高度，让 VerticalLayoutGroup 正确排版。</summary>
        private static void AddLayoutHeight(GameObject go, float height)
        {
            var le = go.AddComponent<LayoutElement>();
            le.preferredHeight = height;
            le.minHeight = height;
        }

        private static RectTransform CreatePanel(Transform parent)
        {
            var go = new GameObject("Panel", typeof(RectTransform), typeof(Image), typeof(ScrollRect));
            go.transform.SetParent(parent, false);

            var rt = go.GetComponent<RectTransform>();
            // 锚定左上角：宽度固定，高度稍后按内容自适应（上限为屏幕高度 - 边距）
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = new Vector2(ScreenPadding, -ScreenPadding);
            rt.sizeDelta = new Vector2(PanelWidth, 100f);

            var img = go.GetComponent<Image>();
            img.color = new Color(0.05f, 0.07f, 0.1f, 0.88f);
            img.raycastTarget = true;

            var scroll = go.GetComponent<ScrollRect>();
            scroll.horizontal = false;
            scroll.vertical = true;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 24f;

            return rt;
        }

        private static RectTransform CreateViewport(RectTransform panel)
        {
            var go = new GameObject("Viewport", typeof(RectTransform), typeof(Image), typeof(RectMask2D));
            var rt = go.GetComponent<RectTransform>();
            rt.SetParent(panel, false);
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(12f, 12f);
            rt.offsetMax = new Vector2(-12f, -12f);

            var img = go.GetComponent<Image>();
            img.color = new Color(1f, 1f, 1f, 0f); // 透明但可接收滚动
            img.raycastTarget = true;

            var scroll = panel.GetComponent<ScrollRect>();
            scroll.viewport = rt;

            return rt;
        }

        private static RectTransform CreateContent(RectTransform viewport)
        {
            var go = new GameObject("Content", typeof(RectTransform),
                typeof(VerticalLayoutGroup), typeof(ContentSizeFitter));
            var rt = go.GetComponent<RectTransform>();
            rt.SetParent(viewport, false);
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(1f, 1f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.anchoredPosition = Vector2.zero;
            rt.sizeDelta = Vector2.zero;

            var layout = go.GetComponent<VerticalLayoutGroup>();
            layout.childAlignment = TextAnchor.UpperLeft;
            layout.spacing = 2f;
            layout.padding = new RectOffset(0, 0, 0, 0);
            layout.childControlHeight = true;
            layout.childControlWidth = true;
            layout.childForceExpandHeight = false;
            layout.childForceExpandWidth = true;

            var fitter = go.GetComponent<ContentSizeFitter>();
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            var scroll = viewport.GetComponentInParent<ScrollRect>();
            scroll.content = rt;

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
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.verticalOverflow = VerticalWrapMode.Overflow;

            return text;
        }
    }
}



