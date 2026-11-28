using UnityEngine;

namespace Velum.Cutscene
{
    public class AcilisVideosu : MonoBehaviour
    {
        public static bool YeniOyun;

        [Tooltip("Açılış videosu oynatıcısı.")]
        [SerializeField] private VideoCutscenePlayer _video;
        [Tooltip("Video bitene kadar bekletilecek açılış cutscene'i (CS_Kamp_BossSonrasi).")]
        [SerializeField] private CutscenePlayer _acilis;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => YeniOyun = false;

        private void Awake()
        {
            if (!YeniOyun || _video == null || !_video.HasClip) { enabled = false; return; }
            YeniOyun = false;

            if (_acilis != null) _acilis.enabled = false;
            _video.Bitti += OnBitti;
        }

        private void Start()
        {
            if (enabled) _video.Play();
        }

        private void OnDestroy()
        {
            if (_video != null) _video.Bitti -= OnBitti;
        }

        private void OnBitti()
        {
            _video.Bitti -= OnBitti;
            if (_acilis != null) _acilis.enabled = true;
        }
    }
}
