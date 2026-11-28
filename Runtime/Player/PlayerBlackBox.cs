#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using Velum.Core;

namespace Velum.Player
{
    public class PlayerBlackBox : MonoBehaviour
    {
        private enum Kind { Respawn, Stuck, LedgeHover, VerticalJump, Fall, Marker, AlanGiris, AlanCikis }

        private struct Entry
        {
            public Kind Kind;
            public float Time;
            public int Frame;
            public Vector3 Pos;
            public Vector3 Aux;
            public float Value;
            public string State;
            public string Note;
        }

        private const string ReportFolder = "VelumReports";
        private const string LogFile = "kara_kutu.json";
        private const string PreviousLogFile = "kara_kutu_onceki.json";
        private const int MaxEntries = 2000;
        private const float FlushInterval = 2f;

        private const float MaxFrameTime = 0.05f;
        private const int BlockerMaxAgeFrames = 10;
        private const int BlockerPathDepth = 4;

        [Header("Sıkışma")]
        [Tooltip("Hareket isteği var ama oyuncu bu süreden (s) uzun kıpırdamıyorsa 'sıkışma' kaydedilir.")]
        [SerializeField] private float _stuckTime = 0.3f;
        [Tooltip("Bu hızın (m/s) altı 'kıpırdamıyor' sayılır.")]
        [SerializeField] private float _stuckSpeed = 0.05f;

        [Header("Kenarda havada durma")]
        [Tooltip("Motor kapsülü uçurum köşesine/dik yüzeye tünemiş sayıyor (dışa kayması gerekiyor) ve bu süreden (s) uzun sürüyorsa kaydedilir. Kayma çalışıyorsa hiç oluşmamalı.")]
        [SerializeField] private float _hoverTime = 0.3f;

        [Header("Dikey sıçrama")]
        [Tooltip("Bir karede dikey hızın açıklamadığı yer değiştirme bundan (m) büyükse 'beklenmedik sıçrama' kaydedilir. Basamak payından büyük tutulmalı.")]
        [SerializeField] private float _jumpMinDelta = 0.35f;

        [Header("Düşüş")]
        [Tooltip("Bu süreden (s) uzun serbest düşüşler kaydedilir.")]
        [SerializeField] private float _fallLogTime = 1f;

        private PlayerController _ctrl;
        private Transform _tr;

        private readonly List<Entry> _entries = new List<Entry>(256);
        private readonly StringBuilder _sb = new StringBuilder(8192);
        private readonly StringBuilder _pathSb = new StringBuilder(128);
        private string _folder;
        private string _logPath;
        private string _sessionStart;
        private bool _dirty = true;
        private float _nextFlush;
        private int _markerCount;

        private Vector3 _lastPos;
        private bool _hasLast;
        private int _skipFrames;
        private MotionMode _lastMotion = MotionMode.None;

        private float _stuckTimer;
        private int _stuckIndex = -1;
        private float _hoverTimer;
        private int _hoverIndex = -1;
        private float _fallTimer;
        private float _fallStartY;

        private float _deathFallTime;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void AutoCreate()
        {
            if (FindFirstObjectByType<PlayerBlackBox>() != null) return;
            var go = new GameObject("PlayerBlackBox");
            DontDestroyOnLoad(go);
            go.AddComponent<PlayerBlackBox>();
        }

        private void Awake()
        {
            _folder = Path.Combine(Path.GetFullPath(Path.Combine(Application.dataPath, "..")), ReportFolder);
            _logPath = Path.Combine(_folder, LogFile);
            _sessionStart = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);
            try
            {
                Directory.CreateDirectory(_folder);
                if (File.Exists(_logPath)) File.Copy(_logPath, Path.Combine(_folder, PreviousLogFile), true);
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
            {
                Debug.LogWarning($"[PlayerBlackBox] Rapor klasörü hazırlanamadı: {e.Message}");
            }
        }

        private void OnEnable() => VelumEvents.PlayerWarped += OnWarped;

        private void OnDisable()
        {
            VelumEvents.PlayerWarped -= OnWarped;
            Flush();
        }

        private bool ResolvePlayer()
        {
            Transform t = PlayerLocator.Transform;
            if (t == _tr) return _ctrl != null;
            _tr = t;
            _ctrl = t != null ? t.GetComponent<PlayerController>() : null;
            _hasLast = false;
            ResetTrackers();
            return _ctrl != null;
        }

        private void ResetTrackers()
        {
            _stuckTimer = 0f;
            _stuckIndex = -1;
            _hoverTimer = 0f;
            _hoverIndex = -1;
            _fallTimer = 0f;
            _deathFallTime = 0f;
        }

        private void OnWarped(Vector3 delta, Quaternion rotation)
        {
            if (_tr == null) return;
            Vector3 to = _tr.position;
            Add(Kind.Respawn, to - delta, to, _deathFallTime, "düşüş süresi (s) = değer (0 = düşmeden yakalandı, örn. duman); konum = ölüm noktası, yardımcı = checkpoint");
            _skipFrames = 2;
            ResetTrackers();
        }

