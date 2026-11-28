using UnityEngine;
using Velum.Core;
using Velum.Interaction;
using Velum.Player;

namespace Velum.World
{
    [DefaultExecutionOrder(-1000)]
    public class RegenerationBootstrap : MonoBehaviour
    {
        [Tooltip("K-20 ayarları (Settings/Tuning/RegenerationSettings.asset).")]
        [SerializeField] private RegenerationSettings _settings;
        [Tooltip("İtme taşı aurası ayarları (Settings/Tuning/PushableAuraSettings.asset). Boşsa varsayılanlar.")]
        [SerializeField] private PushableAuraSettings _pushableAura;

        private int _lastCheckpointId;
        private bool _glideUnlocked;
        private bool _saveRequested;
        private int _pendingSpawnId;

        private int _baslangicCheckpointId;

        public static bool ForceLoadOnce;

        public static bool KayittanBasladi { get; private set; }

        private int _savedSparks = -1;
        private string[] _savedPassed = new string[0];
        private string[] _savedBurned = new string[0];

        private void Awake()
        {
            if (_settings == null)
                Debug.LogWarning("[RegenerationBootstrap] RegenerationSettings atanmadı; varsayılan değerler kullanılıyor.", this);
            RegenerationSettings.SetActive(_settings);
            PushableAuraSettings.SetActive(_pushableAura);

            RegenerationSettings s = RegenerationSettings.Active;

            bool load = s.saveEnabled && ((Application.isEditor && s.loadSaveInEditor) || ForceLoadOnce); ForceLoadOnce = false;
            KayittanBasladi = false;
            if (load && SaveSystem.TryRead(SaveSystem.DefaultPath, out SaveData data))
            {
                KayittanBasladi = true;
                Debug.Log($"[Kayıt] Yüklendi: checkpoint {data.checkpointId} (kıvılcım {data.sparks}).");
                WorldState.Load(data.flags, data.kinds);
                _lastCheckpointId = data.checkpointId;
                _pendingSpawnId = data.checkpointId;
                _glideUnlocked = data.glideUnlocked;
                _savedSparks = data.sparks;
                _savedPassed = data.passedBrains;
                _savedBurned = data.burnedBrains;
                TakilmaKaydi.KureVerilen = data.takilmaKureVerilen;
                TakilmaKaydi.NotGosterildi = data.takilmaNotuGosterildi;
                TakilmaKaydi.IpucuMaskesi = data.ipucuMaskesi;
            }
            else
            {
                WorldState.Clear();
                TakilmaKaydi.Sifirla();
            }
        }

        private void OnEnable()
        {
            VelumEvents.CheckpointReached += OnCheckpointReached;
            VelumEvents.CheckpointIdReached += OnCheckpointId;
            VelumEvents.PlayerRespawned += OnRespawned;
            VelumEvents.WorldFlagSet += OnFlagSet;
            VelumEvents.GlideUnlocked += OnGlideUnlocked;
        }

        private void OnDisable()
        {
            VelumEvents.CheckpointReached -= OnCheckpointReached;
            VelumEvents.CheckpointIdReached -= OnCheckpointId;
            VelumEvents.PlayerRespawned -= OnRespawned;
            VelumEvents.WorldFlagSet -= OnFlagSet;
            VelumEvents.GlideUnlocked -= OnGlideUnlocked;
        }

        private void Start()
        {
            if (_glideUnlocked) VelumEvents.RaiseGlideUnlocked();
            if (!KayittanBasladi) _baslangicCheckpointId = BaslangicCheckpointi();

            Checkpoint spawn = Checkpoint.FindById(_pendingSpawnId);
            if (spawn != null) VelumEvents.RaisePlayerSpawnRequested(spawn.SpawnPosition, spawn.SpawnRotation);
            else if (_pendingSpawnId != 0)
                Debug.LogWarning($"[RegenerationBootstrap] Kayıttaki checkpoint {_pendingSpawnId} sahnede yok; başlangıçtan devam.", this);
            _pendingSpawnId = 0;

            ApplySavedOrbState();
            ResettableRegistry.CaptureAll();
        }

