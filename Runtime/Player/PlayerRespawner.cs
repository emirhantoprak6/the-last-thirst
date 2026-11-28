using UnityEngine;
using Velum.Core;
using Velum.UI;
using Velum.World;

namespace Velum.Player
{
    [RequireComponent(typeof(PlayerController))]
    public class PlayerRespawner : MonoBehaviour
    {
        private enum Phase { Idle, Watching, FadingOut, Holding, FadingIn }

        [Tooltip("Takıldım kurtarmasında kararma ve açılma süresi (s).")]
        [SerializeField] private float _rescueFadeTime = 0.25f;

        [Tooltip("Son checkpoint'in bu kadar metre altına düşen oyuncu, altında zemin olsa bile son checkpoint'e döner. 0 = kapalı.")]
        [SerializeField, Min(0f)] private float _fallKillDepth = 45f;

        private PlayerController _controller;
        private PlayerSafeSpot _safeSpot;
        private bool _rescue;
        private Vector3 _rescuePos;
        private Quaternion _rescueRot;
        private Vector3 _checkpointPos;
        private Quaternion _checkpointRot;
        private Phase _phase;
        private float _timer;
        private float _faderDeadline;
        private int _solidMask;
        private const float FaderSlack = 1.5f;

        private int _sonCheckpointId;
        private int _buradakiOlum;
        private bool _buradaVerildi;
        private bool _olumBekliyor;
        private int _olumOncesiSparks = -1;
        private OlumKaynagi _olumKaynagi;
        private bool _olumFanusAcikti;

        public static readonly string[] IpucuAnahtarlari =
        {
            "IPUCU_OLUM_1", "IPUCU_OLUM_2", "IPUCU_OLUM_3", "IPUCU_OLUM_4", "IPUCU_OLUM_5", "IPUCU_OLUM_6",
            "IPUCU_TAS_1", "IPUCU_TAS_2",
            "IPUCU_BOSS_1",
        };
        private const int BossIpucuSirasi = 8;

        private void Awake()
        {
            _controller = GetComponent<PlayerController>();
            TryGetComponent(out _safeSpot);
            _checkpointPos = transform.position;
            _checkpointRot = transform.rotation;

            _solidMask = ~LayerMask.GetMask("Player", "Ignore Raycast");
        }

        private void OnEnable()
        {
            VelumEvents.CheckpointReached += OnCheckpoint;
            VelumEvents.CheckpointIdReached += OnCheckpointId;
            VelumEvents.KillVolumeEntered += OnKill;
            VelumEvents.PlayerSpawnRequested += OnSpawnRequested;
        }

        private void OnDisable()
        {
            VelumEvents.CheckpointReached -= OnCheckpoint;
            VelumEvents.CheckpointIdReached -= OnCheckpointId;
            VelumEvents.KillVolumeEntered -= OnKill;
            VelumEvents.PlayerSpawnRequested -= OnSpawnRequested;
        }

        public bool IsBusy => _phase != Phase.Idle;

        public bool RespawnNow()
        {
            if (_phase != Phase.Idle) return false;
            _rescue = false;
            BeginFadeOut(_controller.Tuning.respawnFadeOutTime);
            return true;
        }

        public bool RescueNow()
        {
            if (_phase != Phase.Idle) return false;
            if (_safeSpot != null && _safeSpot.TryGetRescueSpot(out _rescuePos, out _rescueRot))
            {
                _safeSpot.DropNewest();
            }
            else
            {
                _rescuePos = _checkpointPos;
                _rescueRot = _checkpointRot;
            }
            _rescue = true;
            BeginFadeOut(_rescueFadeTime);
            return true;
        }

        private void OnCheckpoint(Vector3 position, Quaternion rotation)
        {
            if (_phase != Phase.Idle) return;
            _checkpointPos = position;
            _checkpointRot = rotation;
        }

        private void OnCheckpointId(int id)
        {
            if (id == _sonCheckpointId) return;
            _sonCheckpointId = id;
            _buradakiOlum = 0;
            _buradaVerildi = false;
        }

        private void OnSpawnRequested(Vector3 position, Quaternion rotation)
        {
            if (_phase != Phase.Idle) return;
            _checkpointPos = position;
            _checkpointRot = rotation;
            _controller.Respawn(position, rotation);
            _controller.AnimBridge.ResetToLocomotion();
            _controller.ChangeState(_controller.GroundedStateInstance);
        }

        private void OnKill()
        {
            if (Checkpoint.IsPlayerInvulnerable) return;
            if (_phase != Phase.Idle) return;

            _buradakiOlum++;
            _olumBekliyor = true;
            OlumNedeni.Tuket(out _olumKaynagi, out _olumFanusAcikti);
            _olumOncesiSparks = _controller.Orb != null ? _controller.Orb.Sparks : -1;
            _phase = Phase.Watching;
            _timer = _controller.Tuning.respawnFallWatchTime;
        }

        private void Update()
        {
            switch (_phase)
            {
                case Phase.Idle: TickVoidWatch(); break;
                case Phase.Watching: TickWatch(); break;
                case Phase.Holding: TickHold(); break;
                case Phase.FadingOut: TickFaderTimeout(BeginHold); break;
                case Phase.FadingIn: TickFaderTimeout(Finish); break;
            }
        }

        private void TickFaderTimeout(System.Action devam)
        {
            if (Time.unscaledTime < _faderDeadline) return;
            devam();
        }

        private void ArmFaderTimeout(float duration)
        {
            _faderDeadline = Time.unscaledTime + Mathf.Max(0f, duration) + FaderSlack;
        }

