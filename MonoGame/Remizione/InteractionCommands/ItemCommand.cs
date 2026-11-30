namespace Remizione.InteractionCommands
{
    /// <summary>
    /// ItemCommand
    /// </summary>
    public sealed class ItemCommand : InteractionCommand
    {
        // CanExecute
        public override bool CanExecute(InteractionData data, Actor player, GameThing target, Verb verb)
        {
            var context = player.Session.InteractionContext;
            return context.HandMode == HandMode.Item &&
                   context.HeldItem is IAction action &&
                   action.ActionKind != ActionKind.Outcome;
        }

        // Execute
        public override void Execute(InteractionData data, Actor player, GameThing target, Verb verb)
        {
            var context = player.Session.InteractionContext;
            if (context.HandMode == HandMode.Item && context.HeldItem is Item heldItem)
            {
                if (heldItem.Definition.ActionKind == ActionKind.Projectile && player.Session.Room?.WalkArea == null)
                    return;

                player.ExecuteAction(heldItem, target);
            }
        }
    }
}