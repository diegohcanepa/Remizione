using Adberration.Scripting;

namespace Remizione.Scripting
{
    // CreateDialogCommand
    internal sealed class CreateDialogCommand : NonAwaitableCommand
    {
        // Constructor
        internal CreateDialogCommand(Script script, string source, StatementBody body)
            : base(script, source, body, 0)
        {
        }

        // OnExecute
        protected override void OnExecute()
        {
            Dialog.Instance = new();
        }
    }
}
