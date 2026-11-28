using System.Collections;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using Velum.Core;
using Velum.Player;

namespace Velum.Cutscene
{
    public class CS01Sinematik : MonoBehaviour
    {
        [Header("Parçalar")]
        [Tooltip("Önce oynayan video. Boşsa ya da klibi yoksa doğrudan kameralarla başlar.")]
        [SerializeField] private VideoCutscenePlayer _video;
        [Tooltip("Oyun başlayınca (ana menü kapanınca) kendiliğinden başlasın.")]
        [SerializeField] private bool _otomatikBasla = true;
        [Tooltip("Aynı oturumda yalnız bir kez oynasın.")]
        [SerializeField] private bool _birKezOynasin = true;
        [Tooltip("Oyuncu cutscene başında buraya ışınlanır (video sürerken oyun kamerası oturur). Boşsa yerinde.")]
        [SerializeField] private Transform _oyuncuBaslangic;
        [Tooltip("Kamera bölümü süresince gizlenecek nesneler (HUD).")]
        [SerializeField] private GameObject[] _gizle;

        [Header("Kameralar")]
        [Tooltip("Kamera 1: açıkken oyun kamerasının o anki görüntüsünü birebir kopyalar (konum, yön, FOV). Kapalıyken sahnedeki kendi konumu kullanılır.")]
        [SerializeField] private CinemachineCamera _kamera1;
        [SerializeField] private bool _kamera1OyunKamerasindanAl = true;
        [Tooltip("Kamera 2: karakterin yüzü. Konumu sahnede elle ayarla.")]
        [SerializeField] private CinemachineCamera _kamera2;
        [Tooltip("Kamera 3: oyun kamerasına dönen kamera (CutsceneKameraDonus ekli).")]
        [SerializeField] private CutsceneKameraDonus _kamera3;

        [Header("Süreler (sn)")]
        [Tooltip("Flaş tam beyazken beklenen süre; oyun kamerası bu sürede oturur ve Kamera 1 kopyalanır.")]
        [SerializeField, Min(0f)] private float _flasBekleme = 0.4f;
        [Tooltip("Flaşın sönme süresi.")]
        [SerializeField, Min(0.1f)] private float _flasSonme = 1.8f;
        [SerializeField] private Color _flasRenk = new Color(1f, 0.97f, 0.9f, 1f);
        [Tooltip("Kamera 1'de kalınan süre (flaşın sönme süresi dahil).")]
        [SerializeField, Min(0.5f)] private float _kamera1Sure = 4f;
        [Tooltip("Kamera 1 → 2 geçişi. 0 = sert kesme.")]
        [SerializeField, Min(0f)] private float _kamera2Gecis;
        [Tooltip("Kamera 2'de kalınan süre.")]
        [SerializeField, Min(0.5f)] private float _kamera2Sure = 4f;
        [Tooltip("Kamera 2 → 3 geçişi. 0 = sert kesme.")]
        [SerializeField, Min(0f)] private float _kamera3Gecis;
        [Tooltip("Kamera 1'de kameranın baktığı yöne ilerleme hızı (m/sn). 0 bırak: ilk kare birebir aynı kalsın.")]
        [SerializeField, Min(0f)] private float _kamera1Surunme;
        [Tooltip("Kamera 2'de kameranın baktığı yöne yavaş ilerleme hızı (m/sn).")]
        [SerializeField, Min(0f)] private float _kamera2Surunme = 0.04f;
        [Tooltip("Kamera bölümünü atlamak için Space / gamepad A bu kadar sn basılı tutulur. 0 = atlanamaz.")]
        [SerializeField, Min(0f)] private float _atlaSuresi = 1.2f;

        private static bool _oynadi;

        private CinemachineBrain _brain;
        private PlayerController _oyuncu;
        private InputAction _atla;
        private GameObject _flasTuval;
        private CanvasGroup _flas;
        private CinemachineBlendDefinition _eskiHarman;
        private Coroutine _akis;
        private bool _bekliyor;
        private bool _kameraBolumu;
        private float _atlaSayac;
        private bool _merkeziBildir;

        private void Awake()
        {
            _brain = FindFirstObjectByType<CinemachineBrain>();
            _oyuncu = FindFirstObjectByType<PlayerController>();
            _atla = new InputAction("CS01Atla", InputActionType.Button, "<Keyboard>/space");
            _atla.AddBinding("<Gamepad>/buttonSouth");
            FlasKur();
            KameralariKapat();
        }

        private void OnEnable()
        {
            _atla.Enable();
            if (_video != null) _video.Bitti += VideoBitti;
        }

        private void OnDisable()
        {
            _atla.Disable();
            if (_video != null) _video.Bitti -= VideoBitti;

            if (_merkeziBildir)
            {
                _merkeziBildir = false;
                CutsceneState.End();
            }
        }

        private void OnDestroy() => _atla.Dispose();

        private void Start() => _bekliyor = _otomatikBasla;

        private void Update()
        {
            if (_bekliyor && !GamePause.IsPaused)
            {
                _bekliyor = false;
                Baslat();
            }
        }

        public void Baslat()
        {
            if (_akis != null || _kameraBolumu) return;
            if (_birKezOynasin && _oynadi) return;
            _oynadi = true;
            _merkeziBildir = true;
            CutsceneState.Begin();

            if (_oyuncu != null)
            {
                if (_oyuncu.Orb != null) _oyuncu.Orb.CancelPalm();
                if (_oyuncu.Input != null) _oyuncu.Input.ClearBufferedPresses();
            }

            if (_oyuncu != null && _oyuncuBaslangic != null)
                _oyuncu.Respawn(_oyuncuBaslangic.position, _oyuncuBaslangic.rotation);

            if (_video != null && _video.HasClip)
            {
                _video.Play();
                if (_video.IsPlaying) return;
            }
            VideoBitti();
        }

