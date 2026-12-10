using Microsoft.Xna.Framework;
using System;

namespace Engendro
{
    /// <summary>
    /// State
    /// </summary>
    public abstract class State<TOwner>
    {
        // Machine
        protected StateMachine<TOwner> Machine { get; private set; } = null!;

        // Owner
        public TOwner Owner => Machine.Owner;

        // CanExit
        public virtual bool CanExit(Type nextStateType)
        {
            return true;
        }

        // Enter
        public virtual void Enter()
        {
        }

        // Exit
        public virtual void Exit()
        {
        }

        // Initialize
        public void Initialize(StateMachine<TOwner> machine)
        {
            Machine = machine;
        }

        // Update
        public virtual void Update(GameTime gameTime)
        {
        }
    }
}