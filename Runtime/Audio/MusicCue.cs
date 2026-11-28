using UnityEngine;
using Velum.Cutscene;

namespace Velum.Audio
{
    public class MusicCue : MonoBehaviour
    {
        public enum Trigger { CutsceneStarts, PlayerEnters }
        public enum Action { Play, Stop }

        [Tooltip("Ne zaman tetiklenir: cutscene başlayınca ya da oyuncu bu nesnenin trigger collider'ına girince.")]
        [SerializeField] private Trigger _trigger = Trigger.PlayerEnters;
        [Tooltip("CutsceneStarts için izlenen cutscene.")]
        [SerializeField] private CutscenePlayer _cutscene;
        [Tooltip("Play: klibi başlat. Stop: çalan müziği yavaşça sustur.")]
        [SerializeField] private Action _action = Action.Play;
        [Tooltip("Çalacak müzik.")]
        [SerializeField] private AudioClip _clip;
        [Tooltip("Seviye (0–1).")]
        [Range(0f, 1f)] [SerializeField] private float _volume = 0.6f;
        [Tooltip("Giriş süresi (s).")]
        [Min(0.05f)] [SerializeField] private float _fadeIn = 4f;
        [Tooltip("Önceki müziğin (ya da Stop'ta bu müziğin) sönme süresi (s).")]
        [Min(0.05f)] [SerializeField] private float _fadeOut = 8f;
        [Tooltip("Döngü. Kapalıysa parça bir kez çalar, sonra sessizlik.")]
        [SerializeField] private bool _loop;
        [Tooltip("Tetiklendikten sonra müziğin girmesine kadar bekleme (s). Ör. önce kuş geçişi duyulsun.")]
        [Min(0f)] [SerializeField] private float _delay;
        [Tooltip("Müzik girmeden önce en az bu kadar (s) sessizlik olmalı. Çalan müzik varsa önce 'Sönme süresi' ile kapanır. 0 = kural yok.")]
        [Min(0f)] [SerializeField] private float _sessizlikOnce;
        [Tooltip("Açıksa duman yakınken / gizlilikte müzik susturulmaz (bölüm müziği).")]
        [SerializeField] private bool _tehditBastirmasin;
        [Tooltip("Açıksa bu müzik Q keşfi, Gözcü/duman tehdidi ve savaş sönmesiyle HİÇ kısılmaz ya da söndürülmez (yalnız ölümde susar). Yalnız Efendi korku müziği için.")]
        [SerializeField] private bool _kalici;
        [Tooltip("Oyuncu etiketi.")]
        [SerializeField] private string _playerTag = "Player";

        private bool _fired;
        private bool _waiting;
        private bool _waitSilence;
        private float _fireAt;

        private void Start()
        {
            if (_trigger == Trigger.PlayerEnters) enabled = false;
        }

        private void Update()
        {
            if (_waiting)
            {
                if (Time.time < _fireAt) return;
                if (_waitSilence && MusicDirector.SilentSeconds < _sessizlikOnce) return;
                _waiting = false;
                enabled = false;
                Send();
                return;
            }
            if (_fired || _cutscene == null) { enabled = false; return; }
            if (_cutscene.IsPlaying) Fire();
        }

        private void OnTriggerEnter(Collider other)
        {
            if (_fired || _trigger != Trigger.PlayerEnters || !other.CompareTag(_playerTag)) return;
            Fire();
        }

        private void Fire()
        {
            _fired = true;
            _waitSilence = _action == Action.Play && _sessizlikOnce > 0f;
            if (_waitSilence) MusicDirector.Cue(null, 0f, 0.1f, _fadeOut, false);
            if (_delay > 0f || _waitSilence)
            {
                _waiting = true;
                _fireAt = Time.time + _delay;
                enabled = true;
                return;
            }
            enabled = false;
            Send();
        }

        private void Send()
        {
            if (_action == Action.Play && _kalici && _clip != null) MusicDirector.CuePersistent(_clip, _volume, _fadeIn, _fadeOut, _loop);
            else MusicDirector.Cue(_action == Action.Play ? _clip : null, _volume, _fadeIn, _fadeOut, _loop, _tehditBastirmasin);
        }
    }
}
