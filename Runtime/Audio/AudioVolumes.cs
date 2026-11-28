using System;
using UnityEngine;

namespace Velum.Audio
{
    public static class AudioVolumes
    {
        public static float Master = 1f;
        public static float Music = 1f;
        public static float Ambience = 1f;
        public static float Sfx = 1f;

        public static event Action Changed;

        private const string KeyMaster = "Velum.Audio.Master";
        private const string KeyMusic = "Velum.Audio.Music";
        private const string KeyAmbience = "Velum.Audio.Ambience";
        private const string KeySfx = "Velum.Audio.Sfx";

        public static void Load()
        {
            Master = PlayerPrefs.GetFloat(KeyMaster, 1f);
            Music = PlayerPrefs.GetFloat(KeyMusic, 1f);
            Ambience = PlayerPrefs.GetFloat(KeyAmbience, 1f);
            Sfx = PlayerPrefs.GetFloat(KeySfx, 1f);
            Changed?.Invoke();
        }

        public static void Save()
        {
            PlayerPrefs.SetFloat(KeyMaster, Master);
            PlayerPrefs.SetFloat(KeyMusic, Music);
            PlayerPrefs.SetFloat(KeyAmbience, Ambience);
            PlayerPrefs.SetFloat(KeySfx, Sfx);
            PlayerPrefs.Save();
            Changed?.Invoke();
        }

        public static void SetMaster(float value) { Master = Mathf.Clamp01(value); Changed?.Invoke(); }
        public static void SetMusic(float value) { Music = Mathf.Clamp01(value); Changed?.Invoke(); }
        public static void SetAmbience(float value) { Ambience = Mathf.Clamp01(value); Changed?.Invoke(); }
        public static void SetSfx(float value) { Sfx = Mathf.Clamp01(value); Changed?.Invoke(); }
    }
}
