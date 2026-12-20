using Adberration;
using Adberration.Scripting;
using Engendro;
using Engendro.Audio;
using Microsoft.Xna.Framework;
using System;
using System.Collections.Generic;
using System.Xml;

namespace Remizione
{
    /// <summary>
    /// Actor
    /// </summary>
    public class Actor : GameThing
    {
        #region Private fields

        private Blinker<float>? blinkTimer;
        private BloodSplash? bloodSplash;
        private FloatTween? breathTween;
        private readonly StateMachine<Actor>? combatMachine;
        private FloatTween? creepTween;
        private ParticlePopEffect? footstepEffect;
        private SpriteFrame? footstepLastUsedFrame;
        private Sprite? heldPropSprite;
        private const float InitialSpeedMultiplier = .15f;
        private Vector2? lastKnownHoldPosition;
        private readonly FloatTween moveVerticalTween = new();
        private readonly List<Vector2> pendingPathNodes = [];
        private List<AtlasImage>? remainsPieces;
        private Vector2 scaleFactor;
        private SpeechText? speechText;
        private readonly ColorTween tintTween = new();
        private float moveAccelerationMultiplier = .75f;

        #endregion

        #region Constructor

        // Constructor
        public Actor(GameSession session, string name)
            : base(session, name)
        {
            this.Definition = GameData.Actors.Find(DeclaredName);
            this.Atlas = Atlases.Actors;
            this.ApproachBehavior = ApproachBehavior.FaceToFace;
            this.LabelKey = $"Actor.{DeclaredName}";
            this.IgnoreWalkArea = false;
            this.Faction = Definition == null ? Faction.Neutral : Definition.Faction;
            this.CombatBehavior = GameData.CombatBehaviors.Find(DeclaredName);
            this.BodyMachine = new StateMachine<Actor>(this, new BodyStandState());
            this.BodyMachine.AddState(new BodyMoveState());
            this.ShadowSpotSize = 6;
            this.Verb = Verb.Talk;

            // CombatMachine
            if (CombatBehavior != null)
            {
                combatMachine = new StateMachine<Actor>(this, new CombatIdleState());
                combatMachine.AddState(new CombatStepState());
                combatMachine.AddState(new CombatExposedState());
                combatMachine.AddState(new CombatAttackState());
                combatMachine.AddState(new CombatCooldownState());
                combatMachine.AddState(new CombatHurtState());
                combatMachine.Start();
            }

            if (Definition?.HP > 0)
                MaxHP = Definition.HP;
        }

        #endregion

        #region Private members

        // CheckChargeDamage
        private void CheckChargeDamage()
        {
            if (!IsDealingChargeDamage || Room == null || Definition == null)
                return;

            if (!Definition.HasEffectsForChargeContext)
                return;

            for (int i = 0; i < Room.CulledThings.Count; i++)
            {
                if (Room.CulledThings[i] is not GameThing candidate)
                    continue;

                if (candidate == this || candidate.IsDead || (candidate is Prop && !IsPlayer))
                    continue;

                if (Altitude > candidate.CollisionHeight)
                    continue;

                if (!candidate.CanBeHit())
                    continue;

                // Si la colisión ocurre:
                if (candidate.RuntimeHotspot.ContainsVertex(RuntimeHotspot))
                {
                    // CASO A: El objetivo es un personaje/enemigo (evaluamos hostilidad)
                    if (candidate is Actor targetActor)
                    {
                        if (FactionMatrix.IsHostile(this, targetActor))
                            EffectDescriptor.Apply(Definition.EffectDescriptors, this, targetActor, EffectContext.Charge);
                    }

                    // CASO B: El objetivo es un objeto destructible del escenario (vasijas, antorchas)
                    else
                    {
                        EffectDescriptor.Apply(Definition.EffectDescriptors, this, candidate, EffectContext.Charge);
                    }
                }
            }
        }

        // CheckContactDamage
        private void CheckContactDamage()
        {
            if (!IsPlayer || Room == null || MaxHP <= 0 || !CanTakeDamage() || CollisionSize == Vector2.Zero)
                return;

            float myRadiusX = CollisionSize.X * .5f;
            float myRadiusY = CollisionSize.Y * .5f;
            float aspectY = myRadiusX / MathF.Max(0.1f, myRadiusY);

            for (int i = 0; i < Room.CulledThings.Count; i++)
            {
                if (Room.CulledThings[i] is not Actor other || other == this)
                    continue;

                if (other.IsDead || other.IsDealingChargeDamage || other.CollisionSize == Vector2.Zero)
                    continue;

                if (Altitude > other.CollisionHeight || other.Altitude > CollisionHeight)
                    continue;

                if (!FactionMatrix.IsHostile(other, this))
                    continue;

                Vector2 diff = Position - other.Position;
                diff.Y *= aspectY;

                float minDistX = myRadiusX + (other.CollisionSize.X * .5f);

                if (diff.LengthSquared() < (minDistX * minDistX))
                {
                    if (other.Definition is { HasEffectsForContactContext: true } definition)
                    {
                        EffectDescriptor.Apply(definition.EffectDescriptors, other, this, EffectContext.Contact);
                    }
                    else
                    {
                        TakeDamage(other, DamageType.Physical, 1, EffectDescriptor.GetKnockbackForce(KnockbackIntensity.Medium));
                    }

                    break;
                }
            }
        }

