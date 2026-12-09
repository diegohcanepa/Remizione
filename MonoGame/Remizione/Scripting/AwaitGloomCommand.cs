using Adberration.Scripting;
using Engendro.Audio;

namespace Remizione.Scripting
{
    /// <summary>
    /// AwaitGloomCommand
    /// </summary>
    [ForceAwait]
    public sealed class AwaitGloomCommand : AwaitableCommand
    {
        // Constructor
        internal AwaitGloomCommand(Script script, string source, StatementBody body)
            : base(script, source, body, 0)
        {
        }

        #region Protected members

        // OnExecute
        protected override void OnExecute()
        {
            if (Session is GameSession session && session.CycleManager.CurrentCycle == Cycle.Light)
            {
                session.CycleManager.SpeedUp(40);
                Sound.Play(SoundNames.CycleDark);
            }
        }
        
        #endregion

        // IsAwaiting
        public override bool IsAwaiting()
        {
            return (Session as GameSession)?.CycleManager.CurrentCycle == Cycle.Light;
        }
    }
}
