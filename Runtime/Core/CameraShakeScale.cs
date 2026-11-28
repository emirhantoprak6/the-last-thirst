using UnityEngine;

namespace Velum.Core
{
    public static class CameraShakeScale
    {
        private const string Key = "Velum.CameraShake";

        public static float Value
        {
            get => _value;
            set
            {
                _value = Mathf.Clamp01(value);
                PlayerPrefs.SetFloat(Key, _value);
                PlayerPrefs.Save();
            }
        }

        private static float _value = 1f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            _value = PlayerPrefs.GetFloat(Key, 1f);
        }
    }
}
