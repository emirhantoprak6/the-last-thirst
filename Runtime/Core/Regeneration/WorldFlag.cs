using UnityEngine;

namespace Velum.Core
{
    [CreateAssetMenu(fileName = "WF_", menuName = "Velum/World Flag")]
    public class WorldFlag : ScriptableObject
    {
        public enum FlagKind { Puzzle, Sluice, Dew, Shortcut, Crow, Story }

        [Tooltip("Kalıcı kimlik. Kayıt dosyası bunu yazar; değiştirilirse eski kayıtlar bu bayrağı tanımaz. 0 geçersiz.")]
        [SerializeField] private int _id;
        [Tooltip("Bayrağın türü (sayımlar ve rapor için).")]
        [SerializeField] private FlagKind _kind = FlagKind.Puzzle;

        public int Id => _id;
        public FlagKind Kind => _kind;

#if UNITY_EDITOR

        public void EditorInit(int id, FlagKind kind)
        {
            _id = id;
            _kind = kind;
        }
#endif
    }
}
