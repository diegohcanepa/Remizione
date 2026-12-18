using Adberration.Scripting;
using Engendro;
using Engendro.Audio;
using Microsoft.Xna.Framework;

namespace Remizione
{
    /// <summary>
    /// ConstructibleProp
    /// </summary>
    public class ConstructibleProp : Prop
    {
        private readonly TextSprite amountText;

        // Constructor
        public ConstructibleProp(GameSession session, string name)
            : base(session, name)
        {
            AutoPlayAnimation = false;

            this.amountText = new(Fonts.CommonOutline)
            {
                Color = Colors.Palette.AmountText,
                PivotOrigin = RectanglePoint.Bottom,
                Scale = ScaleInfo.Text.Medium
            };
        }

        #region Private members

        // Invalidate
        private void Invalidate()
        {
            Sprite.ClearAnimations();
            var animation = AddAnimation("Default");
            animation.AddFrameSequence(DefaultImageName, 1000, 1, RequiredMaterial);
        }

        // InvalidateAmount
        private void InvalidateAmount()
        {
            amountText.Text = Built ? string.Empty : $"{Localization.GetValue(MaterialType)} {CurrentMaterial} / {RequiredMaterial}";
        }

        // IsAmountVisible
        private bool IsAmountVisible()
        {
            if (Session.IsAwaiting)
                return false;

            return Session.InteractionContext.Target == this || Session.InteractionData.Target == this;
        }

        #endregion

        #region Protected members

        // OnLoad
        protected override void OnLoad()
        {
            base.OnLoad();
            AnimationPlayer.GoTo(CurrentMaterial);
            InvalidateAmount();
        }

        // OnTransform
        protected override void OnTransform(TransformChange change)
        {
            base.OnTransform(change);

            if (change is TransformChange.BoundingBox or TransformChange.Position)
                amountText.Position = GetOverheadPosition();
        }

        #endregion

        // Build
        public void Build(Material material)
        {
            if (Built)
                return;

            if (MaterialType != material.MaterialType)
                return;

            if (BuildSound != null)
                PlaySound(BuildSound);

            CurrentMaterial++;

            Tweens.XTween = FloatTween.Create(TweenStyle.Linear, X, X + .5f, 60, 12);
            Tweens.AltitudeTween = FloatTween.Create(TweenStyle.CubicIn, Altitude, 2, 150, 2);

            ShowFlyOff(ProgressLabel, Colors.Palette.Text);

            material.Consume();
        }

        // BuildSound
        [ScriptProperty]
        public Sound? BuildSound { get; set; }

        // Built
        [ScriptProperty]
        public bool Built => RequiredMaterial == CurrentMaterial;

        // CurrentMaterial
        [ScriptProperty]
        public int CurrentMaterial
        {
            get;
            set
            {
                if (value != field)
                {
                    field = value;

                    if (field > RequiredMaterial)
                        field = RequiredMaterial;
                    else
                        AnimationPlayer.GoTo(CurrentMaterial);

                    InvalidateAmount();
                }
            }
        }

        // DrawMeter
        public override void DrawMeter(GameTime gameTime)
        {
            base.DrawMeter(gameTime);
            
            if (IsAmountVisible())
                amountText.Draw(gameTime);
        }

        // Material
        [ScriptProperty]
        public MaterialType MaterialType { get; set; }

        // ProgressLabel
        public string ProgressLabel { get; private set; } = string.Empty;

        // RequiredMaterial
        [ScriptProperty]
        public int RequiredMaterial
        {
            get;
            set
            {
                if (value != field)
                {
                    field = value;
                    if (field < 1)
                        field = 1;

                    Invalidate();
                }
            }
        }
    }
}
