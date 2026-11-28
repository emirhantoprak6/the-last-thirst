using System;
using UnityEngine;
using Velum.Audio;
using Velum.Core;

namespace Velum.World
{
    public enum MoverMotion
    {
        Linear,
        Ballistic,
        Physics
    }

    public class TriggeredMover : MonoBehaviour
    {
        [Tooltip("Başlangıç konumuna eklenecek yerel ofset (m, ebeveyn uzayında). Kapı için aşağı, düşen blok için ileri+aşağı.")]
        [SerializeField] private Vector3 _localOffset = new Vector3(0f, -4f, 0f);
        [Tooltip("Başlangıç dönüşüne eklenecek yerel Euler açısı (°). Devrilen köprü/sütun için X ekseninde ±90.")]
        [SerializeField] private Vector3 _localEuler = Vector3.zero;
        [Tooltip("Hareket süresi (s). Ağır taş hissi için 2–4.")]
        [SerializeField] private float _duration = 2.5f;
        [Tooltip("Play() çağrısı ile hareketin başlaması arasındaki bekleme (s). Zincirleme olaylarda sıra için.")]
        [SerializeField] private float _delay = 0f;
        [Tooltip("0→1 ilerleme eğrisi. Düşen blok için hızlanan (ease-in), kapı için yumuşak (ease-in-out).")]
        [SerializeField] private AnimationCurve _curve = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);
        [Tooltip("Açıksa hareket eden kutu çarpıştırıcıları oyuncuya değecekse hareket durup bekler (ezme yok). Canlı olaylar ve yeni mekanizmalarda açık.")]
        [SerializeField] private bool _avoidPlayer;
        [Tooltip("Hareket türü. Ballistic: düşen taş kenarından devrilir, yatayda yavaşlayarak düşer (y = ½gt²), iki küçük zıplama ve oturma. Son poz aynıdır. Physics: Rigidbody serbest bırakılır, gerçek yerçekimi ve çarpışmayla düşer, durunca (ya da zaman aşımında) tekrar kinematik olur (kuyu taşı).")]
        [SerializeField] private MoverMotion _motion = MoverMotion.Linear;
        [Tooltip("Ballistic: zıplama yüksekliği (m).")]
        [Min(0f)] [SerializeField] private float _bounceHeight = 0.28f;
        [Tooltip("Ballistic: düşerken kenar devrilmesi (°), sona doğru sıfırlanır.")]
        [Min(0f)] [SerializeField] private float _tipDegrees = 6f;
        [Tooltip("Ballistic: hafif yalpalama (°), sona doğru sıfırlanır.")]
        [Min(0f)] [SerializeField] private float _rollDegrees = 2.5f;
        [Tooltip("Ballistic: hedefe varış oranı (0–1). Kalan sürede iki küçük zıplama olur.")]
        [Range(0.4f, 0.95f)] [SerializeField] private float _landingAt = 0.72f;

        [Header("Fizik (yalnız Physics türü)")]
        [Tooltip("Physics: serbest bırakılınca itme yönünde (ofsetin yatay bileşeni) verilen ilk hız (m/s). Taş kenardan devrilsin.")]
        [Min(0f)] [SerializeField] private float _physicsKick = 0.6f;
        [Tooltip("Physics: bu süre (s) dolunca taş durmasa bile dondurulur (sonsuz yuvarlanma olmasın).")]
        [Min(1f)] [SerializeField] private float _physicsMaxTime = 8f;
        [Tooltip("Physics: hız bu değerin (m/s) altında yarım saniye kalırsa taş durdu sayılır.")]
        [Min(0.01f)] [SerializeField] private float _physicsRestSpeed = 0.08f;

        [Header("İniş Sesi")]
        [Tooltip("Açıksa dönen/devrilen mekanizma oturunca tek seferlik ağır taş çarpma sesi çalar (devrilen köprü/slab).")]
        [SerializeField] private bool _impactOnFinish = true;
        [Tooltip("İniş çarpma sesi. Boşsa WorldAudio'daki varsayılan taş çarpması (CV07) kullanılır.")]
        [SerializeField] private AudioClip _impactClip;
        [Tooltip("İniş çarpma sesinin seviyesi (0–1).")]
        [Range(0f, 1f)] [SerializeField] private float _impactVolume = 0.9f;

        public static event Action<Vector3> Landed;

        private const string PlayerLayerName = "Player";
        private static readonly Collider[] _overlap = new Collider[4];

        private Rigidbody _body;
        private Transform _parent;
        private Vector3 _startPos;
        private Quaternion _startRot;
        private float _progress;
        private float _wait;
        private bool _played;
        private bool _landed;
        private bool _impactPlayed;
        private bool _physicsReleased;
        private float _physicsTime;
        private float _physicsRest;
        private System.Collections.Generic.List<MeshCollider> _kapatilanMeshler;

        private BoxCollider[] _boxes;
        private Matrix4x4[] _boxToMover;
        private int _playerMask;

        public bool IsDone { get; private set; }
        public bool IsPlayed => _played;

