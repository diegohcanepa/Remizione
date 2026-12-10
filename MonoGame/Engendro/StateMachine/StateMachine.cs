using Microsoft.Xna.Framework;
using System;
using System.Collections.Generic;

namespace Engendro
{
    /// <summary>
    /// StateMachine
    /// </summary>
    public class StateMachine<TOwner>
    {
        private bool isStarted;
        private readonly Dictionary<Type, State<TOwner>> states = [];

        // Constructor
        public StateMachine(TOwner owner, State<TOwner> initialState)
        {
            Owner = owner;
            InitializeAndAdd(initialState);
            CurrentState = initialState;
        }

        #region Private members

        // EnsureStarted
        private void EnsureStarted()
        {
            if (!isStarted)
                throw new InvalidOperationException("State machine not started.");
        }

        // InitializeAndAdd
        private void InitializeAndAdd(State<TOwner> state)
        {
            var type = state.GetType();
            if (!states.ContainsKey(type))
            {
                state.Initialize(this);
                states[type] = state;
            }
            else
            {
                throw new InvalidOperationException("Duplicated state.");
            }
        }

        // TransitionTo
        private void TransitionTo(Type nextStateType)
        {
            // Verificamos si existe, si no, explotamos (fail fast)
            if (states.TryGetValue(nextStateType, out var nextState))
            {
                CurrentState.Exit();
                CurrentState = nextState;
                CurrentState.Enter();
                OnStateChanged();
            }
            else
            {
                throw new InvalidOperationException($"State {nextStateType.Name} not registered.");
            }
        }

        #endregion

        #region Protected members

        // OnStateChanged
        protected virtual void OnStateChanged()
        {
        }

        #endregion

        // AddState
        public void AddState(State<TOwner> state)
        {
            InitializeAndAdd(state);
        }

        // ChangeState
        public void ChangeState<TNextState>()
            where TNextState : State<TOwner>
        {
            ChangeState(typeof(TNextState));
        }

        // ChangeState
        public void ChangeState(Type nextStateType)
        {
            EnsureStarted();

            if (CurrentState.GetType() == nextStateType)
                return;

            if (!CurrentState.CanExit(nextStateType))
                return;

            TransitionTo(nextStateType);
        }

        // CurrentState
        public State<TOwner> CurrentState { get; private set; }

        // FindOrCreateState
        public TState FindOrCreateState<TState>()
            where TState : State<TOwner>, new()
        {
            var type = typeof(TState);

            if (!states.TryGetValue(type, out var state))
            {
                state = new TState();
                InitializeAndAdd(state);
            }

            return (TState)state;
        }

        // FindState
        public TState? FindState<TState>() where TState : State<TOwner>
        {
            return FindState(typeof(TState)) as TState;
        }

        // FindState
        public State<TOwner>? FindState(Type stateType)
        {
            return states.TryGetValue(stateType, out var state) ? state : null;
        }

        // ForceState
        public void ForceState<TNextState>()
            where TNextState : State<TOwner>
        {
            ForceState(typeof(TNextState));
        }

        // ForceState
        public void ForceState(Type nextStateType)
        {
            EnsureStarted();
            TransitionTo(nextStateType);
        }

        // Owner
        public TOwner Owner { get; }

        // Start
        public void Start()
        {
            if (isStarted)
                return;

            isStarted = true;
            CurrentState.Enter();
            OnStateChanged();
        }

        // Update
        public void Update(GameTime gameTime)
        {
            CurrentState.Update(gameTime);
        }
    }
}