        private void VideoBitti()
        {
            if (_akis != null || _kameraBolumu) return;
            _akis = StartCoroutine(KameraAkisi());
        }

        private IEnumerator KameraAkisi()
        {
            _kameraBolumu = true;
            _atlaSayac = 0f;
            if (_oyuncu != null) _oyuncu.ChangeState(_oyuncu.CinematicLockStateInstance);
            Gizle(true);
            _eskiHarman = _brain.DefaultBlend;

            _flasTuval.SetActive(true);
            _flas.alpha = 1f;
            yield return new WaitForSeconds(_flasBekleme);

            Harman(0f);
            if (_kamera1OyunKamerasindanAl) Kamera1iKopyala();
            Ac(_kamera1);

            float t = 0f;
            while (t < _flasSonme)
            {
                t += Time.deltaTime;
                float k = Mathf.Clamp01(t / _flasSonme);
                _flas.alpha = 1f - k * k * (3f - 2f * k);
                Surun(_kamera1, _kamera1Surunme);
                yield return null;
            }
            _flas.alpha = 0f;
            _flasTuval.SetActive(false);

            yield return Bekle(_kamera1Sure - _flasSonme, _kamera1, _kamera1Surunme);

            Harman(_kamera2Gecis);
            Ac(_kamera2);
            Kapat(_kamera1);
            yield return Bekle(_kamera2Sure, _kamera2, _kamera2Surunme);

            Harman(_kamera3Gecis);
            _kamera3.GetComponent<CinemachineCamera>().Priority = CutsceneKameraDonus.AcikOncelik;
            Kapat(_kamera2);
            bool bitti = false;
            _kamera3.Baslat(_brain, () => bitti = true);
            while (!bitti) yield return null;

            Bitir();
        }

        private IEnumerator Bekle(float sure, CinemachineCamera kamera, float hiz)
        {
            float t = 0f;
            while (t < sure)
            {
                t += Time.deltaTime;
                Surun(kamera, hiz);
                yield return null;
            }
        }

        private static void Surun(CinemachineCamera kamera, float hiz)
        {
            if (hiz <= 0f || kamera == null) return;
            kamera.transform.position += kamera.transform.forward * (hiz * Time.deltaTime);
        }

        private void Kamera1iKopyala()
        {
            var cam = _brain.OutputCamera;
            _kamera1.transform.SetPositionAndRotation(cam.transform.position, cam.transform.rotation);
            var lens = _kamera1.Lens;
            lens.FieldOfView = cam.fieldOfView;
            lens.NearClipPlane = cam.nearClipPlane;
            lens.FarClipPlane = cam.farClipPlane;
            _kamera1.Lens = lens;
        }

        private void Harman(float sure)
        {
            _brain.DefaultBlend = sure <= 0f
                ? new CinemachineBlendDefinition(CinemachineBlendDefinition.Styles.Cut, 0f)
                : new CinemachineBlendDefinition(CinemachineBlendDefinition.Styles.EaseInOut, sure);
        }

        private static void Ac(CinemachineCamera k) => k.Priority = CutsceneKameraDonus.AcikOncelik;
        private static void Kapat(CinemachineCamera k) => k.Priority = CutsceneKameraDonus.KapaliOncelik;

        private void KameralariKapat()
        {
            if (_kamera1 != null) Kapat(_kamera1);
            if (_kamera2 != null) Kapat(_kamera2);
            if (_kamera3 != null) _kamera3.GetComponent<CinemachineCamera>().Priority = CutsceneKameraDonus.KapaliOncelik;
        }

        private void Bitir()
        {
            if (_merkeziBildir)
            {
                _merkeziBildir = false;
                CutsceneState.End();
            }
            if (!_kameraBolumu) return;
            if (_akis != null) StopCoroutine(_akis);
            _akis = null;
            _kameraBolumu = false;

            if (_kamera3 != null && _kamera3.Calisiyor) _kamera3.Iptal(_brain, _eskiHarman);
            else _brain.DefaultBlend = _eskiHarman;
            KameralariKapat();
            _flasTuval.SetActive(false);
            Gizle(false);
            if (_oyuncu != null) _oyuncu.ChangeState(_oyuncu.GroundedStateInstance);
        }

        private void Gizle(bool gizle)
        {
            if (_gizle == null) return;
            for (int i = 0; i < _gizle.Length; i++)
                if (_gizle[i] != null) _gizle[i].SetActive(!gizle);
        }

        private void FlasKur()
        {
            _flasTuval = new GameObject("FlasTuval", typeof(Canvas), typeof(CanvasGroup));
            _flasTuval.transform.SetParent(transform, false);
            var canvas = _flasTuval.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 950;
            _flas = _flasTuval.GetComponent<CanvasGroup>();
            _flas.blocksRaycasts = false;
            _flas.interactable = false;

            var beyaz = new GameObject("Beyaz", typeof(RectTransform), typeof(Image));
            beyaz.transform.SetParent(_flasTuval.transform, false);
            var rt = beyaz.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            beyaz.GetComponent<Image>().color = _flasRenk;
            _flasTuval.SetActive(false);
        }
    }
}
