using Engendro;
using Engendro.Input;
using Microsoft.Xna.Framework;

namespace Remizione
{
    /// <summary>
    /// DialogBoxScene
    /// </summary>
    public sealed class DialogBoxScene : Scene
    {
        private readonly UIDialogBox box = new()
        {
            BorderColor = Colors.Palette.AmountTextDark,
            FillColor = Color.Black,
            TextColor = Colors.Palette.Text
        };

        #region Constructor

        // Constructor
        public DialogBoxScene()
            : base()
        {
            this.BackgroundColor = Color.Black;
            this.PausePreviousScenes = true;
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
            base.OnDraw(gameTime);

            Game.SpriteBatch.Begin(Game.Camera);
            box.Draw(gameTime);
            Game.SpriteBatch.End();
        }

        // OnHandleInput
        protected override HandleInputResult OnHandleInput(GameTime gameTime)
        {
            if (HandleMouseInput())
                return HandleInputResult.Handled;

            return base.OnHandleInput(gameTime);
        }

        #endregion

        // CanClose
        public bool CanClose { get; private set; }

        // Show
        public void Show(string text)
        {
            box.Text = text;
            CanClose = false;
        }
    }
}
