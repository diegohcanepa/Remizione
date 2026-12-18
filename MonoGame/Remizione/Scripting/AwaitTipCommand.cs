using Adberration.Scripting;

namespace Remizione.Scripting
{
    // AwaitTipCommand
    // Arguments: {Tip}
    [ForceAwait]
    internal sealed class AwaitTipCommand : AwaitableCommand
    {
        // Constructor
        public AwaitTipCommand(Script script, string source, StatementBody body)
            : base(script, source, body, 1)
        {
            Parser.ParseEnum<Tip>(this, 0);
        }

        #region Protected members

        // OnExecute
        protected override void OnExecute()
        {
            if (Session is GameSession session)
            {
                var tip = Parser.ParseEnum<Tip>(this, 0);
                session.ShowTip(tip);
            }
        }

        #endregion

        // IsAwaiting
        public override bool IsAwaiting()
        {
            return Game.SceneManager.CurrentScene is InfoScene;
        }
    }
}
