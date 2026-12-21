using Engendro.Audio;
using Microsoft.Xna.Framework;
using System;

namespace Remizione
{
    /// <summary>
    /// CycleManager
    /// </summary>
    public sealed class CycleManager
    {
        #region Private members

        private float darknessDamageTimer;
        private static readonly Color defaultLightMapColor = Color.Black;
        private readonly GameSession session;
        private float timeScale = 1;

        #endregion

        #region Constructor

        // Constructor
        public CycleManager(GameSession session)
        {
            this.session = session;
            RenewDarknessTimer();
            SetCycle(Cycle.Light, skipTransition: true);
        }

        #endregion

        #region Private members

        // GetTransitionDuration
        private static float GetTransitionDuration(Cycle cycle) =>
            cycle == Cycle.Dark
                ? GameData.WorldSettings.DarkCycleTransitionDuration
                : GameData.WorldSettings.LightCycleTransitionDuration;

        // GetElapsedTime
        private float GetElapsedTime()
        {
            float totalCycleDuration = GetCycleDuration(CurrentCycle);
            return Math.Max(0f, totalCycleDuration - CycleRemainingTime);
        }

        // RenewDarknessTimer
        private void RenewDarknessTimer()
        {
            darknessDamageTimer = Random.Shared.Next(5, 9);
        }

        #endregion

        // ApplyCycle
        public void ApplyCycle()
        {
            float transitionDuration = GetTransitionDuration(CurrentCycle);
            float elapsedTime = GetElapsedTime();

            float linearProgress = transitionDuration > 0
                ? Math.Clamp(elapsedTime / transitionDuration, 0, 1)
                : 1;

            // Curva CubicIn
            float easedProgress = linearProgress * linearProgress * linearProgress;

            if (CurrentCycle == Cycle.Dark)
            {
                LightOpacity = 1f - easedProgress;
                LightMapColor = Color.Lerp(defaultLightMapColor, Color.Black, easedProgress);
            }
            else
            {
                LightOpacity = easedProgress;
                LightMapColor = Color.Lerp(Color.Black, defaultLightMapColor, easedProgress);
            }
        }

        // CurrentCycle
        public Cycle CurrentCycle { get; private set; } = Cycle.Light;

        // CycleChanged
        public event Action<Cycle>? CycleChanged;

        // CycleRemainingTime
        public float CycleRemainingTime { get; private set; }

        // GetCycleDuration
        public static float GetCycleDuration(Cycle cycle) =>
            cycle == Cycle.Dark
                ? GameData.WorldSettings.DarkCycleDuration
                : GameData.WorldSettings.LightCycleDuration;

        // IsTransitioning
        public bool IsTransitioning => GetElapsedTime() < GetTransitionDuration(CurrentCycle);

        // LightMapColor
        public Color LightMapColor { get; private set; } = defaultLightMapColor;

        // LightOpacity
        public float LightOpacity { get; private set; } = 1;

        // SetCycle
        public void SetCycle(Cycle cycle, float? remainingTime = null, bool skipTransition = false)
        {
            timeScale = 1;
            CurrentCycle = cycle;

            if (remainingTime.HasValue)
            {
                CycleRemainingTime = Math.Max(0f, remainingTime.Value);
            }
            else
            {
                float duration = GetCycleDuration(cycle);
                CycleRemainingTime = skipTransition
                    ? Math.Max(0f, duration - GetTransitionDuration(cycle))
                    : duration;
            }

            ApplyCycle();
        }

        // SpeedUp
        public void SpeedUp(float timeScale = 3)
        {
            if (CurrentCycle == Cycle.Light)
                this.timeScale = Math.Max(1, timeScale);
        }

        // Update
        // Update
        public void Update(GameTime gameTime)
        {
            float dt = (float)gameTime.ElapsedGameTime.TotalSeconds * timeScale;
            WorldTime += dt;
            CycleRemainingTime -= dt;

            if (CycleRemainingTime <= 0)
            {
                timeScale = 1f; // Vuelve a velocidad normal al entrar a la Cerrazón (o cambiar de ciclo)
                Cycle nextCycle = CurrentCycle == Cycle.Dark ? Cycle.Light : Cycle.Dark;
                if (nextCycle == Cycle.Light)
                    darknessDamageTimer = 0;
                SetCycle(nextCycle);
                CycleChanged?.Invoke(nextCycle);
            }
            else
            {
                ApplyCycle();
            }

            if (CurrentCycle == Cycle.Dark && session.Player != null && !session.Player.IsDead)
            {
                if (session.Player.IsIlluminated)
                {
                    RenewDarknessTimer();
                }
                else
                {
                    darknessDamageTimer -= (float)gameTime.ElapsedGameTime.TotalSeconds;
                    if (darknessDamageTimer <= 0)
                    {
                        RenewDarknessTimer();
                        session.Player.HurtSound?.Play();
                        session.Player.HP -= Random.Shared.Next(1, 3);
                        Sound.Play(SoundNames.DarknessCreature);
                    }
                }
            }
        }

        // WorldTime
        public float WorldTime { get; set; }
    }
}