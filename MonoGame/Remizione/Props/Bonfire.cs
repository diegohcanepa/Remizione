using Adberration.Scripting;
using Engendro;
using Engendro.Audio;
using Microsoft.Xna.Framework;

namespace Remizione
{
    /// <summary>
    /// Bonfire
    /// </summary>
    public class Bonfire : TransientLight
    {
        #region Private members

        private readonly AnimatedSprite flame;
        private const float flameOpacity = .8f;
        private const float flameScale = .6f;
        private static readonly Vector2 maxLightScale = new(22, 16);
        private static readonly Vector2 minLightScale = new(12, 8);
        private readonly Sprite patch;
        private SoundInstance? soundInstance;

        #endregion

        #region Constructor

        // Constructor
        public Bonfire(GameSession session, string name)
            : base(session, name)
        {
            Atlas = Atlases.Props;
            DepthOffset = -2;

            // Flame
            this.flame = new()
            {
                Atlas = Atlases.Props,
                PivotOrigin = RectanglePoint.Bottom
            };

            // Patch
            this.patch = new(Atlas?.GetImage("BonfirePatch"))
            {
                PivotOrigin = RectanglePoint.Bottom
            };

            var animation = flame.AddAnimation("Default");
            animation.AddFrameSequence($"BonfireFlame", 60, 1, 8);

            this.AttachedLight = new("Light", LightKind.SulfurBonfire)
            {
                BlendMode = LightBlendMode.Additive,
                PivotOrigin = RectanglePoint.Center,
                Scale = minLightScale
            };

            AttachedLightPosition = new(10, 4);

            Verb = Verb.LookAt;
        }

        #endregion

        #region Protected members

        // ApplyLitVisuals
        protected override void ApplyLitVisuals(bool immediate)
        {
            flame.Player.Play("Default", true);
            soundInstance = PlaySound(SoundNames.Bonfire, true);

            if (immediate)
            {
                flame.Opacity = flameOpacity;
                flame.Scale = new(flameScale);
            }
            else
            {
                flame.Tweens.OpacityTween = FloatTween.Create(TweenStyle.CubicIn, 0, flameOpacity, 500);
                flame.Tweens.ScaleTween = Vector2Tween.Create(TweenStyle.CubicIn, .2f, flameScale, 1000);
            }

            Hotspot = new("18,1;24,15;5,15;12,1");
        }

        // ApplyUnlitVisuals
        protected override void ApplyUnlitVisuals(bool immediate)
        {
            if (immediate)
            {
                soundInstance?.Stop(0);
                soundInstance = null;
                flame.Opacity = 0;
                flame.Scale = new(.2f);
            }
            else
            {
                soundInstance?.Stop(2000);
                flame.Tweens.OpacityTween = FloatTween.Create(TweenStyle.CubicIn, flame.Opacity, 0, 2500);
                flame.Tweens.ScaleTween = Vector2Tween.Create(TweenStyle.CubicIn, flame.Scale.X, .2f, 2000);
            }

            Hotspot = new("18,5;24,15;5,15;12,5");
        }

        // Duration
        protected override float Duration => GameData.WorldSettings.BonfireDuration;

        // MaxLightScale
        protected override Vector2 MaxLightScale => maxLightScale;

        // MinLightScale
        protected override Vector2 MinLightScale => minLightScale;

        // OnDraw
        protected override void OnDraw(GameTime gameTime)
        {
            base.OnDraw(gameTime);

            if (IsLit || flame.Tweens.IsTweening)
            {
                flame.Draw(gameTime);
                patch.Draw(gameTime);
            }
        }

        // OnStopActiveEffects
        protected override void OnStopActiveEffects()
        {
            soundInstance?.Stop(0);
            soundInstance = null;
        }

        // OnTransform
        protected override void OnTransform(TransformChange change)
        {
            base.OnTransform(change);

            if (change == TransformChange.Position)
            {
                flame.Position = Position + new Vector2(1, -8);
                patch.Position = Position;
            }
        }

        // OnUpdate
        protected override void OnUpdate(GameTime gameTime)
        {
            base.OnUpdate(gameTime);
            flame.Update(gameTime);
        }

        // RefuelTweenDuration
        protected override int RefuelTweenDuration => 2000;

        #endregion

        // SetAsDefault
        [ScriptMethod]
        public void SetAsDefault()
        {
            Session.LastBonfire = this;
        }
    }
}