        // GetBloodSplashPosition
        private Vector2 GetBloodSplashPosition()
        {
            return BloodSplashOrigin == Vector2.Zero ? Vector2.Zero : this.GetAnchoredPosition(BloodSplashOrigin);
        }

        // Hurt
        private void Hurt(GameThing attacker)
        {
            if (HurtVoice != null)
                PlaySound(HurtVoice);

            if (attacker == this)
                return;

            if (Sprite.Animations.Contains(ActorStateNames.Hurt))
            {
                //?Stand();
                var state = BodyMachine.FindOrCreateState<BodyHurtState>();
                BodyMachine.ChangeState(state.GetType());
            }

            if (IsPlayer)
            {
                blinkTimer ??= new(.4f, 0);
                blinkTimer.Start(.1f, 10);
            }

            if (BloodSplashOrigin != Vector2.Zero)
            {
                bloodSplash ??= new(this);
                bloodSplash.Show(GetBloodSplashPosition());
            }
        }

        // MoveToNextPathNode
        private void MoveToNextPathNode()
        {
            base.MoveTo(pendingPathNodes[0]);
            pendingPathNodes.RemoveAt(0);
        }

        // RefreshBreathTween
        private void RefreshBreathTween()
        {
            if (BreathEffectForce <= 0 || BreathEffectInterval <= 0)
                breathTween = null;
            else
                breathTween = FloatTween.Create(TweenStyle.CubicInOut, 0, BreathEffectForce, BreathEffectInterval, -1);
        }

        // RefreshCreepTween
        private void RefreshCreepTween()
        {
            if (CreepEffectSize == 0 || CreepEffectInterval == 0)
                creepTween = null;
            else
                creepTween = FloatTween.Create(TweenStyle.CubicInOut, 0, CreepEffectSize, CreepEffectInterval, -1);
        }

        // SpawnRemains
        private void SpawnRemains()
        {
            if (Room == null)
                return;

            // Amount of pieces
            var pieceCount = BodySize switch
            {
                BodySize.Small => 4,
                BodySize.Medium => 7,
                BodySize.Large => 12,
                _ => throw new NotImplementedException(),
            };

            if (RemainsKind == RemainsKind.ToxicGuts)
                pieceCount = 0;

            Remains? remains = null;
            var imageName = string.Empty;

            // Guts
            if (RemainsKind is RemainsKind.Guts or RemainsKind.ToxicGuts or RemainsKind.Tar)
            {
                var stains = RemainsKind switch
                {
                    RemainsKind.Guts => Atlases.Environment.GutStains,
                    RemainsKind.Tar => Atlases.Environment.TarStains,
                    RemainsKind.ToxicGuts => Atlases.Environment.ToxicGutStains,
                    _ => throw new NotImplementedException(),
                };

                var guts = RemainsKind switch
                {
                    RemainsKind.Guts => Atlases.Environment.Guts,
                    RemainsKind.Tar => Atlases.Environment.Tar,
                    RemainsKind.ToxicGuts => Atlases.Environment.ToxicGuts,
                    _ => throw new NotImplementedException(),
                };

                if (stains.GetRandomItem() is AtlasImage atlasImage)
                    imageName = atlasImage.Name;

                remains = new Remains(Session, imageName, Vector2.One, guts, pieceCount, false, true, Definition?.EffectDescriptors);

                _ = BodySize switch
                {
                    BodySize.Small => remains.PlaySound(SoundNames.GutsSmall),
                    BodySize.Medium => remains.PlaySound(SoundNames.GutsMedium),
                    BodySize.Large => remains.PlaySound(SoundNames.GutsLarge),
                    _ => throw new NotImplementedException(),
                };
            }

            // Bones
            else if (RemainsKind == RemainsKind.Bones)
            {
                remains = new Remains(Session, imageName, Vector2.One, Atlases.Environment.Bones, pieceCount, true, false);
                remains.PlaySound(SoundNames.Bones);
            }

            // Custom
            else if (RemainsKind == RemainsKind.Custom)
            {
                if (remainsPieces != null)
                    remains = new Remains(Session, imageName, Vector2.One, remainsPieces, remainsPieces.Count, false, false);
            }

            if (remains != null)
            {
                remains.Position = Position;
                Room.Children.Add(remains);
                Unparent();
            }
        }

