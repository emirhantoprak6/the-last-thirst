using System.Collections.Generic;
using UnityEngine;

namespace Velum.JarHarness
{
    [DefaultExecutionOrder(160)]
    public class JarHarnessController : MonoBehaviour
    {
        [Header("Bağlama")]
        [Tooltip("Karakterin Animator'ı. Boşsa üst objelerde aranır.")]
        [SerializeField] private Animator _animator;
        [Tooltip("Sırtta hedeflenen kemik. UpperChest yoksa Chest, o da yoksa Spine'a düşer.")]
        [SerializeField] private HumanBodyBones _targetBone = HumanBodyBones.UpperChest;
        [Tooltip("Sokete göre KONUM offseti (m). Play ve Edit modunda canlı ayarlanabilir.")]
        [SerializeField] private Vector3 _positionOffset = Vector3.zero;
        [Tooltip("Sokete göre DÖNÜŞ offseti (°). Play ve Edit modunda canlı ayarlanabilir. Harness'ın ileri ekseni sırt düzlemine otursun diye kullanılır.")]
        [SerializeField] private Vector3 _rotationOffset = Vector3.zero;
        [Tooltip("Açılışta BackpackSocket_Pivot yoksa oluşturulsun mu?")]
        [SerializeField] private bool _autoCreateSocket = true;

        [Header("Ayarlar")]
        [Tooltip("Fizik profili (Assets/_Velum/Settings/JarHarnessPhysicsProfile). Boşsa varsayılanlar kullanılır.")]
        [SerializeField] private JarHarnessPhysicsProfileSO _profile;

        [Header("Alt Parçalar (Opsiyonel)")]
        [Tooltip("Ana gövdeden faz gecikmesiyle sallanacak alt transform'lar (kavanoz içi, kayış ucu, filiz, kapak). Boşsa isimden otomatik bulunur.")]
        [SerializeField] private List<Transform> _subParts = new List<Transform>();

        private Transform _bone;
        private Transform _socketPivot;
        private Transform _harnessRoot;

        private SpringMath.Vector3Spring _posSpring;
        private SpringMath.Vector3Spring _angSpring;

        private bool _hasHistory;
        private Vector3 _prevWorldPos;
        private Quaternion _prevWorldRot;
        private Vector3 _velSmooth;
        private Vector3 _prevVelSmooth;

        private float _stepPhase;
        private float _idleTime;
        private float _idleWeight;

        private class SubPart
        {
            public Transform transform;
            public Vector3 baseLocalPos;
            public Quaternion baseLocalRot;
            public Vector3 posValue;
            public Vector3 posVel;
            public Vector3 angValue;
            public Vector3 angVel;
            public Vector3 angTarget;
        }
        private readonly List<SubPart> _subPartStates = new List<SubPart>();

#if UNITY_EDITOR
        private Vector3 _gizmoAccel;
        private Vector3 _gizmoAngles;
#endif

        public JarHarnessPhysicsProfileSO Profile => _profile;
        public Transform SocketPivot => _socketPivot;

        private void Awake()
        {
            _harnessRoot = transform;
            if (_animator == null) _animator = GetComponentInParent<Animator>();
            if (_profile == null)
            {
                Debug.LogWarning("[JarHarnessController] Fizik profili atanmadı, varsayılanlar kullanılıyor.", this);
                _profile = ScriptableObject.CreateInstance<JarHarnessPhysicsProfileSO>();
            }

            ResolveBone();
            if (_bone == null)
            {
                Debug.LogWarning("[JarHarnessController] Sırt kemiği bulunamadı; bileşen kapatıldı.", this);
                enabled = false;
                return;
            }

            EnsureSocket();
            ReparentToSocket();

            if (_subParts == null) _subParts = new List<Transform>();
            if (_subParts.Count == 0) AutoDetectSubParts();
            BuildSubPartStates();
        }

        private void OnEnable() => ResetMotion();
        private void OnDisable() => ResetMotion();

        private void LateUpdate()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f || _socketPivot == null) return;
            JarHarnessPhysicsProfileSO p = _profile;

            Vector3 basePos = _positionOffset;
            Quaternion baseRot = Quaternion.Euler(_rotationOffset);

