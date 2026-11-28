using UnityEngine;
using Velum.Cutscene;

namespace Velum.Audio
{
    [AddComponentMenu("Velum/Audio/Şelale Sesi")]
    public class SelaleSesi : MonoBehaviour
    {
        [Tooltip("Şelale döngü sesi (Sesi_Selale_Yeni). Bileşen bu kaynağı 2D'ye çevirir ve sesini kendi yönetir.")]
        [SerializeField] private AudioSource _kaynak;
        [Tooltip("Şelalenin kapladığı hacim (SELALENINYERİ kutusu). Mesafe bu kutunun en yakın noktasına ölçülür.")]
        [SerializeField] private BoxCollider _hacim;

        [Header("Mesafe")]
        [Tooltip("Kamera bu mesafeden (m) yakınsa ses tam seviyede.")]
        [SerializeField, Min(0f)] private float _tamSesMesafe = 25f;
        [Tooltip("Kamera bu mesafeden (m) uzaksa ses hiç duyulmaz.")]
        [SerializeField, Min(1f)] private float _duyulmaMesafe = 320f;
        [Tooltip("Sönme eğrisi. 1 = doğrusal, 2 = uzakta çabuk kısılır, yaklaşınca hızla kabarır.")]
        [SerializeField, Range(0.5f, 4f)] private float _egri = 2f;

        [Header("Seviye")]
        [Tooltip("Tam yakındaki ses seviyesi (0–1).")]
        [SerializeField, Range(0f, 1f)] private float _seviye = 0.9f;
        [Tooltip("Sesin sağ/sol kulağa yönlenme gücü (0 = ortada, 1 = tam yön).")]
        [SerializeField, Range(0f, 1f)] private float _yonGucu = 0.6f;
        [Tooltip("Kamera kesmelerinde sesin yeni seviyeye oturma süresi (sn).")]
        [SerializeField, Min(0.01f)] private float _oturmaSuresi = 0.5f;

        private Transform _kamera;
        private float _kazanc;

        private void Awake()
        {
            if (_hacim == null) _hacim = GetComponent<BoxCollider>();
            if (_kaynak == null) _kaynak = GetComponentInChildren<AudioSource>(true);
            if (_kaynak == null) { enabled = false; return; }
            _kaynak.spatialBlend = 0f;
            _kaynak.loop = true;
            _kaynak.playOnAwake = false;
            _kaynak.volume = 0f;
        }

        private void LateUpdate()
        {
            if (_kamera == null)
            {
                Camera ana = Camera.main;
                if (ana == null) return;
                _kamera = ana.transform;
            }

            Vector3 kp = _kamera.position;
            Vector3 yakin = _hacim != null ? _hacim.ClosestPoint(kp) : transform.position;
            Vector3 fark = yakin - kp;
            float mesafe = fark.magnitude;

            float hedef = 1f - Mathf.InverseLerp(_tamSesMesafe, _duyulmaMesafe, mesafe);
            hedef = Mathf.Pow(hedef, _egri);

            if (VideoCutscenePlayer.AnyPlaying) hedef = 0f;
            _kazanc = Mathf.MoveTowards(_kazanc, hedef, Time.unscaledDeltaTime / _oturmaSuresi);

            if (_kazanc > 0.001f)
            {
                if (!_kaynak.isPlaying && !AudioListener.pause) _kaynak.Play();
                _kaynak.volume = _seviye * _kazanc * AudioVolumes.Ambience * AudioVolumes.Master;
                float yan = mesafe > 0.5f ? Vector3.Dot(_kamera.right, fark / mesafe) : 0f;
                _kaynak.panStereo = yan * _yonGucu;
            }
            else if (_kaynak.isPlaying)
            {
                _kaynak.Stop();
            }
        }
    }
}
