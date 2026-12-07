using Engendro;
using Engendro.Audio;
using System;

namespace Remizione
{
    /// <summary>
    /// Skull
    /// </summary>
    public sealed class Skull : Prop
    {
        // Constructor
        public Skull(GameSession session, string name)
            : base(session, name)
        {
            Atlas = Atlases.Props;
            DeathSound = Sound.Find(SoundNames.SkullBreak);
            Hotspot = new("6,-1;6,6;-1,6;-1,-1");
            IsKickable = true;
            IsStatic = false;
            LabelKey = "Prop.Skull";
            Scale = new(Random.Shared.Next(.6f, .8f));
            ShadowSpotSize = 4;
            Verb = Verb.NoInteraction;
        }

        #region Protected members

        // OnLoad
        protected override void OnLoad()
        {
            base.OnLoad();
            if (DiceExpression.Dice10.Roll() <= 5)
                FlipHorizontally();
        }

        #endregion
    }
}
