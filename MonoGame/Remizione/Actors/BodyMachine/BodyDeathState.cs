using Microsoft.Xna.Framework;
using System;

namespace Remizione
{
    /// <summary>
    /// BodyDeathState
    /// </summary>
    public sealed class BodyDeathState : BodyAnimatedState
    {
        // Constructor
        public BodyDeathState()
            : base(AnimationNames.Death, false)
        {
        }

        // CanExit
        public override bool CanExit(Type nextStateType)
        {
            return false;
        }

        // Update
        public override void Update(GameTime gameTime)
        {
            base.Update(gameTime);

            if (!Owner.AnimationPlayer.IsPlaying)
            {
                if (Owner.IsPlayer)
                    Owner.Session.AwaitRoutine(RoutineNames.DeathByHealth);
                else
                    Machine.ChangeState<BodyStandState>();
            }
        }
    }
}
