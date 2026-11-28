using UnityEngine;
using Velum.Interaction;

namespace Velum.Player
{
    public class InteractState : PlayerState
    {
        public override MotionMode Motion => _rootMotion && !_aligning ? MotionMode.RootMotion : MotionMode.None;

        private const float EnterFade = 0.2f;
        private const float MaxDuration = 6f;
        private const float AlignMaxSpeed = 3f;

        private MechanismInteractable _mechanism;
        private ThrowableStone _stone;
        private int _stateHash;
        private float _contactTime;
        private bool _rootMotion;
        private bool _contactDone;

        private Vector3 _alignFrom;
        private Quaternion _alignFromRot;
        private Vector3 _alignTo;
        private Quaternion _alignToRot;
        private float _alignTimer;
        private float _alignDuration;
        private bool _aligning;
        private float _elapsed;

        public void Begin(MechanismInteractable mechanism)
        {
            _mechanism = mechanism;
            _stone = null;
            _contactTime = mechanism.ActivateNormalizedTime;
            _rootMotion = mechanism.Type == MechanismInteractable.Kind.Door;
            _stateHash = mechanism.Type == MechanismInteractable.Kind.Lever ? PlayerAnimatorBridge.StatePullLever
                : mechanism.Type == MechanismInteractable.Kind.Door ? PlayerAnimatorBridge.StateDoorPush
                : PlayerAnimatorBridge.StateButtonPush;

            Transform stand = mechanism.StandPoint;
            _alignTo = stand.position;
            _alignToRot = Quaternion.LookRotation(Vector3.ProjectOnPlane(stand.forward, Vector3.up), Vector3.up);
            Controller.AnimBridge.SetInteractHand(mechanism.RightHand);
            Controller.ChangeState(this);
        }

        public void BeginPickUp(ThrowableStone stone)
        {
            _mechanism = null;
            _stone = stone;
            _contactTime = stone.GrabNormalizedTime;
            _rootMotion = false;
            _stateHash = PlayerAnimatorBridge.StatePickUp;

            _alignTo = InteractionFinder.PickUpStand(stone.transform.position, Controller.transform.position, Controller.Tuning, out _alignToRot);
            Controller.ChangeState(this);
        }

        public override void Enter()
        {
            _alignFrom = Controller.transform.position;
            _alignFromRot = Controller.transform.rotation;
            _alignTo.y = _alignFrom.y;

            _alignDuration = Mathf.Max(Controller.Tuning.interactAlignTime, Vector3.Distance(_alignFrom, _alignTo) / AlignMaxSpeed);
            _alignTimer = 0f;
            _aligning = true;
            _contactDone = false;
            _elapsed = 0f;

            Controller.Motor.ResetVelocities();
            Controller.AnimBridge.SetSpeed(0f);
            Controller.AnimBridge.SetLean(0f);
            Controller.AnimBridge.SetTurnRate(0f);
            Controller.AnimBridge.CrossFade(PlayerAnimatorBridge.StateIdle, EnterFade);
        }

        public override void Tick()
        {
            var tuning = Controller.Tuning;
            float dt = Time.deltaTime;
            _elapsed += dt;

            if (_aligning)
            {
                _alignTimer += dt;
                float t = _alignDuration > 0.0001f ? Mathf.Clamp01(_alignTimer / _alignDuration) : 1f;
                Controller.Motor.Teleport(Vector3.Lerp(_alignFrom, _alignTo, t), Quaternion.Slerp(_alignFromRot, _alignToRot, t));
                if (t < 1f) return;

                _aligning = false;
                if (_rootMotion)
                {
                    Controller.Motor.SetCollisionEnabled(false);
                    Controller.Motor.SetRootMotion(true);
                }
                Controller.AnimBridge.CrossFade(_stateHash, EnterFade);
                return;
            }

            bool inState = Controller.AnimBridge.IsInState(_stateHash, out float normalized);
            if (inState && !_contactDone && normalized >= _contactTime)
            {
                _contactDone = true;
                Contact();
            }

            if ((inState && normalized >= tuning.interactExitNormalizedTime) || _elapsed > MaxDuration)
                Finish();
        }

        private void Contact()
        {
            if (_mechanism != null) _mechanism.Activate();
            if (_stone != null && Controller.AnimBridge.RightHand != null)
                Controller.ThrowStateInstance.Hold(_stone, Controller.AnimBridge.RightHand);
        }

        private void Finish()
        {
            if (!_contactDone) Contact();
            bool moving = Controller.Input.MoveInput.sqrMagnitude > 0.01f;
            Controller.AnimBridge.CrossFade(moving ? PlayerAnimatorBridge.StateLocomotion : PlayerAnimatorBridge.StateIdle, Controller.Tuning.actionExitFade);
            Controller.ChangeState(Controller.GroundedStateInstance);
            Controller.GroundedStateInstance.ClearMomentum(true);
        }

        public override void Exit()
        {
            if (_rootMotion)
            {
                Controller.Motor.SetRootMotion(false);
                Controller.Motor.SetCollisionEnabled(true);
            }
            _mechanism = null;
            _stone = null;
        }
    }
}