        // UpdateDirection
        private void UpdateDirection()
        {
            if (Sprite.Velocity.X != 0)
            {
                if (Sprite.Velocity.X < 0)
                    Sprite.FlipLeft();
                else
                    Sprite.FlipRight();
            }
        }

        // UpdateFootstep
        private void UpdateFootstep()
        {
            if (Room == null || !IsMoving)
                return;

            if (IsPlayer && MaxHP == 0)
                return;

            if (Sprite.Player.Frame == null || Sprite.Player.Frame == footstepLastUsedFrame || !Sprite.Player.Frame.IsTrigger)
                return;

            if (!IsMoving)
                return;

            for (var i = 0; i < Room.CulledThings.Count; i++)
            {
                if (Room.CulledThings[i] is GameThing thing && thing.TerrainSound != null && thing.GetFootstepSound(Position) is Sound sound)
                {
                    footstepEffect ??= new();
                    if (!footstepEffect.IsActive)
                        footstepEffect.Spawn(Position, thing.TerrainParticleColor);

                    PlaySound(sound);
                    footstepLastUsedFrame = Sprite.Player.Frame;
                    return;
                }
            }

            PlaySound(SoundNames.FootstepGrass);
            footstepLastUsedFrame = Sprite.Player.Frame;
        }

        #endregion

        #region Protected members

        // BodyMachine
        protected StateMachine<Actor> BodyMachine { get; }

        // CalculateSpeed
        protected override float CalculateSpeed()
        {
            var result = base.CalculateSpeed();

            if (FastMove)
                result *= FastMoveFactor;

            if (HeldProp != null)
                result *= .9f;

            // Se aplica la curva de aceleración al resultado final
            result *= moveAccelerationMultiplier;

            return result;
        }

        // CanCheckCollisions
        protected override bool CanCheckCollisions()
        {
            return !IsFollowingPath && base.CanCheckCollisions();
        }

        // GetKnockbackMultiplier
        protected override float GetKnockbackMultiplier(GameThing target)
        {
            if (target is Prop)
                return 0;

            if (target is Actor targetActor)
            {
                // Esto permite asimetría y evita números mágicos en fórmulas
                return (BodySize, targetActor.BodySize) switch
                {
                    (BodySize.Small, BodySize.Large) => 0.2f, // Penalización severa
                    (BodySize.Small, BodySize.Medium) => 0.8f,

                    (BodySize.Medium, BodySize.Small) => 1.5f,
                    (BodySize.Medium, BodySize.Large) => 0.7f,

                    (BodySize.Large, BodySize.Small) => 3.0f, // Bonus masivo (Smash)
                    (BodySize.Large, BodySize.Medium) => 1.5f,

                    _ => 1.0f // Tamaños iguales o casos no cubiertos
                };
            }

            return 1;
        }

        // OnAtlasChanged
        protected override void OnAtlasChanged()
        {
            base.OnAtlasChanged();

            remainsPieces?.Clear();

            if (Atlas == null)
                return;

            var index = 0;
            while (true)
            {
                if (Atlas.FindImage(Sprite.ImagePath + $"Remains{index}") is AtlasImage image)
                {
                    remainsPieces ??= [];
                    remainsPieces.Add(image);
                }
                else
                {
                    break;
                }

                index++;
            }
        }

        // OnDeath
        protected override void OnDeath()
        {
            blinkTimer?.Stop();

            speechText?.Hide();

            if (Sprite.Animations.Contains(AnimationNames.Death))
            {
                var deathState = BodyMachine.FindOrCreateState<BodyDeathState>();
                BodyMachine.ChangeState(deathState.GetType());
            }
            else if (RemainsKind != RemainsKind.None)
            {
                SpawnRemains();
            }
        }

        // OnDraw
        protected override void OnDraw(GameTime gameTime)
        {
            if (moveVerticalTween.IsRunning)
                Y -= moveVerticalTween.CurrentValue;

            if (tintTween.IsRunning)
                Color = tintTween.CurrentValue;

            if (blinkTimer?.IsRunning == true)
                OpacityFactor -= blinkTimer.CurrentValue;

            if (scaleFactor != Vector2.Zero)
                Sprite.ScaleFactor += scaleFactor;

            base.OnDraw(gameTime);

            if (scaleFactor != Vector2.Zero)
                Sprite.ScaleFactor -= scaleFactor;

            if (blinkTimer?.IsRunning == true)
                OpacityFactor += blinkTimer.CurrentValue;

            bloodSplash?.Draw(gameTime);

            if (heldPropSprite?.RenderImage != null)
            {
                heldPropSprite.Position = RuntimeHotspot.BoundingRectangleF.GetPoint(RectanglePoint.Top, 0, 3);
                heldPropSprite.Draw(gameTime);
            }

            if (tintTween.IsRunning)
                Color = Color.White;

            if (moveVerticalTween.IsRunning)
                Y += moveVerticalTween.CurrentValue;

            footstepEffect?.Draw(gameTime);
        }

