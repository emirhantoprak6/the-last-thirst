using System;
using UnityEngine;
using UnityEngine.InputSystem;
using Velum.Player;

namespace Velum.Core
{
    public static class GamePause
    {
        public static bool IsPaused { get; private set; }

        public static bool Kilitli { get; private set; }

        private static bool _arkaPlanEski;

        public static void KilitAc()
        {
            if (!Kilitli) return;
            Kilitli = false;
            Application.runInBackground = _arkaPlanEski;
        }

        public static void Kilitle()
        {
            if (Kilitli) return;
            Kilitli = true;

            _arkaPlanEski = Application.runInBackground;
            Application.runInBackground = true;
            if (IsPaused) Resume();
        }

        public static float NormalTimeScale
        {
            get => _normalTimeScale;
            set
            {
                _normalTimeScale = Mathf.Clamp(value, 0.05f, 4f);
                if (!IsPaused) Time.timeScale = _normalTimeScale;
            }
        }

        public static event Action<bool> Changed;

        private static float _normalTimeScale = 1f;
        private static PlayerInput _playerInput;
        internal static bool _waitThrowRelease;

        public static void Pause()
        {
            if (IsPaused || Kilitli) return;
            IsPaused = true;
            Time.timeScale = 0f;
            AudioListener.pause = true;

            PlayerInput input = ResolvePlayerInput();
            if (input != null) input.DeactivateInput();
            Changed?.Invoke(true);
        }

        public static void Resume()
        {
            if (!IsPaused) return;
            IsPaused = false;

            Time.timeScale = _normalTimeScale;
            AudioListener.pause = false;
            PlayerInput input = ResolvePlayerInput();
            if (input != null)
            {
                input.ActivateInput();
                var reader = input.GetComponent<PlayerInputReader>();
                if (reader != null)
                {
                    reader.ClearBufferedPresses();
                    reader.IgnoreThrowUntil = Time.unscaledTime + 0.3f;
                }
            }

            var mouse = UnityEngine.InputSystem.Mouse.current;
            var gamepad = UnityEngine.InputSystem.Gamepad.current;
            _waitThrowRelease = (mouse != null && mouse.leftButton.isPressed)
                                || (gamepad != null && gamepad.rightTrigger.isPressed);
            Changed?.Invoke(false);
        }

        private static PlayerInput ResolvePlayerInput()
        {
            if (_playerInput == null && PlayerLocator.Transform != null)
                PlayerLocator.Transform.TryGetComponent(out _playerInput);
            return _playerInput;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void SahneDinle()
        {
            UnityEngine.SceneManagement.SceneManager.sceneUnloaded -= SahneKapandi;
            UnityEngine.SceneManagement.SceneManager.sceneUnloaded += SahneKapandi;
        }

        private static void SahneKapandi(UnityEngine.SceneManagement.Scene _) => KilitAc();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            IsPaused = false;
            Kilitli = false;
            Changed = null;
            _normalTimeScale = 1f;
            _playerInput = null;
            _waitThrowRelease = false;
            AudioListener.pause = false;
        }
    }
}
