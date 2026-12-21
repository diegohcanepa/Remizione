using Engendro;
using Microsoft.Xna.Framework;

namespace Remizione
{
    /// <summary>
    /// SulfurStone
    /// </summary>
    public sealed class SulfurStone : TransientLight
    {
        private static readonly Vector2 maxLightScale = new(16, 10);
        private static readonly Vector2 minLightScale = new(8, 6);

        #region Constructor

        // Constructor
        public SulfurStone(GameSession session, string name)
            : base(session, name)
        {
            Atlas = Atlases.Environment;
            RenderLayer = RenderLayer.Default;

            AttachedLight = new("Light", LightKind.Sulfur)
            {
                PivotOrigin = RectanglePoint.Center
            };

            AttachedLightPosition = new(2, 2);
        }

        #endregion

        #region Protected members

        // ApplyLitVisuals
        protected override void ApplyLitVisuals(bool immediate)
        {
            Tweens.OpacityTween = FloatTween.Create(TweenStyle.Linear, 1, .8f, 70, -1);
        }

        // Duration
        protected override float Duration => GameData.WorldSettings.SulfurStoneDuration;

        // MaxLightScale
        protected override Vector2 MaxLightScale => maxLightScale;

        // MinLightScale
        protected override Vector2 MinLightScale => minLightScale;

        // OnExpired
        protected override void OnExpired(bool immediate)
        {
            if (immediate)
                Unparent();
            else
                Tweens.OpacityTween = FloatTween.Create(TweenStyle.Linear, Opacity, 0, 1000, Unparent);
        }

        // OnSpawn
        protected override void OnSpawn()
        {
            base.OnSpawn();
            Refuel();
        }

        #endregion
    }
}