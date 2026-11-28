using UnityEngine;

namespace Velum.Player
{
    [RequireComponent(typeof(Animator))]
    public class PlayerAnimatorBridge : MonoBehaviour
    {
        public static readonly int MoveX          = Animator.StringToHash("MoveX");
        public static readonly int MoveY          = Animator.StringToHash("MoveY");
        public static readonly int Speed          = Animator.StringToHash("Speed");
        public static readonly int TurnAngle      = Animator.StringToHash("TurnAngle");
        public static readonly int IsGrounded     = Animator.StringToHash("IsGrounded");
        public static readonly int VerticalVelocity = Animator.StringToHash("VerticalVelocity");
        public static readonly int TimeInAir       = Animator.StringToHash("TimeInAir");
        public static readonly int JumpTrigger    = Animator.StringToHash("JumpTrigger");
        public static readonly int LandTrigger    = Animator.StringToHash("LandTrigger");
        public static readonly int LandHeight     = Animator.StringToHash("LandHeight");
        public static readonly int StopTrigger    = Animator.StringToHash("StopTrigger");
        public static readonly int PivotTrigger   = Animator.StringToHash("PivotTrigger");
        public static readonly int PivotDir       = Animator.StringToHash("PivotDir");
        public static readonly int LeadFoot       = Animator.StringToHash("LeadFoot");
        public static readonly int JumpFoot       = Animator.StringToHash("JumpFoot");
        public static readonly int RunJump        = Animator.StringToHash("RunJump");
        public static readonly int HasMoveInput   = Animator.StringToHash("HasMoveInput");
        public static readonly int LocoRate       = Animator.StringToHash("LocoRate");
        public static readonly int ActionRate     = Animator.StringToHash("ActionRate");
        public static readonly int HangPoseTime   = Animator.StringToHash("HangPoseTime");
        public static readonly int GlideBank      = Animator.StringToHash("GlideBank");
        public static readonly int Lean           = Animator.StringToHash("Lean");
        public static readonly int TurnRate       = Animator.StringToHash("TurnRate");
        public static readonly int IdleRate       = Animator.StringToHash("IdleRate");
        public static readonly int FidgetIndex    = Animator.StringToHash("FidgetIndex");
        public static readonly int FidgetTrigger  = Animator.StringToHash("FidgetTrigger");
        public static readonly int IsCrouched     = Animator.StringToHash("IsCrouched");
        public static readonly int SideStep       = Animator.StringToHash("SideStep");
        public static readonly int InteractHand   = Animator.StringToHash("InteractHand");

        public static readonly int StateIdle       = Animator.StringToHash("Idle");
        public static readonly int StateLocomotion = Animator.StringToHash("Locomotion");
        public static readonly int StateFall       = Animator.StringToHash("Fall");
        public static readonly int StateJump       = Animator.StringToHash("Jump");
        public static readonly int StateLandNormal = Animator.StringToHash("LandNormal");
        public static readonly int StateLandHard   = Animator.StringToHash("LandHard");
        public static readonly int StateRunLand    = Animator.StringToHash("RunLand");
        public static readonly int StateRunLand2Run = Animator.StringToHash("RunLand2Run");
        public static readonly int StateLandNormal2Walk = Animator.StringToHash("LandNormal2Walk");
        public static readonly int StateLedgeHang  = Animator.StringToHash("LedgeHang");
        public static readonly int StateClimbUp    = Animator.StringToHash("ClimbUp");
        public static readonly int StateGlide      = Animator.StringToHash("Glide");
        public static readonly int StatePush       = Animator.StringToHash("Push");
        public static readonly int StatePushStart  = Animator.StringToHash("PushStart");
        public static readonly int StatePushStop   = Animator.StringToHash("PushStop");
        public static readonly int StateFidget       = Animator.StringToHash("Fidget");
        public static readonly int StateTurn180      = Animator.StringToHash("Turn180");
        public static readonly int StateCrouchEnter  = Animator.StringToHash("CrouchEnter");
        public static readonly int StateCrouch       = Animator.StringToHash("Crouch");
        public static readonly int StateCrouchExit   = Animator.StringToHash("CrouchExit");
        public static readonly int StateNarrowPassage = Animator.StringToHash("NarrowPassage");
        public static readonly int StateLadder       = Animator.StringToHash("Ladder");
        public static readonly int StateButtonPush   = Animator.StringToHash("ButtonPush");
        public static readonly int StatePullLever    = Animator.StringToHash("PullLever");
        public static readonly int StateDoorPush     = Animator.StringToHash("DoorPush");
        public static readonly int StatePickUp       = Animator.StringToHash("PickUp");
        public static readonly int StateThrowStart   = Animator.StringToHash("ThrowStart");
        public static readonly int StateThrowAim     = Animator.StringToHash("ThrowAim");
        public static readonly int StateThrowFar     = Animator.StringToHash("ThrowFar");
        public static readonly int StateThrowSingle  = Animator.StringToHash("ThrowSingle");
        public static readonly int StateThrowCancel  = Animator.StringToHash("ThrowCancel");

        private Animator _animator;
        public Transform LeftFoot { get; private set; }
        public Transform RightFoot { get; private set; }

        public Animator Animator => _animator;
        public Transform LeftHand { get; private set; }
        public Transform RightHand { get; private set; }
        public Transform Head { get; private set; }
        public Transform Chest { get; private set; }
        public Transform Hips { get; private set; }