            MeasureWorldMotion(dt);
            Vector3 accelLocal = ToSocketLocal(_worldAccelCache);
            Vector3 velLocal = ToSocketLocal(_velSmooth);

#if UNITY_EDITOR
            _gizmoAccel = accelLocal;
#endif

            float horizSpeed = new Vector2(_velSmooth.x, _velSmooth.z).magnitude;

            Vector3 downLocal = _socketPivot.InverseTransformDirection(Vector3.down);
            float sag = ComputeSag(_velSmooth.y, p);
            UpdateIdleWeight(horizSpeed, dt, p);
            Vector3 cadencePos = ComputeCadencePosition(horizSpeed, dt, p);
            Vector3 idlePos = ComputeIdlePosition(p);
            Vector3 posTarget = basePos + downLocal * sag + cadencePos + idlePos;
            _posSpring.Step(posTarget, p.posFrequency, p.posDamping, dt);
            _harnessRoot.localPosition = _posSpring.Value;

            float yawRate = MeasureYawRate(dt);
            Vector3 angTarget = ComputeAngularTarget(accelLocal, velLocal, yawRate, horizSpeed, dt, p);
            ClampTarget(ref angTarget, p);
            _angSpring.Step(angTarget, p.rotFrequency, p.rotDamping, dt);
            ApplySoftWalls(ref _angSpring.Value, ref _angSpring.Velocity, p);
            _harnessRoot.localRotation = baseRot * Quaternion.Euler(_angSpring.Value);

#if UNITY_EDITOR
            _gizmoAngles = _angSpring.Value;
#endif

