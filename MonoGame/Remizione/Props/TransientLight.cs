using Adberration;
using Adberration.Scripting;
using Engendro;
using Microsoft.Xna.Framework;
using System;

namespace Remizione
{
    /// <summary>
    /// TransientLight
    /// </summary>
    public abstract class TransientLight : Prop, IExpirable
    {
        #region Private fields

        private bool isShowingLit;
        private readonly FloatTween refuelTween = new();

        #endregion

        #region Constructor

        // Constructor
        protected TransientLight(GameSession session, string name)
            : base(session, name)
        {
        }

        #endregion

        #region Private members

        // RefreshLightScale
        private void RefreshLightScale(float normalizedProgress)
        {
            if (AttachedLight != null)
                AttachedLight.Scale = Vector2.Lerp(MinLightScale, MaxLightScale, normalizedProgress);
        }

        #endregion

        #region Protected members

        // ApplyLitVisuals
        protected virtual void ApplyLitVisuals(bool immediate)
        {
        }

        // ApplyUnlitVisuals
        protected virtual void ApplyUnlitVisuals(bool immediate)
        {
        }

        // Duration
        protected abstract float Duration { get; }

        // GetNormalizedRemaining
        protected float GetNormalizedRemaining()
        {
            var duration = Duration;
            return duration > 0 ? MathHelper.Clamp(RemainingTime / duration, 0, 1) : 0;
        }

        // LitTweenDuration
        protected virtual int LitTweenDuration => 2000;

        // MaxLightScale
        protected virtual Vector2 MaxLightScale => Vector2.One;

        // MinLightScale
        protected virtual Vector2 MinLightScale => Vector2.One;

        // OnExpired
        protected virtual void OnExpired(bool immediate)
        {
        }

        // OnLoad
        protected override void OnLoad()
        {
            base.OnLoad();

            float worldTime = Session.CycleManager.WorldTime;
            float maxExtinguishAt = worldTime + Duration;

            if (ExpiresAt > maxExtinguishAt)
                ExpiresAt = maxExtinguishAt;

            if (RemainingTime > 0)
            {
                isShowingLit = true;
                AttachedLight?.Lit(true);
                ApplyLitVisuals(true);
                RefreshLightScale(GetNormalizedRemaining());
            }
            else
            {
                bool wasExpired = ExpiresAt > 0;
                ExpiresAt = 0;
                isShowingLit = false;

                if (AttachedLight != null)
                {
                    AttachedLight.Unlit(true);
                    AttachedLight.Scale = MinLightScale;
                }

                ApplyUnlitVisuals(true);

                if (wasExpired)
                    OnExpired(true);
            }
        }

        // OnStopActiveEffects
        protected virtual void OnStopActiveEffects()
        {
        }

        // OnUnload
        protected override void OnUnload()
        {
            base.OnUnload();
            refuelTween.Stop();
            isShowingLit = false;
            OnStopActiveEffects();
        }

        // OnUpdate
        protected override void OnUpdate(GameTime gameTime)
        {
            base.OnUpdate(gameTime);

            if (isShowingLit && Session.IsGameplayActive)
            {
                if (RemainingTime <= 0f)
                {
                    Extinguish();
                }
                else
                {
                    if (refuelTween.IsRunning)
                        refuelTween.Update(gameTime);

                    float progress = refuelTween.IsRunning
                        ? refuelTween.CurrentValue
                        : GetNormalizedRemaining();

                    RefreshLightScale(progress);
                }
            }
        }

        // RefuelTweenDuration
        protected virtual int RefuelTweenDuration => 0;

        #endregion

        // Extinguish
        [ScriptMethod]
        public void Extinguish()
        {
            ExpiresAt = 0;
            refuelTween.Stop();

            if (isShowingLit)
            {
                isShowingLit = false;
                bool immediate = Session.State == GameSessionState.Loading;

                if (AttachedLight != null)
                {
                    AttachedLight.Unlit(immediate);                                      
                    AttachedLight.Scale = MinLightScale;
                }

                ApplyUnlitVisuals(immediate);
                OnExpired(immediate);
            }
        }

        // ExpiresAt
        public float ExpiresAt { get; set; }

        // IsLit
        [ScriptProperty]
        public bool IsLit
        {
            get => RemainingTime > 0;
            set
            {
                if (value)
                    Refuel();
                else
                    Extinguish();
            }
        }

        // Refuel
        [ScriptMethod]
        public void Refuel()
        {
            var startProgress = GetNormalizedRemaining();
            ExpiresAt = Session.CycleManager.WorldTime + Duration;

            if (RefuelTweenDuration > 0 && LoadState == LoadState.Loaded && Session.State != GameSessionState.Loading)
                refuelTween.Start(TweenStyle.Linear, startProgress, 1, RefuelTweenDuration);
            else
                refuelTween.Stop();

            if (!isShowingLit && LoadState == LoadState.Loaded)
            {
                isShowingLit = true;
                bool immediate = Session.State == GameSessionState.Loading;

                if (AttachedLight != null)
                {
                    if (immediate)
                    {
                        AttachedLight.Lit(true);
                    }
                    else if (LitTweenDuration > 0)
                    {
                        AttachedLight.Lit(LitTweenDuration);
                    }
                    else
                    {
                        AttachedLight.Lit(false);
                    }
                }

                ApplyLitVisuals(immediate);
            }

            if (isShowingLit)
            {
                float progress = refuelTween.IsRunning
                    ? refuelTween.CurrentValue
                    : GetNormalizedRemaining();

                RefreshLightScale(progress);
            }
        }

        // RemainingTime
        public float RemainingTime => ExpiresAt > 0 ? Math.Max(0f, ExpiresAt - Session.CycleManager.WorldTime) : 0;
    }
}