using UnityEngine;

namespace Velum.Interaction
{
    public class StoneResupply : MonoBehaviour
    {
        [Tooltip("Yenilenecek taşlar. Boşsa sahnedeki tüm alınabilir taşlar.")]
        [SerializeField] private ThrowableStone[] _stones;
        [Tooltip("İlk yerinden bu kadar (m) uzaklaşmış taşlar geri döner; yerinde duranlara dokunulmaz.")]
        [SerializeField] private float _awayTolerance = 0.5f;

        public void Resupply()
        {
            if (_stones != null && _stones.Length > 0)
            {
                for (int i = 0; i < _stones.Length; i++) Return(_stones[i]);
                return;
            }

            var all = ThrowableStone.All;
            for (int i = 0; i < all.Count; i++) Return(all[i]);
        }

        private void Return(ThrowableStone stone)
        {
            if (stone == null || !stone.isActiveAndEnabled) return;
            if (stone.IsAwayFromHome(_awayTolerance)) stone.ReturnHome();
        }
    }
}
