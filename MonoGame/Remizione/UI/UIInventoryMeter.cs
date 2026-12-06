using Engendro;
using Engendro.Audio;
using Microsoft.Xna.Framework;
using Remizione.UI;

namespace Remizione
{
    /// <summary>
    /// UIInventoryMeter
    /// </summary>
    public sealed class UIInventoryMeter : HUDComponent
    {
        #region Private fields

        private readonly UICapacity capacity;
        private readonly Sprite flyingIcon = new() { PivotOrigin = RectanglePoint.Center };
        private readonly Sprite icon;
        private readonly ItemContainer inventory;
        private int lastKnownCount = -1;
        private readonly FloatTween rotationTween = new();
        private readonly Vector2Tween scaleTween = new();

        #endregion

        #region Constructor

        // Constructor
        public UIInventoryMeter(ItemContainer inventory)
            : base(inventory.Session)
        {
            this.inventory = inventory;

            // Icon
            this.icon = new(Atlases.UI.Sack)
            {
                PivotOrigin = RectanglePoint.LeftBottom,
                Position = Screen.HUDArea.GetPoint(RectanglePoint.LeftBottom, 2, -2)
            };

            // Capacity
            this.capacity = new()
            {
                MaximumReachedColor = Colors.Palette.Red,
                PivotOrigin = RectanglePoint.LeftBottom,
                Position = icon.BoundingBox.GetPoint(RectanglePoint.RightBottom, 1, 0)
            };

            BoundingBox = icon.BoundingBox;
        }

        #endregion

        #region Protected members

        // OnDraw
        protected override void OnDraw(GameTime gameTime)
        {
            if (!Session.InventoryEnabled)
                return;

            Game.SpriteBatch.Begin(Game.Camera);
            flyingIcon.Draw(gameTime);
            icon.Draw(gameTime);
            capacity.Draw(gameTime);
            Game.SpriteBatch.End();
        }

        // OnUpdate
        protected override void OnUpdate(GameTime gameTime)
        {
            flyingIcon.Update(gameTime);
            icon.Update(gameTime);

            if (lastKnownCount != inventory.Count)
            {
                lastKnownCount = inventory.Count;
                capacity.CurrentAmount = inventory.Count;
                capacity.MaximumAmount = inventory.Capacity;
            }
        }

        #endregion

        // Animate
        public void Animate()
        {
            flyingIcon.RenderImage = null;

            rotationTween.Start(TweenStyle.QuadraticInOut, 0, 15, 50, 6);
            scaleTween.Start(TweenStyle.QuadraticInOut, Vector2.One, Vector2.One * 1.3f, 150, 2);

            icon.Tweens.RotationTween = rotationTween;
            icon.Tweens.ScaleTween = scaleTween;

            Sound.Play(SoundNames.ItemAdd);
        }

        // AnimateAddItem
        public void AnimateAddItem(Item item, Vector2 hudPos)
        {
            if (item.Definition.Image is not AtlasImage image)
                return;

            Sound.Play(SoundNames.MoveToSack);

            flyingIcon.RenderImage = image;
            flyingIcon.Position = hudPos;
            flyingIcon.Scale = ScaleInfo.UIElement.Large;
            flyingIcon.Tweens.PositionTween = Vector2Tween.Create(TweenStyle.CubicInOut, flyingIcon.Position, icon.BoundingBox.Center, 1400);
            flyingIcon.Tweens.ScaleTween = Vector2Tween.Create(TweenStyle.CubicInOut, flyingIcon.Scale, ScaleInfo.UIElement.Large, 600, 2, Animate);
        }
    }
}