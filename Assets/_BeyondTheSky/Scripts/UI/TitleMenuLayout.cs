using UnityEngine;

namespace BeyondTheSky.UI
{
    [RequireComponent(typeof(RectTransform))]
    public class TitleMenuLayout : MonoBehaviour
    {
        [SerializeField] private RectTransform content;
        private RectTransform _panel;
        private RectTransform _canvas;
        private Rect _lastSafe;
        private Vector2 _lastScreen, _lastCanvas;

        private void OnEnable()
        {
            _panel = (RectTransform)transform;
            _canvas = (RectTransform)_panel.parent;
            _lastScreen = Vector2.zero;
            ApplyLayout();
            Canvas.willRenderCanvases += ApplyLayout;
        }

        private void OnDisable() => Canvas.willRenderCanvases -= ApplyLayout;

        private void ApplyLayout()
        {
            Rect safe = Screen.safeArea;
            if (Screen.width <= 0 || Screen.height <= 0 || _canvas.rect.width <= 0f || _canvas.rect.height <= 0f) return;
            if (safe.width <= 0f || safe.height <= 0f) safe = new Rect(0f, 0f, Screen.width, Screen.height);
            var screen = new Vector2(Screen.width, Screen.height);
            if (_lastSafe == safe && _lastScreen == screen && _lastCanvas == _canvas.rect.size) return;
            _lastSafe = safe;
            _lastScreen = screen;
            _lastCanvas = _canvas.rect.size;
            Vector2 min = new Vector2(safe.xMin / Screen.width, safe.yMin / Screen.height);
            Vector2 max = new Vector2(min.x, safe.yMax / Screen.height);
            float availableWidth = _canvas.rect.width * safe.width / Screen.width;
            float availableHeight = _canvas.rect.height * safe.height / Screen.height;
            float width = Mathf.Min(520f, availableWidth);
            float scale = Mathf.Min(1f, Mathf.Min(width / 520f, availableHeight / 520f));

            _panel.anchorMin = min;
            _panel.anchorMax = max;
            _panel.sizeDelta = new Vector2(width, 0f);
            _panel.anchoredPosition = new Vector2(width / 2f, 0f);
            content.localScale = new Vector3(scale, scale, 1f);
            content.anchoredPosition = new Vector2(width / 2f, 5f * scale);
        }
    }
}