        // OnEnergyChanged
        protected virtual void OnEnergyChanged(int previousValue)
        {
        }

        // OnInitialize
        protected override void OnInitialize()
        {
            base.OnInitialize();
            BodyMachine.Start();
            combatMachine?.Start();
        }

        // OnLoad
        protected override void OnLoad()
        {
            base.OnLoad();
            OpacityFactor = 1;
            Stand();
        }

        // OnMoveToCompleted
        protected override void OnMoveToCompleted()
        {
            if (pendingPathNodes.Count > 0)
            {
                MoveToNextPathNode();
            }
            else
            {
                StopMoving();
                IsFollowingPath = false;

                if (IsPlayer && IsInCurrentRoom)
                    Session.InteractionData.ExecutePending(this);
            }
        }

        // OnRead
        protected override void OnRead(XmlAttributeCollection attributes)
        {
            base.OnRead(attributes);

            // MaxHP
            if (attributes[nameof(MaxHP)]?.Value is string maxHPValue)
                MaxHP = XmlConvert.ToInt32(maxHPValue);
        }

        // OnStartMoving
        protected override void OnStartMoving()
        {
            lastKnownHoldPosition = null;

            BodyMachine.ChangeState<BodyMoveState>();

            // Reiniciamos el multiplicador de velocidad para aplicar la aceleración
            moveAccelerationMultiplier = MoveAccelerationTime > 0f ? InitialSpeedMultiplier : 1f;

            if (!SuppressMoveBounceEffect)
                moveVerticalTween.Start(TweenStyle.QuadraticInOut, 0, .8f, 200, -1);
        }

        // OnStopMoving
        protected override void OnStopMoving()
        {
            base.OnStopMoving();

            if (IsPlayer)
                Session.HUD.DestinationMark.Position = null;

            FastMove = false;
            moveVerticalTween.Stop();
        }

        // OnTakeDamage
        protected override void OnTakeDamage(GameThing attacker, int amount, DamageType damageType)
        {
            // 2. Flujo nativo de reacción al impacto en Actor
            IsDealingChargeDamage = false;

            if (Faction == Faction.Neutral && attacker is Actor targetActor && FactionMatrix.IsHostile(targetActor, this))
                Faction = Faction.Penitent;

            if (combatMachine != null && !IsPlayer && !IsDead)
            {
                if (combatMachine.FindState<CombatAttackState>() is CombatAttackState attackState)
                {
                    attackState.Intent = null;
                    attackState.Target = null;
                }

                combatMachine.ChangeState<CombatHurtState>();
            }

            DiscardHeldProp();

            if (!IsDead)
            {
                FaceTo(attacker);
                Hurt(attacker);
            }

            if (IsPlayer)
            {
                if (Session.InterruptAwaitingScripts())
                    this.Game.SceneManager.PopUntil(Session);

                Session.Camera.Shake(TweenStyle.Linear, Vector2.One, 40, 6);
            }
        }

        // OnUpdate
        protected override void OnUpdate(GameTime gameTime)
        {
            base.OnUpdate(gameTime);

            if (BodyMachine.CurrentState is BodyDeathState && !AnimationPlayer.IsPlaying)
                SpawnRemains();

            breathTween?.Update(gameTime);
            scaleFactor.Y = !IsMoving && breathTween != null ? breathTween.CurrentValue : 0;

            creepTween?.Update(gameTime);
            scaleFactor.X = IsMoving && creepTween?.IsRunning == true ? creepTween.CurrentValue : 0;

            blinkTimer?.Update(gameTime);
            speechText?.Update(gameTime);
            moveVerticalTween.Update(gameTime);
            bloodSplash?.Update(gameTime);
            UpdateDirection();
            UpdateFootstep();
            footstepEffect?.Update(gameTime);
            BodyMachine.Update(gameTime);
            tintTween.Update(gameTime);

            if (!IsDead && !IsPlayer)
                combatMachine?.Update(gameTime);

            // Lógica de aceleración
            if (IsMoving && moveAccelerationMultiplier < 1f)
            {
                if (MoveAccelerationTime <= 0f)
                {
                    moveAccelerationMultiplier = 1f;
                }
                else
                {
                    float dt = (float)gameTime.ElapsedGameTime.TotalSeconds;
                    if (dt > 0f)
                        moveAccelerationMultiplier = float.Min(1f, moveAccelerationMultiplier + (dt / MoveAccelerationTime));
                }
            }

            CheckChargeDamage();
            CheckContactDamage();
        }

