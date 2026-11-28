using UnityEngine;

namespace Velum.Player
{
    [DefaultExecutionOrder(11000)]
    [RequireComponent(typeof(PlayerController))]
    public class ThrowLaunchRelay : MonoBehaviour
    {
        private PlayerController _controller;

        private void Awake() => _controller = GetComponent<PlayerController>();

        private void LateUpdate()
        {
            if (_controller == null || _controller.ThrowStateInstance == null) return;
            _controller.ThrowStateInstance.SyncHeldVisibility();
            _controller.ThrowStateInstance.FlushRelease();
        }
    }
}
