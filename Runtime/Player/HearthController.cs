using UnityEngine;
using Velum.Core;

namespace Velum.Player
{
    [RequireComponent(typeof(PlayerController))]
    public class HearthController : MonoBehaviour
    {
        [Tooltip("Sırttaki fanusun yerel konumu (ışık kapalıyken çiy buraya uçar).")]
        [SerializeField] private Vector3 _backJarOffset = new Vector3(0f, 1.3f, -0.28f);

        private const float LightRangeScale = 1.3f;

        private PlayerController _controller;
        private SproutGrowth _sprout;
        private Light _light;
        private float _radius;
        private float _raise;
        private float _hintTimer;
        private bool _oncekiBasili;
        private bool _oncekiHazir;
        private float _hazirFlas;

        [Header("Boss arenası (bas-çek fanus göstergesi)")]
        [Tooltip("Şarj tamamen dolu iken fanusun sırtta yaktığı bekleme ışığının menzili (m). Şarj azaldıkça küçülür; boşken neredeyse söner. Oyuna ışık bilgisi vermez, yalnız görseldir.")]
        [Min(0.5f)] [SerializeField] private float _beklemeMenzil = 3.5f;

        [Tooltip("Şarj dolu iken bekleme ışığının şiddeti (normal fanus şiddetinin oranı). Çok yüksek olursa fanus 'açık' sanılır.")]
        [Range(0.05f, 1f)] [SerializeField] private float _beklemeIsik = 0.4f;

        [Tooltip("Şarj dolduğu anda ışığın 12 fps adımlı çakma süresi (s).")]
        [Min(0.1f)] [SerializeField] private float _hazirCakmaSuresi = 0.4f;

        public bool IsRaised => _raise > 0.5f;
        public float Radius => _radius;

        public static bool Raising { get; private set; }

        private void Awake()
        {
            _controller = GetComponent<PlayerController>();
            _sprout = GetComponent<SproutGrowth>();

            var go = new GameObject("HearthLight");
            _light = go.AddComponent<Light>();
            _light.type = LightType.Point;
            _light.shadows = LightShadows.None;
            _light.enabled = false;
        }

        private void OnEnable() => VelumEvents.HearthHintRequested += OnHint;

        private void OnDisable()
        {
            VelumEvents.HearthHintRequested -= OnHint;
            Raising = false;
            HearthState.Clear();
            if (_light != null) _light.enabled = false;
        }

        private void OnDestroy()
        {
            if (_light != null) Destroy(_light.gameObject);
        }

        private void OnHint() => _hintTimer = RegenerationSettings.Active.hearth.hintPulseTime;

        private void Update()
        {
            RegenerationSettings s = RegenerationSettings.Active;
            var t = s.hearth;
            float dt = Time.deltaTime;

            bool held = s.hearthEnabled && _controller.Input != null && _controller.Input.HearthHeld;
            bool want;
            if (FanusSarj.Aktif)
            {
                if (held && !_oncekiBasili && CanRaise(t)) FanusSarj.Bas();
                want = FanusSarj.Darbe && CanRaise(t);
                FanusSarj.Tick(dt);
            }
            else want = held && CanRaise(t);
            _oncekiBasili = held;
            Raising = want;

            bool hazir = FanusSarj.Hazir;
            if (hazir && !_oncekiHazir) _hazirFlas = _hazirCakmaSuresi;
            _oncekiHazir = hazir;
            if (_hazirFlas > 0f) _hazirFlas -= dt;
            int stage = _sprout != null ? _sprout.Stage : 0;
            float max = t.revealRadius + stage * t.radiusBonusPerStage;

            float rate = want ? max / t.revealRiseTime : max / t.revealFallTime;
            _radius = Mathf.MoveTowards(_radius, want ? max : 0f, rate * dt);
            _raise = Mathf.MoveTowards(_raise, want ? 1f : 0f, dt / t.revealRiseTime);

            float shown = _radius;
            if (_hintTimer > 0f && s.hearthEnabled)
            {
                _hintTimer -= dt;
                float k = 1f - Mathf.Clamp01(_hintTimer / Mathf.Max(0.01f, t.hintPulseTime));

                float stepped = Mathf.Floor(k * t.hintPulseTime * 12f) / Mathf.Max(1f, t.hintPulseTime * 12f);
                shown = Mathf.Max(shown, Mathf.Sin(stepped * Mathf.PI) * t.hintPulseRadius);
            }

            Vector3 jar = transform.TransformPoint(_backJarOffset);
            HearthState.Set(jar, shown, jar);

            UpdateLight(t, shown, max, jar);
        }

        private bool CanRaise(RegenerationSettings.HearthTuning t)
        {
            return _controller.CurrentState != _controller.CinematicLockStateInstance;
        }

        private void UpdateLight(RegenerationSettings.HearthTuning t, float shown, float max, Vector3 jar)
        {
            float radius = shown;
            float intensity = t.lightIntensity * Mathf.Clamp01(shown / Mathf.Max(0.01f, max)) * SarjIsigi();
            if (FanusSarj.Aktif && !FanusSarj.Darbe && shown <= 0.05f) BeklemeIsigi(t, ref radius, ref intensity);

            bool on = radius > 0.05f && intensity > 0.001f;
            if (_light.enabled != on) _light.enabled = on;
            if (!on) return;
            _light.transform.position = jar;
            _light.color = t.lightColor;
            _light.range = radius * LightRangeScale;
            _light.intensity = intensity;
        }

        private void BeklemeIsigi(RegenerationSettings.HearthTuning t, ref float radius, ref float intensity)
        {
            float s = FanusSarj.Sarj;
            radius = Mathf.Lerp(0.4f, _beklemeMenzil, s);
            intensity = t.lightIntensity * Mathf.Lerp(0.03f, _beklemeIsik, s * s);

            if (FanusSarj.Hazir)
            {
                float adim = Mathf.Floor(Time.unscaledTime * 12f) / 12f;
                intensity *= 0.85f + 0.15f * Mathf.Sin(adim * Mathf.PI * 2f * 1.2f);
            }

            if (_hazirFlas > 0f && Mathf.FloorToInt(_hazirFlas * 12f) % 2 == 0)
            {
                intensity *= 2.4f;
                radius *= 1.4f;
            }
        }

        private static float SarjIsigi()
        {
            if (!FanusSarj.Aktif) return 1f;
            float o = FanusSarj.DarbeOrani;
            float k = Mathf.Lerp(0.5f, 1f, o);
            if (o < 0.3f && Mathf.FloorToInt(Time.unscaledTime * 12f) % 2 == 0) k *= 0.45f;
            return k;
        }
    }
}
