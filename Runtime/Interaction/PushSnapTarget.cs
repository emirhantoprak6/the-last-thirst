using UnityEngine;
using UnityEngine.Events;

namespace Velum.Interaction
{
    public class PushSnapTarget : MonoBehaviour
    {
        [Tooltip("Blok yerine oturduğunda çağrılır (ses, kamera impulse, geçit açılması vb.).")]
        [SerializeField] private UnityEvent _onSnapped = new UnityEvent();

        public UnityEvent OnSnapped => _onSnapped;

        public void NotifySnapped() => _onSnapped.Invoke();

#if UNITY_EDITOR
        private void OnDrawGizmos()
        {
            Gizmos.color = new Color(0.9f, 0.7f, 0.3f, 0.8f);
            Gizmos.DrawWireSphere(transform.position, 0.25f);
        }
#endif
    }
}
