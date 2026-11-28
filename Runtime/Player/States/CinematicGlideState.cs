using UnityEngine;

namespace Velum.Player
{
    public class CinematicGlideState : PlayerState
    {
        public const float ZiplamaSuresi = 0.45f;

        private const float AnimFade = 0.25f;

        private const float HizlanmaOrani = 0.3f;

        private const float ZiplamaIleriMax = 0.6f;

        private const float DevamHiziOrani = 0.35f;

        public override MotionMode Motion => MotionMode.None;
        public override BodyReactionProfile ReactionProfile => BodyReactionProfile.Glide;
        public override float HorizontalSpeed => _horizontalSpeed;

        private Vector3 _hedef;
        private float _sure;
        private float _ziplamaYuksekligi;

        private float _t;
        private Vector3 _baslangic;
        private Vector3 _ziplamaYonu;
        private float _ziplamaIleri;
        private Vector3 _tepe;
        private Vector3 _suzulmeYatayYon;
        private Vector3 _devamYonu;
        private float _devamHizi;
        private float _devamInisHizi;
        private float _horizontalSpeed;
        private bool _kanatAcildi;
        private bool _suzuluyor;

        public void Begin(Vector3 hedef, float sure, float ziplamaYuksekligi)
        {
            _hedef = hedef;
            _sure = Mathf.Max(0.1f, sure);
            _ziplamaYuksekligi = Mathf.Max(0f, ziplamaYuksekligi);
            Controller.ChangeState(this);
        }

        public override void Enter()
        {
            var motor = Controller.Motor;
            motor.ResetVelocities();
            motor.SetCollisionEnabled(false);

            _t = 0f;
            _baslangic = Controller.transform.position;

            Vector3 yatay = _hedef - _baslangic;
            yatay.y = 0f;
            float mesafe = yatay.magnitude;
            _ziplamaYonu = mesafe > 0.0001f ? yatay / mesafe : Controller.transform.forward;
            _ziplamaIleri = Mathf.Min(ZiplamaIleriMax, mesafe * 0.1f);

            _tepe = _baslangic;
            _suzulmeYatayYon = _ziplamaYonu;
            _devamYonu = Vector3.zero;
            _devamHizi = 0f;
            _horizontalSpeed = 0f;
            _kanatAcildi = false;
            _suzuluyor = false;

            Controller.Input.ClearBufferedPresses();
            Controller.AnimBridge.SetGlideBank(0f);
            Controller.AnimBridge.TriggerJump();
        }

        public override void Tick()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;

            Controller.Input.ClearBufferedPresses();
            Vector3 onceki = Controller.transform.position;
            _t += dt;

            if (!_suzuluyor)
            {
                float u = Mathf.Clamp01(_t / ZiplamaSuresi);
                float yukseklik = _ziplamaYuksekligi * (1f - (1f - u) * (1f - u));
                float ileri = _ziplamaIleri * Mathf.SmoothStep(0f, 1f, u);
                Controller.transform.position = _baslangic + _ziplamaYonu * ileri + Vector3.up * yukseklik;
                DonusYap(_ziplamaYonu, dt);

                if (u >= 0.5f && !_kanatAcildi) KanatAc();
                if (u >= 1f) SuzulmeyeGec();
            }
            else
            {
                float g = Mathf.Max(0f, (_t - ZiplamaSuresi) / _sure);
                Controller.transform.position = SuzulmeKonumu(g);
                DonusYap(_devamYonu.sqrMagnitude > 0.0001f ? _devamYonu : _suzulmeYatayYon, dt);
            }

            Vector3 delta = Controller.transform.position - onceki;
            delta.y = 0f;
            _horizontalSpeed = delta.magnitude / dt;
        }

        public override void Exit()
        {
            if (Controller.Cloak != null) Controller.Cloak.SetGlideOpen(false);
            Controller.AnimBridge.SetGlideBank(0f);
            Controller.Motor.SetCollisionEnabled(true);
        }

        private void KanatAc()
        {
            _kanatAcildi = true;
            Controller.AnimBridge.CrossFade(PlayerAnimatorBridge.StateGlide, AnimFade);
            if (Controller.Cloak != null) Controller.Cloak.SetGlideOpen(true);
        }

        private void SuzulmeyeGec()
        {
            _suzuluyor = true;
            _tepe = Controller.transform.position;

            Vector3 fark = _hedef - _tepe;
            Vector3 yatay = new Vector3(fark.x, 0f, fark.z);
            float yatayMesafe = yatay.magnitude;
            _suzulmeYatayYon = yatayMesafe > 0.0001f ? yatay / yatayMesafe : _ziplamaYonu;

            _devamYonu = _suzulmeYatayYon;
            _devamHizi = YatayEgriSonHizi() * yatayMesafe / _sure;
            _devamInisHizi = Mathf.Max(0f, _tepe.y - _hedef.y) / _sure * DevamHiziOrani;

            if (!_kanatAcildi) KanatAc();
        }

        private Vector3 SuzulmeKonumu(float g)
        {
            if (g >= 1f)
            {
                float s = (g - 1f) * _sure;

                return _hedef + _devamYonu * (_devamHizi * s) + Vector3.down * (_devamInisHizi * s * s / (s + 1f));
            }

            float yatay = YatayEgri(g);
            float dikey = Mathf.SmoothStep(0f, 1f, g);
            Vector3 konum = _tepe;
            konum.x = Mathf.Lerp(_tepe.x, _hedef.x, yatay);
            konum.z = Mathf.Lerp(_tepe.z, _hedef.z, yatay);
            konum.y = Mathf.Lerp(_tepe.y, _hedef.y, dikey);
            return konum;
        }

        private static float YatayEgri(float u)
        {
            const float a = HizlanmaOrani;
            float k = 1f / (2f * a - a * a);
            if (u <= a) return k * u * u;
            return k * a * a + 2f * k * a * (u - a);
        }

        private static float YatayEgriSonHizi()
        {
            const float a = HizlanmaOrani;
            return 2f * a / (2f * a - a * a);
        }

        private void DonusYap(Vector3 yon, float dt)
        {
            Vector3 duz = new Vector3(yon.x, 0f, yon.z);
            if (duz.sqrMagnitude < 0.0001f) return;
            Controller.transform.rotation = Quaternion.RotateTowards(
                Controller.transform.rotation,
                Quaternion.LookRotation(duz.normalized, Vector3.up),
                Controller.Tuning.approachTurnSpeed * 0.5f * dt);
        }
    }
}
