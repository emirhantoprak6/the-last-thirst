using UnityEngine;
using Velum.Interaction;

namespace Velum.Player
{
    public class PushState : PlayerState
    {
        public override MotionMode Motion => MotionMode.None;

        public override float HorizontalSpeed => _block != null ? _block.CurrentSpeed : 0f;

        public PushableBlock Block => _block;

        private const float StartFade = 0.2f;
        private const float StopFade = 0.2f;
        private const float SpeedDamp = 0.15f;

        private PushableBlock _block;
        private Vector3 _blockToPlayer;
        private Vector3 _alignFrom;
        private Quaternion _alignFromRot;
        private Quaternion _pushRot;
        private float _alignTimer;

        public void Begin(PushableBlock block)
        {
            _block = block;

            block.OnPushBegin(Controller.transform.position);
            Controller.ChangeState(this);
        }

        public override void Enter()
        {
            var tuning = Controller.Tuning;
            Vector3 dir = _block.PushDirection;

            float standDistance = Mathf.Max(tuning.pushStandDistance, Controller.Motor.Radius + 0.02f);
            Vector3 stand = _block.SurfacePoint - dir * standDistance;
            stand.y = Controller.transform.position.y;

            _blockToPlayer = stand - _block.transform.position;
            _alignFrom = Controller.transform.position;
            _alignFromRot = Controller.transform.rotation;
            _pushRot = Quaternion.LookRotation(dir, Vector3.up);
            _alignTimer = 0f;

            Controller.Motor.ResetVelocities();

            Controller.Motor.SetRootMotion(true);
            Controller.AnimBridge.SetSpeed(0f);
            Controller.AnimBridge.SetLocomotionRate(tuning.pushAnimRate);
            Controller.AnimBridge.CrossFade(PlayerAnimatorBridge.StatePushStart, StartFade);
        }

        public override void Tick()
        {
            var tuning = Controller.Tuning;
            Vector3 dir = _block.PushDirection;
            _alignTimer += Time.deltaTime;

            Vector3 target = _block.transform.position + _blockToPlayer;
            Vector3 current = Controller.transform.position;
            target.y = current.y;

            float t = tuning.pushAlignTime > 0.0001f ? Mathf.Clamp01(_alignTimer / tuning.pushAlignTime) : 1f;
            if (t < 1f)
            {
                Controller.Motor.Teleport(Vector3.Lerp(_alignFrom, target, t), Quaternion.Slerp(_alignFromRot, _pushRot, t));
                return;
            }

            Controller.Motor.MoveCollide(target - current + Vector3.up * (tuning.groundStickVelocity * Time.deltaTime));
            Controller.transform.rotation = _pushRot;

            Vector3 outward = -dir;
            float minClearance = tuning.pushBodyClearance;
            Transform head = Controller.AnimBridge.Head;
            Transform chest = Controller.AnimBridge.Chest;
            float headDist = head != null
                ? Vector3.Dot(SkullPoint(head, chest, tuning) - _block.SurfacePoint, outward)
                : 1f;
            float chestDist = chest != null
                ? Vector3.Dot(chest.position - _block.SurfacePoint, outward)
                : 1f;
            float minActual = Mathf.Min(headDist, chestDist);
            if (minActual < minClearance)
            {
                _blockToPlayer -= dir * (minClearance - minActual);
            }

            bool inPushLoop = Controller.AnimBridge.IsInState(PlayerAnimatorBridge.StatePush, out _);
            bool inPushStart = Controller.AnimBridge.IsInState(PlayerAnimatorBridge.StatePushStart, out _);
            bool holding = inPushLoop || inPushStart;
            UpdateHands(holding, tuning);

            float forward = Controller.Input.MoveInput.y;
            bool release = _block.IsSolved
                || !_block.AcceptsPusher
                || forward < tuning.pushReleaseDot
                || Controller.Input.ConsumeInteract(tuning.interactBufferTime);
            if (release)
            {
                Release();
                return;
            }

            bool pushing = inPushLoop && forward > tuning.pushEngageInput;
            Controller.AnimBridge.SetSpeed(pushing ? 1f : 0f, SpeedDamp);
            Controller.AnimBridge.SetLocomotionRate(tuning.pushAnimRate);

            float animSpeed = AnimForwardSpeed(dir);
            float nominalSpeed = Mathf.Max(0.2f, tuning.pushClipSpeed * tuning.pushAnimRate);
            float driveSpeed = animSpeed > 0.05f ? animSpeed : nominalSpeed;
            _block.Drive(pushing ? driveSpeed : 0f);
        }

        private static Vector3 SkullPoint(Transform head, Transform chest, PlayerTuning tuning)
        {
            if (chest == null) return head.position;
            Vector3 neckAxis = head.position - chest.position;
            float length = neckAxis.magnitude;
            return length > 0.0001f ? head.position + neckAxis * (tuning.pushHeadExtent / length) : head.position;
        }

        private float AnimForwardSpeed(Vector3 dir)
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return 0f;
            return Vector3.Dot(Controller.AnimBridge.Animator.deltaPosition, dir) / dt;
        }

        private void UpdateHands(bool holding, PlayerTuning tuning)
        {
            if (Controller.HandIK == null) return;
            if (!holding)
            {
                Controller.HandIK.Release();
                return;
            }
            Controller.HandIK.SetSurface(_block.SurfacePoint, -_block.PushDirection, tuning.pushPalmOffset);
        }

        private void Release()
        {
            bool walkAway = Controller.Input.MoveInput.y < Controller.Tuning.pushReleaseDot;
            Controller.AnimBridge.CrossFade(walkAway ? PlayerAnimatorBridge.StateIdle : PlayerAnimatorBridge.StatePushStop, StopFade);
            Controller.ChangeState(Controller.GroundedStateInstance);
            Controller.GroundedStateInstance.ClearMomentum();
        }

        public override void Exit()
        {
            if (_block != null) _block.Drive(0f);
            if (Controller.HandIK != null) Controller.HandIK.Release();
            Controller.AnimBridge.SetLocomotionRate(1f);
            Controller.Motor.SetRootMotion(false);
            _block = null;
        }
    }
}
