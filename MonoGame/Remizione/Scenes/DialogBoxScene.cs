using Engendro;
using Engendro.Audio;
using Engendro.Input;
using Microsoft.Xna.Framework;
using System;

namespace Remizione
{
    /// <summary>
    /// DialogBoxScene
    /// </summary>
    public sealed class DialogBoxScene : Scene
    {
        private readonly UIImageButton backButton = UIImageButton.CreateBackButton();
        private readonly TextSprite descriptionText;
        private readonly FloatTween opacityTween = new();
        private readonly TextSprite titleText;

        #region Constructor

        // Constructor
        public DialogBoxScene()
            : base()
        {
            this.PausePreviousScenes = true;

            backButton.Position = Screen.HUDArea.GetPoint(RectanglePoint.LeftTop);

            // Title text
            this.titleText = new(Fonts.Common)
            {
                Color = Colors.Palette.Text,
                PivotOrigin = RectanglePoint.Center,
                Position = Screen.Area.GetPoint(RectanglePoint.Center, 0, -30),
                Scale = ScaleInfo.Text.Giant,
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

        #region Protected members

        // OnActivate
        protected override void OnActivate()
        {
            base.OnActivate();
            MouseCursor.Icon = MouseCursorIcon.Cross;
            MouseCursor.Text = null;
            MouseCursor.CustomImage = null;
        }

        // OnDraw
        protected override void OnDraw(GameTime gameTime)
        {
            Game.SpriteBatch.Begin(Game.Camera);
            Game.Shapes.DrawRectangle(Screen.Area, Color.Black * opacityTween.CurrentValue);
            if (!opacityTween.IsRunning)
                backButton.Draw(gameTime);
            titleText.Draw(gameTime);
            descriptionText.Draw(gameTime);
            Game.SpriteBatch.End();
        }

        // OnHandleInput
        protected override HandleInputResult OnHandleInput(GameTime gameTime)
        {
            if (!descriptionText.Tweens.IsTweening)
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

        // OnLoadContent
        protected override void OnLoadContent()
        {
            base.OnLoadContent();
            titleText.Opacity = 0;
            descriptionText.Opacity = 0;
            opacityTween.Start(TweenStyle.CubicIn, 0, 1, 1000);
        }

        // OnUpdate
        protected override void OnUpdate(GameTime gameTime)
        {
            opacityTween.Update(gameTime);
            descriptionText.Update(gameTime);
            backButton.Update(gameTime);
            descriptionText.Opacity = opacityTween.CurrentValue;
            titleText.Opacity = opacityTween.CurrentValue;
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