        // OnWrite
        protected override void OnWrite(XmlWriter output)
        {
            base.OnWrite(output);

            // MaxHP
            if (Faction == Faction.Player)
                output.WriteAttributeString(nameof(MaxHP), XmlConvert.ToString(MaxHP));
        }

        #endregion

        // Animate
        public SpriteAnimation? Animate(string animationName)
        {
            return Animate(animationName, false, AnimationDirection.Forward, false);
        }

        // Animate
        public SpriteAnimation? Animate(string animationName, bool loop, AnimationDirection direction, bool preserve)
        {
            StopMoving();
            var result = AnimationPlayer.Play(animationName, loop, direction);
            if (result != null)
            {
                var state = BodyMachine.FindOrCreateState<BodyAnimateState>();
                state.Preserve = preserve;
                BodyMachine.ChangeState(state.GetType());
            }

            return result;
        }

        // ApplyAction
        public void ApplyAction(IAction action)
        {
            // HP penalty
            if (action.HPCost > 0)
            {
                HP -= action.HPCost;
                /*
                if (IsPlayer)
                    ShowFlyOff(Atlases.UI.DroolIcon);
                */
            }
        }

        // BloodSplashOrigin
        [ScriptProperty]
        public Vector2 BloodSplashOrigin { get; set; }

        // BreathEffectForce
        [ScriptProperty]
        public float BreathEffectForce
        {
            get;
            set
            {
                if (value != field)
                {
                    field = value;
                    RefreshBreathTween();
                }
            }
        }

        // BreathEffectInterval
        [ScriptProperty]
        public int BreathEffectInterval
        {
            get;
            set
            {
                if (value != field)
                {
                    field = value;
                    RefreshBreathTween();
                }
            }
        }

        // CanBuild
        public bool CanBuild(GameThing target)
        {
            if (HeldProp is not Material material)
                return false;

            if (target is not ConstructibleProp cp)
                return false;

            if (cp.CurrentMaterial == cp.RequiredMaterial)
                return false;

            return cp.MaterialType == material.MaterialType;
        }

        // CanInteract
        public override bool CanInteract()
        {
            if (IsPlayer && Session.InteractionContext.HeldItem == null && HeldProp == null)
                return false;

            return base.CanInteract();
        }

        // CanTakeDamage
        public override bool CanTakeDamage()
        {
            if (IsInvulnerable)
                return false;

            if (IsPlayer && Session.CanInterruptScripts)
                return false;

            return base.CanTakeDamage();
        }

        // Charge
        public virtual void Charge(Vector2 destination)
        {
            var state = BodyMachine.FindOrCreateState<BodyChargeState>();
            state.Destination = destination;
            BodyMachine.ChangeState(state.GetType());
        }

        // CombatBehavior
        public CombatBehavior? CombatBehavior { get; }

        // CreepEffectSize
        [ScriptProperty]
        public float CreepEffectSize
        {
            get;
            set
            {
                if (value != field)
                {
                    field = value;
                    RefreshCreepTween();
                }
            }
        }

        // CreepEffectInterval
        [ScriptProperty]
        public int CreepEffectInterval
        {
            get;
            set
            {
                if (value != field)
                {
                    field = value;
                    RefreshCreepTween();
                }
            }
        }

        // Definition
        public override ActorDefinition? Definition { get; }

        // DiscardHeldProp
        [ScriptMethod]
        public void DiscardHeldProp()
        {
            if (HeldProp == null)
                return;

            StopMoving();

            if (HeldProp.MaxHP > 0)
            {
                var thrownObject = new FallingProp(this, HeldProp);
                thrownObject.Fall();
                HeldProp = null;
                lastKnownHoldPosition = null;
            }
            else
            {
                DropHeldProp();
            }
        }

        // DropHeldProp
        [ScriptMethod]
        public void DropHeldProp()
        {
            if (HeldProp == null || Room == null)
                return;

            Room.Children.Add(HeldProp);

            if (lastKnownHoldPosition == null)
            {
                HeldProp.Position = Position;
                HeldProp.Y += HeldProp.RuntimeCollider.BoundingRectangleF.Height;
            }
            else
            {
                HeldProp.Position = lastKnownHoldPosition.Value;
                lastKnownHoldPosition = null;
            }

            HeldProp = null;

            PlaySound(SoundNames.PropPlace);
        }

