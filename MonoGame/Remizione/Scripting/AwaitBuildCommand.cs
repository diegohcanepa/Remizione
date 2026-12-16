using Adberration.Scripting;
using Engendro.Audio;

namespace Remizione.Scripting
{
    // AwaitBuildCommand
    // Syntax: {Actor}
    [ForceAwait]
    internal sealed class AwaitBuildCommand : AwaitableCommand
    {
        private Actor? actor;
        private MaterialProp? materialProp;
        private ConstructibleProp? target;

        // Constructor
        internal AwaitBuildCommand(Script script, string source, StatementBody body)
            : base(script, source, body, 1)
        {
            AssertEntity<Actor>(0);
        }

        #region Protected members

        // OnExecute
        protected override void OnExecute()
        {
            actor = AssertEntity<Actor>(0);
            if (actor == null || actor.HeldProp == null)
                return;

            materialProp = actor.HeldProp as MaterialProp;
            if (materialProp == null)
                return;

            target = Session.OutcomeTarget as ConstructibleProp;
            if (target == null)
                return;

            actor.ReleaseHeldProp();
        }

        // OnExecutionCompleted
        protected override void OnExecutionCompleted()
        {
            if (target != null && materialProp != null)
            {
                target.Build(materialProp);

                if (target.Built)
                    Sound.Play(SoundNames.BuiltNotification);
            }

            actor = null;
            materialProp = null;
            target = null;
        }

        #endregion

        // IsAwaiting
        public override bool IsAwaiting()
        {
            return actor != null && !actor.IsStanding;
        }
    }
}