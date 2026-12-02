using Adberration.Scripting;

namespace Remizione.Scripting
{
    // AddDialogOptionCommand
    // Syntax: {Id:Integer} {"Text"} [#condition:FlagCondition] [#lid:Integer]
    internal sealed class AddDialogOptionCommand : LocalizableCommand
    {
        // Constructor
        internal AddDialogOptionCommand(Script script, string source, StatementBody body)
            : base(script, source, body, 2, ConditionArg, LocalizationIdArg)
        {
            Parser.ParseInt32(this, 0);
            Parser.ParseQuotedString(this, 1);
            Parser.ParseFlagConditionArgument(this, ConditionArg);
        }

        // GetTextEmitterName()
        protected override string GetTextEmitterName()
        {
            return "Player";
        }

        // OnExecute
        protected override void OnExecute()
        {
            var dialog = Dialog.Instance ?? throw new ScriptException(this, "No dialog has been created.");
            var id = Parser.ParseInt32(this, 0);
            var text = GetDisplayText();
            var condition = Parser.ParseFlagConditionArgument(this, ConditionArg);
            dialog.Insert(dialog.Count, id, text, condition);
        }

        // TextClauseIndex
        protected override int TextClauseIndex => 1;
    }
}