        private void TickVoidWatch()
        {
            if (_fallKillDepth > 0f && transform.position.y < _checkpointPos.y - _fallKillDepth)
            {
                OlumNedeni.Ayarla(OlumKaynagi.Dusme);
                OnKill();
                return;
            }

            RegenerationSettings s = RegenerationSettings.Active;
            if (!s.safetyEnabled) return;
            AirborneState air = _controller.AirborneStateInstance;
            if (_controller.CurrentState != air) return;
            if (air.TimeInAir < s.safety.voidFallTime || _controller.Motor.VerticalVelocity > -s.safety.voidFallSpeed) return;
            bool ground = Physics.Raycast(transform.position + Vector3.up * 0.5f, Vector3.down, s.safety.voidProbeDistance,
                _solidMask, QueryTriggerInteraction.Ignore);
            if (!ground) { OlumNedeni.Ayarla(OlumKaynagi.Dusme); OnKill(); }
        }

        private void TickWatch()
        {
            PlayerState state = _controller.CurrentState;
            bool falling = state == _controller.AirborneStateInstance || state == _controller.GlideStateInstance;
            if (!falling && state != _controller.CinematicLockStateInstance)
                _controller.ChangeState(_controller.CinematicLockStateInstance);

            _timer -= Time.deltaTime;
            if (_timer > 0f) return;

            _rescue = false;
            BeginFadeOut(_controller.Tuning.respawnFadeOutTime);
        }

        private void BeginFadeOut(float duration)
        {
            _controller.ChangeState(_controller.CinematicLockStateInstance);
            _phase = Phase.FadingOut;
            ArmFaderTimeout(duration);
            ScreenFader fader = ScreenFader.Instance;
            if (fader != null) fader.StartFade(1f, duration, BeginHold);
            else BeginHold();
        }

        private void BeginHold()
        {
            if (_phase != Phase.FadingOut) return;
            _timer = _rescue ? 0f : _controller.Tuning.respawnHoldTime;
            _phase = Phase.Holding;
        }

        private void TickHold()
        {
            _timer -= Time.deltaTime;
            if (_timer > 0f) return;

            float fadeIn;
            if (_rescue)
            {
                _controller.Respawn(_rescuePos, _rescueRot);
                if (ChaseState.Active) VelumEvents.RaiseChaseStopRequested();
                fadeIn = _rescueFadeTime;
            }
            else
            {
                _controller.Respawn(_checkpointPos, _checkpointRot);
                VelumEvents.RaisePlayerRespawned();
                fadeIn = _controller.Tuning.respawnFadeInTime;
            }

            _phase = Phase.FadingIn;
            ArmFaderTimeout(fadeIn);
            ScreenFader fader = ScreenFader.Instance;
            if (fader != null) fader.StartFade(0f, fadeIn, Finish);
            else Finish();
        }

        private void Finish()
        {
            if (_phase != Phase.FadingIn) return;
            bool gercekOlum = _olumBekliyor;
            _olumBekliyor = false;
            _phase = Phase.Idle;
            _rescue = false;
            _controller.AnimBridge.ResetToLocomotion();
            _controller.ChangeState(_controller.GroundedStateInstance);
            _controller.GroundedStateInstance.ClearMomentum();
            if (gercekOlum) OlumOdulleri();
        }

        private void OlumOdulleri()
        {
            OrbCaster orb = _controller.Orb;
            OrbTuning tuning = orb != null ? orb.Tuning : null;
            int kureEsigi = tuning != null ? Mathf.Max(1, tuning.takilmaOlumEsigi) : 3;
            int kureHakki = tuning != null ? Mathf.Max(0, tuning.takilmaKureHakki) : 0;

            bool stokArtti = orb != null && _olumOncesiSparks >= 0 && orb.Sparks > _olumOncesiSparks;
            if (orb != null && !stokArtti && !_buradaVerildi && _buradakiOlum >= kureEsigi
                && TakilmaKaydi.KureVerilen < kureHakki)
            {
                if (orb.HediyeVer(1))
                {
                    _buradaVerildi = true;
                    TakilmaKaydi.KureVerilen++;
                }
            }

            if ((orb != null && orb.ArenaModu) || FanusSarj.Aktif)
            {
                if (!TakilmaKaydi.IpucuGosterildi(BossIpucuSirasi))
                {
                    TakilmaKaydi.IpucuIsaretle(BossIpucuSirasi);
                    SagIpucu.Goster(Dil.T(IpucuAnahtarlari[BossIpucuSirasi]), 8f);
                }
                return;
            }
            OlumIpucuGoster(orb);
        }

        private void OlumIpucuGoster(OrbCaster orb)
        {
            int a = -1, b = -1;
            switch (_olumKaynagi)
            {
                case OlumKaynagi.Gozcu:
                    a = _olumFanusAcikti ? 1 : 0;
                    b = 2;
                    break;
                case OlumKaynagi.KucukDuman:
                    a = _olumFanusAcikti ? 1 : 0;
                    b = orb != null && orb.Sparks > 0 ? 3 : -1;
                    break;
                case OlumKaynagi.Efendi:
                    a = 4;
                    break;
                case OlumKaynagi.Dusme:
                    a = 5;
                    break;
            }

            int sec = a >= 0 && !TakilmaKaydi.IpucuGosterildi(a) ? a
                : b >= 0 && !TakilmaKaydi.IpucuGosterildi(b) ? b : -1;
            if (sec < 0) return;
            TakilmaKaydi.IpucuIsaretle(sec);
            SagIpucu.Goster(Dil.T(IpucuAnahtarlari[sec]), 7f);
        }
    }
}
