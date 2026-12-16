using Adberration;
using Engendro.Input;
using Microsoft.Xna.Framework;
using Remizione.InteractionCommands;
using System;

namespace Remizione
{
    /// <summary>
    /// InteractionData
    /// </summary>
    public sealed class InteractionData
    {
        #region Private fields

        private InteractionCommand? activeCommand;
        private readonly BuildCommand buildCommand = new();
        private readonly ExecuteActionCommand combatCommand = new();
        private readonly InteractionCommand[] commandChain;
        private readonly HoldCommand holdCommand = new();
        private readonly ItemCommand itemCommand = new();
        private readonly OutcomeCommand scriptCommand = new();
        private readonly UnarmedAttackCommand unarmedAttackCommand = new();

        #endregion

        // Constructor
        public InteractionData(GameSession session)
        {
            this.Session = session;
            this.commandChain = [unarmedAttackCommand, buildCommand, combatCommand, holdCommand, scriptCommand, itemCommand];
        }

        #region Private members

        // ApproachAndExecute
        private void ApproachAndExecute(Actor player, GameThing target)
        {
            var context = Session.InteractionContext;
            AttackRange range = GetCurrentAttackRange(context);
            Vector2 destination;

            // Solo si requiere cálculo especial de tiro a distancia (Medium / Long)
            if (range is AttackRange.Medium or AttackRange.Long)
            {
                var (minX, maxX) = range.GetHorzRange();

                var rangedDestination = target.GetRangedApproachPosition(
                    player,
                    maxX,
                    minX,
                    GameSettings.YTolerance
                );

                if (!rangedDestination.HasValue)
                {
                    player.FaceTo(target);
                    Clear();
                    return;
                }

                destination = rangedDestination.Value;
            }
            else
            {
                ApproachBehavior? behavior = this.IsAttack || context.HandMode == HandMode.Prop
                    ? ApproachBehavior.ClosestSide
                    : null;
                destination = target.GetApproachPosition(player, behavior);

                if (target.Room?.WalkArea != null && !target.Room.WalkArea.IsWalkableAt(destination))
                    destination = target.GetApproachPosition(player, ApproachBehavior.OppositeToClosestSide);
            }

            var fastMove = this.IsAttack || Vector2.Distance(player.Position, destination) > GameSettings.WalkThreshold;
            var moveToResult = destination == Vector2.Zero ? MoveToResult.NoPath : player.MoveTo(destination, fastMove);

            if (destination != Vector2.Zero && moveToResult == MoveToResult.NoPath)
            {
                player.FaceTo(target);
                Clear();
            }
            else if (moveToResult == MoveToResult.LessThan2px || destination == Vector2.Zero)
            {
                // Medir cuánto se desplazó el target desde que se inició la orden
                float targetDisplacement = Vector2.Distance(target.Position, this.TargetPosition);

                // Si es un ataque de contacto y el target se movió de su posición original
                if (this.IsAttack && range == AttackRange.None && targetDisplacement > 5f)
                {
                    player.FaceTo(target);
                    Clear();
                    return;
                }

                ExecutePending(player);
            }
        }

        // GetCurrentAttackRange
        private static AttackRange GetCurrentAttackRange(InteractionContext context)
        {
            return context.HandMode switch
            {
                HandMode.Item => context.HeldItem?.Definition.AttackRange ?? AttackRange.None,
                _ => AttackRange.None
            };
        }

        // IsInThrowZone
        private static bool IsInThrowZone(Actor player, GameThing target)
        {
            AttackRange range = GetCurrentAttackRange(player.Session.InteractionContext);

            if (range == AttackRange.None)
                return false;

            var (minX, maxX) = range.GetHorzRange();

            float deltaY = Math.Abs(player.Position.Y - target.Position.Y);
            float deltaX = Math.Abs(player.Position.X - target.Position.X);

            bool inYTolerance = deltaY <= GameSettings.YTolerance;
            bool inXRange = deltaX >= minX && deltaX <= maxX;

            if (!inYTolerance || !inXRange)
                return false;

            // Validación de línea de visión mediante tu método de Raycasting en el GameRoom
            return player.Room?.HasLineOfSight(player.Position, target.Position) == true;
        }

