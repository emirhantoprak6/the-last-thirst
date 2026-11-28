using System;
using System.Collections;
using Unity.Cinemachine;
using UnityEngine;

namespace Velum.Cutscene
{
    [RequireComponent(typeof(CinemachineCamera))]
    public class CutsceneKameraDonus : MonoBehaviour
    {
        [Tooltip("Oyun kamerasına dönmeden önce bu kamerada kalınan süre (sn).")]
        [SerializeField, Min(0f)] private float _bekleme = 1.5f;
        [Tooltip("Bekleme süresince kameranın baktığı yöne doğru yavaş ilerleme hızı (m/sn). 0 = sabit.")]
        [SerializeField, Min(0f)] private float _surunme = 0.05f;
        [Tooltip("Oyun kamerasına dönüş süresi (sn). Büyük değer = daha ağır ve yavaş.")]
        [SerializeField, Min(0.5f)] private float _donusSuresi = 6f;
        [Tooltip("Dönüş eğrisi: yatay = geçen süre (0–1), dikey = harman (0–1). Başta ve sonda yatay kalması ağır hissi verir.")]
        [SerializeField] private AnimationCurve _egri = new AnimationCurve(
            new Keyframe(0f, 0f, 0f, 0.15f),
            new Keyframe(0.5f, 0.5f, 1.6f, 1.6f),
            new Keyframe(1f, 1f, 0.15f, 0f));

        public const int AcikOncelik = 1000;
        public const int KapaliOncelik = -1000;

        private CinemachineCamera _cam;
        private bool _calisiyor;

        public bool Calisiyor => _calisiyor;

        private void Awake() => _cam = GetComponent<CinemachineCamera>();

        public void Baslat(CinemachineBrain brain, Action bitti)
        {
            if (_calisiyor) return;
            StartCoroutine(Akis(brain, bitti));
        }

        private IEnumerator Akis(CinemachineBrain brain, Action bitti)
        {
            _calisiyor = true;
            float gecen = 0f;
            while (gecen < _bekleme)
            {
                gecen += Time.deltaTime;
                transform.position += transform.forward * (_surunme * Time.deltaTime);
                yield return null;
            }

            var eski = brain.DefaultBlend;
            var harman = new CinemachineBlendDefinition(CinemachineBlendDefinition.Styles.Custom, _donusSuresi);
            harman.CustomCurve = _egri;
            brain.DefaultBlend = harman;
            _cam.Priority = KapaliOncelik;

            yield return null;
            yield return null;
            while (brain.IsBlending) yield return null;

            brain.DefaultBlend = eski;
            _calisiyor = false;
            bitti?.Invoke();
        }

        public void Iptal(CinemachineBrain brain, CinemachineBlendDefinition eskiHarman)
        {
            StopAllCoroutines();
            _calisiyor = false;
            brain.DefaultBlend = eskiHarman;
            _cam.Priority = KapaliOncelik;
        }
    }
}
