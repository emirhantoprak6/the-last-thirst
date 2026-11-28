using System;
using System.Collections.Generic;
using UnityEngine;

namespace Velum.Audio
{
    public enum FootstepSurface { Toprak, Tas, Cakil, SuCamur, Ahsap, Buz }

    [Serializable]
    public class FootstepSurfaceEntry
    {
        [Tooltip("Zemin türü.")]
        public FootstepSurface surface = FootstepSurface.Toprak;
        [Tooltip("Adım klipleri (rastgele, aynı ardışık çalmaz).")]
        public AudioClip[] stepClips;
        [Tooltip("İniş klipleri.")]
        public AudioClip[] landClips;
        [Tooltip("Seviye (0–1).")]
        [Range(0f, 1f)] public float volume = 0.7f;
        [Tooltip("Pitch aralığı.")]
        public Vector2 pitchRange = new Vector2(0.95f, 1.05f);
    }

    [CreateAssetMenu(fileName = "FootstepSettings", menuName = "Velum/Ses/Ayak Sesi Ayarları")]
    public class FootstepSettings : ScriptableObject
    {
        [Tooltip("Zemin türü → klipler.")]
        public List<FootstepSurfaceEntry> surfaces = new List<FootstepSurfaceEntry>();

        [Tooltip("Yürüme hız eşiği (m/s).")]
        public float walkSpeed = 1.2f;
        [Tooltip("Koşu hız eşiği (m/s).")]
        public float runSpeed = 4.5f;

        [Tooltip("Yürüme seviyesi.")]
        [Range(0f, 1f)] public float walkVolume = 0.5f;
        [Tooltip("Koşu seviyesi.")]
        [Range(0f, 1f)] public float runVolume = 0.8f;
        [Tooltip("Çömelme seviyesi.")]
        [Range(0f, 1f)] public float crouchVolume = 0.3f;

        [Tooltip("İniş seviye çarpanı (düşüş hızına göre).")]
        [Range(0f, 2f)] public float landVolumeScale = 1f;

        [Tooltip("Sert iniş (toz + taş, INS03). Gerçek yüksekten düşünce çalar.")]
        public AudioClip hardLandClip;
        [Tooltip("Sert iniş sesi için gereken en az düşüş yüksekliği (metre).")]
        public float hardLandMinDrop = 4f;
        [Tooltip("İki sert iniş sesi arasındaki en kısa süre (saniye).")]
        public float hardLandCooldown = 1.5f;

        public FootstepSurfaceEntry Get(FootstepSurface s)
        {
            if (surfaces == null) return null;
            for (int i = 0; i < surfaces.Count; i++)
                if (surfaces[i] != null && surfaces[i].surface == s) return surfaces[i];
            return null;
        }
    }
}
