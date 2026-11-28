namespace Velum.Player
{
    public class CinematicLockState : PlayerState
    {
        public override MotionMode Motion => MotionMode.None;

        public override void Enter()
        {
            Controller.Motor.ResetVelocities();
            Controller.AnimBridge.SetSpeed(0f);
            Controller.AnimBridge.SetHasMoveInput(false);
        }
    }
}
