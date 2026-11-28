using UnityEngine;
using Velum.Core;
using Velum.Interaction;

namespace Velum.World.Sentinels
{
    [RequireComponent(typeof(SentinelBrain))]
    public class TasaIsinlanan : MonoBehaviour
    {
        [Tooltip("Taş, gözcünün başlangıç noktasına bu mesafeden (m) yakına düşerse gözcü oraya ışınlanır.")]
        [SerializeField, Min(1f)] private float _alanYaricapi = 30f;
        [Tooltip("Gözcü taşın tam üstüne değil, bu kadar (m) yanına ışınlanır (taşın içine gömülmesin).")]
        [SerializeField, Min(0f)] private float _yanMesafe = 2f;
        [Tooltip("Oyuncu düşüş noktasına bu mesafeden (m) yakınsa ışınlanmaz, yürüyerek gelir (oyuncunun dibine doğmasın).")]
        [SerializeField, Min(0f)] private float _oyuncuKoruma = 3f;
        [Tooltip("Atılan taşlar (ThrowableStone) da sayılsın mı. Kapalıysa yalnız düşen taş (TriggeredMover).")]
        [SerializeField] private bool _atilanTaslar = true;

        private SentinelBrain _brain;

        private void Awake() => _brain = GetComponent<SentinelBrain>();

        private void OnEnable()
        {
            TriggeredMover.Landed += OnDustu;
            ThrowableStone.Landed += OnAtilanDustu;
        }

        private void OnDisable()
        {
            TriggeredMover.Landed -= OnDustu;
            ThrowableStone.Landed -= OnAtilanDustu;
        }

        private void OnAtilanDustu(Vector3 nokta, float hiz)
        {
            if (_atilanTaslar) OnDustu(nokta);
        }

        private void OnDustu(Vector3 nokta)
        {
            if (_brain == null || _brain.IsDead || !_brain.CanReceiveNews) return;
            Vector3 fark = nokta - _brain.StartPosition;
            fark.y = 0f;
            if (fark.sqrMagnitude > _alanYaricapi * _alanYaricapi) return;

            bool oyuncuYakin = false;
            if (PlayerLocator.Exists)
            {
                Vector3 p = PlayerLocator.Position - nokta;
                p.y = 0f;
                oyuncuYakin = p.sqrMagnitude < _oyuncuKoruma * _oyuncuKoruma;
            }

            if (!oyuncuYakin && _brain.Motor != null)
            {
                Vector3 yon = transform.position - nokta;
                yon.y = 0f;
                yon = yon.sqrMagnitude > 0.01f ? yon.normalized : Vector3.forward;
                Vector3 hedef = nokta + yon * _yanMesafe;
                float yaw = Mathf.Atan2(-yon.x, -yon.z) * Mathf.Rad2Deg;
                _brain.Motor.Warp(hedef, yaw);
            }

            _brain.OnSquadNews(nokta, false);
        }
    }
}
