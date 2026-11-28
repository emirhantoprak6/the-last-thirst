using System.Text;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using Velum.Core;
using Velum.Player;

namespace Velum.UI
{
    public class DevOverlay : MonoBehaviour
    {
        private Text _text;
        private Canvas _canvas;
        private readonly StringBuilder _sb = new StringBuilder(512);
        private float _nextUpdate;
        private bool _visible;

        private void Awake()
        {
            _canvas = gameObject.AddComponent<Canvas>();
            _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _canvas.sortingOrder = 200;
            var scaler = gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);

            var go = new GameObject("DevOverlayText", typeof(RectTransform));
            go.transform.SetParent(transform, false);
            var rect = (RectTransform)go.transform;
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = new Vector2(16f, -16f);
            rect.sizeDelta = new Vector2(420f, 260f);

            _text = go.AddComponent<Text>();
            _text.font = VelumFont.Get();
            _text.fontSize = 18;
            _text.color = new Color(1f, 0.957f, 0.863f, 1f);
            _text.alignment = TextAnchor.UpperLeft;
            _text.text = "";
            _text.enabled = false;
        }

        private void Update()
        {
            bool f3 = Keyboard.current != null && Keyboard.current.f3Key.wasPressedThisFrame;
            if ((Application.isEditor || Debug.isDebugBuild) && f3)
            {
                _visible = !_visible;
                if (_text != null) _text.enabled = _visible;
            }

            if (!_visible || _text == null) return;
            if (Time.unscaledTime < _nextUpdate) return;
            _nextUpdate = Time.unscaledTime + 0.25f;

            _sb.Length = 0;
            Transform player = PlayerLocator.Transform;
            if (player != null)
            {
                _sb.Append("FPS: ").Append((1f / Mathf.Max(Time.unscaledDeltaTime, 0.0001f)).ToString("F0")).AppendLine();
                _sb.Append("Pos: ").Append(player.position.x.ToString("F1")).Append(", ")
                    .Append(player.position.y.ToString("F1")).Append(", ")
                    .Append(player.position.z.ToString("F1")).AppendLine();
                var controller = player.GetComponent<PlayerController>();
                if (controller != null)
                {
                    _sb.Append("State: ").Append(controller.CurrentState != null ? controller.CurrentState.GetType().Name : "null").AppendLine();
                    var animator = player.GetComponent<Animator>();
                    if (animator != null)
                        _sb.Append("AnimHash: ").Append(animator.GetCurrentAnimatorStateInfo(0).shortNameHash).AppendLine();
                }
                _sb.Append("Sparks: ").Append(controller != null && controller.Orb != null ? controller.Orb.Sparks : 0).AppendLine();
            }
            else
            {
                _sb.AppendLine("Player: yok");
            }

            string area = "yok";
            if (player != null)
            {
                Transform t = player;
                while (t != null)
                {
                    if (t.name.StartsWith("Area_")) { area = t.name; break; }
                    t = t.parent;
                }
            }
            _sb.Append("Area: ").AppendLine(area);
            _sb.Append("Chase: ").Append(ChaseState.Active ? "kucuk" : (ChaseState.MasterActive ? "efendi" : "yok")).AppendLine();
            _text.text = _sb.ToString();
        }
    }
}
