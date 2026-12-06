using Engendro;
using Engendro.Audio;
using Engendro.Input;
using Microsoft.Xna.Framework;

namespace Remizione
{
    /// <summary>
    /// DialogBoxScene
    /// </summary>
    public sealed class DialogBoxScene : Scene
    {
        private readonly UIImageButton backButton = UIImageButton.CreateBackButton();
        private readonly TextSprite description;

        #region Constructor

        // Constructor
        public DialogBoxScene()
            : base()
        {
            this.BackgroundColor = Color.Black;
            this.IsOpaque = true;
            this.PausePreviousScenes = true;

            backButton.Position = Screen.HUDArea.GetPoint(RectanglePoint.LeftTop);

            // Text
            this.description = new(Fonts.Common)
            {
                Color = Colors.Palette.TextDark,
                MaximumWidth = 150,
                PivotOrigin = RectanglePoint.Center,
                Position = Screen.Center,
                Scale = ScaleInfo.Text.VeryLarge
            };
        }

        #endregion

        #region Private members

        // HandleMouseInput
        private bool HandleMouseInput()
        {
            if (InputManager.DefaultPlayer.LastInputMethod != InputMethod.Mouse)
                return false;

            if (InputManager.DefaultPlayer.Mouse.IsLeftButtonPressed() ||
                InputManager.DefaultPlayer.Mouse.IsRightButtonPressed())
            {
                CanClose = true;
                Game.SceneManager.Pop();
                return true;
            }

            return false;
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
            backButton.Draw(gameTime);
            description.Draw(gameTime);
            Game.SpriteBatch.End();
        }

        // OnHandleInput
        protected override HandleInputResult OnHandleInput(GameTime gameTime)
        {
            if (backButton.TestPressed() ||
                InputBindings.Back.IsPressed(PlayerIndex.One) ||
                InputManager.DefaultPlayer.Mouse.IsRightButtonPressed())
            {
                Game.SceneManager.Pop();
                Sound.Play(SoundNames.ButtonPress);
                return HandleInputResult.Handled;
            }

            return base.OnHandleInput(gameTime);
        }

        // OnUpdate
        protected override void OnUpdate(GameTime gameTime)
        {
            description.Update(gameTime);
            backButton.Update(gameTime);
        }

        #endregion

        // CanClose
        public bool CanClose { get; private set; }

        // Show
        public void Show(string text)
        {
            this.description.Text = text;
            CanClose = false;
        }
    }
}
