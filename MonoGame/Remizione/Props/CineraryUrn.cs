using Adberration.Scripting;
using Engendro;
using Engendro.Audio;
using Microsoft.Xna.Framework;
using System;

namespace Remizione
{
    /// <summary>
    /// CineraryUrn
    /// </summary>
    public class CineraryUrn : Prop
    {
        private readonly TextSprite amountText;
        private Cycle lastKnownCycle = Cycle.Light;
        private readonly FloatTween amountTextTween = new();

        #region Constructor

        // Constructor
        public CineraryUrn(GameSession session, string name)
            : base(session, name)
        {
            Atlas = Atlases.Props;
            ApproachBehavior = ApproachBehavior.ClosestSide;
            Collider = new("14,12;15,16;0,16;1,12");
            DeathSound = Sound.Find(SoundNames.CineraryUrnBreak);
            DepthOffset = 1;
            Hotspot = new("12,0;12,15;3,15;3,0");
            IsHittable = true;
            LabelKey = "Prop.CineraryUrn";
            OverheadOrigin = new(7, -4);
            ShadowOffset = new(2, -3);
            ShadowSpotSize = 6;
            Verb = Verb.Use;

            var anim = AddAnimation(nameof(Cycle.Light));
            anim.AddFrame(nameof(CineraryUrn) + anim.Name, 10000);

            anim = AddAnimation(nameof(Cycle.Dark));
            anim.AddFrame(nameof(CineraryUrn) + anim.Name, 10000);

            this.amountText = new(Fonts.CommonOutline)
            {
                Color = Colors.Palette.AmountText,
                PivotOrigin = RectanglePoint.Bottom,
                Scale = ScaleInfo.Text.Medium
            };
        }

        #endregion

        #region Private members

        // InvalidateAmount
        private void InvalidateAmount()
        {
            amountText.Text = $"{Ashes} / {AshCost}";
        }

        // IsAmountVisible
        private bool IsAmountVisible()
        {
            return !IsDead && (Session.InteractionContext.Target == this || amountText.Tweens.IsTweening || Session.OutcomeTarget == this || Session.InteractionData.Target == this);
        }

        // Refresh
        private void Refresh()
        {
            if (Session.CycleManager.CurrentCycle == Cycle.Dark && Session.CycleManager.IsTransitioning)
                return;

            lastKnownCycle = Session.CycleManager.CurrentCycle;
            AnimationPlayer.Play(Session.CycleManager.CurrentCycle.ToString());
            //if (lastKnownCycle == Cycle.Light)
            {
                if (IsInViewport)
                {
                    Tweens.XTween = FloatTween.Create(TweenStyle.Linear, X, X + .75f, 50, 6);
                    PlaySound(SoundNames.VesselCover);
                }
            }

            IsOpen = lastKnownCycle == Cycle.Dark;
        }

        // TestFilled
        private void TestFilled()
        {
            if (Ashes >= AshCost)
            {
                if (Target == null || Action == CineraryUrnAction.None || Room is not { }  room)
                    return;

                Die();

                if (Action == CineraryUrnAction.ReloadTarget)
                {
                    Target?.Reload();
                }
                else if (Action == CineraryUrnAction.PlaceTarget)
                {
                    Sound.Play(SoundNames.CineraryUrnAction);
                    room.Children.Add(Target);
                    Target.Tweens.OpacityTween = FloatTween.Create(TweenStyle.CubicIn, 0, 1, 3000);
                }
            }
        }

        #endregion

        #region Protected members

        // OnLoad
        protected override void OnLoad()
        {
            base.OnLoad();
            InvalidateAmount();
            Refresh();
        }

        // OnTransform
        protected override void OnTransform(TransformChange change)
        {
            base.OnTransform(change);

            if (change == TransformChange.Position)
                amountText?.Position = GetOverheadPosition(new(0, 3));
        }

        // OnUpdate
        protected override void OnUpdate(GameTime gameTime)
        {
            base.OnUpdate(gameTime);

            if (lastKnownCycle != Session.CycleManager.CurrentCycle)
                Refresh();

            if (amountTextTween.IsRunning)
            {
                amountTextTween.Update(gameTime);
                Ashes = (int)amountTextTween.CurrentValue;
            }
            else
                TestFilled();
        }

        #endregion

        // Action
        [ScriptProperty]
        public CineraryUrnAction Action { get; set; } = CineraryUrnAction.ReloadTarget;

        // Ashes
        [ScriptProperty]
        public int Ashes
        {
            get;
            set
            {
                if (value != field)
                {
                    field = value;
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

        // IsOpen
        [ScriptProperty]
        public bool IsOpen { get; private set; }

        // OfferAshes
        [ScriptMethod]
        public void OfferAshes()
        {
            if (Session.PlayerData.Ashes == 0)
                return;

            var amount = Math.Min(AshCost, Session.PlayerData.Ashes);
            Session.PlayerData.Ashes -= amount;
            amountTextTween.Start(TweenStyle.Linear, Ashes, Ashes + amount, 1500);
        }

        // Target
        [ScriptProperty]
        public GameThing? Target { get; set; }
    }
}

