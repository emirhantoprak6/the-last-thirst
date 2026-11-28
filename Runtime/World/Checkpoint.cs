using System.Collections.Generic;
using UnityEngine;
using Velum.Core;
using Velum.Player;
using Velum.World.Sentinels;

namespace Velum.World
{
    [RequireComponent(typeof(BoxCollider))]
    public class Checkpoint : MonoBehaviour
    {
        private static readonly List<Checkpoint> _all = new List<Checkpoint>(); public static System.Collections.Generic.IReadOnlyList<Checkpoint> All => _all;

        [Tooltip("Oyuncuyu tanıyan tag.")]
        [SerializeField] private string _playerTag = "Player";

        [Tooltip("Respawn noktası. Boşsa bu objenin kendisi. Mavi ok (Z) oyuncunun bakacağı yön.")]
        [SerializeField] private Transform _spawnPoint;

        [Tooltip("Geçilince süzülme açılır (Durum 3 kalkış). Adında 'Takeoff' geçen checkpoint'ler bu kutu işaretsiz de açar.")]
        [SerializeField] private bool _unlocksGlide;

        [Tooltip("Kayıt kimliği (K-20 S4). Builder sırayla atar; 0 = kayıt noktası değil.")]
        [SerializeField] private int _saveId;

        [Tooltip("Checkpoint'e değince oyuncunun kaç saniye ölümsüz kalacağı (Gözcü/kovalayan tespit sıfırlanır).")]
        [SerializeField, Min(0f)] private float _invulnerabilityDuration = 2f;

        [Tooltip("İlk geçişte oyuncuya verilen yeşil küre (0 = yok). Stok doluysa verilmez.")]
        [SerializeField, Min(0)] private int _kureHediyesi;

        private bool _hediyeVerildi;

        private static float _invulnerableUntil;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => _invulnerableUntil = 0f;

        private const string GlideUnlockNameTag = "Takeoff";

        public int SaveId => _saveId;

        public static bool IsPlayerInvulnerable => Time.time < _invulnerableUntil;

        public static void GrantInvulnerability(float seconds) => _invulnerableUntil = Mathf.Max(_invulnerableUntil, Time.time + seconds);

        public Vector3 SpawnPosition => (_spawnPoint != null ? _spawnPoint : transform).position;

        public Quaternion SpawnRotation
        {
            get
            {
                Transform point = _spawnPoint != null ? _spawnPoint : transform;
                Vector3 forward = Vector3.ProjectOnPlane(point.forward, Vector3.up);
                if (forward.sqrMagnitude < 0.0001f) forward = Vector3.forward;
                return Quaternion.LookRotation(forward, Vector3.up);
            }
        }

        public static Checkpoint FindNearest(Vector3 position)
        {
            Checkpoint best = null;
            float bestSqr = float.MaxValue;
            for (int i = 0; i < _all.Count; i++)
            {
                Checkpoint c = _all[i];
                if (c == null) continue;
                float d = (c.SpawnPosition - position).sqrMagnitude;
                if (d < bestSqr)
                {
                    bestSqr = d;
                    best = c;
                }
            }
            return best;
        }

        public static Checkpoint FindById(int saveId)
        {
            if (saveId == 0) return null;
            for (int i = 0; i < _all.Count; i++)
                if (_all[i]._saveId == saveId) return _all[i];
            return null;
        }

        private void Reset()
        {
            GetComponent<BoxCollider>().isTrigger = true;
        }

        private void Awake()
        {
            if (name.Contains(GlideUnlockNameTag)) _unlocksGlide = true;
        }

        private void OnEnable() => _all.Add(this);
        private void OnDisable() => _all.Remove(this);

        public void Etkinlestir()
        {
            if (_unlocksGlide) VelumEvents.RaiseGlideUnlocked();
            VelumEvents.RaiseCheckpointReached(SpawnPosition, SpawnRotation);
            if (_saveId != 0) VelumEvents.RaiseCheckpointIdReached(_saveId);
        }

        private void OnTriggerEnter(Collider other)
        {
            if (!other.CompareTag(_playerTag)) return;

            if (!_hediyeVerildi && _kureHediyesi > 0)
            {
                PlayerController player = other.GetComponentInParent<PlayerController>();
                if (player != null && player.Orb != null)
                {
                    int once = player.Orb.Sparks;
                    player.Orb.HediyeVer(_kureHediyesi);
                    if (player.Orb.Sparks > once) _hediyeVerildi = true;
                }
            }

            foreach (var sb in UnityEngine.Object.FindObjectsByType<SentinelBrain>(UnityEngine.FindObjectsInactive.Exclude, UnityEngine.FindObjectsSortMode.None))
                sb.ResetOnCheckpoint();
            foreach (var sc in UnityEngine.Object.FindObjectsByType<SmokeChaser>(UnityEngine.FindObjectsInactive.Exclude, UnityEngine.FindObjectsSortMode.None))
                sc.ResetOnCheckpoint();
            foreach (var sm in UnityEngine.Object.FindObjectsByType<SmokeMaster>(UnityEngine.FindObjectsInactive.Exclude, UnityEngine.FindObjectsSortMode.None))
                sm.ResetOnCheckpoint();

            _invulnerableUntil = Time.time + _invulnerabilityDuration;

            if (_unlocksGlide) VelumEvents.RaiseGlideUnlocked();

            VelumEvents.RaiseCheckpointReached(SpawnPosition, SpawnRotation);
            if (_saveId != 0) VelumEvents.RaiseCheckpointIdReached(_saveId);
        }

#if UNITY_EDITOR

        public void EditorSetSaveId(int id) => _saveId = id;

        public Transform EditorSpawnPoint => _spawnPoint;

        private void OnDrawGizmos()
        {
            Transform point = _spawnPoint != null ? _spawnPoint : transform;
            Gizmos.color = new Color(0.4f, 0.8f, 0.4f, 0.8f);
            Gizmos.DrawWireSphere(point.position, 0.3f);
            Gizmos.DrawLine(point.position, point.position + point.forward);
        }
#endif
    }
}
