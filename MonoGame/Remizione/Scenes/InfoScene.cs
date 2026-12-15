using Engendro;
using Engendro.Audio;
using Engendro.Input;
using Microsoft.Xna.Framework;

namespace Remizione
{
    /// <summary>
    /// InfoScene
    /// </summary>
    public sealed class InfoScene : Scene
    {
        #region Private members

        private readonly FloatTween opacityTween = new();
        private float safeTimeWindow;
        private readonly TextSprite text;
        private bool transitionDone;
        private readonly Sprite transitionImage = new(Atlases.UI.TransitionBackground)
        {
            PivotOrigin = RectanglePoint.LeftBottom
        };

        #endregion

        #region Constructor

        // Constructor
        public InfoScene()
            : base()
        {
            // Text
            this.text = new(Fonts.Common)
            {
                Color = Colors.Palette.TextDark,
                MaximumWidth = 150,
                PivotOrigin = RectanglePoint.Top,
                Position = Screen.Area.GetPoint(RectanglePoint.Center, 0, -20),
                Scale = ScaleInfo.Text.ExtraLarge,
            };
        }

        #endregion

        #region Private members

        // ShowCore
        private void ShowCore()
        {
            transitionDone = true;
            safeTimeWindow = 2;
            opacityTween.Start(TweenStyle.CubicIn, 0, 1, 1000);
        }

        #endregion

        #region Protected members

        // OnActivate
        protected override void OnActivate()
        {
            base.OnActivate();
            transitionDone = false;
            text.Opacity = 0;
            transitionImage.Tweens.YTween = FloatTween.Create(TweenStyle.CubicIn, 0, 200, 1000, ShowCore);
            MouseCursor.Icon = MouseCursorIcon.Wait;
            MouseCursor.Text = null;
            MouseCursor.CustomImage = null;
            Sound.Play(SoundNames.UIDialogBox);
        }

        // OnDraw
        protected override void OnDraw(GameTime gameTime)
        {
            Game.SpriteBatch.Begin(Game.Camera);
            transitionImage.Draw(gameTime);
            text.Draw(gameTime);
            Game.SpriteBatch.End();
        }

        // OnHandleInput
        protected override HandleInputResult OnHandleInput(GameTime gameTime)
        {
            if (safeTimeWindow <= 0)
            {
                if (InputManager.DefaultPlayer.Mouse.IsLeftButtonPressed())
                {
                    Game.SceneManager.Pop();
                    Sound.Play(SoundNames.ButtonPress);
                    return HandleInputResult.Handled;
                }
            }

            return base.OnHandleInput(gameTime);
        }

        // OnUpdate
        protected override void OnUpdate(GameTime gameTime)
        {
            if (transitionDone && safeTimeWindow > 0)
            {
                safeTimeWindow -= (float)gameTime.ElapsedGameTime.TotalSeconds;
                if (safeTimeWindow <= 0)
                    MouseCursor.Icon = MouseCursorIcon.Talk;
            }

            opacityTween.Update(gameTime);
            text.Update(gameTime);
            text.Opacity = opacityTween.CurrentValue;
            transitionImage.Update(gameTime);
        }

        #endregion

        // Show
        public void Show(string text)
        {
            this.text.Text = text;
        }
    }
}