        // Prepare
        private void Prepare(Actor player, GameThing target, Verb verb)
        {
            Clear();

            var context = Session.InteractionContext;

            switch (context.HandMode)
            {
                case HandMode.Prop:
                    verb = player.CanBuild(target) ? Verb.Build : Verb.NoInteraction;
                    break;

                case HandMode.Item:
                    var heldItem = context.HeldItem;
                    if (heldItem != null && !Utils.IsGoToVerb(verb))
                    {
                        if (!target.CanBeHit() && heldItem.Definition.Category == ItemCategory.Weapon)
                            return;

                        if (player == target && !heldItem.Definition.AllowSelfAction)
                            return;
                    }
                    break;

                case HandMode.Unarmed:
                case HandMode.None:
                    break;
            }

            this.Target = target;
            this.TargetPosition = target.Position;
            this.Verb = verb;

            for (int i = 0; i < commandChain.Length; i++)
            {
                if (commandChain[i].CanExecute(this, player, target, Verb))
                {
                    activeCommand = commandChain[i];
                    break;
                }
            }
        }

        #endregion

        // Clear
        public void Clear()
        {
            Target = null;
            TargetPosition = Vector2.Zero;
            Verb = Verb.None;
            activeCommand = null;
        }

        // ExecutePending
        public void ExecutePending(Actor player)
        {
            if (player.IsDead || Target == null || activeCommand == null)
                return;

            if (Session.State != GameSessionState.Idle)
                return;

            activeCommand.Execute(this, player, Target, Verb);

            Clear();
        }

        // IsAttack
        public bool IsAttack => activeCommand == combatCommand || activeCommand == unarmedAttackCommand;

        // ProcessPrimaryAction
        public void ProcessPrimaryAction(Actor player)
        {
            if (player.IsDead)
                return;

            var context = Session.InteractionContext;

            // 1. Walk to (no target)
            if (context.Target == null || (context.Target is Actor actor && actor.HeldProp != null))
            {
                Clear();
                var destination = InputManager.DefaultPlayer.Mouse.WorldPosition(Session.Camera);
                var fastMove = Vector2.Distance(player.Position, destination) > GameSettings.WalkThreshold;
                player.MoveTo(destination, fastMove);
                MouseCursor.Click(true);
                return;
            }

            // 2. Prepare interaction
            Prepare(player, context.Target, context.Target.Verb);

            if (Target == null || activeCommand == null)
            {
                MouseCursor.InvalidClick();
                return;
            }

            // Identificar si la acción actual involucra un ataque a distancia o lanzamiento
            AttackRange currentRange = GetCurrentAttackRange(context);
            bool isRangedAction = currentRange is AttackRange.Medium or AttackRange.Long;

            // In-place action?
            bool isSelfTarget = Target == player || Target.IsPlayer;
            bool executeInPlace = (isSelfTarget && context.HandMode != HandMode.Prop) ||
                                  (isRangedAction && IsInThrowZone(player, Target));

            if (executeInPlace)
            {
                ExecutePending(player);
            }
            else
            {
                MouseCursor.Click();
                ApproachAndExecute(player, Target);
            }
        }

        // ProcessSecondaryAction
        public void ProcessSecondaryAction(Actor player)
        {
            if (player.IsDead)
                return;

            var context = Session.InteractionContext;

            Clear();

            switch (context.HandMode)
            {
                case HandMode.Prop:
                    player.ReleaseHeldProp();
                    break;

                case HandMode.Item:
                    player.StopMoving();
                    context.ClearHandMode();
                    MouseCursor.Click();
                    break;

                case HandMode.Unarmed:
                    context.ClearHandMode();
                    MouseCursor.Click();
                    break;

                case HandMode.None:
                    context.InteractionMode = InteractionMode.Strike;
                    MouseCursor.Click();
                    break;
            }
        }

        // Session
        public GameSession Session { get; }

        // Target
        public GameThing? Target { get; private set; }

        // TargetPosition
        public Vector2 TargetPosition { get; private set; }

        // Verb
        public Verb Verb { get; private set; }
    }
}