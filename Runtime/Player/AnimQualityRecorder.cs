#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using UnityEngine;

namespace Velum.Player
{
    [DefaultExecutionOrder(20000)]
    public sealed class AnimQualityRecorder : MonoBehaviour
    {
        private const float PopThreshold = 720f;
        private const int MaxPopEvents = 40;

        [SerializeField] private PlayerController _player;
        [SerializeField] private float _duration = 20f;

        private static readonly string[] BoneNames = { "Hips", "Spine", "Head", "RightHand", "LeftHand" };

        private Animator _animator;
        private CharacterController _cc;
        private Transform[] _bones;
        private Quaternion[] _prevWorld;
        private Quaternion[] _prevLocal;
        private Transform _leftFoot, _rightFoot;
        private Vector3 _prevLeftFoot, _prevRightFoot;
        private float _footSlipLeft, _footSlipRight;
        private int _footSlipEventsLeft, _footSlipEventsRight;
        private float _maxPop, _maxPopLocal;
        private string _maxPopState;
        private float _maxCapsuleSep;
        private float _startTime;
        private bool _running;
        private bool _hasPrev;
        private int _popCount;
        private string _reportPath = "VelumReports/anim_kalite_once.md";
        private string _framePath;
        private readonly List<string> _popEvents = new List<string>();
        private readonly StringBuilder _frames = new StringBuilder(1 << 20);

        public float MaxPop => _maxPop;
        public int PopCount => _popCount;
        public bool Running => _running;

        private void Awake()
        {
            if (_player == null) _player = GetComponent<PlayerController>();
            if (_player == null) _player = FindFirstObjectByType<PlayerController>();
            if (_player == null) { enabled = false; return; }
            _animator = _player.GetComponent<Animator>();
            _cc = _player.GetComponent<CharacterController>();
            CacheBones();
        }

        private void CacheBones()
        {
            if (_animator == null) return;
            _bones = new[]
            {
                _animator.GetBoneTransform(HumanBodyBones.Hips),
                _animator.GetBoneTransform(HumanBodyBones.Spine),
                _animator.GetBoneTransform(HumanBodyBones.Head),
                _animator.GetBoneTransform(HumanBodyBones.RightHand),
                _animator.GetBoneTransform(HumanBodyBones.LeftHand),
            };
            _prevWorld = new Quaternion[_bones.Length];
            _prevLocal = new Quaternion[_bones.Length];
            _leftFoot = _animator.GetBoneTransform(HumanBodyBones.LeftFoot);
            _rightFoot = _animator.GetBoneTransform(HumanBodyBones.RightFoot);
            if (_leftFoot != null) _prevLeftFoot = _leftFoot.position;
            if (_rightFoot != null) _prevRightFoot = _rightFoot.position;
        }

        public void StartRecording(float duration) => StartRecording(duration, "VelumReports/anim_kalite_once.md", null);

        public void StartRecording(float duration, string reportPath, string framePath)
        {
            _duration = duration;
            _reportPath = reportPath;
            _framePath = framePath;
            _startTime = Time.time;
            _running = true;
            _hasPrev = false;
            _footSlipLeft = _footSlipRight = 0f;
            _footSlipEventsLeft = _footSlipEventsRight = 0;
            _maxPop = _maxPopLocal = 0f; _maxPopState = "";
            _maxCapsuleSep = 0f;
            _popCount = 0;
            _popEvents.Clear();
            _frames.Clear();
            if (_framePath != null)
                _frames.AppendLine("frame,t,dt,state,anim,next,trans,transN,grounded,perched,ccH,ccCy,yaw,bone,popWorld,popLocal,hipsLocalY,speedP,turnP,locoP,ccVel,flags");
        }

        public void StopRecording() { _running = false; WriteReport(); }

        private void LateUpdate()
        {
            if (!_running || _player == null || _animator == null) return;
            float dt = Time.deltaTime;
            if (dt <= 0f) return;

            MeasureFootSlip(_leftFoot, ref _prevLeftFoot, ref _footSlipLeft, ref _footSlipEventsLeft);
            MeasureFootSlip(_rightFoot, ref _prevRightFoot, ref _footSlipRight, ref _footSlipEventsRight);

            int bone = -1;
            float pop = 0f, popLocal = 0f;
            Quaternion rootInv = Quaternion.Inverse(_player.transform.rotation);
            for (int i = 0; i < _bones.Length; i++)
            {
                Transform b = _bones[i];
                if (b == null) continue;
                Quaternion w = b.rotation;
                Quaternion l = rootInv * w;
                if (_hasPrev)
                {
                    float sw = Quaternion.Angle(_prevWorld[i], w) / dt;
                    float sl = Quaternion.Angle(_prevLocal[i], l) / dt;
                    if (sw > pop) { pop = sw; bone = i; }
                    if (sl > popLocal) popLocal = sl;
                }
                _prevWorld[i] = w;
                _prevLocal[i] = l;
            }
            _hasPrev = true;

            string state = _player.CurrentState != null ? _player.CurrentState.GetType().Name : "?";
            if (pop > _maxPop) { _maxPop = pop; _maxPopState = state; }
            if (popLocal > _maxPopLocal) _maxPopLocal = popLocal;
            if (pop > PopThreshold)
            {
                _popCount++;
                if (_popEvents.Count < MaxPopEvents)
                    _popEvents.Add($"t={Time.time - _startTime:F2} state={state} bone={(bone >= 0 ? BoneNames[bone] : "-")} pop={pop:F0} yerel={popLocal:F0} deg/s");
            }

            if (_bones[0] != null && _cc != null)
            {
                Vector3 h = _bones[0].position, c = _player.transform.position;
                float sep = new Vector2(h.x - c.x, h.z - c.z).magnitude;
                if (sep > _maxCapsuleSep) _maxCapsuleSep = sep;
            }

            if (_framePath != null) AppendFrame(dt, state, bone, pop, popLocal);

            if (Time.time - _startTime >= _duration) StopRecording();
        }

