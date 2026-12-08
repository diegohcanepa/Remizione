using Adberration.Scripting;

namespace Remizione.Scripting
{
    // AwaitInfoSceneCommand
    // Arguments: {"Text"} [#lid:Integer] [#literal]
    [ForceAwait]
    internal sealed class AwaitInfoSceneCommand : LocalizableCommand
    {
        // Constructor
        public AwaitInfoSceneCommand(Script script, string source, StatementBody body)
            : base(script, source, body, 1, LiteralArg, LocalizationIdArg)
        {
            Parser.ParseQuotedString(this, 0);
        }

        #region Protected members

        // OnExecute
        protected override void OnExecute()
        {
            if (Session is GameSession session)
                session.Overlays.ShowInfo(GetDisplayText());
        }

        // TextClauseIndex
        protected override int TextClauseIndex => 0;

        #endregion

        // GetTextEmitterName
        protected override string GetTextEmitterName()
        {
            return "(InfoScene)";
        }

        // IsAwaiting
        public override bool IsAwaiting()
        {
            return Game.SceneManager.CurrentScene is InfoScene;
        }
    }
}
