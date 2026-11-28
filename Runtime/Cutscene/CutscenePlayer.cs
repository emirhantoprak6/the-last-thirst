using System.Collections.Generic;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.Events;
using Velum.CameraControl;
using UnityEngine.InputSystem;
using UnityEngine.Playables;
using Velum.Core;
using Velum.Player;
using Velum.Rendering;

namespace Velum.Cutscene
{
    [RequireComponent(typeof(PlayableDirector))]
    public class CutscenePlayer : MonoBehaviour
    {
        private static readonly HashSet<string> PlayedThisSession = new HashSet<string>();

        [Tooltip("Oyun başlayınca (ana menü kapanınca) kendiliğinden oynasın. Açılış cutscene'i için açık.")]
        [SerializeField] private bool _playOnStart;
        [Tooltip("Aynı oturumda yalnız bir kez oynasın (checkpoint'ten yeniden başlayınca tekrar etmesin).")]
        [SerializeField] private bool _playOnlyOnce = true;
        [Tooltip("Atlamak için Space / gamepad A bu kadar saniye basılı tutulur. 0 = atlanamaz.")]
        [SerializeField, Min(0f)] private float _skipHoldTime = 1.2f;
        [Tooltip("Cutscene sırasında anamorfik kenar blur çarpanı (1 = oyun değeri, 2 = daha güçlü).")]
        [SerializeField, Min(0f)] private float _anamorfikCutsceneCarpan = 2f;
        [Tooltip("Bitince oyuncu buraya ışınlansın (cutscene'de karakter yer değiştirdiyse). Boşsa yerinde kalır.")]
        [SerializeField] private Transform _endPlayerPoint;
        [Tooltip("Cutscene süresince gizlenecek nesneler (ör. HUD).")]
        [SerializeField] private GameObject[] _hideWhilePlaying;

        [Tooltip("Cutscene başlarken.")]
        [SerializeField] private UnityEvent _onStarted;
        [Tooltip("Cutscene bitince ya da atlanınca (ör. yeşil küre gücünü ver, müziği başlat).")]
        [SerializeField] private UnityEvent _onFinished;
        [Tooltip("Cutscene başladığı anda çalan ses (ör. sinematik BUM bas vuruşu). Boş olabilir.")]
        [SerializeField] private AudioClip _baslangicSesi;
        [Tooltip("Başlangıç sesinin seviyesi.")]
        [SerializeField, Range(0f, 1f)] private float _baslangicSesiSeviye = 1f;

        private AudioSource _baslangicKaynak;
        private PlayableDirector _director;
        private PlayerController _player;
        private InputAction _skipAction;
        private bool _pendingStart;
        private bool _playing;
        private static int _playingCount;
        private float _skipTimer;
        private CameraDirector _gameCamera;
        private const int CutsceneCameraPriority = -100;

        public bool IsPlaying => _playing;
        public static bool AnyPlaying => _playingCount > 0;

        private void Awake()
        {
            _director = GetComponent<PlayableDirector>();
            _director.playOnAwake = false;
            _player = FindFirstObjectByType<PlayerController>();
            _skipAction = new InputAction("CutsceneAtla", InputActionType.Button, "<Keyboard>/space");
            _skipAction.AddBinding("<Gamepad>/buttonSouth");
            var cams = GetComponentsInChildren<CinemachineCamera>(true);
            for (int i = 0; i < cams.Length; i++) cams[i].Priority = CutsceneCameraPriority;
        }

        private void OnEnable()
        {
            _director.stopped += OnDirectorStopped;
            _skipAction.Enable();
        }

        private void OnDisable()
        {
            _director.stopped -= OnDirectorStopped;
            _skipAction.Disable();
            if (_playing) Finish();
        }

        private void OnDestroy() => _skipAction.Dispose();

        private void Start()
        {
            _pendingStart = _playOnStart && !Velum.World.RegenerationBootstrap.KayittanBasladi;
        }

        public static void OturumuSifirla() => PlayedThisSession.Clear();

        private void Update()
        {
            if (_pendingStart && !GamePause.IsPaused)
            {
                _pendingStart = false;
                Play();
            }
        }

        public void Play()
        {
            if (_playing) return;
            string id = gameObject.scene.name + "/" + name;
            if (_playOnlyOnce && !PlayedThisSession.Add(id)) return;

            _playing = true;
            _playingCount++;
            CutsceneState.Begin();
            _skipTimer = 0f;
            SetHidden(true);
            AnamorfikLens.SetBoost(_anamorfikCutsceneCarpan);
            if (_player != null) _player.ChangeState(_player.CinematicLockStateInstance);
            _onStarted?.Invoke();
            _director.time = 0;
            _director.Play();
            if (_baslangicSesi != null)
            {
                if (_baslangicKaynak == null)
                {
                    _baslangicKaynak = gameObject.AddComponent<AudioSource>();
                    _baslangicKaynak.playOnAwake = false;
                    _baslangicKaynak.spatialBlend = 0f;
                }
                _baslangicKaynak.PlayOneShot(_baslangicSesi, _baslangicSesiSeviye);
            }
        }

        public void Skip()
        {
            if (!_playing) return;

            _director.time = _director.duration;
            _director.Evaluate();
            _director.Stop();
        }

        private void OnDirectorStopped(PlayableDirector director)
        {
            if (_playing) Finish();
        }

        private void Finish()
        {
            _playing = false;
            _playingCount = Mathf.Max(0, _playingCount - 1);
            CutsceneState.End();
            if (_playingCount <= 0 && !OyunIciSinematik.HerhangiOynuyor) AnamorfikLens.SetBoost(1f);
            SetHidden(false);
            if (_player != null)
            {
                if (_endPlayerPoint != null) _player.Respawn(_endPlayerPoint.position, _endPlayerPoint.rotation);
                _player.ChangeState(_player.GroundedStateInstance);
            }
            ReleaseCutsceneCameras();
            _onFinished?.Invoke();
        }

        private void ReleaseCutsceneCameras()
        {
            var cams = GetComponentsInChildren<CinemachineCamera>(true);
            for (int i = 0; i < cams.Length; i++) cams[i].Priority = CutsceneCameraPriority;

            if (_gameCamera == null) _gameCamera = FindFirstObjectByType<CameraDirector>();
            if (_gameCamera == null) return;
            var gameCam = _gameCamera.GetComponent<CinemachineCamera>();
            if (gameCam != null && gameCam.Priority.Value < 0) gameCam.Priority = 0;
            _gameCamera.ResnapAfterCutscene();
        }

        private void SetHidden(bool hidden)
        {
            if (_hideWhilePlaying == null) return;
            for (int i = 0; i < _hideWhilePlaying.Length; i++)
                if (_hideWhilePlaying[i] != null) _hideWhilePlaying[i].SetActive(!hidden);
        }
    }
}