        private void LateUpdate()
        {
            float dt = Time.unscaledDeltaTime;
            if (dt <= 0f || !ResolvePlayer()) return;

            if (Keyboard.current != null && Keyboard.current.f9Key.wasPressedThisFrame) AddMarker();

            PlayerState state = _ctrl.CurrentState;
            Vector3 pos = _tr.position;
            float scaledDt = Time.deltaTime;
            bool skip = _skipFrames > 0 || !_hasLast || state == null || scaledDt <= 0f || dt > MaxFrameTime;
            if (_skipFrames > 0) _skipFrames--;

            if (!skip)
            {
                TrackStuck(state, pos - _lastPos, scaledDt);
                TrackJump(state, pos - _lastPos, scaledDt);
                TrackFall(state, pos, scaledDt);
                TrackHover(state, pos, scaledDt);
            }

            _lastMotion = state != null ? state.Motion : MotionMode.None;
            _lastPos = pos;
            _hasLast = true;

            if (_dirty && Time.unscaledTime >= _nextFlush) Flush();
        }

        private void TrackStuck(PlayerState state, Vector3 delta, float dt)
        {
            bool airborne = state == _ctrl.AirborneStateInstance;
            bool counts = state.Motion == MotionMode.GroundVelocity || state.Motion == MotionMode.Air;
            if (state == _ctrl.InteractStateInstance || state == _ctrl.ThrowStateInstance || state == _ctrl.OrbCastStateInstance) counts = false;
            bool wantsMove = airborne || _ctrl.Input.MoveInput.sqrMagnitude > 0.04f;
            bool stuck = counts && wantsMove && delta.magnitude / dt < _stuckSpeed;

            if (!stuck)
            {
                _stuckTimer = 0f;
                _stuckIndex = -1;
                return;
            }

            _stuckTimer += dt;
            if (_stuckTimer < _stuckTime) return;

            if (_stuckIndex < 0) _stuckIndex = Add(Kind.Stuck, _tr.position, Vector3.zero, _stuckTimer, BlockerNote());
            else SetValue(_stuckIndex, _stuckTimer);
        }

        private string BlockerNote()
        {
            PlayerMotor motor = _ctrl.Motor;
            Collider blocker = motor.LastBlockerCollider;
            if (blocker == null || Time.frameCount - motor.LastBlockerFrame > BlockerMaxAgeFrames) return null;

            _pathSb.Clear();
            int depth = 0;
            for (Transform t = blocker.transform; t != null && depth < BlockerPathDepth; t = t.parent, depth++)
            {
                if (_pathSb.Length > 0) _pathSb.Insert(0, '/');
                _pathSb.Insert(0, t.name);
            }
            return "takıldığı: " + _pathSb + " (" + blocker.GetType().Name + ")";
        }

        private void TrackJump(PlayerState state, Vector3 delta, float dt)
        {
            MotionMode motion = state.Motion;
            bool drivenByMotor = motion == MotionMode.GroundVelocity || motion == MotionMode.Air;
            bool lastDriven = _lastMotion == MotionMode.GroundVelocity || _lastMotion == MotionMode.Air;
            if (!drivenByMotor || !lastDriven) return;

            float diff = delta.y - _ctrl.Motor.VerticalVelocity * dt;
            if (Mathf.Abs(diff) < _jumpMinDelta) return;
            Add(Kind.VerticalJump, _tr.position, _lastPos, diff, null);
        }

        private void TrackFall(PlayerState state, Vector3 pos, float dt)
        {
            bool falling = state == _ctrl.AirborneStateInstance && _ctrl.Motor.VerticalVelocity < 0f;
            if (falling)
            {
                if (_fallTimer <= 0f) _fallStartY = pos.y;
                _fallTimer += dt;
                return;
            }

            if (_fallTimer >= _fallLogTime) Add(Kind.Fall, pos, new Vector3(0f, _fallStartY - pos.y, 0f), _fallTimer, "yardımcı.y = düşülen yükseklik (m)");
            if (state == _ctrl.CinematicLockStateInstance) { if (_fallTimer > 0f) _deathFallTime = _fallTimer; }
            else _deathFallTime = 0f;
            _fallTimer = 0f;
        }

        private void TrackHover(PlayerState state, Vector3 pos, float dt)
        {
            MotionMode motion = state.Motion;
            bool driven = motion == MotionMode.GroundVelocity || motion == MotionMode.Air;
            PlayerMotor motor = _ctrl.Motor;
            if (!driven || !motor.IsPerched)
            {
                _hoverTimer = 0f;
                _hoverIndex = -1;
                return;
            }

            _hoverTimer += dt;
            if (_hoverTimer < _hoverTime) return;

            float dist = motor.GroundOffset;
            if (_hoverIndex < 0) _hoverIndex = Add(Kind.LedgeHover, pos, Vector3.zero, dist, "değer = zemin noktasının merkezden yatay uzaklığı (m)");
            else if (dist > _entries[_hoverIndex].Value) SetValue(_hoverIndex, dist);
        }

