using UnityEngine;
using UnityEngine.InputSystem;
using Velum.Cutscene;

namespace Velum.Player
{
    public class LanternController : MonoBehaviour
    {
        [Header("Işık Ayarları")]
        [SerializeField] private Color _amberColor = new Color(1.0f, 0.72f, 0.3f, 1f);
        [SerializeField] private float _targetIntensity = 2.5f;
        [SerializeField] private float _range = 14f;
        [SerializeField] private float _fadeSpeed = 5f;
        [Tooltip("Feneri aç/kapa tuşu. K-35: Q dinlemeye geçti; Key.None ise tuş okunmaz (Lantern sahnede kalır).")]
        [SerializeField] private Key _toggleKey = Key.None;

        private Light _light;
        private bool _isOn = false;
        private float _currentIntensity = 0f;

        private void Awake()
        {
            _light = GetComponentInChildren<Light>();
            if (_light == null)
            {
                var lightObj = new GameObject("AmberLantern_Light");
                lightObj.transform.SetParent(transform, false);
                lightObj.transform.localPosition = new Vector3(0f, 1.35f, -0.3f);
                _light = lightObj.AddComponent<Light>();
                _light.type = LightType.Point;
                _light.shadows = LightShadows.Soft;
            }

            _light.color = _amberColor;
            _light.range = _range;
            _light.intensity = 0f;
            _light.enabled = false;
        }

        private void Update()
        {
            if (_toggleKey == Key.None) return;

            if (!CutsceneState.IsPlaying && Keyboard.current != null && Keyboard.current[_toggleKey].wasPressedThisFrame)
            {
                _isOn = !_isOn;
                if (_isOn) _light.enabled = true;
            }

            float target = _isOn ? _targetIntensity : 0f;
            _currentIntensity = Mathf.MoveTowards(_currentIntensity, target, _fadeSpeed * Time.deltaTime);
            _light.intensity = _currentIntensity;

            if (!_isOn && _currentIntensity <= 0.01f)
            {
                _light.enabled = false;
            }
        }
    }
}
