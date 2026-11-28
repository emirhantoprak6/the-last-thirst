#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.Reflection;
using UnityEngine;
using Velum.Player;

namespace Velum.Player
{
    public sealed class AnimTestDriver : MonoBehaviour
    {
        [SerializeField] private PlayerController _player;
        [SerializeField] private PlayerInputReader _input;
        private float _t;
        private int _phase;
        private float _phaseStart;

        private void Awake()
        {
            if (_player == null) _player = GetComponent<PlayerController>();
            if (_input == null) _input = GetComponent<PlayerInputReader>();

            enabled = false;
        }

        public void Begin() => enabled = true;

        private void OnEnable() { _t = 0f; _phase = 0; _phaseStart = Time.time; }

        private void Update()
        {
            if (_input == null) return;
            float elapsed = Time.time - _phaseStart;
            switch (_phase)
            {
                case 0:
                    SetMove(Vector2.zero);
                    if (elapsed > 2f) Next();
                    break;
                case 1:
                    SetMove(new Vector2(0f, 0.5f));
                    if (elapsed > 3f) Next();
                    break;
                case 2:
                    SetMove(Vector2.zero);
                    if (elapsed > 2f) Next();
                    break;
                case 3:
                    SetMove(new Vector2(0f, 1f));
                    SetSprint(true);
                    if (elapsed > 3f) Next();
                    break;
                case 4:
                    SetMove(Vector2.zero);
                    SetSprint(false);
                    if (elapsed > 2f) Next();
                    break;
                case 5:
                    SetMove(new Vector2(1f, 0f));
                    if (elapsed > 1.5f) Next();
                    break;
                case 6:
                    SetMove(new Vector2(0f, -1f));
                    if (elapsed > 2f) Next();
                    break;
                case 7:
                    SetMove(new Vector2(0f, 0.5f));
                    TriggerJump();
                    if (elapsed > 2f) Next();
                    break;
                case 8:
                    SetMove(Vector2.zero);
                    TriggerCrouch();
                    if (elapsed > 2f) Next();
                    break;
                case 9:
                    SetMove(Vector2.zero);
                    enabled = false;
                    break;
            }
        }

        private void Next() { _phase++; _phaseStart = Time.time; }

        private void SetMove(Vector2 v)
        {
            var f = typeof(PlayerInputReader).GetField("<MoveInput>k__BackingField", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            if (f != null) f.SetValue(_input, v);
        }

        private void SetSprint(bool on)
        {
            var f = typeof(PlayerInputReader).GetField("_sprintMessage", BindingFlags.NonPublic | BindingFlags.Instance);
            f.SetValue(_input, on);
        }

        private void TriggerJump()
        {
            var f = typeof(PlayerInputReader).GetField("<LastJumpPressTime>k__BackingField", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            if (f != null) f.SetValue(_input, Time.time);
        }

        private void TriggerCrouch()
        {
            var f = typeof(PlayerInputReader).GetField("<LastCrouchPressTime>k__BackingField", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            if (f != null) f.SetValue(_input, Time.time);
        }
    }
}
#else
using UnityEngine;

namespace Velum.Player
{
    public sealed class AnimTestDriver : MonoBehaviour { }
}
#endif
