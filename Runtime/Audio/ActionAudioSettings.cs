using UnityEngine;

namespace Velum.Audio
{
    [CreateAssetMenu(fileName = "ActionAudioSettings", menuName = "Velum/Ses/Aksiyon Sesi Ayarları")]
    public class ActionAudioSettings : ScriptableObject
    {
        [Tooltip("Küre fırlatma vınlaması.")]
        public AudioClip orbCast;
        [Tooltip("Küre çarpma.")]
        public AudioClip orbImpact;
        [Tooltip("Duman dağılması.")]
        public AudioClip chaseBanished;
        [Tooltip("Menü tık.")]
        public AudioClip uiClick;
        [Tooltip("Menü hover.")]
        public AudioClip uiHover;
        [Tooltip("Fanus aç/kapa.")]
        public AudioClip lanternToggle;
        [Tooltip("Fanus açılış sesi.")]
        public AudioClip lanternOpen;
        [Tooltip("Fanus kapanış sesi.")]
        public AudioClip lanternClose;
        [Tooltip("İtme taşı sürtünme döngüsü.")]
        public AudioClip pushScrape;
        [Tooltip("Kol/etkileşim.")]
        public AudioClip interact;
        [Tooltip("Kapı aç/kapa.")]
        public AudioClip door;

        [Range(0f, 1f)] public float volume = 0.8f;
        public Vector2 pitchRange = new Vector2(0.95f, 1.05f);
    }
}
