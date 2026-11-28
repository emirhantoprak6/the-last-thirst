using UnityEngine;
using UnityEngine.InputSystem;
using Velum.Core;

namespace Velum.Input
{
    public sealed class KumandaBaglantiKoruyucu : MonoBehaviour
    {
        private static KumandaBaglantiKoruyucu _ornek;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void StatikleriSifirla() => _ornek = null;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Kur()
        {
            if (_ornek != null) return;
            var go = new GameObject("[Velum] Kumanda Baglanti Koruyucu");
            DontDestroyOnLoad(go);
            _ornek = go.AddComponent<KumandaBaglantiKoruyucu>();
        }

        private void OnEnable() => InputSystem.onDeviceChange += AygitDegisti;
        private void OnDisable() => InputSystem.onDeviceChange -= AygitDegisti;

        private void AygitDegisti(InputDevice device, InputDeviceChange change)
        {
            if (!(device is Gamepad)) return;
            if (change != InputDeviceChange.Removed &&
                change != InputDeviceChange.Disconnected &&
                change != InputDeviceChange.Disabled) return;

            if (!VelumInput.GamepadAktif || GamePause.IsPaused) return;

            GamePause.Pause();
            Debug.Log("[KumandaBaglantiKoruyucu] Kol koptu: oyun duraklatıldı.");
        }

        private void OnApplicationFocus(bool odakta)
        {
            if (odakta || GamePause.IsPaused || !VelumInput.GamepadAktif) return;
            GamePause.Pause();
        }
    }
}
