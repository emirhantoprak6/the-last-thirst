using UnityEngine;

namespace Velum.Player
{
    [DefaultExecutionOrder(-100)]
    [RequireComponent(typeof(Animator))]
    public class SpinePopLimiter : MonoBehaviour
    {
        private static readonly HumanBodyBones[] SpineChain =
        {
            HumanBodyBones.Spine, HumanBodyBones.Chest, HumanBodyBones.UpperChest
        };
        private static readonly HumanBodyBones[] HeadChain =
        {
            HumanBodyBones.Neck, HumanBodyBones.Head
        };

        [Tooltip("Spine/Chest/UpperChest için saniyedeki en yüksek dönüş hızı (°/s). Normal yürüme/koşu salınımı bunun çok altında kalır; sadece klip geçişindeki ani sıçramalar kırpılır. Düşürürsen gövde daha 'ağır', yükseltirsen daha serbest.")]
        [SerializeField] private float _maxSpineDegPerSec = 240f;

        [Tooltip("Neck/Head için saniyedeki en yüksek dönüş hızı (°/s). Baş doğal olarak gövdeden hızlı hareket eder.")]
        [SerializeField] private float _maxHeadDegPerSec = 360f;

        [Tooltip("Tek karede bu açıdan (°) büyük fark ışınlanma veya sinematik kesme sayılır; sınırlanmadan doğrudan kabul edilir.")]
        [SerializeField] private float _snapAngle = 75f;

        private Transform[] _bones;
        private float[] _limits;
        private Quaternion[] _last;
        private int _count;
        private bool _hasLast;

        private void Awake()
        {
            Animator animator = GetComponent<Animator>();
            int max = SpineChain.Length + HeadChain.Length;
            _bones = new Transform[max];
            _limits = new float[max];
            _last = new Quaternion[max];

            if (animator.avatar == null || !animator.isHuman)
            {
                Debug.LogWarning("[SpinePopLimiter] Humanoid avatar yok; bileşen devre dışı.", this);
                enabled = false;
                return;
            }

            AddChain(animator, SpineChain, _maxSpineDegPerSec);
            AddChain(animator, HeadChain, _maxHeadDegPerSec);
        }

        private void AddChain(Animator animator, HumanBodyBones[] chain, float limit)
        {
            for (int i = 0; i < chain.Length; i++)
            {
                Transform bone = animator.GetBoneTransform(chain[i]);
                if (bone == null) continue;
                _bones[_count] = bone;
                _limits[_count] = limit;
                _count++;
            }
        }

        private void OnEnable() => _hasLast = false;

        private void LateUpdate()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;

            for (int i = 0; i < _count; i++)
            {
                Quaternion animated = _bones[i].localRotation;
                if (!_hasLast || Quaternion.Angle(_last[i], animated) > _snapAngle)
                {
                    _last[i] = animated;
                    continue;
                }

                Quaternion limited = Quaternion.RotateTowards(_last[i], animated, _limits[i] * dt);
                _bones[i].localRotation = limited;
                _last[i] = limited;
            }
            _hasLast = true;
        }
    }
}