        // DropItem
        public bool DropItem(Item item)
        {
            if (IsDead)
                return false;

            StopMoving();

            var state = BodyMachine.FindOrCreateState<BodyDropItemState>();
            state.Item = item;
            BodyMachine.ChangeState(state.GetType());

            return true;
        }

        // Energy
        [ScriptProperty]
        public int Energy
        {
            get;
            set
            {
                if (value != field)
                {
                    var previousValue = field;
                    field = Math.Clamp(value, 0, MaxEnergy);
                    OnEnergyChanged(previousValue);
                }
            }
        }

        // ExecuteAction
        public bool ExecuteAction(IAction action, GameThing? target)
        {
            if (IsDead)
                return false;

            StopMoving();

            if (target != null)
            {
                FaceTo(target);

                if (action.ActionKind is ActionKind.Projectile or ActionKind.Proximity)
                {
                    if (target.Verb == Verb.Attack && !IsInAttackLane(target))
                        return false;
                }
            }

            var state = BodyMachine.FindOrCreateState<BodyExecuteActionState>();
            state.Action = action;
            state.Target = target;
            BodyMachine.ChangeState(state.GetType());

            return true;
        }

        // Faction
        [ScriptProperty]
        public Faction Faction
        {
            get;
            set
            {
                if (field != value)
                {
                    field = value;
                    OnFactionChanged();
                }
            }
        } = Faction.Neutral;

        // FastMove
        public bool FastMove { get; private set; }

        // FastMoveFactor
        [ScriptProperty(CodingContext.EntityDeclaration)]
        public float FastMoveFactor { get; set; } = 1;

        // Fatigue
        public bool Fatigue()
        {
            if (Sprite.Animations.Contains(ActorStateNames.Fatigue))
            {
                StopMoving();
                DiscardHeldProp();
                var state = BodyMachine.FindOrCreateState<BodyFatigueState>();
                BodyMachine.ChangeState(state.GetType());
                return true;
            }

            return false;
        }

        // Flee
        public virtual void Flee()
        {
            MoveRandomly();
        }

        // FootstepSound
        [ScriptProperty]
        public Sound? FootstepSound { get; set; }

        // ForceStand
        public void ForceStand()
        {
            BodyMachine.ForceState<BodyStandState>();
        }

        // GetHeldPropPosition
        public Vector2? GetHeldPropPosition()
        {
            return heldPropSprite?.Position;
        }

        // HasSpeechText
        public bool HasSpeechText => speechText != null && speechText.State != SpeechTextState.Hidden;

        // HeldProp
        [ScriptProperty]
        public Prop? HeldProp
        {
            get;
            set
            {
                if (value != field)
                {
                    field = value;

                    if (field != null)
                    {
                        heldPropSprite ??= new Sprite() { PivotOrigin = RectanglePoint.Bottom };
                        heldPropSprite.RenderImage = Atlases.Environment.FindImage(field.GetHeldPropImageName());
                        field.Unparent();
                    }
                    else
                    {
                        heldPropSprite?.RenderImage = null;
                    }
                }
            }
        }

        // Hold
        public void Hold(Prop prop)
        {
            if (IsDead)
                return;

            StopMoving();

            FaceTo(prop);

            var state = BodyMachine.FindOrCreateState<BodyHoldState>();
            state.Target = prop;
            lastKnownHoldPosition = prop.Position;
            BodyMachine.ChangeState(state.GetType());

            if (IsPlayer)
                Session.InteractionContext.HeldItem = null;
        }

        // HurtVoice
        [ScriptProperty]
        public Sound? HurtVoice { get; set; }

        // IsExecutingAction
        public bool IsExecutingAction => BodyMachine.CurrentState is BodyExecuteActionState;

        // IsFatigued
        public bool IsFatigued => BodyMachine.CurrentState is BodyFatigueState;

        // IsFollowingPath
        public bool IsFollowingPath { get; private set; }

        // IsInAttackLane
        public bool IsInAttackLane(GameThing target, int attackLaneThickness = 3)
        {
            float dy = Math.Abs(Y - target.Y);
            return dy <= attackLaneThickness;
        }

        // IsInvulnerable
        public bool IsInvulnerable => blinkTimer?.IsRunning == true;

        // IsLockedByPlayer
        public bool IsLockedByPlayer { get; set; }

        // IsStanding
        public bool IsStanding => BodyMachine.CurrentState is BodyStandState;

        // Label
        public override string Label
        {
            get
            {
                if (IsPlayer && HeldProp != null)
                    return HeldProp.Label;

                return base.Label;
            }
        }

        // MaxEnergy
        [ScriptProperty]
        public int MaxEnergy
        {
            get;
            set
            {
                if (value != field)
                {
                    var prevValue = field;

                    field = value;

                    if (Energy == 0 && prevValue == 0)
                    {
                        Energy = value;
                    }
                    else if (Energy > field)
                    {
                        Energy = field;
                    }
                }
            }
        }

