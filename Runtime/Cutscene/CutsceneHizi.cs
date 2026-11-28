using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Video;
using Velum.Core;

namespace Velum.Cutscene
{
    public static class CutsceneHizi
    {
        public const float HizliCarpan = 2f;

        private const float SfxCarpan = 1.3f;

        private const float UzunSesSn = 8f;

        public static float Carpan { get; private set; } = 1f;

        private static Runner _runner;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Sifirla()
        {
            Carpan = 1f;
            _runner = null;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Kur()
        {
            if (_runner != null) return;
            var go = new GameObject("CutsceneHizi");
            go.hideFlags = HideFlags.HideInHierarchy;
            Object.DontDestroyOnLoad(go);
            _runner = go.AddComponent<Runner>();
        }

        private sealed class Runner : MonoBehaviour
        {
            private const float TaramaAraligi = 0.25f;

            private InputAction _tus;
            private float _tabanHiz = 1f;
            private float _sonrakiTarama;

            private readonly Dictionary<AudioSource, Pitch> _yazilan = new Dictionary<AudioSource, Pitch>(64);
            private readonly List<AudioSource> _silinecek = new List<AudioSource>(16);

            private struct Pitch { public float Orijinal; public float Yazilan; }

            private void Awake()
            {
                _tus = new InputAction("SinematikHizlandir", InputActionType.Button, "<Keyboard>/space");
                _tus.AddBinding("<Gamepad>/buttonSouth");
            }

            private void OnEnable() => _tus.Enable();
            private void OnDisable() { _tus.Disable(); Birak(); }
            private void OnDestroy() => _tus.Dispose();

            private void Update()
            {
                bool hizli = CutsceneState.IsPlaying && !OyunIciSinematik.HizYasakAktif && !GamePause.IsPaused && !GamePause.Kilitli && _tus.IsPressed();
                if (hizli && Carpan == 1f) Hizlan();
                else if (!hizli && Carpan != 1f) Birak();
                else if (hizli && Time.unscaledTime >= _sonrakiTarama) SesleriTara();
            }

            private void Hizlan()
            {
                _tabanHiz = GamePause.NormalTimeScale;
                Carpan = HizliCarpan;
                GamePause.NormalTimeScale = _tabanHiz * HizliCarpan;
                SesleriTara();
            }

            private void Birak()
            {
                if (Carpan == 1f) return;
                Carpan = 1f;
                GamePause.NormalTimeScale = _tabanHiz;
                foreach (KeyValuePair<AudioSource, Pitch> kv in _yazilan)
                {
                    AudioSource s = kv.Key;
                    if (s != null && Mathf.Approximately(s.pitch, kv.Value.Yazilan)) s.pitch = kv.Value.Orijinal;
                }
                _yazilan.Clear();
            }

            private static bool PerdeKorunur(AudioSource s)
            {
                if (s.GetComponentInParent<Velum.Audio.MusicDirector>() != null) return true;
                if (s.loop) return true;
                return s.clip != null && s.clip.length > UzunSesSn;
            }

            private void SesleriTara()
            {
                _sonrakiTarama = Time.unscaledTime + TaramaAraligi;
                _silinecek.Clear();
                foreach (KeyValuePair<AudioSource, Pitch> kv in _yazilan)
                    if (kv.Key == null) _silinecek.Add(kv.Key);
                for (int i = 0; i < _silinecek.Count; i++) _yazilan.Remove(_silinecek[i]);

                AudioSource[] hepsi = Object.FindObjectsByType<AudioSource>(FindObjectsSortMode.None);
                for (int i = 0; i < hepsi.Length; i++)
                {
                    AudioSource s = hepsi[i];

                    if (s.TryGetComponent(out VideoPlayer _)) continue;
                    if (PerdeKorunur(s)) continue;
                    if (_yazilan.TryGetValue(s, out Pitch yazilan) && Mathf.Approximately(s.pitch, yazilan.Yazilan)) continue;
                    float orijinal = s.pitch;
                    float yeni = orijinal * SfxCarpan;
                    s.pitch = yeni;
                    _yazilan[s] = new Pitch { Orijinal = orijinal, Yazilan = yeni };
                }
            }
        }
    }
}
