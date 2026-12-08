using Engendro.Input;

namespace Remizione
{
    /// <summary>
    /// InteractionContext
    /// </summary>
    public sealed class InteractionContext
    {
        private readonly MouseCursorAppearance mouseCursorAppearance;

        #region Constructor

        // Constructor
        public InteractionContext(GameSession session)
        {
            this.Session = session;
            this.mouseCursorAppearance = new(this);
        }

        #endregion

        #region Private members

        // ScanTarget
        private GameThing? ScanTarget()
        {
            if (Session.Room == null)
                return null;

            var mousePos = InputManager.DefaultPlayer.Mouse.WorldPosition(Session.Camera);

            for (int i = Session.Room.CulledThings.Count - 1; i >= 0; i--)
            {
                if (Session.Room.CulledThings[i] is GameThing target)
                {
                    if (target.CanInteract() && target.RuntimeHotspot.Contains(mousePos))
                    {
                        if (Session.CycleManager.CurrentCycle == Cycle.Dark)
                            return Session.Room.IsIlluminated(target) ? target : null;
                        else
                            return target;
                    }
                }
            }

            return null;
        }

        #endregion

        // ClearHandMode
        public void ClearHandMode()
        {
            HeldItem = null;
            InteractionMode = InteractionMode.Explore;
        }

        // HandMode
        public HandMode HandMode
        {
            get
            {
                if (Session.Player?.HeldProp != null)
                    return HandMode.Prop;

                if (HeldItem != null)
                    return HandMode.Item;

                if (InteractionMode == InteractionMode.Strike)
                    return HandMode.Unarmed;

                return HandMode.None;
            }
        }

        // HeldItem
        public Item? HeldItem
        {
            get;
            set
            {
                if (value != field)
                {
                    field = value;
                    if (field != null)
                        InteractionMode = InteractionMode.Explore;
                }
            }
        }

        // InteractionMode
        public InteractionMode InteractionMode
        {
            get;
            set
            {
                if (value != field)
                {
                    if (value == InteractionMode.Strike && (Session.Player?.HeldProp != null || Session.SoulMode))
                        return;

                    field = value;

                    if (field == InteractionMode.Strike)
                        HeldItem = null;
                }
            }
        }

        // Refresh
        public void Refresh()
        {
            Target = Session.IsGameplayActive ? ScanTarget() : null;

            if (Session.Player?.HeldProp != null)
                ClearHandMode();
            else if (HeldItem?.Amount == 0)
                HeldItem = null;

            mouseCursorAppearance.Refresh();
        }

        // Session
        public GameSession Session { get; }

        // Target
        public GameThing? Target { get; private set; }
    }
}