        private void Awake()
        {
            _body = GetComponent<Rigidbody>();
            _parent = transform.parent;
            if (_avoidPlayer) CacheBoxes();

            enabled = false;
        }

        private void CacheBoxes()
        {
            _playerMask = LayerMask.GetMask(PlayerLayerName);
            BoxCollider[] all = GetComponentsInChildren<BoxCollider>();
            int n = 0;
            for (int i = 0; i < all.Length; i++) if (!all[i].isTrigger) n++;
            _boxes = new BoxCollider[n];
            _boxToMover = new Matrix4x4[n];
            Matrix4x4 worldToMover = transform.worldToLocalMatrix;
            for (int i = 0, k = 0; i < all.Length; i++)
            {
                if (all[i].isTrigger) continue;
                _boxes[k] = all[i];
                _boxToMover[k] = worldToMover * all[i].transform.localToWorldMatrix;
                k++;
            }
        }

        public void Play()
        {
            if (_played) return;
            _played = true;

            _startPos = transform.localPosition;
            _startRot = transform.localRotation;
            _progress = 0f;
            _wait = _delay;
            _landed = false;
            _physicsReleased = false;
            enabled = true;
        }

        public void SnapToEnd()
        {
            if (IsDone) return;
            if (!_played)
            {
                _played = true;
                _startPos = transform.localPosition;
                _startRot = transform.localRotation;
            }
            _progress = 1f;
            _wait = 0f;
            _landed = true;
            transform.SetLocalPositionAndRotation(_startPos + _localOffset, _startRot * Quaternion.Euler(_localEuler));
            if (_body != null)
            {
                _body.position = transform.position;
                _body.rotation = transform.rotation;
            }
            IsDone = true;
            enabled = false;
        }

        private void Update()
        {
            if (_body == null && _motion != MoverMotion.Physics) Step(Time.deltaTime);
        }

        private void FixedUpdate()
        {
            if (_body == null) return;
            if (_motion == MoverMotion.Physics) StepPhysics(Time.fixedDeltaTime);
            else Step(Time.fixedDeltaTime);
        }

        private void StepPhysics(float dt)
        {
            if (_wait > 0f)
            {
                _wait -= dt;
                return;
            }
            if (!_physicsReleased) ReleasePhysics();

            _physicsTime += dt;
            bool rest = _body.linearVelocity.sqrMagnitude < _physicsRestSpeed * _physicsRestSpeed
                        && _body.angularVelocity.sqrMagnitude < 0.04f;
            _physicsRest = rest ? _physicsRest + dt : 0f;
            if ((_physicsTime > 0.8f && _physicsRest > 0.5f) || _physicsTime > _physicsMaxTime) FinishPhysics();
        }

        private void ReleasePhysics()
        {
            _physicsReleased = true;
            _physicsTime = 0f;
            _physicsRest = 0f;

            _kapatilanMeshler = new System.Collections.Generic.List<MeshCollider>(2);
            foreach (MeshCollider mc in GetComponentsInChildren<MeshCollider>())
            {
                if (!mc.enabled || mc.convex || mc.isTrigger) continue;
                mc.enabled = false;
                _kapatilanMeshler.Add(mc);
            }

            _body.isKinematic = false;
            _body.useGravity = true;
            _body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            _body.interpolation = RigidbodyInterpolation.Interpolate;
            _body.constraints = RigidbodyConstraints.None;

            Vector3 world = _parent != null ? _parent.TransformDirection(_localOffset) : _localOffset;
            world.y = 0f;
            _body.linearVelocity = world.sqrMagnitude > 0.0001f ? world.normalized * _physicsKick : Vector3.zero;
            _body.angularVelocity = Vector3.zero;
        }

        private void FinishPhysics()
        {
            _body.linearVelocity = Vector3.zero;
            _body.angularVelocity = Vector3.zero;
            _body.isKinematic = true;
            if (_kapatilanMeshler != null)
                for (int i = 0; i < _kapatilanMeshler.Count; i++)
                    if (_kapatilanMeshler[i] != null) _kapatilanMeshler[i].enabled = true;
            _kapatilanMeshler = null;
            if (!_landed) { _landed = true; Land(); }
            IsDone = true;
            enabled = false;
        }

        private void OnCollisionEnter(Collision collision)
        {
            if (_motion != MoverMotion.Physics || !_physicsReleased || _landed) return;
            if (collision.relativeVelocity.sqrMagnitude < 2.25f) return;
            _landed = true;
            Land();
        }

        private void Step(float dt)
        {
            if (_wait > 0f)
            {
                _wait -= dt;
                return;
            }

            float next = Mathf.Min(1f, _progress + dt / Mathf.Max(0.01f, _duration));
            Vector3 pos;
            Quaternion rot;
            if (_motion == MoverMotion.Ballistic)
            {
                EvaluateBallistic(next, out pos, out rot);
            }
            else
            {
                float k = _curve.Evaluate(next);
                pos = _startPos + _localOffset * k;
                rot = _startRot * Quaternion.Euler(_localEuler * k);
            }

            if (_avoidPlayer && WouldTouchPlayer(pos, rot)) return;
            _progress = next;

            if (_body != null)
            {
                _body.MovePosition(_parent != null ? _parent.TransformPoint(pos) : pos);
                _body.MoveRotation(_parent != null ? _parent.rotation * rot : rot);
            }
            else
            {
                transform.SetLocalPositionAndRotation(pos, rot);
            }

            if (_motion == MoverMotion.Ballistic && !_landed && _progress >= _landingAt)
            {
                _landed = true;
                Land();
            }

            if (_progress >= 1f)
            {
                PlayImpactOnce();
                IsDone = true;
                enabled = false;
            }
        }

