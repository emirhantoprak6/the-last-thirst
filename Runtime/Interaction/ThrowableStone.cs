using System.Collections.Generic;
using UnityEngine;
using Velum.Core;

namespace Velum.Interaction
{
    [RequireComponent(typeof(Rigidbody))]
    public class ThrowableStone : MonoBehaviour
    {
        private static readonly List<ThrowableStone> _all = new List<ThrowableStone>();

        public static IReadOnlyList<ThrowableStone> All => _all;

        public static event System.Action<Vector3, float> Landed;

        public static event System.Action<Vector3> Thrown;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetLanded() => Landed = null;

        [Header("Alma")]
        [Tooltip("Oyuncu ayak noktasının taşa en fazla yatay uzaklığı (m).")]
        [SerializeField] private float _pickUpRadius = 1.1f;
        [Tooltip("Oyuncunun taşa bakış açısı toleransı (°).")]
        [SerializeField] private float _maxFacingAngle = 70f;
        [Tooltip("PickUp klibinde elin taşı kavradığı normalize zaman (0–1). Taş bu karede ele geçer.")]
        [Range(0f, 1f)] [SerializeField] private float _grabNormalizedTime = 0.45f;
        [Tooltip("Kavrama anında taşın yerden avuca oturma süresi (s). 0 = anında (pat diye) yapışır.")]
        [SerializeField] private float _attachBlendTime = 0.12f;

        [Header("Elde")]
        [Tooltip("Avuç merkezi (el kemiği yerel, metre). Parmaklar +Y yönünde.")]
        [SerializeField] private Vector3 _palmCenter = new Vector3(0f, 0.085f, 0f);
        [Tooltip("Avuç içi normali (el kemiği yerel). Parmaklar +Y, avuç içi -Z.")]
        [SerializeField] private Vector3 _palmNormal = new Vector3(0.12f, 0f, -0.99f);
        [Tooltip("Elde tutulurken taşın görsel ölçeği (0 = kapalı). Büyük taşlar kısalır.")]
        [SerializeField] private float _holdScaleMaxRadius = 0.09f;
        [Tooltip("Taşın avuca gömülme oranı (yarıçapın kesri). 0 = avuç yüzeyine değer, 0.45 = parmaklar taşı sarar.")]
        [Range(0f, 0.9f)] [SerializeField] private float _palmSink = 0.45f;
        [Tooltip("Taşın bağlandığı parmak kemiği (el altında aranır). Taş bu kemiğe yapışık durur. Boşsa/yoksa eski avuç merkezi kullanılır.")]
        [SerializeField] private string _tutusKemigi = "c_middle1.r";
        [Tooltip("Taşın görünür merkezinin kemiğe göre yerel konumu (m). Kemik: +Y parmak ucu, +X işaret parmağı, -Z avuç içi.")]
        [SerializeField] private Vector3 _kemikOfset = new Vector3(0.03f, 0.03f, -0.03f);

        [Header("Hedefe süzülme")]
        [Tooltip("Hedefin yakalama yarıçapına girince haznesine uçuşun en uzun süresi (s). Taş fizikle uçar, hazneye gerçekten çarpar.")]
        [SerializeField] private float _homingTime = 0.35f;

        [Header("Oyuncu çarpışması")]
        [Tooltip("Fırlatıldıktan sonra taşın oyuncuyla çarpışmasının yok sayıldığı süre (s). Taş elden çıkarken oyuncuya takılıp düşmesin.")]
        [SerializeField] private float _playerIgnoreTime = 0.35f;

        private Rigidbody _rb;
        private Collider _collider;
        private Collider[] _colliders;
        private bool[] _colliderStates;
        private Collider _playerCollider;
        private float _playerIgnoreTimer;
        private RigidbodyInterpolation _interpolation;
        private bool _inFlight;

        private Vector3 _homePosition;
        private Quaternion _homeRotation;

        private float _attachTimer;
        private bool _kemigeBagli;
        private Vector3 _tutusMerkezi;
        private Vector3 _attachFromPos;
        private Quaternion _attachFromRot;
        private Vector3 _attachFromScale;

        private Velum.Player.TasElAyari _elAyari;
        private Vector3 _tutusOncesiOlcek;
        private string _anahtar;

        private ThrowTarget _homingTarget;
        private float _homingTimer;
        private float _homingSure;

        private const float HomingVarisMesafesi = 0.35f;
        private const float HomingEkSure = 0.25f;
        private const float HomingEnKisa = 0.12f;
        private const float HedefSekme = 0.3f;
        private const float HedefSekmeYukari = 1.5f;

