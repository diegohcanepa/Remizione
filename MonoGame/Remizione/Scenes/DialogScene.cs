using Engendro;
using Engendro.Audio;
using Engendro.Input;
using Microsoft.Xna.Framework;

namespace Remizione
{
    /// <summary>
    /// DialogScene 
    /// </summary>
    public sealed class DialogScene : Scene
    {
        #region Private fields

        private readonly Sprite background = new(Atlases.UI.EchoBackground) { PivotOrigin = RectanglePoint.LeftBottom, Position = Screen.Area.GetPoint(RectanglePoint.LeftBottom) };
        private readonly Sprite bottomOrnament = new(Atlases.UI.GetImage("DialogOrnament")) { PivotOrigin = RectanglePoint.Top, Scale = ScaleInfo.UIElement.Small };
        private readonly Dialog dialog;
        private readonly UIContextMenu<int> menu;
        private readonly GameSession session;
        private readonly Sprite topOrnament = new(Atlases.UI.GetImage("DialogOrnament")) { PivotOrigin = RectanglePoint.Bottom, Scale = ScaleInfo.UIElement.Small, Effects = Microsoft.Xna.Framework.Graphics.SpriteEffects.FlipVertically };

        #endregion

        #region Constructor

        // Constructor
        public DialogScene(GameSession session, Dialog dialog)
        {
            this.session = session;
            this.dialog = dialog;

            this.menu = new UIContextMenu<int>(Fonts.CommonOutline)
            {
                Alignment = HorizontalAlignment.Center,
                OptionSpacing = 1.5f,
                OptionColor = Colors.Button.Text,
                OptionSelectedColor = Colors.Button.Hover,
                OptionTextScale = ScaleInfo.Text.VeryLarge,
                SelectInputBinding = InputBindings.SelectDialogOption
            };
        }

        #endregion

        #region Private members

        // HandleMouseInput
        private bool HandleMouseInput()
        {
            if (!dialog.PreventQuit && InputManager.DefaultPlayer.Mouse.IsRightButtonPressed())
            {
                session.DialogOptionId = -1;
                Game.SceneManager.Pop();
                return true;
            }

            if (menu.SelectedOption != null && InputManager.DefaultPlayer.Mouse.IsLeftButtonPressed())
            {
                session.DialogOptionId = menu.SelectedOption.Key;
                Game.SceneManager.Pop();
                return true;
            }

            return false;
        }

        // InvalidateOptions
        private void InvalidateOptions()
        {
            menu.Clear();

            dialog.Invalidate();

            foreach (var option in dialog.AvailableOptions)
            {
                var optionText = option.Text;
                var menuOption = menu.AddOption(option.Id, optionText);
                menuOption.IconOffset = new(0, -1);
            }

            Layout();
        }

        // Layout
        private void Layout()
        {
            menu.X = Screen.Area.Center.X;
            menu.Y = Screen.HUDArea.Bottom - menu.BoundingBox.Height - 12;
            bottomOrnament.Position = menu.BoundingBox.GetPoint(RectanglePoint.Bottom, 0, 2);
            topOrnament.X = bottomOrnament.X;
            topOrnament.Y = menu.BoundingBox.Top - 2;
        }

        #endregion

        #region Protected members

        // OnDraw
        protected override void OnDraw(GameTime gameTime)
        {
            Game.SpriteBatch.Begin(Game.Camera);
            background.Draw(gameTime);
            session.HUD.AshMeter.Draw(gameTime);
            topOrnament.Draw(gameTime);
            bottomOrnament.Draw(gameTime);
            Game.SpriteBatch.End();

            session.HUD.InventoryMeter.Draw(gameTime);

            menu.Draw(gameTime);
        }

        // OnHandleInput
        protected override HandleInputResult OnHandleInput(GameTime gameTime)
        {
            if (!dialog.PreventQuit && InputBindings.Back.IsPressed(PlayerIndex.One))
            {
                session.DialogOptionId = -1;
                Game.SceneManager.Pop();
                return HandleInputResult.Handled;
            }

            if (menu.HandleInput(gameTime) == HandleInputResult.Handled)
                return HandleInputResult.Handled;

            if (HandleMouseInput())
                return HandleInputResult.Handled;

            // Select
            else if (menu.SelectInputBinding != null && menu.SelectInputBinding.IsPressed(PlayerIndex.One))
            {
                Sound.Play(SoundNames.UISelect);
                return HandleInputResult.Handled;
            }

            return base.OnHandleInput(gameTime);
        }

        // OnLoadContent
        protected override void OnLoadContent()
        {
            base.OnLoadContent();
            MouseCursor.Icon = MouseCursorIcon.Arrow;
            MouseCursor.Text = null;
            MouseCursor.CustomImage = null;
            InvalidateOptions();
        }

        // OnUpdate
        protected override void OnUpdate(GameTime gameTime)
        {
            base.OnUpdate(gameTime);
            menu.Update(gameTime);
        }

        #endregion
    }
}