            UpdateSubParts(dt, p);
        }

        private void ResolveBone()
        {
            if (_animator == null) return;
            if (_animator.isHuman)
            {
                _bone = _animator.GetBoneTransform(_targetBone);
                if (_bone == null) _bone = _animator.GetBoneTransform(HumanBodyBones.Chest);
                if (_bone == null) _bone = _animator.GetBoneTransform(HumanBodyBones.Spine);
            }
            if (_bone == null)
            {
                Transform root = _animator.transform;
                _bone = root.FindDeepChild("Spine2")
                     ?? root.FindDeepChild("Spine_03")
                     ?? root.FindDeepChild("UpperChest")
                     ?? root.FindDeepChild("Chest")
                     ?? root.FindDeepChild("Spine_02")
                     ?? root.FindDeepChild("Spine");
            }
        }

        private void EnsureSocket()
        {
            const string socketName = "BackpackSocket_Pivot";
            _socketPivot = _bone.Find(socketName);
            if (_socketPivot == null && _autoCreateSocket)
            {
                var go = new GameObject(socketName);
                _socketPivot = go.transform;
                _socketPivot.SetParent(_bone, false);
                _socketPivot.localPosition = Vector3.zero;
                _socketPivot.localRotation = Quaternion.identity;
            }
        }

        private void ReparentToSocket()
        {
            if (_socketPivot == null || _harnessRoot.parent == _socketPivot) return;
            _harnessRoot.SetParent(_socketPivot, false);
            _harnessRoot.localPosition = Vector3.zero;
            _harnessRoot.localRotation = Quaternion.identity;
        }

        private void ResetMotion()
        {
            _posSpring.Reset();
            _angSpring.Reset();
            _posSpring.Value = _positionOffset;
            _hasHistory = false;
            _velSmooth = Vector3.zero;
            _prevVelSmooth = Vector3.zero;
            _stepPhase = 0f;
            _idleTime = 0f;
            _idleWeight = 0f;
            for (int i = 0; i < _subPartStates.Count; i++)
            {
                SubPart s = _subPartStates[i];
                s.posValue = Vector3.zero; s.posVel = Vector3.zero;
                s.angValue = Vector3.zero; s.angVel = Vector3.zero; s.angTarget = Vector3.zero;
                if (s.transform != null) s.transform.localPosition = s.baseLocalPos;
            }
        }

        private Vector3 _worldAccelCache;

        private void MeasureWorldMotion(float dt)
        {
            Vector3 pos = _socketPivot.position;
            Quaternion rot = _socketPivot.rotation;

            if (!_hasHistory)
            {
                _prevWorldPos = pos;
                _prevWorldRot = rot;
                _hasHistory = true;
                _worldAccelCache = Vector3.zero;
                return;
            }

            Vector3 rawVel = (pos - _prevWorldPos) / dt;
            _prevWorldPos = pos;
            _prevWorldRot = rot;

            if (rawVel.sqrMagnitude > 40f * 40f)
            {
                _velSmooth = Vector3.zero;
                _prevVelSmooth = Vector3.zero;
                _worldAccelCache = Vector3.zero;
                return;
            }

            float smooth = 1f - Mathf.Exp(-dt / 0.06f);
            _prevVelSmooth = _velSmooth;
            _velSmooth = Vector3.Lerp(_velSmooth, rawVel, smooth);

            Vector3 accel = (_velSmooth - _prevVelSmooth) / Mathf.Max(1e-4f, dt);
            _worldAccelCache = Vector3.ClampMagnitude(accel, 30f);
        }

        private float _prevYaw;
        private bool _hasRot;

        private float MeasureYawRate(float dt)
        {
            Vector3 fwd = Vector3.ProjectOnPlane(_socketPivot.forward, Vector3.up);
            if (fwd.sqrMagnitude < 1e-6f) return 0f;
            float yaw = Mathf.Atan2(fwd.x, fwd.z) * Mathf.Rad2Deg;
            if (!_hasRot)
            {
                _prevYaw = yaw;
                _hasRot = true;
                return 0f;
            }
            float delta = Mathf.DeltaAngle(_prevYaw, yaw);
            _prevYaw = yaw;
            return delta / Mathf.Max(1e-4f, dt);
        }

        private Vector3 ToSocketLocal(Vector3 world)
            => _socketPivot != null ? _socketPivot.InverseTransformDirection(world) : world;

        private float ComputeSag(float verticalSpeed, JarHarnessPhysicsProfileSO p)
        {
            float down = Mathf.Clamp01(-verticalSpeed / Mathf.Max(0.01f, p.sagSpeedRef));
            return Mathf.Clamp(down * p.maxSagMeters * p.massFactor, 0f, p.maxSagMeters * p.massFactor);
        }

        private Vector3 ComputeCadencePosition(float horizSpeed, float dt, JarHarnessPhysicsProfileSO p)
        {
            float speedT = Mathf.Clamp01(horizSpeed / Mathf.Max(0.01f, p.cadenceMaxSpeed));
            float speedFade = Mathf.InverseLerp(p.stepMinSpeed, p.stepMinSpeed + 0.5f, horizSpeed);
            float stepFreq = Mathf.Lerp(p.baseStepFrequency, p.maxStepFrequency, speedT);
            _stepPhase += stepFreq * Mathf.PI * 2f * dt;
            if (_stepPhase > Mathf.PI * 2f) _stepPhase -= Mathf.PI * 2f;

            float blend = speedFade * p.stepBlend;
            if (blend <= 0.001f) return Vector3.zero;

            float up = -Mathf.Abs(Mathf.Cos(_stepPhase)) * p.stepBounceMeters * blend;
            float side = Mathf.Sin(_stepPhase) * p.stepBounceMeters * 0.5f * blend;
            return new Vector3(side, up, 0f);
        }

        private void UpdateIdleWeight(float horizSpeed, float dt, JarHarnessPhysicsProfileSO p)
        {
            float target = horizSpeed < p.stepMinSpeed ? p.idleBlend : 0f;
            _idleWeight = Mathf.MoveTowards(_idleWeight, target, dt / Mathf.Max(0.01f, p.idleFadeTime));
        }

        private Vector3 ComputeIdlePosition(JarHarnessPhysicsProfileSO p)
        {
            if (_idleWeight <= 0.001f) return Vector3.zero;
            _idleTime += Time.deltaTime;
            float t = _idleTime * p.idleFrequency;
            float x = (Mathf.PerlinNoise(t, 0.13f) * 2f - 1f);
            float y = (Mathf.PerlinNoise(0.71f, t) * 2f - 1f);
            return new Vector3(x, y, 0f) * (p.idleMeters * _idleWeight);
        }

        private Vector3 ComputeAngularTarget(Vector3 accelLocal, Vector3 velLocal, float yawRate,
            float horizSpeed, float dt, JarHarnessPhysicsProfileSO p)
        {
            float aFwd = accelLocal.z;
            float aSide = accelLocal.x;

            float bias = aFwd < 0f ? p.brakeBias : p.launchBias;
            float pitch = -aFwd * p.pitchGain * bias;
            float roll = -aSide * p.rollGain;

            float yaw = -yawRate * p.turnLagGain;
            roll += -yawRate * p.turnRollGain;

            float speedT = Mathf.Clamp01(horizSpeed / Mathf.Max(0.01f, p.cadenceMaxSpeed));
            float speedFade = Mathf.InverseLerp(p.stepMinSpeed, p.stepMinSpeed + 0.5f, horizSpeed);
            float stepBlend = speedFade * p.stepBlend;
            roll += Mathf.Sin(_stepPhase) * p.stepRollDegrees * stepBlend;
            pitch += Mathf.Cos(_stepPhase * 2f) * p.stepRollDegrees * 0.15f * stepBlend;

            if (_idleWeight > 0.001f)
            {
                float t = _idleTime * p.idleFrequency * Mathf.PI * 2f;
                roll += (Mathf.PerlinNoise(t, 0.5f) * 2f - 1f) * p.idleDegrees * _idleWeight;
                pitch += (Mathf.PerlinNoise(0.5f, t) * 2f - 1f) * p.idleDegrees * 0.5f * _idleWeight;
            }

            return new Vector3(pitch, yaw, roll);
        }

        private static void ClampTarget(ref Vector3 deg, JarHarnessPhysicsProfileSO p)
        {
            float lo = Mathf.Min(p.limitPitchIntoBack, p.limitPitchOutward);
            float hi = Mathf.Max(p.limitPitchIntoBack, p.limitPitchOutward);
            deg.x = Mathf.Clamp(deg.x, lo, hi);
            deg.z = Mathf.Clamp(deg.z, -p.limitRoll, p.limitRoll);
            deg.y = Mathf.Clamp(deg.y, -p.limitYaw, p.limitYaw);
        }

        private static void ApplySoftWalls(ref Vector3 deg, ref Vector3 velocity, JarHarnessPhysicsProfileSO p)
        {
            float lo = Mathf.Min(p.limitPitchIntoBack, p.limitPitchOutward);
            float hi = Mathf.Max(p.limitPitchIntoBack, p.limitPitchOutward);
            SoftWall(ref deg.x, ref velocity.x, lo, hi, p.softClampWidth, p.bounceFactor);
            SoftWall(ref deg.z, ref velocity.z, -p.limitRoll, p.limitRoll, p.softClampWidth, p.bounceFactor);
            SoftWall(ref deg.y, ref velocity.y, -p.limitYaw, p.limitYaw, p.softClampWidth, p.bounceFactor);
        }

        private static void SoftWall(ref float value, ref float velocity, float min, float max, float band, float bounce)
        {
            band = Mathf.Max(0.01f, band);
            if (velocity < 0f && value < min + band)
                velocity *= Mathf.Clamp01((value - min) / band);
            else if (velocity > 0f && value > max - band)
                velocity *= Mathf.Clamp01((max - value) / band);

            if (value < min) { value = min; if (velocity < 0f) velocity = -velocity * bounce; }
            else if (value > max) { value = max; if (velocity > 0f) velocity = -velocity * bounce; }
        }

        private void AutoDetectSubParts()
        {
            if (_harnessRoot == null) return;
            string[] names = { "Jar", "jar", "Lid", "lid", "Cap", "cap", "Strap", "strap",
                               "Contents", "contents", "Interior", "interior", "Soil", "soil",
                               "Sprout", "sprout", "Plant", "plant", "Fill", "fill" };
            for (int i = 0; i < names.Length; i++)
            {
                Transform tr = FindRecursive(_harnessRoot, names[i]);
                if (tr != null && tr != _harnessRoot && !_subParts.Contains(tr)) _subParts.Add(tr);
            }
        }

        private static Transform FindRecursive(Transform parent, string token)
        {
            if (parent.name.IndexOf(token, System.StringComparison.OrdinalIgnoreCase) >= 0) return parent;
            for (int i = 0; i < parent.childCount; i++)
            {
                Transform r = FindRecursive(parent.GetChild(i), token);
                if (r != null) return r;
            }
            return null;
        }

        private void BuildSubPartStates()
        {
            _subPartStates.Clear();
            for (int i = 0; i < _subParts.Count; i++)
            {
                Transform t = _subParts[i];
                if (t == null) continue;
                _subPartStates.Add(new SubPart
                {
                    transform = t,
                    baseLocalPos = t.localPosition,
                    baseLocalRot = t.localRotation
                });
            }
        }

        private void UpdateSubParts(float dt, JarHarnessPhysicsProfileSO p)
        {
            if (!p.enableSubParts || _subPartStates.Count == 0) return;
            float lagBlend = 1f - Mathf.Exp(-dt / Mathf.Max(0.01f, p.subPartDelay));

            for (int i = 0; i < _subPartStates.Count; i++)
            {
                SubPart s = _subPartStates[i];
                if (s.transform == null) continue;

                Vector3 lagTarget = -_angSpring.Value * p.subPartScale;
                s.angTarget = Vector3.Lerp(s.angTarget, lagTarget, lagBlend);

                s.angVel += (s.angTarget - s.angValue) * (2f * Mathf.PI * p.subPartFrequency) *
                            (2f * Mathf.PI * p.subPartFrequency) * dt;
                s.angVel *= Mathf.Exp(-2f * p.subPartDamping * 2f * Mathf.PI * p.subPartFrequency * dt);
                s.angValue += s.angVel * dt;

                s.transform.localRotation = s.baseLocalRot * Quaternion.Euler(s.angValue);

                Vector3 posTarget = (_posSpring.Value - _positionOffset) * p.subPartScale * 0.5f;
                s.posVel += (posTarget - s.posValue) * (2f * Mathf.PI * p.subPartFrequency) *
                            (2f * Mathf.PI * p.subPartFrequency) * dt;
                s.posVel *= Mathf.Exp(-2f * p.subPartDamping * 2f * Mathf.PI * p.subPartFrequency * dt);
                s.posValue += s.posVel * dt;
                s.transform.localPosition = s.baseLocalPos + s.posValue;
            }
        }

