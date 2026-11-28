using System;
using UnityEngine;
using UnityEngine.UI;

namespace Velum.Core
{
    public class ScreenFader : MonoBehaviour
    {
        public static ScreenFader Instance { get; private set; }

        [Tooltip("Kararma rengi. Kanon: F0.1 Kömür #1B1915 (saf siyah yasak).")]
        [SerializeField] private Color _fadeColor = new Color(0.106f, 0.098f, 0.082f, 1f);

        [Tooltip("Kararma/açılma süresi (s). Kanon K-13: 0.6.")]
        [SerializeField] private float _defaultDuration = 0.6f;

        [Tooltip("Canvas sıralaması; tüm UI'ın üstünde kalmalı.")]
        [SerializeField] private int _sortingOrder = 1000;

        private Image _image;
        private float _alpha;
        private float _targetAlpha;
        private float _speed;
        private Action _onComplete;

        public float DefaultDuration => _defaultDuration;
        public bool IsBusy => !Mathf.Approximately(_alpha, _targetAlpha);

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            BuildOverlay();
            ApplyAlpha(0f);
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        public void FadeOut(Action onComplete = null) => StartFade(1f, _defaultDuration, onComplete);

        public void FadeIn(Action onComplete = null) => StartFade(0f, _defaultDuration, onComplete);

        public void StartFade(float target, float duration, Action onComplete)
        {
            _targetAlpha = Mathf.Clamp01(target);
            _speed = duration > 0.0001f ? 1f / duration : float.MaxValue;
            _onComplete = onComplete;
            enabled = true;
        }

        private void Update()
        {
            _alpha = Mathf.MoveTowards(_alpha, _targetAlpha, _speed * Time.unscaledDeltaTime);
            ApplyAlpha(_alpha);

            if (!Mathf.Approximately(_alpha, _targetAlpha)) return;

            enabled = false;
            Action callback = _onComplete;
            _onComplete = null;
            callback?.Invoke();
        }

        private void ApplyAlpha(float a)
        {
            _alpha = a;
            Color c = _fadeColor;
            c.a = a;
            _image.color = c;
            _image.enabled = a > 0.001f;
        }

        private void BuildOverlay()
        {
            _image = GetComponentInChildren<Image>(true);
            if (_image != null) return;

            var canvas = gameObject.GetComponent<Canvas>();
            if (canvas == null) canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = _sortingOrder;

            var child = new GameObject("Fade", typeof(RectTransform), typeof(Image));
            child.transform.SetParent(transform, false);
            var rect = (RectTransform)child.transform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;

            _image = child.GetComponent<Image>();
            _image.raycastTarget = false;
        }
    }
}
