using Engendro;
using Engendro.Audio;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Remizione
{
    /// <summary>
    /// UIMessage
    /// </summary>
    public sealed class UIMessage : GameObject
    {
        private readonly Sprite bottomIcon = new() { PivotOrigin = RectanglePoint.Top };
        private readonly FloatTween bottomIconTween = FloatTween.Create(TweenStyle.ElasticOut, 0, 1, 400, -1);
        private readonly FloatTween fadeTween = new();
        private readonly Sprite leftIcon = new() { PivotOrigin = RectanglePoint.Right };
        private readonly TextSprite messageText;
        private readonly Vector2 scale = ScaleInfo.Text.VeryLarge;
        private readonly Vector2Tween scaleTween = new();
        private readonly Sprite topIcon = new() { PivotOrigin = RectanglePoint.Bottom };

        #region Constructor

        // Constructor
        public UIMessage(RectanglePoint pivotOrigin, Vector2 position)
        {
            this.messageText = new(Fonts.CommonOutline)
            {
                MaximumWidth = 150,
                PivotOrigin = pivotOrigin,
                Position = position
            };
        }

        #endregion

        #region Private members

        // GetDefaultOptions
        private static UIMessageOptions GetDefaultOptions(MessageKind message) => message switch
        {
            MessageKind.NotEnoughAshes => new()
            {
                LeftIcon = Atlases.UI.CineraryUrn
            },
            MessageKind.OpenSack => new()
            {
                DurationMs = 12000,
                BottomIcon = Atlases.UI.ArrowDownIcon
            },
            MessageKind.InventoryFull => new()
            {
                Color = Colors.Palette.Yellow,
                LeftIcon = Atlases.UI.Sack
            },
            MessageKind.StackFull => new()
            {
                Color = Colors.Palette.Orange,
                DurationMs = 5000
            },
            MessageKind.GloomComing => new()
            {
                Color = Colors.Palette.Terra,
                DurationMs = 8000
            },
            _ => UIMessageOptions.Default
        };

        #endregion

        #region Protected members

        // OnDraw
        protected override void OnDraw(GameTime gameTime)
        {
            if (!IsVisible)
                return;

            Game.SpriteBatch.Begin(Game.Camera, SamplerState.PointClamp);

            leftIcon.Draw(gameTime);
            bottomIcon.Draw(gameTime);
            topIcon.Draw(gameTime);

            Game.SpriteBatch.End();

            Game.SpriteBatch.Begin(Game.Camera, SamplerState.LinearClamp);
            messageText.Draw(gameTime);
            Game.SpriteBatch.End();
        }

        // OnUpdate
        protected override void OnUpdate(GameTime gameTime)
        {
            if (!IsVisible)
                return;

            bottomIconTween.Update(gameTime);
            fadeTween.Update(gameTime);
            messageText.Update(gameTime);

            float currentOpacity = fadeTween.IsRunning ? fadeTween.CurrentValue : 1f;
            messageText.Opacity = currentOpacity;

            if (bottomIcon.RenderImage != null)
            {
                bottomIcon.Opacity = currentOpacity;
                bottomIcon.Position = messageText.BoundingBox.GetPoint(RectanglePoint.Bottom, 0, bottomIconTween.CurrentValue);
            }

            if (leftIcon.RenderImage != null)
            {
                leftIcon.Opacity = currentOpacity;
                leftIcon.Position = messageText.BoundingBox.GetPoint(RectanglePoint.Left, -1, 0);
            }

            if (topIcon.RenderImage != null)
            {
                topIcon.Opacity = currentOpacity;
                topIcon.Position = messageText.BoundingBox.GetPoint(RectanglePoint.Top);
            }

            if (!fadeTween.IsRunning)
                IsVisible = false;
        }

        #endregion

        // Hide
        public void Hide()
        {
            fadeTween.Stop();
            scaleTween.Stop();
            IsVisible = false;
        }

        // InventoryFull
        public void InventoryFull()
        {
            Show(MessageKind.InventoryFull);
        }

        // IsVisible
        public bool IsVisible { get; private set; }

        // Show
        public void Show(MessageKind message, UIMessageOptions? overrideOptions = null)
        {
            var text = Localization.GetValue(message);
            var options = overrideOptions ?? GetDefaultOptions(message);

            Show(text, options);
        }

        // Show
        public void Show(string text)
        {
            Show(text, UIMessageOptions.Default);
        }

        // Show
        public void Show(string text, UIMessageOptions options)
        {
            messageText.Color = options.Color;
            messageText.Text = text;
            bottomIcon.RenderImage = options.BottomIcon;
            leftIcon.RenderImage = options.LeftIcon;
            topIcon.RenderImage = options.TopIcon;
            fadeTween.StartDelay = options.DurationMs;
            fadeTween.Start(TweenStyle.CubicIn, 1f, 0f, 200);
            scaleTween.Start(TweenStyle.CubicIn, scale * .8f, scale, 50);
            messageText.Tweens.ScaleTween = scaleTween;
            IsVisible = true;
            Sound.Play(SoundNames.UIMessageAlert);
        }

        // ShowItem
        public void ShowItem(Item item, Color color)
        {
            Show(item.Definition.Label, new UIMessageOptions
            {
                Color = color,
                LeftIcon = item.Definition.Image,
                DurationMs = 5000
            });
        }

        // StackFull
        public void StackFull()
        {
            Show(MessageKind.StackFull);
        }
    }
}