        private static int BaslangicCheckpointi()
        {
            PlayerController player = FindFirstObjectByType<PlayerController>();
            if (player == null) return 0;
            Vector3 p = player.transform.position + Vector3.up * 0.9f;
            Checkpoint[] hepsi = FindObjectsByType<Checkpoint>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
            for (int i = 0; i < hepsi.Length; i++)
            {
                if (hepsi[i].SaveId == 0 || !hepsi[i].TryGetComponent(out Collider tetik)) continue;
                if ((tetik.bounds.ClosestPoint(p) - p).sqrMagnitude < 0.25f) return hepsi[i].SaveId;
            }
            return 0;
        }

        private void ApplySavedOrbState()
        {
            if (_savedSparks < 0 && _savedPassed.Length == 0 && _savedBurned.Length == 0) return;
            PlayerController player = FindFirstObjectByType<PlayerController>();
            if (player == null) return;

            if (_savedSparks >= 0 && player.Orb != null) player.Orb.SetSparks(_savedSparks);
            StealthPassReward stealth = player.GetComponent<StealthPassReward>();
            if (stealth != null) stealth.Restore(_savedPassed, _savedBurned);
        }

        private void LateUpdate()
        {
            if (!_saveRequested) return;
            _saveRequested = false;
            Save();
        }

        private void OnCheckpointReached(Vector3 position, Quaternion rotation) => ResettableRegistry.CaptureAll();

        private void OnCheckpointId(int id)
        {
            _lastCheckpointId = id;
            PlayerController player = FindFirstObjectByType<PlayerController>();
            if (player != null && player.Orb != null)
            {
                player.Orb.EnsureMinSparks(player.Orb.Tuning.checkpointMinSparks);
                player.Orb.OnCheckpointVisited(id);
            }
            CaptureOrbState();
            if (id != _baslangicCheckpointId) _saveRequested = true;
        }

        private void CaptureOrbState()
        {
            PlayerController player = FindFirstObjectByType<PlayerController>();
            if (player == null) return;
            if (player.Orb != null) _savedSparks = player.Orb.Sparks;
            StealthPassReward stealth = player.GetComponent<StealthPassReward>();
            if (stealth == null) return;
            _savedPassed = stealth.PassedPaths();
            _savedBurned = stealth.BurnedPaths();
        }

        private void OnRespawned() => ResettableRegistry.ResetAll();

        private void OnFlagSet(int id) => _saveRequested = true;

        private void OnGlideUnlocked()
        {
            if (_glideUnlocked) return;
            _glideUnlocked = true;
            _saveRequested = true;
        }

        private void Save()
        {
            if (!RegenerationSettings.Active.saveEnabled) return;

            if (_lastCheckpointId == 0 || _lastCheckpointId == _baslangicCheckpointId) return;
            WorldState.Snapshot(out int[] ids, out int[] kinds);
            var data = new SaveData
            {
                checkpointId = _lastCheckpointId,
                glideUnlocked = _glideUnlocked,
                flags = ids,
                kinds = kinds,
                sparks = _savedSparks,
                passedBrains = _savedPassed,
                burnedBrains = _savedBurned,
                takilmaKureVerilen = TakilmaKaydi.KureVerilen,
                takilmaNotuGosterildi = TakilmaKaydi.NotGosterildi,
                ipucuMaskesi = TakilmaKaydi.IpucuMaskesi,
            };
            if (SaveSystem.TryWrite(data, SaveSystem.DefaultPath))
            {
                WorldState.MarkClean();
                Debug.Log($"[Kayıt] Yazıldı: checkpoint {data.checkpointId} (kıvılcım {data.sparks}).");
            }
        }

        public static void DeleteSave() => SaveSystem.Delete(SaveSystem.DefaultPath);
    }
}
