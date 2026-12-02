using Adberration.Scripting;

namespace Remizione.Scripting
{
    // CreateDialogCommand
    // Syntax: [#prevent-quit]
    internal sealed class CreateDialogCommand : NonAwaitableCommand
    {
        private const string preventQuitArg = "#prevent-quit";

        // Constructor
        internal CreateDialogCommand(Script script, string source, StatementBody body)
            : base(script, source, body, 0)
        {
        }

        // OnExecute
        protected override void OnExecute()
        {
            Dialog.Instance = new(HasArg(preventQuitArg));
        }
    }
}
