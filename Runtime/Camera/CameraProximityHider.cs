using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.Rendering;

namespace Velum.CameraControl
{
    public class CameraProximityHider : MonoBehaviour
    {
        [Tooltip("Kameranın mesafesinin ölçüldüğü nokta (CameraTarget).")]
        [SerializeField] private Transform _focus;

        [Tooltip("Kamera bu mesafeden (m) daha yakınsa karakter gizlenir, sadece gölgesi kalır.")]
        [SerializeField] private float _hideDistance = 0.45f;

        [Tooltip("Dar geçitteyken gizleme eşiği (m). Sadece kamera gerçekten kafanın içine girerse gizler.")]
        [SerializeField] private float _narrowHideDistance = 0.25f;

        private Velum.Player.PlayerController _player;

        [Tooltip("Tekrar görünmek için gereken ek mesafe (m). Sınırda titremeyi önler.")]
        [SerializeField] private float _hysteresis = 0.2f;

        private Renderer[] _renderers;
        private ShadowCastingMode[] _originalShadowModes;
        private UnityAction<CinemachineBrain> _onCameraUpdated;
        private bool _hidden;

        private void Awake()
        {
            _renderers = GetComponentsInChildren<Renderer>(true);
            _originalShadowModes = new ShadowCastingMode[_renderers.Length];
            for (int i = 0; i < _renderers.Length; i++)
            {
                _originalShadowModes[i] = _renderers[i].shadowCastingMode;
            }

            if (_focus == null) _focus = transform;
            _player = GetComponentInParent<Velum.Player.PlayerController>();
            _onCameraUpdated = OnCameraUpdated;
        }

        private void OnEnable() => CinemachineCore.CameraUpdatedEvent.AddListener(_onCameraUpdated);

        private void OnDisable()
        {
            CinemachineCore.CameraUpdatedEvent.RemoveListener(_onCameraUpdated);
            SetHidden(false);
        }

        private void OnCameraUpdated(CinemachineBrain brain)
        {
            float sqrDist = (brain.transform.position - _focus.position).sqrMagnitude;
            bool narrow = _player != null && _player.CurrentState == _player.NarrowPassageStateInstance;
            float hide = narrow ? _narrowHideDistance : _hideDistance;
            float threshold = _hidden ? hide + _hysteresis : hide;
            SetHidden(sqrDist < threshold * threshold);
        }

        private void SetHidden(bool hidden)
        {
            if (hidden == _hidden || _renderers == null) return;
            _hidden = hidden;

            for (int i = 0; i < _renderers.Length; i++)
            {
                if (_renderers[i] == null) continue;
                _renderers[i].shadowCastingMode = hidden ? ShadowCastingMode.ShadowsOnly : _originalShadowModes[i];
            }
        }
    }
}
