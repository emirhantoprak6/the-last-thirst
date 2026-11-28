using UnityEngine;

namespace Velum.Player
{
    public enum MotionMode
    {
        GroundVelocity,

        Air,

        RootMotion,

        None
    }

    public enum BodyReactionProfile
    {
        None,
        Grounded,
        Airborne,
        Crouch,
        Slide,
        Glide
    }

    public abstract class PlayerState
    {
        protected PlayerController Controller { get; private set; }

        public abstract MotionMode Motion { get; }

        public virtual bool UsesGravity => true;

        public virtual Vector3 GroundVelocity => Vector3.zero;

        public virtual float HorizontalSpeed => 0f;

        public virtual BodyReactionProfile ReactionProfile => BodyReactionProfile.None;

        public void Init(PlayerController controller) => Controller = controller;

        public virtual void Enter() { }

        public virtual void Tick() { }

        public virtual void FixedTick() { }

        public virtual void Exit() { }
    }
}
