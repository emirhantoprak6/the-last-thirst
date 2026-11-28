using UnityEngine;
using UnityEngine.UI;
using Velum.Core;
using Velum.UI;

namespace Velum.Audio
{
    [RequireComponent(typeof(VelumMenus))]
    public class MenuAudio : MonoBehaviour
    {
        [Tooltip("Oyun sesleri (Settings/Audio/OyunSesAyarlari.asset).")]
        [SerializeField] private GameSoundSettings _sounds;

        [Tooltip("Başlık müziğinin girme süresi (s).")]
        [Min(0.05f)] [SerializeField] private float _musicFadeIn = 3f;
        [Tooltip("Oyuna geçince başlık müziğinin sönme süresi (s).")]
        [Min(0.05f)] [SerializeField] private float _musicFadeOut = 4f;

        private static AudioSource _music;
        private static float _musicLevel;

        private VelumMenus _menus;
        private SfxVoices _voices;
        private int _hookedSelectables = -1;
        private int _hookUntilFrame;
        private MenuScreen _lastScreen;

        private void Awake()
        {
            _menus = GetComponent<VelumMenus>();
            _hookUntilFrame = Time.frameCount + 5;
        }

        private void Start() => EnsureVoices();

        private void EnsureVoices()
        {
            if (_voices != null) return;
            _voices = new SfxVoices(transform, "MenuSesi", 4);
            _voices.IgnorePause();
        }

        private void OnEnable() => GamePause.Changed += OnPauseChanged;
        private void OnDisable() => GamePause.Changed -= OnPauseChanged;

        private void OnPauseChanged(bool paused)
        {
            if (_sounds == null || Time.frameCount < 3 || _menus.BaslikAcik) return;
            EnsureVoices();
            _voices.Play(_sounds.uiPause, _sounds.uiVolume, paused ? 1f : 0.85f);
        }

        private void LateUpdate()
        {
            if (_sounds == null) return;
            HookButtons();
            UpdateMusic();
        }

        private void HookButtons()
        {
            MenuScreen screen = _menus.Current;
            if (Time.frameCount > _hookUntilFrame && screen == _lastScreen) return;
            _lastScreen = screen;
            Selectable[] all = GetComponentsInChildren<Selectable>(true);
            if (all.Length == _hookedSelectables) return;
            _hookedSelectables = all.Length;
            for (int i = 0; i < all.Length; i++)
            {
                if (all[i].GetComponent<MenuSoundHook>() != null) continue;
                var hook = all[i].gameObject.AddComponent<MenuSoundHook>();
                hook.Owner = this;
                if (all[i] is Button b) b.onClick.AddListener(PlayClick);
            }
        }

        internal void PlayClick()
        {
            if (_sounds == null) return;
            EnsureVoices();
            _voices.Play(_sounds.uiClick, _sounds.uiVolume, Random.Range(0.97f, 1.03f));
        }

        internal void PlayHover()
        {
            if (_sounds == null) return;
            EnsureVoices();
            _voices.Play(_sounds.uiHover, _sounds.uiVolume * 0.35f, Random.Range(1.45f, 1.55f));
        }

        private void UpdateMusic()
        {
            bool want = _menus.BaslikAcik && _sounds.menuMusic != null;
            if (_music == null)
            {
                if (!want) return;
                var go = new GameObject("BaslikMuzigi");
                DontDestroyOnLoad(go);
                _music = go.AddComponent<AudioSource>();
                _music.loop = true;
                _music.playOnAwake = false;
                _music.spatialBlend = 0f;
                _music.ignoreListenerPause = true;
                _music.priority = 0;
                _music.clip = _sounds.menuMusic;
                _musicLevel = 0f;
                _music.Play();
            }

            float dt = Time.unscaledDeltaTime;
            _musicLevel = Mathf.MoveTowards(_musicLevel, want ? 1f : 0f, dt / (want ? _musicFadeIn : _musicFadeOut));
            float t = _musicLevel * _musicLevel * (3f - 2f * _musicLevel);
            _music.volume = t * _sounds.menuMusicVolume * AudioVolumes.Music * AudioVolumes.Master;
            if (!want && _musicLevel <= 0f)
            {
                Destroy(_music.gameObject);
                _music = null;
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            _music = null;
            _musicLevel = 0f;
        }
    }
}
