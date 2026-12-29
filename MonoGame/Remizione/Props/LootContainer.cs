using Adberration.Scripting;
using Engendro;
using Microsoft.Xna.Framework;

namespace Remizione
{
    /// <summary>
    /// LootContainer
    /// </summary>
    public abstract class LootContainer : Prop
    {
        private readonly Sprite lootImage;

        // Constructor
        public LootContainer(GameSession session, string name)
            : base(session, name)
        {
            ApproachBehavior = ApproachBehavior.ClosestSide;
            Atlas = Atlases.Props;
            IsHittable = true;

            // Loot image
            this.lootImage = new(Atlas.FindImage($"{DeclaredName}Loot"))
            {
                PivotOrigin = RectanglePoint.Bottom,
            };
            this.lootImage.Tweens.OpacityTween = FloatTween.Create(TweenStyle.Linear, .9f, 1, 90, -1);

            SyncLabelKey();
        }

        #region Private members

        // SyncLabelKey
        private void SyncLabelKey()
        {
            if (IsOpen && ItemReward != null)
                LabelKey = ItemReward != null ? $"Item.{ItemReward.Name}.Name" : string.Empty;
            else
                LabelKey = GetLabelKey();
        }

        #endregion

        #region Protected members

        // GetLabelKey
        protected abstract string GetLabelKey();

        // OnDraw
        protected override void OnDraw(GameTime gameTime)
        {
            base.OnDraw(gameTime);

            if (IsOpen && ItemReward != null)
                lootImage.Draw(gameTime);
        }

        // OnItemRewardChanged
        protected override void OnItemRewardChanged()
        {
            base.OnItemRewardChanged();

            if (ItemReward != null)
            {
                this.AttachedLight ??= new("Light")
                {
                    PivotOrigin = RectanglePoint.Center,
                };

                this.AttachedLight.LightKind = ItemReward.OrbLightKind;
                this.lootImage.Color = AttachedLight.Color;
            }

            SyncLabelKey();
        }

        // OnTransform
        protected override void OnTransform(TransformChange change)
        {
            base.OnTransform(change);
            lootImage?.MatchTransform(this.Sprite);
        }

        // OnUpdate
        protected override void OnUpdate(GameTime gameTime)
        {
            IgnoreAttachedLight = ItemReward == null || !IsOpen;

            base.OnUpdate(gameTime);

            if (IsOpen && ItemReward != null)
                lootImage.Update(gameTime);

            if (IsOpen && ItemReward != null)
            {
                Verb = Verb.PickUp;
            }
        }

        #endregion

        // CanInteract
        public override bool CanInteract()
        {
            return (!IsOpen || ItemReward != null) && base.CanInteract();
        }

        // IsOpen
        [ScriptProperty]
        public bool IsOpen
        {
            get;
            set
            {
                if (value != field)
                {
                    field = value;
                    SyncLabelKey();
                }
            }
        }
    }
}
