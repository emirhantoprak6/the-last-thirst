using System;
using UnityEngine;
using UnityEngine.Events;
using Velum.Audio;
using Velum.Core;
using Velum.Player;
using Velum.Cutscene;

namespace Velum.World
{
    public class BossArena : MonoBehaviour
    {
        public enum State { Bekliyor, Basladi, Bitti }

        [Tooltip("Efendi (SmokeMaster).")]
        [SerializeField] private SmokeMaster _efendi;
        [Tooltip("Arena checkpoint'i (respawn).")]
        [SerializeField] private Checkpoint _arenaCheckpoint;
        [Tooltip("Kamera efendiye dönük kalma süresi (s).")]
        [SerializeField, Min(0.1f)] private float _introHintTime = 2.5f;
        [Tooltip("Arena tetikleyicisi (BoxCollider, isTrigger). Boşsa çocuklardan bulunur.")]
        [SerializeField] private BoxCollider _arenaTrigger;
        [Tooltip("Efendi ölünce çağrılır (ör. kamp cutscene Play).")]
        [SerializeField] private UnityEvent _onDefeated;

        [Tooltip("Boss yüzleşme sinematiği (boşsa eski kısa kamera ipucu).")]
        [SerializeField] private BossGirisSinematik _girisSinematik;

        [Tooltip("Efendi ölümü bu mesafeden (m) yakınsa arena sonu sayılır.")]
        [SerializeField, Min(1f)] private float _defeatMatchRadius = 6f;

        [Header("Müzik")]
        [Tooltip("Oyuncu dövüşte ölüp doğunca çalan döngülü parça (after death bossfight loop song).")]
        [SerializeField] private AudioClip _oldukSonraMuzik;
        [SerializeField, Range(0f, 1f)] private float _oldukSonraMuzikSes = 0.8f;
        [Tooltip("Giriş müziği bitmeden bu kadar saniye önce döngü parçasına çapraz geçiş başlar (s). 0 = eski sert geçiş.")]
        [SerializeField, Min(0f)] private float _gecisSuresi = 3f;

        [Header("Boss sesleri")]
        [Tooltip("3. vuruşta ve son (öldüren) vuruşta bir kez çalar (boss-death).")]
        [SerializeField] private AudioClip _olumSesi;
        [Tooltip("Sıçrama evresinde sırayla çalan sesler (boss-transation1, 2, 3).")]
        [SerializeField] private AudioClip[] _sicramaSesleri;
        [SerializeField, Range(0f, 1f)] private float _sesSeviye = 1f;
        [Tooltip("Dövüş bitince müziğin sönme süresi (s).")]
        [SerializeField, Min(0f)] private float _bitisMuzikSonme = 3f;

        private State _state = State.Bekliyor;
        private float _trackTimer;
        private Vector3 _lastEfendiPos;
        private PlayerController _player;
        private OrbCaster _orbCaster;
        private Checkpoint _checkpoint;
        private bool _playerInside;
        private bool _dovusBende;
        private bool _ucuncuCaldi;
        private bool _yedinciCaldi;
        private bool _sonCaldi;
        private AudioSource _ses;

        public State CurrentState => _state;
        public BossGirisSinematik GirisSinematik => _girisSinematik;
        public BoxCollider ArenaTetik => _arenaTrigger != null ? _arenaTrigger : GetComponentInChildren<BoxCollider>();

        private void Awake()
        {
            if (_arenaTrigger == null)
                _arenaTrigger = GetComponentInChildren<BoxCollider>();
            _player = FindFirstObjectByType<PlayerController>();
            if (_player != null) _orbCaster = _player.GetComponent<OrbCaster>();
            _checkpoint = GetComponentInChildren<Checkpoint>(true);
            if (_efendi != null) _efendi.gameObject.SetActive(false);
            _ses = gameObject.AddComponent<AudioSource>();
            _ses.playOnAwake = false;
            _ses.spatialBlend = 0f;
        }

        private void OnEnable()
        {
            VelumEvents.SmokeMasterDefeated += OnMasterDefeated;
            VelumEvents.PlayerRespawned += OnPlayerRespawned;
            VelumEvents.SmokeMasterHit += OnMasterHit;
            if (_efendi != null) _efendi.BossSicradi += OnSicradi;
        }

        private void OnDisable()
        {
            VelumEvents.SmokeMasterDefeated -= OnMasterDefeated;
            VelumEvents.PlayerRespawned -= OnPlayerRespawned;
            VelumEvents.SmokeMasterHit -= OnMasterHit;
            if (_efendi != null) _efendi.BossSicradi -= OnSicradi;
            if (_orbCaster != null) _orbCaster.SetArenaRecharge(false);
        }