        // MoveAccelerationTime
        [ScriptProperty]
        public float MoveAccelerationTime { get; set; }

        // MoveLurk
        public virtual void MoveLurk(GameThing target)
        {
            if (WalkArea == null)
                return;

            /*
            if (CombatBehavior?.Archetype is not { } arch)
                return;

            // 1. Calculamos la métrica espacial con el jugador
            Vector2 toTarget = target.Position - Position;
            float currentDistance = toTarget.Length();

            if (currentDistance <= 0.1f)
                return;

            // 2. Definimos los parámetros de comportamiento basados en el Arquetipo
            float minLurkDistance = arch.MeleeRange * 1.4f;  // Justo afuera de su rango de ataque
            float maxLurkDistance = arch.MeleeRange * 3f;    // Distancia máxima de acecho proporcional
            float maxStepThisTurn = arch.MeleeRange * 0.75f; // El paso es una fracción de su rango para que sea corto

            Vector2 desiredDirection;

            // 3. Evaluamos la posición en base a su zona de confort
            if (currentDistance > maxLurkDistance)
            {
                // Muy lejos: Acorta distancia en línea recta (como MoveNearby pero a paso corto)
                desiredDirection = toTarget;
                desiredDirection.Normalize();
            }
            else if (currentDistance < minLurkDistance)
            {
                // Muy cerca: Da un paso de retirada para recuperar su distancia de acecho
                desiredDirection = -toTarget;
                desiredDirection.Normalize();
            }
            else
            {
                // En zona de confort: Orbita de costado de forma errática tendiendo a buscar los bordes
                toTarget.Normalize();

                // Calculamos los vectores perpendiculares (izquierda y derecha)
                var perpendicularLeft = new Vector2(-toTarget.Y, toTarget.X);
                var perpendicularRight = new Vector2(toTarget.Y, -toTarget.X);

                // Determinismo espacial para elegir el sentido de la órbita
                bool chooseLeft = (int)(Position.X + Position.Y) % 2 == 0;
                Vector2 orbitDirection = chooseLeft ? perpendicularLeft : perpendicularRight;

                // CRÍTICO: Mezclamos la dirección lateral con un empuje HACIA AFUERA (-toTarget)
                // Esto arrastra al bicho hacia los muros y rincones del WalkArea
                desiredDirection = (orbitDirection * 0.7f) - (toTarget * 0.3f);
                desiredDirection.Normalize();
            }

            // 4. Proyectamos el punto potencial de este turno
            Vector2 potentialTarget = Position + (desiredDirection * maxStepThisTurn);

            // 5. Blindaje geométrico contra los muros del cuarto
            Vector2 bestPoint = WalkArea.Polygon.Clamp(potentialTarget);

            // Evitamos vibraciones rústicas contra los colisionadores
            if (Vector2.Distance(Position, bestPoint) > 4f)
                MoveTo(bestPoint);

            */
        }

        public virtual void MoveNearby(GameThing target)
        {
            var arch = CombatBehavior?.Archetype;
            if (arch == null || WalkArea == null)
                return;

            Vector2 direction = target.Position - Position;
            float currentDistance = direction.Length();

            if (currentDistance <= 0.1f)
                return;

            direction.Normalize();

            // AHORA SÍ: El paso de este turno está limitado por su velocidad de zancada, no por el rango de golpe
            float maxStepThisTurn = arch.MaxStepPerTurn;

            // No queremos que camine sobre el centro del player, frenamos a un margen razonable
            float idealStopDistance = Math.Max(0f, currentDistance - 12f);

            float actualMoveDistance = Math.Min(maxStepThisTurn, idealStopDistance);

            Vector2 potentialTarget = Position + (direction * actualMoveDistance);
            Vector2 bestPoint = WalkArea.Polygon.Clamp(potentialTarget);

            if (Vector2.Distance(Position, bestPoint) > 4f)
                MoveTo(bestPoint);
        }

        // MoveRandomly
        public void MoveRandomly(float maxDistance = 0)
        {
            MoveRandomlyAround(Position, maxDistance);
        }

        // MoveRandomlyAround
        public void MoveRandomlyAround(Vector2 center, float maxDistance = 0)
        {
            if (Room?.WalkArea is WalkArea walkArea)
            {
                Vector2 destination;

                for (var i = 0; i < 10; i++)
                {
                    destination = walkArea.RandomWalkablePoint(Random.Shared);
                    float distFromActor = DistanceTo(destination);
                    float distFromCenter = Vector2.Distance(center, destination);

                    if (distFromActor > 20 && (maxDistance <= 0 || distFromCenter <= maxDistance))
                    {
                        MoveTo(destination);
                        return;
                    }
                }
            }
        }