        private Renderer _visualRenderer;
        private Transform _visualRoot;
        private Vector3 _visualOriginalScale;
        private float _radius;

        private Renderer[] _allRenderers;
        private bool[] _rendererStates;
        private bool _visible = true;

        public bool IsHeld { get; private set; }
        public float GrabNormalizedTime => _grabNormalizedTime;

        public string ElAnahtari => _anahtar;

        public bool ElindeOturdu => IsHeld && _kemigeBagli && _attachTimer >= _attachBlendTime;

        public void SetHeldVisible(bool visible)
        {
            if (_visible == visible || _allRenderers == null) return;
            _visible = visible;
            for (int i = 0; i < _allRenderers.Length; i++)
                if (_allRenderers[i] != null) _allRenderers[i].enabled = visible && _rendererStates[i];
        }

        private void Awake()
        {
            _rb = GetComponent<Rigidbody>();
            _collider = GetComponent<Collider>();
            _colliders = GetComponentsInChildren<Collider>(true);
            _colliderStates = new bool[_colliders.Length];
            for (int i = 0; i < _colliders.Length; i++) _colliderStates[i] = _colliders[i].enabled;
            if (_collider == null)
            {
                Debug.LogError("[ThrowableStone] Collider yok: taş zeminden düşer. Velum/Onarım/Mekanizma Collider Onar.", this);
                if (_rb != null) _rb.isKinematic = true;
            }
            _rb.interpolation = RigidbodyInterpolation.Interpolate;
            _rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            _interpolation = _rb.interpolation;
            _homePosition = transform.position;
            _homeRotation = transform.rotation;
            _anahtar = string.Format(System.Globalization.CultureInfo.InvariantCulture, "{0} @{1:0.0},{2:0.0},{3:0.0}",
                name, _homePosition.x, _homePosition.y, _homePosition.z);

            var renders = GetComponentsInChildren<Renderer>(true);
            _allRenderers = renders;
            _rendererStates = new bool[renders.Length];
            for (int i = 0; i < renders.Length; i++) _rendererStates[i] = renders[i].enabled;
            foreach (var r in renders)
            {
                if (!r.enabled) continue;
                _visualRenderer = r;
                _visualRoot = r.transform;

                Vector3 s = r.transform.lossyScale;
                Vector3 ext = Vector3.Scale(r.localBounds.extents, new Vector3(Mathf.Abs(s.x), Mathf.Abs(s.y), Mathf.Abs(s.z)));
                _radius = Mathf.Max(Mathf.Max(ext.x, ext.y, ext.z), 0.01f);
                break;
            }
            if (_visualRenderer != null)
            {
                _visualOriginalScale = _visualRoot.localScale;
                if (_visualRoot == transform) _visualRoot = null;
            }
            else _radius = 0.07f;
        }

        private void OnEnable() => _all.Add(this);
        private void OnDisable() => _all.Remove(this);

        public bool CanBePickedUp => enabled && !IsHeld && !_inFlight && _homingTarget == null;

        public bool CanPickUpFrom(Vector3 playerPosition, Vector3 playerForward)
        {
            if (!CanBePickedUp) return false;
            Vector3 offset = Vector3.ProjectOnPlane(transform.position - playerPosition, Vector3.up);
            if (offset.sqrMagnitude > _pickUpRadius * _pickUpRadius) return false;
            if (offset.sqrMagnitude < 0.0001f) return true;
            return Vector3.Angle(Vector3.ProjectOnPlane(playerForward, Vector3.up), offset) <= _maxFacingAngle;
        }

        public void Attach(Transform hand)
        {
            IsHeld = true;
            _inFlight = false;
            _rb.isKinematic = true;

            _rb.interpolation = RigidbodyInterpolation.None;
            SetCollidersEnabled(false);
            Transform kemik = Velum.Player.OrbCaster.KemikBul(hand, _tutusKemigi);
            _kemigeBagli = kemik != null;
            _tutusOncesiOlcek = transform.lossyScale;
            transform.SetParent(_kemigeBagli ? kemik : hand, true);
            ApplyHoldScale(true);

            _tutusMerkezi = _visualRenderer != null ? transform.InverseTransformPoint(_visualRenderer.bounds.center) : Vector3.zero;
            Velum.Player.OrbCaster caster = _kemigeBagli ? hand.GetComponentInParent<Velum.Player.OrbCaster>() : null;
            _elAyari = caster != null && caster.Tuning != null ? caster.Tuning.TasAyariBul(_anahtar) : null;
            _attachFromPos = transform.localPosition;
            _attachFromRot = transform.localRotation;
            _attachFromScale = transform.localScale;
            _attachTimer = 0f;
            if (_attachBlendTime <= 0f) SnapToHold();
        }

