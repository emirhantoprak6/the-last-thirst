#if UNITY_EDITOR || DEVELOPMENT_BUILD
using UnityEngine;
using Velum.Core;
using Velum.Level;

namespace Velum.Player
{
    public sealed class AreaTimeTracker : MonoBehaviour
    {
        private const float AnketAraligi = 0.5f;

        private AreaStreamManager _yonetici;
        private string _mevcut;
        private float _sonrakiAnket;
        private bool _donusBasladi;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void AutoCreate()
        {
            if (FindFirstObjectByType<AreaTimeTracker>() != null) return;
            var go = new GameObject("AreaTimeTracker");
            DontDestroyOnLoad(go);
            go.AddComponent<AreaTimeTracker>();
        }

        private void OnEnable()
        {
            VelumEvents.RegrowthStarted += DonusGiris;
            VelumEvents.JourneyEnded += DonusCikis;
        }

        private void OnDisable()
        {
            VelumEvents.RegrowthStarted -= DonusGiris;
            VelumEvents.JourneyEnded -= DonusCikis;
        }

        private void Update()
        {
            if (Time.unscaledTime < _sonrakiAnket) return;
            _sonrakiAnket = Time.unscaledTime + AnketAraligi;
            if (_yonetici == null)
            {
                _yonetici = FindFirstObjectByType<AreaStreamManager>();
                if (_yonetici == null) return;
            }
            string id = _yonetici.CurrentAreaId;
            if (id == _mevcut) return;
            if (_mevcut != null) PlayerBlackBox.LogArea(_mevcut, false);
            if (id != null) PlayerBlackBox.LogArea(id, true);
            _mevcut = id;
        }

        private void DonusGiris()
        {
            if (_donusBasladi) return;
            _donusBasladi = true;
            PlayerBlackBox.LogArea("Donus", true);
        }

        private void DonusCikis()
        {
            if (!_donusBasladi) return;
            _donusBasladi = false;
            PlayerBlackBox.LogArea("Donus", false);
        }
    }
}
#endif
