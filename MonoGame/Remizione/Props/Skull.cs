using Engendro;
using Engendro.Audio;
using Microsoft.Xna.Framework;
using System;

namespace Remizione
{
    /// <summary>
    /// Skull
    /// </summary>
    public sealed class Skull : Prop
    {
        private readonly FloatTween shakeTween = new();
        private bool isAboutToDie;

        // Constructor
        public Skull(GameSession session, string name)
            : base(session, name)
        {
            Atlas = Atlases.Props;
            DeathSound = Sound.Find(SoundNames.SkullBreak);
            IsStatic = false;
            Scale = new(Random.Shared.Next(.6f, .8f));
            ShadowSpotSize = 4;
        }

        #region Private members

        // ShakeAndDie
        private void ShakeAndDie()
        {
            isAboutToDie = true;
            shakeTween.Start(TweenStyle.Linear, X, X + .25f, 30, 4, Die);
            Tweens.XTween = shakeTween;
        }

        #endregion

        #region Protected members

        // OnLoad
        protected override void OnLoad()
        {
            base.OnLoad();
            if (DiceExpression.Dice10.Roll() <= 5)
                FlipHorizontally();
        }

        // OnUpdate
        protected override void OnUpdate(GameTime gameTime)
        {
            base.OnUpdate(gameTime);
            
            if (!Session.SoulMode && !isAboutToDie && Session.Player != null && BoundingBox.Contains(Session.Player.Position))
                ShakeAndDie();
        }

        #endregion
    }
}