        public void Launch(Vector3 velocity)
        {
            SetHeldVisible(true);
            ApplyHoldScale(false);
            SnapToHold();
            transform.SetParent(null, true);

            if (_elAyari != null) transform.localScale = _tutusOncesiOlcek;
            _elAyari = null;
            IsHeld = false;
            _inFlight = true;
            SetCollidersEnabled(true);
            IgnorePlayerCollisions(true);
            _rb.interpolation = _interpolation;
            _rb.isKinematic = false;
            _rb.linearVelocity = velocity;
            _rb.angularVelocity = Random.insideUnitSphere * 6f;
            Thrown?.Invoke(transform.position);
        }

        private void SetCollidersEnabled(bool on)
        {
            for (int i = 0; i < _colliders.Length; i++)
            {
                Collider c = _colliders[i];
                if (c != null) c.enabled = on && _colliderStates[i];
            }
        }

        private void IgnorePlayerCollisions(bool ignore)
        {
            if (ignore)
            {
                Transform player = PlayerLocator.Transform;
                _playerCollider = player != null ? player.GetComponent<CharacterController>() : null;
                if (_playerCollider == null && player != null) _playerCollider = player.GetComponent<Collider>();
                _playerIgnoreTimer = _playerCollider != null ? _playerIgnoreTime : 0f;
            }
            if (_playerCollider == null) return;
            for (int i = 0; i < _colliders.Length; i++)
                if (_colliders[i] != null) Physics.IgnoreCollision(_colliders[i], _playerCollider, ignore);
            if (!ignore) _playerCollider = null;
        }

        private bool IsPlayerCollider(Collider other)
        {
            if (other == null) return false;
            if (_playerCollider != null && other == _playerCollider) return true;
            Transform player = PlayerLocator.Transform;
            return player != null && other.transform.IsChildOf(player);
        }

        public void ReturnHome()
        {
            if (IsHeld || _homingTarget != null) return;
            _inFlight = false;
            _rb.isKinematic = true;
            transform.SetPositionAndRotation(_homePosition, _homeRotation);
            _rb.position = _homePosition;
            _rb.rotation = _homeRotation;
            _rb.isKinematic = false;
            _rb.linearVelocity = Vector3.zero;
            _rb.angularVelocity = Vector3.zero;
        }

        public bool IsAwayFromHome(float tolerance)
            => (transform.position - _homePosition).sqrMagnitude > tolerance * tolerance;

        private void Update()
        {
            if (_playerIgnoreTimer > 0f)
            {
                _playerIgnoreTimer -= Time.deltaTime;
                if (_playerIgnoreTimer <= 0f) IgnorePlayerCollisions(false);
            }

            if (IsHeld && _attachTimer < _attachBlendTime)
            {
                _attachTimer += Time.deltaTime;
                float t = Mathf.Clamp01(_attachTimer / _attachBlendTime);
                t = t * t * (3f - 2f * t);
                transform.localPosition = Vector3.Lerp(_attachFromPos, _palmTargetPosition(), t);
                transform.localRotation = Quaternion.Slerp(_attachFromRot, HedefDonus, t);
                if (_elAyari != null) transform.localScale = Vector3.Lerp(_attachFromScale, _elAyari.olcek, t);
            }
        }

        private Quaternion HedefDonus => _elAyari != null ? _elAyari.donus : Quaternion.identity;

        private void SnapToHold()
        {
            _attachTimer = _attachBlendTime;
            if (_elAyari != null) transform.localScale = _elAyari.olcek;
            transform.localPosition = _palmTargetPosition();
            transform.localRotation = HedefDonus;
        }

        public void ElAyariniUygula(Velum.Player.TasElAyari ayar)
        {
            if (!IsHeld || !_kemigeBagli) return;
            if (ayar == null && _elAyari != null) transform.localScale = _attachFromScale;
            _elAyari = ayar;
            SnapToHold();
        }

        public void VarsayilanElPozu(Transform kemik, out Vector3 konum, out Quaternion donus, out Vector3 olcek)
        {
            Vector3 kl = kemik.lossyScale, tl = transform.lossyScale;
            olcek = new Vector3(tl.x / kl.x, tl.y / kl.y, tl.z / kl.z);
            donus = Quaternion.identity;
            Matrix4x4 rel = OnizlemeMatrisi();
            Vector3 merkez = _visualRenderer != null ? rel.MultiplyPoint3x4(_visualRenderer.localBounds.center) : Vector3.zero;
            konum = _kemikOfset - Vector3.Scale(olcek, merkez);
        }

