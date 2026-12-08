using Engendro;
using Engendro.Audio;
using Microsoft.Xna.Framework;
using System;

namespace Remizione
{
    /// <summary>
    /// InfoScene
    /// </summary>
    public sealed class InfoScene : Scene
    {
        private readonly UIImageButton backButton = UIImageButton.CreateBackButton();
        private readonly TextSprite descriptionText;
        private readonly FloatTween opacityTween = new();
        private readonly TextSprite titleText;
        private readonly Sprite transition = new(Atlases.UI.TransitionBackground) { PivotOrigin = RectanglePoint.LeftBottom };
        private bool transitionDone;

        #region Constructor

        // Constructor
        public InfoScene()
            : base()
        {
            this.PausePreviousScenes = true;

            backButton.Position = Screen.HUDArea.GetPoint(RectanglePoint.LeftTop);

            // Title text
            this.titleText = new(Fonts.Common)
            {
                Color = Colors.Palette.Text,
                PivotOrigin = RectanglePoint.Top,
                Position = Screen.Area.GetPoint(RectanglePoint.Top, 0, 30),
                Scale = ScaleInfo.Text.ExtraGiant,
                Text = "Text"
            };

            // Text
            this.descriptionText = new(Fonts.Common)
            {
                Color = Colors.Palette.TextDark,
                MaximumWidth = 150,
                PivotOrigin = RectanglePoint.Top,
                Position = titleText.BoundingBox.GetPoint(RectanglePoint.Bottom, 0, 1),
                Scale = ScaleInfo.Text.VeryLarge
            };
        }

        #endregion

        #region Private members

        // ShowCore
        private void ShowCore()
        {
            opacityTween.Start(TweenStyle.CubicIn, 0, 1, 1000, () => transitionDone = true);
        }

        #endregion

        #region Protected members

        // OnActivate
        protected override void OnActivate()
        {
            base.OnActivate();
            transitionDone = false;
            titleText.Opacity = 0;
            descriptionText.Opacity = 0;
            transition.Tweens.YTween = FloatTween.Create(TweenStyle.CubicIn, 0, 200, 1000, ShowCore);
            MouseCursor.Icon = MouseCursorIcon.Arrow;
            MouseCursor.Text = null;
            MouseCursor.CustomImage = null;
            Sound.Play(SoundNames.UIDialogBox);
        }

        // OnDraw
        protected override void OnDraw(GameTime gameTime)
        {
            Game.SpriteBatch.Begin(Game.Camera);
            transition.Draw(gameTime);
            if (transitionDone)
                backButton.Draw(gameTime);
            titleText.Draw(gameTime);
            descriptionText.Draw(gameTime);
            Game.SpriteBatch.End();
        }

        // OnHandleInput
        protected override HandleInputResult OnHandleInput(GameTime gameTime)
        {
            if (transitionDone)
            {
                if (backButton.TestPressed() || InputBindings.Back.IsPressed(PlayerIndex.One))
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
            opacityTween.Update(gameTime);
            descriptionText.Update(gameTime);
            backButton.Update(gameTime);
            descriptionText.Opacity = opacityTween.CurrentValue;
            titleText.Opacity = opacityTween.CurrentValue;
            transition.Update(gameTime);
        }

        #endregion

        // Show
        public void Show(string text)
        {
            var values = text.Split('|');

            titleText.Text = string.Empty;
            descriptionText.Text = string.Empty;

            // Empty
            if (values.Length == 0)
                return;

            // Decription only
            if (values.Length == 1)
            {
                titleText.Text = string.Empty;
                descriptionText.Text = text;
                return;
            }

            var doubleNewLine = Environment.NewLine + Environment.NewLine;
            titleText.Text = values[0];
            descriptionText.Text = string.Join(doubleNewLine, values[1..]);
        }
    }
}
