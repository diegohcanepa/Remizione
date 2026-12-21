using Engendro;
using Engendro.Audio;
using Microsoft.Xna.Framework;

namespace Remizione
{
    /// <summary>
    /// BodyExecuteActionState
    /// </summary>
    public sealed class BodyExecuteActionState : BodyAnimatedState
    {
        private bool animationFound;
        private bool eventDone;
        private static readonly string missText = TextRepository.GetValue("Misc.Miss");

        // Constructor
        public BodyExecuteActionState()
            : base(string.Empty, false)
        {
        }

        #region Private members

        // CanInflictDamage
        private bool CanInflictDamage(GameThing target)
        {
            if (target.CanBeHit() && Owner.AnimationPlayer.Frame?.IsTrigger == true)
            {
                if (Owner.IsInAttackLane(target))
                    return true;
            }

            return false;
        }

        // ResolveProjectileAction
        private void ResolveProjectileAction(IAction action)
        {
            if (Target != null && Owner.AnimationPlayer.Frame?.SpawnPoint is Vector2 spawnPoint && spawnPoint != Vector2.Zero)
            {
                var projectile = Owner.Session.ObjectPools.Projectiles.Get();
                var pos = Owner.GetAnchoredPosition(spawnPoint);
                projectile.Throw(Owner, pos, action, Target);
            }
        }

        // ResolveProximityAction
        private void ResolveProximityAction(IAction action)
        {
            if (Target != null && CanInflictDamage(Target))
            {
                if (action.MissChance.Roll())
                {
                    Owner.ShowFlyOff(missText, Colors.Palette.Text);
                }
                else
                {
                    EffectDescriptor.Apply(action.EffectDescriptors, Owner, Target, EffectContext.Attack);
                }

                //Owner.Session.InterruptAwaitingScript();
            }
        }

        // ResolveSelfAction
        private void ResolveSelfAction(IAction action)
        {
            EffectDescriptor.Apply(action.EffectDescriptors, Owner, null, EffectContext.Use);

            if (action.Spawn && Owner.Room is { } room)
            {
                var instance = Owner.Session.CreateThingClone<Prop>(action.Name);
                instance.Position = Owner.Position;
                room.Children.Spawn(instance);
            }
        }

        #endregion

        #region Protected members

        // GetAnimationName
        protected override string GetAnimationName()
        {
            return Action?.AnimationName ?? string.Empty;
        }

        #endregion

        // Action
        public IAction? Action { get; set; }

        // Enter
        public override void Enter()
        {
            base.Enter();

            Target?.StopMoving();

            /*
            if (Target is Actor targetActor && !targetActor.IsPlayer)
                targetActor.IsLockedByPlayer = true;
            */

            animationFound = Owner.ContainsAnimation(GetAnimationName());
            eventDone = !animationFound;

            if (Action?.SoundStart != null)
                Owner.PlaySound(Action.SoundStart);
        }

        // Exit
        public override void Exit()
        {
            base.Exit();
            Action = null;

            /*
            if (Target is Actor targetActor)
                targetActor.IsLockedByPlayer = false;
            */

            Target = null;
        }

        // Target
        public GameThing? Target { get; set; }

        // Update
        public override void Update(GameTime gameTime)
        {
            if (Action is IAction action && !eventDone && Owner.AnimationPlayer.Frame?.IsTrigger == true)
            {
                eventDone = true;

                if (action.SoundTrigger != null)
                    Owner.PlaySound(action.SoundTrigger);

                switch (action.ActionKind)
                {
                    // ProjectileAction
                    case ActionKind.Projectile:
                        ResolveProjectileAction(action);
                        break;

                    // ProximityAction
                    case ActionKind.Proximity:
                        ResolveProximityAction(action);
                        break;

                    // ScriptOutcome
                    case ActionKind.Outcome:
                        if (action.AllowSelfAction)
                            ResolveSelfAction(action);
                        break;

                    default:
                        break;
                }

                if (Target?.MaxHP > 0 && action.ApplyUsage(Owner) == ApplyUsageOutcome.Broken)
                {
                    if (action is Item item)
                    {
                        Owner.ShowFlyOff(Localization.GetValue(MessageKind.ItemBroken), Colors.Palette.Orange);
                        Sound.Play(SoundNames.ItemBreak);
                        Owner.Session.HUD.BottomMessage.ShowItem(item, Colors.Palette.Red);
                    }
                }

                return;
            }

            if (!animationFound || !Owner.AnimationPlayer.IsPlaying)
                Machine.ChangeState<BodyStandState>();
        }
    }
}