        private void AppendFrame(float dt, string state, int bone, float pop, float popLocal)
        {
            AnimatorStateInfo cur = _animator.GetCurrentAnimatorStateInfo(0);
            AnimatorStateInfo next = _animator.GetNextAnimatorStateInfo(0);
            bool trans = _animator.IsInTransition(0);
            float transN = trans ? _animator.GetAnimatorTransitionInfo(0).normalizedTime : 0f;
            var ci = CultureInfo.InvariantCulture;
            _frames.Append(Time.frameCount).Append(',')
                .Append((Time.time - _startTime).ToString("F3", ci)).Append(',')
                .Append((dt * 1000f).ToString("F1", ci)).Append(',')
                .Append(state).Append(',')
                .Append(StateName(cur.shortNameHash)).Append(',')
                .Append(trans ? StateName(next.shortNameHash) : "").Append(',')
                .Append(trans ? 1 : 0).Append(',')
                .Append(transN.ToString("F2", ci)).Append(',')
                .Append(_player.Motor.IsGrounded ? 1 : 0).Append(',')
                .Append(_player.Motor.IsPerched ? 1 : 0).Append(',')
                .Append(_cc.height.ToString("F3", ci)).Append(',')
                .Append(_cc.center.y.ToString("F3", ci)).Append(',')
                .Append(_player.transform.eulerAngles.y.ToString("F1", ci)).Append(',')
                .Append(bone >= 0 ? BoneNames[bone] : "-").Append(',')
                .Append(pop.ToString("F0", ci)).Append(',')
                .Append(popLocal.ToString("F0", ci)).Append(',')
                .Append(_bones[0] != null ? _bones[0].localPosition.y.ToString("F3", ci) : "").Append(',')
                .Append(_animator.GetFloat(PlayerAnimatorBridge.Speed).ToString("F3", ci)).Append(',')
                .Append(_animator.GetFloat(PlayerAnimatorBridge.TurnRate).ToString("F3", ci)).Append(',')
                .Append(_animator.GetFloat(PlayerAnimatorBridge.LocoRate).ToString("F3", ci)).Append(',')
                .Append(new Vector2(_cc.velocity.x, _cc.velocity.z).magnitude.ToString("F3", ci)).Append(',')
                .Append((int)_cc.collisionFlags)
                .AppendLine();
        }

        private static Dictionary<int, string> _stateNames;

        private static string StateName(int hash)
        {
            if (_stateNames == null)
            {
                _stateNames = new Dictionary<int, string>();
                foreach (var f in typeof(PlayerAnimatorBridge).GetFields(System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static))
                    if (f.FieldType == typeof(int) && f.Name.StartsWith("State")) _stateNames[(int)f.GetValue(null)] = f.Name.Substring(5);
            }
            return _stateNames.TryGetValue(hash, out string n) ? n : hash.ToString();
        }

        private void MeasureFootSlip(Transform foot, ref Vector3 prev, ref float total, ref int events)
        {
            if (foot == null) return;
            bool grounded = foot.position.y <= 0.05f;
            if (grounded)
            {
                float slip = new Vector3(foot.position.x - prev.x, 0f, foot.position.z - prev.z).magnitude;
                if (slip > 0.0001f) { total += slip; events++; }
            }
            prev = foot.position;
        }

        private void WriteReport()
        {
            float elapsed = Time.time - _startTime;
            var sb = new StringBuilder();
            sb.AppendLine("# Animasyon kalite ölçümü (G10)");
            sb.AppendLine();
            sb.AppendLine($"- Süre: {elapsed:F1} s");
            sb.AppendLine($"- Ayak kayması sol: {_footSlipLeft * 100f:F1} cm ({_footSlipEventsLeft} olay)");
            sb.AppendLine($"- Ayak kayması sağ: {_footSlipRight * 100f:F1} cm ({_footSlipEventsRight} olay)");
            sb.AppendLine($"- Max pop (dünya): {_maxPop:F0} deg/s ({_maxPopState})");
            sb.AppendLine($"- Max pop (köke göre yerel): {_maxPopLocal:F0} deg/s");
            sb.AppendLine($"- Pop olayı (>{PopThreshold:F0} deg/s): {_popCount}");
            sb.AppendLine($"- Max kapsül-gövde ayrışması: {_maxCapsuleSep * 100f:F1} cm");
            sb.AppendLine();
            sb.AppendLine($"## Pop olayları (>{PopThreshold:F0} deg/s, ilk {MaxPopEvents})");
            if (_popEvents.Count == 0) sb.AppendLine("(yok)");
            else foreach (var e in _popEvents) sb.AppendLine("- " + e);
            string dir = System.IO.Path.GetDirectoryName(_reportPath);
            if (!string.IsNullOrEmpty(dir)) System.IO.Directory.CreateDirectory(dir);
            System.IO.File.WriteAllText(_reportPath, sb.ToString());
            if (_framePath != null) System.IO.File.WriteAllText(_framePath, _frames.ToString());
            Debug.Log("[AnimQualityRecorder] Rapor yazıldı: " + _reportPath);
        }
    }
}
#else
using UnityEngine;

namespace Velum.Player
{
    public sealed class AnimQualityRecorder : MonoBehaviour { }
}
#endif
