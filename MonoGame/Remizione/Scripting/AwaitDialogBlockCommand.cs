using Adberration.Scripting;
using Engendro.Audio;

namespace Remizione.Scripting
{
    /// <summary>
    /// AwaitDialogBlockCommand
    /// </summary>
    [ForceAwait]
    public sealed class AwaitDialogBlockCommand : AwaitableCommand
    {
        // Constructor
        internal AwaitDialogBlockCommand(Script script, string source, StatementBody body)
            : base(script, source, body, 0)
        {
        }

        #region Protected members

        // OnExecute
        protected override void OnExecute()
        {
            if (Session is not GameSession session || Dialog.Instance == null || Dialog.Instance.AvailableOptions.Count == 0)
                return;

            Sound.Play(SoundNames.UIMessageAlert);
            session.Overlays.ShowDialog(Dialog.Instance);
            Dialog.Instance = null;
        }

        protected override void OnExecutionCompleted()
        {
            base.OnExecutionCompleted();
        }

        #endregion

        // IsAwaiting
        public override bool IsAwaiting()
        {
            return Game.SceneManager.CurrentScene is DialogScene;
        }
    }
}
