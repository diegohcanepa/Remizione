using Adberration;
using Engendro;
using Microsoft.Xna.Framework;

namespace Remizione
{
    /// <summary>
    /// UIModeTip
    /// </summary>
    public sealed class UIModeTip : SessionGameObject<GameSession>
    {
        private readonly Sprite iconSprite;
        private readonly TextSprite textSprite;

        // Constructor
        public UIModeTip(GameSession session)
            : base(session)
        {
            iconSprite = new(Atlases.UI.MouseRightButtonIcon)
            {
                PivotOrigin = RectanglePoint.RightBottom,
                Position = Screen.HUDArea.GetPoint(RectanglePoint.RightBottom, -3, -3),
            };

            textSprite = new(Fonts.CommonOutline)
            {
                Color = Colors.Palette.Text,
                PivotOrigin = RectanglePoint.Right,
                Position = iconSprite.BoundingBox.GetPoint(RectanglePoint.Left, -2, 0),
                Scale = ScaleInfo.Text.VeryLarge,
                Text = Localization.GetValue(InteractionMode.Strike)
            };
        }

        #region Protected members

        // OnDraw
        protected override void OnDraw(GameTime gameTime)
        {
            if (Session.InteractionContext.InteractionMode == InteractionMode.Explore)
            {
                iconSprite.Draw(gameTime);
                textSprite.Draw(gameTime);
            }
        }

        #endregion
    }
}
