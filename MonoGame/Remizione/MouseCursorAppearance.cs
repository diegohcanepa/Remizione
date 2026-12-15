using Engendro;
using Remizione.Scripting;

namespace Remizione
{
    /// <summary>
    /// MouseCursorAppearance
    /// </summary>
    internal sealed class MouseCursorAppearance(InteractionContext context)
    {
        private HandMode lastKnownHandMode;
        private Item? lastKnownHeldItem;
        private GameThing? lastKnownTarget;
        private Verb? lastKnownVerb;

        #region Private members

        // DetermineIcon
        private MouseCursorIcon? DetermineIcon()
        {
            var target = context.Target;

            if (target != null && !target.CanInteract())
                return null;

            // Modal speech text active
            if (SpeechText.ModalInstance != null)
                return MouseCursorIcon.Talk;

            // Session is awaiting script
            if (context.Session.IsAwaiting)
            {
                if (context.Session.AwaitingScript?.CurrentStatement is SayCommand)
                    return MouseCursorIcon.Talk;

                if (EngendroGame.Instance.SceneManager.CurrentScene is DialogScene)
                    return MouseCursorIcon.Cross;

                if (context.Session.IsCurrentScene)
                    return MouseCursorIcon.Wait;

                return null;
            }

            switch (context.HandMode)
            {
                case HandMode.Prop:
                    if (target != null)
                    {
                        if (target.IsPlayer)
                            return MouseCursorIcon.Cross;

                        else if (context.Session.Player?.CanBuild(target) == true)
                            return MouseCursorIcon.Build;

                        else
                            return MouseCursorIcon.Disabled;
                    }
                    break;

                case HandMode.Item:
                    if (target == null || !Utils.IsGoToVerb(target.Verb))
                        return null;
                    break;

                case HandMode.Unarmed:
                    if (target is not Orb)
                    {
                        if (target == null)
                            return MouseCursorIcon.TargetOff;
                        else
                            return target.CanBeHit() ? MouseCursorIcon.TargetOn : MouseCursorIcon.TargetDisabled;
                    }
                    break;

                case HandMode.None:
                    break;
            }

            if (target != null)
            {
                if (target.Verb == Verb.PickUp && target.ItemReward != null)
                    return MouseCursorIcon.Sack;

                return MapVerbToIcon(target.Verb);
            }

            return MouseCursorIcon.Cross;
        }

        // MapVerbToIcon
        private static MouseCursorIcon MapVerbToIcon(Verb verb)
        {
            return verb switch
            {
                Verb.Attack => MouseCursorIcon.TargetOn,
                Verb.Build => MouseCursorIcon.Build,
                Verb.LookAt => MouseCursorIcon.Eye,
                Verb.GoDown => MouseCursorIcon.Down,
                Verb.GoLeft => MouseCursorIcon.Left,
                Verb.GoRight => MouseCursorIcon.Right,
                Verb.GoUp => MouseCursorIcon.Up,
                Verb.Lift => MouseCursorIcon.Lift,
                Verb.PickUp => MouseCursorIcon.Sack,
                Verb.Talk => MouseCursorIcon.Talk,
                Verb.Use => MouseCursorIcon.Hand,
                Verb.None => MouseCursorIcon.Cross,
                Verb.NoInteraction => MouseCursorIcon.Disabled,
                _ => MouseCursorIcon.Cross
            };
        }

        // RefreshIcon
        private void RefreshIcon()
        {
            var player = context.Session.Player;
            var target = context.Target;
            var isItemMode = context.HandMode == HandMode.Item;

            // 1. Player is dead
            if (player?.IsDead == true)
            {
                MouseCursor.Icon = MouseCursorIcon.Wait;
                return;
            }

            // 2. Held item
            MouseCursor.CustomImage = isItemMode ? context.HeldItem?.Definition.Image : null;

            // 3. Highlight Color
            if (isItemMode && (target == null || !Utils.IsGoToVerb(target.Verb)))
            {
                MouseCursor.HightlightColor = target == null ? null : Colors.MouseCursor.Highlight;
            }
            else
            {
                MouseCursor.HightlightColor = null;
            }

            // 4. Determinar y aplicar el Icono
            var targetIcon = DetermineIcon();
            if (targetIcon.HasValue)
                MouseCursor.Icon = targetIcon.Value;
        }

        // SyncText
        private void SyncText()
        {
            var target = context.Target;

            MouseCursor.TextColor = Colors.MouseCursor.Tooltip;
            MouseCursor.SubTextColor = Colors.MouseCursor.SubText;

            switch (context.HandMode)
            {
                // Prop
                case HandMode.Prop:
                    if (target is ConstructibleProp cp)
                    {
                        MouseCursor.Text = cp.Label;
                        MouseCursor.SubText = cp.ProgressLabel;
                    }
                    else
                    {
                        MouseCursor.Text = null;
                        MouseCursor.SubText = null;
                    }
                    break;

                // Item
                case HandMode.Item:
                    var heldItem = context.HeldItem;
                    if (heldItem != null)
                    {
                        MouseCursor.Text = heldItem.Definition.Label;
                        MouseCursor.TextColor = heldItem.Definition.LabelColor;
                        MouseCursor.SubText = target?.Label;

                        if (MouseCursor.SubText != null)
                            MouseCursor.SubTextColor = Colors.Palette.Text;
                    }
                    else
                    {
                        MouseCursor.Text = null;
                        MouseCursor.SubText = null;
                    }
                    break;

                case HandMode.Unarmed:
                case HandMode.None:
                    if (target != null)
                    {
                        MouseCursor.Text = target.Label;
                        if (target.ItemRewardAmount > 1)
                            MouseCursor.Text += $" (x{target.ItemRewardAmount})";
                        else if (target is ConstructibleProp cp2)
                            MouseCursor.SubText = cp2.ProgressLabel;
                    }
                    else
                    {
                        MouseCursor.Text = null;
                        MouseCursor.SubText = null;
                    }
                    break;
            }
        }

        #endregion

        // Refresh
        internal void Refresh()
        {
            RefreshIcon();

            var handMode = context.HandMode;
            var target = context.Target;
            var heldItem = context.HeldItem;
            var verb = target?.Verb;

            if (handMode != lastKnownHandMode ||
                target != lastKnownTarget ||
                verb != lastKnownVerb ||
                heldItem != lastKnownHeldItem)
            {
                SyncText();
                lastKnownHandMode = handMode;
                lastKnownTarget = target;
                lastKnownHeldItem = heldItem;
                lastKnownVerb = verb;
            }

            MouseCursor.IsVisible = true;
            if (context.Session.Player?.IsExecutingAction == true)
                MouseCursor.IsVisible = false;
        }
    }
}