        // MoveTo
        public MoveToResult MoveTo(Vector2 destination, bool fastMove = false)
        {
            // No path needed
            if (WalkArea == null || IgnoreWalkArea)
            {
                this.FastMove = fastMove;
                return base.MoveTo(destination);
            }

            if (!CanMove)
                return MoveToResult.MoveNotAllowed;

            if (destination == Position || DistanceTo(destination) <= 2)
                return MoveToResult.LessThan2px;

            var path = WalkArea.FindPath(this, destination);

            // No path
            if (path == null || path.Length == 0)
                return MoveToResult.NoPath;

            // Only one path node equals to starting position
            if (path.Length == 1 && path[0] == Position)
                return MoveToResult.LessThan2px;

            this.FastMove = fastMove && HeldProp == null;

            pendingPathNodes.Clear();
            pendingPathNodes.AddRange(path);
            MoveToNextPathNode();

            IsFollowingPath = true;

            if (IsPlayer && MaxHP > 0)
                Session.HUD.DestinationMark.Position = path[^1];

            return MoveToResult.Success;
        }

        // MoveToDestination
        public Vector2? MoveToDestination => pendingPathNodes.Count == 0 ? null : pendingPathNodes[^1];

        // MoveTowards
        public void MoveTowards(Vector2 targetPosition, float maxDistance)
        {
            if (maxDistance <= 0)
                return;

            Vector2 currentPos = Position;
            Vector2 direction = targetPosition - currentPos;
            float distance = direction.Length();

            if (distance > 0.0001f)
            {
                // Si el objetivo está más cerca que el tramo máximo, camina directo al punto final
                // para no sobrepasarlo.
                if (distance <= maxDistance)
                {
                    MoveTo(targetPosition);
                }
                else
                {
                    direction /= distance; // Evita normalize redundante si ya tenías la longitud
                    Vector2 destination = currentPos + (direction * maxDistance);
                    MoveTo(destination);
                }
            }
        }

        // Recharge
        [ScriptMethod]
        public virtual void Recharge()
        {
            Energy = MaxEnergy;
        }

        // ReleaseHeldProp
        public void ReleaseHeldProp()
        {
            if (HeldProp == null || Room == null)
                return;

            ForceStand();
            var state = BodyMachine.FindOrCreateState<BodyPlaceHeldPropState>();
            BodyMachine.ChangeState(state.GetType());
        }

        // RemainsKind
        [ScriptProperty]
        public RemainsKind RemainsKind { get; set; } = RemainsKind.Guts;

        // Say
        public void Say(string text, bool awaitInput, string? soundName)
        {
            speechText ??= new(this);
            speechText.Show(text, awaitInput, soundName);
        }

        // Target
        public Actor? Target => (combatMachine?.CurrentState as CombatAttackState)?.Target;

        // Vibrate
        public void Vibrate(float progress)
        {
            float shakeIntensity = float.Lerp(.1f, .3f, progress);
            float offsetX = (float)((Random.Shared.NextDouble() * 2) - 1) * shakeIntensity;
            float offsetY = (float)((Random.Shared.NextDouble() * 2) - 1) * (shakeIntensity * 0.5f);

            Sprite.Offset = new Vector2(offsetX, offsetY);
        }

        // SpeechColor
        public Color SpeechColor { get; set; } = Color.Transparent;

        // SpeechSound
        [ScriptProperty(CodingContext.EntityDeclaration)]
        public Sound? SpeechSound { get; set; }

        // Stand
        public void Stand(bool enforce = false)
        {
            BodyMachine.ChangeState<BodyStandState>();
        }

        // StartTalking
        public void StartTalking()
        {
            Animate(AnimationNames.Talk, true, AnimationDirection.Forward, false);
        }

        // StartAttackTelegraph
        public void StartAttackTelegraph(CombatIntent intent, float duration)
        {
            switch (intent.TelegraphKind)
            {
                // Animation
                case AttackTelegraphKind.Animation:
                    if (!string.IsNullOrEmpty(intent.TelegraphAnimationName))
                        Animate(intent.TelegraphAnimationName, false, AnimationDirection.Forward, true);
                    break;

                // Vibration
                case AttackTelegraphKind.Vibration:
                    // La lógica de offset que vimos antes la puede controlar el propio Actor o un timer interno
                    break;
            }
        }

        // StopAttackTelegraph
        public void StopAttackTelegraph()
        {
            Sprite.Offset = Vector2.Zero;
        }

        // StopTalking
        public void StopTalking()
        {
            Stand();
        }

        // SuppressMoveBounceEffect
        [ScriptProperty]
        public bool SuppressMoveBounceEffect { get; set; }
    }
}