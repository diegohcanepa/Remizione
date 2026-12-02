using Adberration.Scripting;

namespace Remizione
{
    /// <summary>
    /// DialogOption
    /// </summary>
    public sealed class DialogOption
    {
        private readonly FlagCondition? condition;

        // Constructor
        public DialogOption(Dialog dialog, int id, string text, FlagCondition? condition)
        {
            this.Dialog = dialog;
            this.Id = id;
            this.Text = text;
            this.condition = condition;
        }

        // Dialog
        public Dialog Dialog { get; }

        // Id
        public int Id { get; }

        // IsAvailable
        public bool IsAvailable => condition == null || condition.Evaluate();

        // Text
        public string Text { get; }
    }
}