        private void Awake()
        {
            _animator = GetComponent<Animator>();
            if (_animator.isHuman)
            {
                LeftFoot = _animator.GetBoneTransform(HumanBodyBones.LeftFoot);
                RightFoot = _animator.GetBoneTransform(HumanBodyBones.RightFoot);
                LeftHand = _animator.GetBoneTransform(HumanBodyBones.LeftHand);
                RightHand = _animator.GetBoneTransform(HumanBodyBones.RightHand);
                Head = _animator.GetBoneTransform(HumanBodyBones.Head);
                Chest = _animator.GetBoneTransform(HumanBodyBones.Chest);
                Hips = _animator.GetBoneTransform(HumanBodyBones.Hips);
            }
        }

        public void SetMove(float x, float y)
        {
            _animator.SetFloat(MoveX, x);
            _animator.SetFloat(MoveY, y);
        }

        public void SetSpeed(float speed, float dampTime = 0f)
        {
            if (dampTime <= 0.001f)
                _animator.SetFloat(Speed, speed);
            else
                _animator.SetFloat(Speed, speed, dampTime, Time.deltaTime);
        }

        public void SetLocomotionRate(float rate)
            => _animator.SetFloat(LocoRate, rate);

        public void SetActionRate(float rate)
            => _animator.SetFloat(ActionRate, rate);

        public void SetTurnAngle(float angle)
            => _animator.SetFloat(TurnAngle, angle);

        public void SetGrounded(bool grounded)
            => _animator.SetBool(IsGrounded, grounded);

        public void SetVerticalVelocity(float v)
            => _animator.SetFloat(VerticalVelocity, v);

        public void SetTimeInAir(float t)
            => _animator.SetFloat(TimeInAir, t);

        public void SetHasMoveInput(bool hasInput)
            => _animator.SetBool(HasMoveInput, hasInput);

        public void SetGlideBank(float bank)
            => _animator.SetFloat(GlideBank, bank);

        public void SetHangPoseTime(float normalizedTime)
            => _animator.SetFloat(HangPoseTime, normalizedTime);

        public void SetLean(float lean)
            => _animator.SetFloat(Lean, lean);

        public void SetTurnRate(float rate)
            => _animator.SetFloat(TurnRate, rate);

        public void SetIdleRate(float rate)
            => _animator.SetFloat(IdleRate, rate);

        public void SetCrouched(bool crouched)
            => _animator.SetBool(IsCrouched, crouched);

        public void SetSideStep(float direction)
            => _animator.SetFloat(SideStep, direction);

        public void SetInteractHand(bool rightHand)
            => _animator.SetFloat(InteractHand, rightHand ? 1f : 0f);

        public void TriggerFidget(int index)
        {
            _animator.SetFloat(FidgetIndex, index);
            _animator.SetTrigger(FidgetTrigger);
        }

        public void TriggerJump()
        {
            UpdateLeadFoot();
            _animator.ResetTrigger(LandTrigger);
            _animator.SetFloat(JumpFoot, _animator.GetFloat(LeadFoot));
            _animator.SetBool(RunJump, true);
            _animator.SetTrigger(JumpTrigger);
        }

        public bool IsInAirClip()
        {
            int current = _animator.GetCurrentAnimatorStateInfo(0).shortNameHash;
            return current == StateJump || current == StateFall;
        }

        public void ClearLandTrigger() => _animator.ResetTrigger(LandTrigger);

        public void SetRunJump(bool runJump) => _animator.SetBool(RunJump, runJump);

        public void TriggerLand(float fallHeight)
        {
            _animator.SetFloat(LandHeight, fallHeight);
            _animator.SetTrigger(LandTrigger);
        }

        public void TriggerStop()
        {
            UpdateLeadFoot();
            _animator.SetTrigger(StopTrigger);
        }

        public void TriggerPivot(float direction)
        {
            _animator.SetFloat(PivotDir, direction);
            _animator.SetTrigger(PivotTrigger);
        }

        public void PlayTurn180(float direction, float fade)
        {
            _animator.SetFloat(PivotDir, direction);
            CrossFade(StateTurn180, fade);
        }

        public void CrossFade(int stateHash, float duration)
        {
            ResetTriggers();
            _animator.CrossFadeInFixedTime(stateHash, duration, 0);
        }

        public void PlayAt(int stateHash, float normalizedTime)
        {
            ResetTriggers();
            _animator.Play(stateHash, 0, normalizedTime);
        }

        public void CrossFadeAt(int stateHash, float fadeNormalized, float normalizedTime)
        {
            ResetTriggers();
            _animator.CrossFade(stateHash, fadeNormalized, 0, normalizedTime);
        }

        public bool IsInState(int stateHash, out float normalizedTime)
        {
            AnimatorStateInfo info = _animator.GetCurrentAnimatorStateInfo(0);
            normalizedTime = info.normalizedTime;
            return info.shortNameHash == stateHash && !_animator.IsInTransition(0);
        }

public void ResetToLocomotion()
{
    SetCrouched(false);
    SetSpeed(0f);
    SetTurnRate(0f);
    SetMove(0f, 0f);
    SetHasMoveInput(false);
    CrossFade(StateLocomotion, 0.15f);
}

public void ResetTriggers()
        {
            _animator.ResetTrigger(JumpTrigger);
            _animator.ResetTrigger(LandTrigger);
            _animator.ResetTrigger(StopTrigger);
            _animator.ResetTrigger(PivotTrigger);
            _animator.ResetTrigger(FidgetTrigger);
        }

        private void UpdateLeadFoot()
        {
            if (LeftFoot == null || RightFoot == null) return;
            _animator.SetFloat(LeadFoot, LeftFoot.position.y > RightFoot.position.y ? 0f : 1f);
        }
    }
}