        private void Update()
        {
            if (_state != State.Bekliyor)
            {
                if (_state == State.Basladi && _efendi != null)
                {
                    _trackTimer += Time.deltaTime;
                    if (_trackTimer >= 0.25f)
                    {
                        _lastEfendiPos = _efendi.transform.position;
                        _trackTimer = 0f;
                    }
                }
                return;
            }
            if (_arenaTrigger == null || _player == null) return;
            bool inside = _arenaTrigger.bounds.Contains(_player.transform.position);
            if (inside && !_playerInside)
            {
                _playerInside = true;
                StartArena();
            }
            else if (!inside)
            {
                _playerInside = false;
            }
        }

        private void StartArena()
        {
            _state = State.Basladi;
            _trackTimer = 0f;

            if (_efendi != null && !_efendi.gameObject.activeSelf)
            {
                bool sinematik = _girisSinematik != null;
                if (sinematik) _efendi.SinematikBekle = true;
                _efendi.gameObject.SetActive(true);
                _lastEfendiPos = _efendi.transform.position;
                if (sinematik) _girisSinematik.Baslat(_arenaTrigger != null ? _arenaTrigger.bounds.center : _efendi.transform.position);
                else VelumEvents.RaiseCinematicHint(_efendi.transform.position, _introHintTime, 40f);
                _dovusBende = true;

                if (sinematik && _girisSinematik.Oynuyor)
                {
                    if (_oldukSonraMuzik != null) MusicDirector.QueueAfter(_oldukSonraMuzik, _oldukSonraMuzikSes, _gecisSuresi);
                }
                else OlumSonrasiMuzik();
                _efendi.SetBossModu(true, _arenaTrigger != null ? _arenaTrigger.bounds : default);
            }
            if (_orbCaster != null) _orbCaster.SetArenaRecharge(true);

            if (_checkpoint != null && _checkpoint.isActiveAndEnabled) _checkpoint.Etkinlestir();
        }

        private void OnPlayerRespawned()
        {
            int esik = _efendi != null ? _efendi.KalanEsik : 0;
            _ucuncuCaldi = esik >= 3;
            _yedinciCaldi = esik >= 7;
            _sonCaldi = false;
            if (_state != State.Basladi || !_dovusBende) return;
            OlumSonrasiMuzik();
        }

        private void OlumSonrasiMuzik()
        {
            if (_oldukSonraMuzik != null) MusicDirector.CuePersistent(_oldukSonraMuzik, _oldukSonraMuzikSes, 0.5f, 1f, true);
        }

        private void OnMasterHit(Vector3 pos, int kalan)
        {
            if (!_dovusBende || _efendi == null) return;
            int vurulan = _efendi.Settings.hitsToKill - kalan;
            if (kalan <= 0) { if (!_sonCaldi) { _sonCaldi = true; Cal(_olumSesi); } }
            else if (vurulan >= 7 && !_yedinciCaldi) { _yedinciCaldi = true; _ucuncuCaldi = true; Cal(_olumSesi); }
            else if (vurulan >= 3 && !_ucuncuCaldi) { _ucuncuCaldi = true; Cal(_olumSesi); }
        }

        private void OnSicradi(int sira)
        {
            if (_state == State.Basladi && _efendi != null) _lastEfendiPos = _efendi.transform.position;
            if (!_dovusBende || _sicramaSesleri == null || _sicramaSesleri.Length == 0) return;
            Cal(_sicramaSesleri[Mathf.Min(sira, _sicramaSesleri.Length - 1)]);
        }

        private void Cal(AudioClip klip)
        {
            if (klip == null || _ses == null) return;
            _ses.PlayOneShot(klip, _sesSeviye * AudioVolumes.Sfx * AudioVolumes.Master);
        }

        private void OnMasterDefeated(Vector3 pos)
        {
            if (_state != State.Basladi) return;
            if (Vector3.Distance(pos, _lastEfendiPos) > _defeatMatchRadius) return;
            _state = State.Bitti;
            bool benim = _dovusBende;
            _dovusBende = false;
            if (_orbCaster != null) _orbCaster.SetArenaRecharge(false);

            if (!benim) return;
            MusicDirector.Cue(null, 0f, 0f, _bitisMuzikSonme, false);
            _onDefeated?.Invoke();
        }
    }
}
