using Microsoft.Xna.Framework;

namespace Adberration.Scripting
{
    // AwaitEnterRoomCommand
    // Syntax: {Room} {#at:Vector2}
    [ForceAwait]
    internal sealed class AwaitEnterRoomCommand : AwaitableCommand
    {
        private Room? room;

        // Constructor
        internal AwaitEnterRoomCommand(Script script, string source, StatementBody body)
            : base(script, source, body, 1, AtArg)
        {
            AssertEntity<Room>(0);
            Parser.ParseVector2Argument(this, AtArg);
        }

        // OnExecute
        protected override void OnExecute()
        {
            room = AssertEntity<Room>(0);
            room ??= Session.StartingRoom;
            Vector2? position = HasArg(AtArg) ? Parser.ParseVector2Argument(this, AtArg, Vector2.Zero) : null;

            if (room != null && !Session.EnterRoom(room, position))
                room = null;
        }

        // OnExecutionCompleted
        protected override void OnExecutionCompleted()
        {
            base.OnExecutionCompleted();
            room = null;
        }

        // IsAwaiting
        public override bool IsAwaiting()
        {
            return room != null && room != Session.PreviousRoom && Session.IsEnteringRoom(room);
        }
    }
}