        public Matrix4x4 OnizlemeMatrisi()
        {
            if (_visualRenderer == null) return Matrix4x4.identity;
            Matrix4x4 rel = transform.worldToLocalMatrix * _visualRenderer.transform.localToWorldMatrix;
            bool kucult = !IsHeld && _visualRoot != null && _holdScaleMaxRadius > 0f && _radius > _holdScaleMaxRadius;
            if (kucult) rel *= Matrix4x4.Scale(Vector3.one * (_holdScaleMaxRadius / _radius));
            return rel;
        }

        public Renderer GorselRenderer => _visualRenderer;

        private Vector3 _palmTargetPosition()
        {
            if (_elAyari != null) return _elAyari.konum;
            if (_kemigeBagli) return _kemikOfset - Vector3.Scale(transform.localScale, _tutusMerkezi);
            float r = _holdScaleMaxRadius > 0f ? Mathf.Min(_radius, _holdScaleMaxRadius) : _radius;
            return _palmCenter + _palmNormal.normalized * (r * (1f - _palmSink) + 0.01f);
        }

        private void ApplyHoldScale(bool hold)
        {
            if (_visualRenderer == null || _holdScaleMaxRadius <= 0f || _radius <= _holdScaleMaxRadius) return;
            float factor = _holdScaleMaxRadius / _radius;
            if (_visualRoot == null)
            {
                if (hold) _visualOriginalScale = transform.localScale;
                transform.localScale = hold ? _visualOriginalScale * factor : _visualOriginalScale;
            }
            else
            {
                if (hold) _visualOriginalScale = _visualRoot.localScale;
                _visualRoot.localScale = hold ? _visualOriginalScale * factor : _visualOriginalScale;
            }
        }

        private void FixedUpdate()
        {
            if (_homingTarget != null)
            {
                TickHoming();
                return;
            }

            if (!_inFlight) return;
            ThrowTarget target = ThrowTarget.FindCatcher(_rb.position);
            if (target != null) BeginHoming(target);
        }

        private void BeginHoming(ThrowTarget target)
        {
            _homingTarget = target;
            _homingTimer = 0f;
            _inFlight = false;
            Vector3 d = target.CatchPoint - _rb.position;
            float hiz = Mathf.Max(1f, _rb.linearVelocity.magnitude);
            _homingSure = Mathf.Clamp(d.magnitude / hiz, HomingEnKisa, Mathf.Max(HomingEnKisa, _homingTime));
            Vector3 yercekimi = _rb.useGravity ? Physics.gravity : Vector3.zero;
            _rb.linearVelocity = d / _homingSure - 0.5f * _homingSure * yercekimi;
        }

        private void TickHoming()
        {
            _homingTimer += Time.fixedDeltaTime;
            float kalan = (_homingTarget.CatchPoint - _rb.position).sqrMagnitude;

            if (kalan <= HomingVarisMesafesi * HomingVarisMesafesi || _homingTimer >= _homingSure + HomingEkSure)
                HedefiVur();
        }

        private void HedefiVur()
        {
            ThrowTarget target = _homingTarget;
            _homingTarget = null;
            if (target == null) return;
            float carpma = _rb.linearVelocity.magnitude;

            Collider[] hedefCollider = target.GetComponentsInChildren<Collider>(true);
            for (int i = 0; i < _colliders.Length; i++)
            {
                if (_colliders[i] == null) continue;
                for (int j = 0; j < hedefCollider.Length; j++)
                    if (hedefCollider[j] != null) Physics.IgnoreCollision(_colliders[i], hedefCollider[j], true);
            }

            Vector3 geri = -_rb.linearVelocity * HedefSekme;
            geri.y = Mathf.Abs(geri.y) * 0.5f + HedefSekmeYukari;
            _rb.linearVelocity = geri;
            _rb.angularVelocity = Random.insideUnitSphere * 8f;

            target.Hit();
            Landed?.Invoke(_rb.position, carpma);
        }

        private void OnCollisionEnter(Collision collision)
        {
            if (_homingTarget != null)
            {
                if (!IsPlayerCollider(collision.collider) && collision.collider.GetComponentInParent<ThrowTarget>() == _homingTarget) HedefiVur();
                return;
            }
            if (!_inFlight) return;

            if (IsPlayerCollider(collision.collider)) return;
            _inFlight = false;

            VelumEvents.RaiseNoise(_rb.position, RegenerationSettings.Active.noise.stoneImpactRadius);
            Landed?.Invoke(_rb.position, collision.relativeVelocity.magnitude);
            var target = collision.collider.GetComponentInParent<ThrowTarget>();
            if (target != null) target.Hit();
        }
    }
}