        private void PlayImpactOnce()
        {
            if (_impactPlayed || !_impactOnFinish || _motion == MoverMotion.Ballistic) return;
            _impactPlayed = true;
            bool donuyor = Mathf.Abs(_localEuler.x) > 10f || Mathf.Abs(_localEuler.y) > 10f || Mathf.Abs(_localEuler.z) > 10f;
            if (!donuyor) return;
            WorldAudio.PlayMoverImpact(_impactClip, transform.position, _impactVolume);
        }

        private void EvaluateBallistic(float t, out Vector3 pos, out Quaternion rot)
        {
            float land = Mathf.Clamp(_landingAt, 0.4f, 0.95f);
            float u = Mathf.Clamp01(t / land);
            float horizontal = 1f - (1f - u) * (1f - u);
            float y = _startPos.y + _localOffset.y * (u * u);
            if (t > land)
            {
                float s = (t - land) / Mathf.Max(0.0001f, 1f - land);
                y += Mathf.Abs(Mathf.Sin(s * Mathf.PI * 2f)) * (1f - s) * _bounceHeight;
            }
            pos = new Vector3(
                _startPos.x + _localOffset.x * horizontal,
                y,
                _startPos.z + _localOffset.z * horizontal);

            float tip = _tipDegrees * Mathf.Sin(Mathf.PI * u);
            float roll = _rollDegrees * Mathf.Sin(Mathf.PI * u);
            float rk = u * u * (3f - 2f * u);
            rot = Quaternion.Slerp(_startRot, _startRot * Quaternion.Euler(_localEuler), rk)
                * Quaternion.Euler(tip, 0f, roll);
        }

        private void Land()
        {
            Landed?.Invoke(transform.position);
            VelumEvents.RaiseNoise(transform.position, 12f);
            VelumEvents.RaiseCameraJolt(0.25f);
        }

        private bool WouldTouchPlayer(Vector3 localPos, Quaternion localRot)
        {
            if (_boxes == null || _playerMask == 0) return false;
            Matrix4x4 local = Matrix4x4.TRS(localPos, localRot, transform.localScale);
            Matrix4x4 moverToWorld = _parent != null ? _parent.localToWorldMatrix * local : local;
            for (int i = 0; i < _boxes.Length; i++)
            {
                BoxCollider box = _boxes[i];
                if (box == null || !box.enabled) continue;
                Matrix4x4 m = moverToWorld * _boxToMover[i];
                Vector3 half = Vector3.Scale(box.size * 0.5f, m.lossyScale);
                half = new Vector3(Mathf.Abs(half.x), Mathf.Abs(half.y), Mathf.Abs(half.z));
                int n = Physics.OverlapBoxNonAlloc(m.MultiplyPoint3x4(box.center), half, _overlap, m.rotation, _playerMask, QueryTriggerInteraction.Ignore);
                if (n > 0) return true;
            }
            return false;
        }

#if UNITY_EDITOR

        public void EditorConfigure(Vector3 localOffset, float duration, float delay)
        {
            _localOffset = localOffset;
            _duration = duration;
            _delay = delay;
        }

        public Bounds EditorEndBounds()
        {
            var bounds = new Bounds(transform.position, Vector3.zero);
            Transform p = transform.parent;
            Matrix4x4 end = Matrix4x4.TRS(transform.localPosition + _localOffset, transform.localRotation * Quaternion.Euler(_localEuler), transform.localScale);
            Matrix4x4 moverToWorld = p != null ? p.localToWorldMatrix * end : end;
            Matrix4x4 worldToMover = transform.worldToLocalMatrix;
            bool any = false;
            foreach (Collider c in GetComponentsInChildren<Collider>())
            {
                if (c.isTrigger) continue;
                Bounds b = c.bounds;
                Matrix4x4 rel = moverToWorld * worldToMover;
                Vector3 center = rel.MultiplyPoint3x4(b.center);
                if (!any) { bounds = new Bounds(center, b.size); any = true; }
                else bounds.Encapsulate(new Bounds(center, b.size));
            }
            return bounds;
        }

        public bool EditorAvoidsPlayer => _avoidPlayer;

        private void OnDrawGizmosSelected()
        {
            Transform p = transform.parent;
            Vector3 from = transform.position;
            Vector3 to = p != null ? p.TransformPoint(transform.localPosition + _localOffset) : transform.localPosition + _localOffset;
            Gizmos.color = new Color(0.6f, 0.3f, 0.9f, 0.9f);
            Gizmos.DrawLine(from, to);
            Gizmos.DrawWireSphere(to, 0.3f);
        }
#endif
    }
}
