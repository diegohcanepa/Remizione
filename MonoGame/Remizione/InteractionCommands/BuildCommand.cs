namespace Remizione.InteractionCommands
{
    /// <summary>
    /// BuildCommand
    /// </summary>
    public sealed class BuildCommand : InteractionCommand
    {
        // CanExecute
        public override bool CanExecute(InteractionData data, Actor player, GameThing target, Verb verb)
        {
            return player.CanBuild(target);
        }

        // Execute
        public override void Execute(InteractionData data, Actor player, GameThing target, Verb verb)
        {
            if (!CanExecute(data, player, target, verb))
                return;

            if (player.HeldProp is MaterialProp materialProp && target is ConstructibleProp { } cp)
            {
                /*
                player.ReleaseHeldProp();
                materialProp.Apply(cp);
                */

                var scriptOutcome = data.Session.ScriptLibrary.FindOutcomeOverload(target.DeclaredName, GameSettings.BuildSuffix);
                if (scriptOutcome != null)
                    data.Session.BeginOutcome(scriptOutcome, target);
            }
        }
    }
}