#if UNITY_EDITOR
        private void OnDrawGizmosSelected()
        {
            if (_socketPivot == null) return;

            Vector3 origin = _socketPivot.position;

            Gizmos.color = Color.cyan;
            Gizmos.DrawWireSphere(origin, 0.025f);
            Gizmos.DrawLine(origin, origin + _socketPivot.forward * 0.12f);

            Gizmos.color = Color.blue;
            Gizmos.DrawLine(origin, origin + _socketPivot.forward * 0.08f);
            Gizmos.color = Color.red;
            Gizmos.DrawLine(origin, origin + _socketPivot.right * 0.06f);
            Gizmos.color = Color.green;
            Gizmos.DrawLine(origin, origin + _socketPivot.up * 0.06f);

            if (!Application.isPlaying) return;

            float len = 0.18f;
            Gizmos.color = new Color(1f, 0.4f, 0.1f, 0.9f);
            Gizmos.DrawLine(origin, origin + (_socketPivot.rotation * Quaternion.Euler(-LimitHi(), 0f, 0f)) * Vector3.forward * len);
            Gizmos.color = new Color(0.4f, 0.7f, 1f, 0.9f);
            Gizmos.DrawLine(origin, origin + (_socketPivot.rotation * Quaternion.Euler(-LimitLo(), 0f, 0f)) * Vector3.forward * len);

            Gizmos.color = new Color(1f, 0.9f, 0.2f, 0.7f);
            Gizmos.DrawLine(origin, origin + _socketPivot.right * _profile.limitRoll * 0.004f * Mathf.Sign(1f) * len * 5f);

            Gizmos.color = Color.magenta;
            Gizmos.DrawLine(origin, origin + (_socketPivot.rotation * Quaternion.Euler(_gizmoAngles)) * Vector3.forward * len * 1.05f);

            Gizmos.color = new Color(1f, 1f, 1f, 0.6f);
            Gizmos.DrawLine(origin, origin + _socketPivot.rotation * new Vector3(_gizmoAccel.x, 0f, _gizmoAccel.z) * 0.02f);
        }

        private float LimitHi() => _profile != null ? Mathf.Max(_profile.limitPitchIntoBack, _profile.limitPitchOutward) : 18f;
        private float LimitLo() => _profile != null ? Mathf.Min(_profile.limitPitchIntoBack, _profile.limitPitchOutward) : -2f;
#endif
    }
}