        private void AddMarker()
        {
            _markerCount++;
            string file = $"isaret_{_markerCount:00}_{DateTime.Now:HHmmss}.png";
            Vector3 camDir = _ctrl.CameraTransform != null ? _ctrl.CameraTransform.forward : _tr.forward;
            Add(Kind.Marker, _tr.position, camDir, 0f, file);
            try
            {
                Directory.CreateDirectory(_folder);
                ScreenCapture.CaptureScreenshot(Path.Combine(_folder, file));
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
            {
                Debug.LogWarning($"[PlayerBlackBox] Ekran görüntüsü alınamadı: {e.Message}");
            }
            Debug.Log($"[PlayerBlackBox] F9 işareti #{_markerCount} → {file}");
            Flush();
        }

        public void LogAreaEvent(string areaId, bool entering)
        {
            if (string.IsNullOrEmpty(areaId)) return;
            Vector3 pos = _tr != null ? _tr.position : Vector3.zero;
            Add(entering ? Kind.AlanGiris : Kind.AlanCikis, pos, Vector3.zero, 0f, "alan=" + areaId);
            Flush();
        }

        public static void LogArea(string areaId, bool entering)
        {
            PlayerBlackBox box = FindFirstObjectByType<PlayerBlackBox>();
            if (box != null) box.LogAreaEvent(areaId, entering);
        }

        private int Add(Kind kind, Vector3 pos, Vector3 aux, float value, string note)
        {
            if (_entries.Count >= MaxEntries) return -1;
            _entries.Add(new Entry
            {
                Kind = kind,
                Time = Time.unscaledTime,
                Frame = Time.frameCount,
                Pos = pos,
                Aux = aux,
                Value = value,
                State = _ctrl != null && _ctrl.CurrentState != null ? _ctrl.CurrentState.GetType().Name : "-",
                Note = note
            });
            _dirty = true;
            return _entries.Count - 1;
        }

        private void SetValue(int index, float value)
        {
            if (index < 0 || index >= _entries.Count) return;
            Entry e = _entries[index];
            e.Value = value;
            _entries[index] = e;
            _dirty = true;
        }

        private void Flush()
        {
            _nextFlush = Time.unscaledTime + FlushInterval;
            if (!_dirty || _logPath == null) return;
            _dirty = false;

            _sb.Clear();
            _sb.Append("{\n  \"oturum\": { \"baslangic\": \"").Append(_sessionStart)
               .Append("\", \"sahne\": \"").Append(Escape(SceneManager.GetActiveScene().name))
               .Append("\", \"unity\": \"").Append(Application.unityVersion).Append("\" },\n  \"olaylar\": [");
            for (int i = 0; i < _entries.Count; i++)
            {
                Entry e = _entries[i];
                _sb.Append(i == 0 ? "\n    " : ",\n    ");
                _sb.Append("{ \"tur\": \"").Append(KindName(e.Kind))
                   .Append("\", \"zaman\": ").Append(F(e.Time))
                   .Append(", \"kare\": ").Append(e.Frame)
                   .Append(", \"konum\": ").Append(V(e.Pos));
                if (e.Aux != Vector3.zero) _sb.Append(", \"yardimci\": ").Append(V(e.Aux));
                _sb.Append(", \"deger\": ").Append(F(e.Value))
                   .Append(", \"durum\": \"").Append(Escape(e.State)).Append('"');
                if (!string.IsNullOrEmpty(e.Note)) _sb.Append(", \"not\": \"").Append(Escape(e.Note)).Append('"');
                _sb.Append(" }");
            }
            _sb.Append("\n  ]\n}\n");

            try { File.WriteAllText(_logPath, _sb.ToString()); }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
            {
                _dirty = true;
                Debug.LogWarning($"[PlayerBlackBox] Kara kutu yazılamadı: {e.Message}");
            }
        }

        private static string KindName(Kind kind)
        {
            switch (kind)
            {
                case Kind.Respawn: return "respawn";
                case Kind.Stuck: return "sikisma";
                case Kind.LedgeHover: return "havada_durma";
                case Kind.VerticalJump: return "dikey_sicrama";
                case Kind.Fall: return "dusus";
                case Kind.AlanGiris: return "alan_giris";
                case Kind.AlanCikis: return "alan_cikis";
                default: return "isaret";
            }
        }

        private static string F(float v) => v.ToString("0.###", CultureInfo.InvariantCulture);

        private static string V(Vector3 v) => $"[{F(v.x)}, {F(v.y)}, {F(v.z)}]";

        private static string Escape(string s) => s.Replace("\\", "\\\\").Replace("\"", "\\\"");
    }
}
#endif
