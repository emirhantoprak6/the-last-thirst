using UnityEngine;
using Velum.World;

namespace Velum.Audio
{
    public class KapiGecisMuzigi : MonoBehaviour
    {
        [Tooltip("Kapı menteşeleri (TriggeredMover). Biri açılmaya başlayıp bitince şarkı çalar.")]
        [SerializeField] private TriggeredMover[] _menteseler;
        [Tooltip("Kapı açılınca çalacak şarkı.")]
        [SerializeField] private AudioClip _sarki;
        [Tooltip("Şarkı ses seviyesi (0–1).")]
        [SerializeField, Range(0f, 1f)] private float _ses = 0.9f;
        [Tooltip("Şarkının açılış süresi (s).")]
        [SerializeField, Min(0f)] private float _fadeIn = 0.5f;
        [Tooltip("O an çalan müziğin kısılma süresi (s).")]
        [SerializeField, Min(0f)] private float _fadeOut = 1.5f;

        private bool[] _acilirkenGoruldu;

        private void Awake()
        {
            _acilirkenGoruldu = new bool[_menteseler != null ? _menteseler.Length : 0];
        }

        private void Update()
        {
            if (_sarki == null || _acilirkenGoruldu.Length == 0) { enabled = false; return; }

            bool acildi = false;
            for (int i = 0; i < _menteseler.Length; i++)
            {
                TriggeredMover m = _menteseler[i];
                if (m == null || !m.IsPlayed) continue;
                if (!m.IsDone) _acilirkenGoruldu[i] = true;
                else if (_acilirkenGoruldu[i]) acildi = true;
            }
            if (!acildi) return;

            MusicDirector.Cue(_sarki, _ses, _fadeIn, _fadeOut, false, true);
            enabled = false;
        }

#if UNITY_EDITOR

        public void EditorKur(TriggeredMover[] menteseler, AudioClip sarki)
        {
            _menteseler = menteseler;
            _sarki = sarki;
        }
#endif
    }
}
