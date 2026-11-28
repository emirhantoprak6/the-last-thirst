using UnityEngine;

namespace Velum.Level
{
    public enum SocketKind { Giris, Cikis, KapiGiris, KapiCikis }

    public sealed class ModuleSocket : MonoBehaviour
    {
        [SerializeField] private SocketKind _kind;
        [Tooltip("Geçit genişliği (m). Rota koridoru (Anayasa 6) en az 1.2 m ister.")]
        [SerializeField] private float _width = 3f;
        [Tooltip("Soketin üstündeki serbest yükseklik (m). Rota koridoru en az 2.2 m ister.")]
        [SerializeField] private float _clearHeight = 2.2f;

        public SocketKind Kind => _kind;
        public float Width => _width;
        public float ClearHeight => _clearHeight;
        public bool IsGate => _kind == SocketKind.KapiGiris || _kind == SocketKind.KapiCikis;

        public Quaternion FlatRotation => Quaternion.Euler(0f, transform.eulerAngles.y, 0f);

        public void Configure(SocketKind kind, float width, float clearHeight)
        {
            _kind = kind;
            _width = width;
            _clearHeight = clearHeight;
        }

        public static void SnapRoot(Transform root, ModuleSocket socket, Vector3 targetPosition, Quaternion targetRotation)
        {
            Quaternion rootRot = root.rotation;
            Quaternion inv = Quaternion.Inverse(rootRot);
            Vector3 relPos = inv * (socket.transform.position - root.position);
            Quaternion relRot = inv * socket.FlatRotation;

            Quaternion newRot = targetRotation * Quaternion.Inverse(relRot);
            root.SetPositionAndRotation(targetPosition - newRot * relPos, newRot);
        }

        public static ModuleSocket Find(Transform root, SocketKind kind)
        {
            ModuleSocket[] sockets = root.GetComponentsInChildren<ModuleSocket>(true);
            for (int i = 0; i < sockets.Length; i++)
                if (sockets[i]._kind == kind) return sockets[i];
            return null;
        }

#if UNITY_EDITOR
        private void OnDrawGizmos()
        {
            bool entry = _kind == SocketKind.Giris || _kind == SocketKind.KapiGiris;
            Gizmos.color = IsGate ? new Color(1f, 0.8f, 0.1f) : entry ? new Color(0.2f, 0.9f, 0.3f) : new Color(0.9f, 0.3f, 0.2f);
            Vector3 p = transform.position;
            Vector3 f = FlatRotation * Vector3.forward;
            Vector3 r = FlatRotation * Vector3.right;
            Gizmos.DrawLine(p - r * _width * 0.5f, p + r * _width * 0.5f);
            Gizmos.DrawLine(p, p + f * 1.5f);
            Gizmos.DrawLine(p + f * 1.5f, p + f * 1.1f + r * 0.3f);
            Gizmos.DrawLine(p + f * 1.5f, p + f * 1.1f - r * 0.3f);
            Gizmos.DrawWireCube(p + Vector3.up * _clearHeight * 0.5f, new Vector3(0.05f, _clearHeight, 0.05f));
        }
#endif
    }
}
