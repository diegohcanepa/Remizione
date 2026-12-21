using Adberration;
using Adberration.Scripting;
using Engendro;
using Engendro.Audio;
using Engendro.Input;
using Engendro.PathFinding;
using Microsoft.Xna.Framework;
using System;
using System.Collections.Generic;

namespace Remizione
{
    /// <summary> 
    /// GameThing 
    /// </summary>
    public abstract class GameThing : Thing, IHoleArea, ILightSource
    {
        #region Private fields

        private Vector2[] collisionVerticesBuffer = [];
        private bool dieCalled;
        private FloatTween? floatingTween;
        private readonly Polygon holePoly = new();
        private Vector2[] hotspotVerticesBuffer = [];
        private static readonly Vector2 hurtShakeForce = new(1, 0);
        private Vector2Tween? hurtShakeTween;
        private FloatTween? hurtTween;
        private bool isCollisionDirty;
        private bool isHotspotDirty = true;
        private Vector2 knockbackVelocity;
        private const float KnockbackFriction = .90f;
        private Vector2 lastCheckedPosition;
        private FlatMeter? hpMeter;
        private PathNode[]? pathNodes;
        private int renderLayerDepth;
        private readonly ShadowSpot shadowSpot;
        private bool shouldClampToWalkablePosition;

        #endregion

        #region Constructor

        // Constructor
        protected GameThing(GameSession session, string name)
            : base(session, name)
        {
            this.RenderLayer = RenderLayer.Default;
            this.Session = session;
            this.ResistanceTableName = DeclaredName;
            this.shadowSpot = new ShadowSpot(this);
        }

        #endregion

        #region IHoleArea explicit implementation

        // BlocksLineOfSight
        bool IHoleArea.BlocksLineOfSight => BlocksLineOfSight;

        // ClampOutside
        Vector2 IHoleArea.ClampOutside(Vector2 position)
        {
            if (!Collider.IsEmpty)
            {
                InvalidateCollisionPolygons();
                if (holePoly.Contains(position))
                    position = RuntimeCollider.GetClosestPointOnEdge(position);
            }

            return position;
        }

        // CollectPathNodes
        void IHoleArea.CollectPathNodes(IList<PathNode> list)
        {
            InvalidateCollisionPolygons();

            if (Collider.IsEmpty)
                return;

            if (pathNodes == null || pathNodes.Length != Collider.Vertices.Count)
                pathNodes = new PathNode[Collider.Vertices.Count];

            for (int i = 0; i < RuntimeCollider.Vertices.Count; i++)
            {
                // Is point concave?
                if (RuntimeCollider.IsVertexConcave(i))
                    continue;

                // Is point outside walk area
                if (WalkArea != null && !WalkArea.Contains(RuntimeCollider.Vertices[i]))
                    continue;

                if (pathNodes[i] == null)
                    pathNodes[i] = new(RuntimeCollider.Vertices[i]);
                else
                    pathNodes[i].Position = RuntimeCollider.Vertices[i];

                list.Add(pathNodes[i]);
            }
        }

        // Contains
        bool IHoleArea.Contains(Vector2 point)
        {
            InvalidateCollisionPolygons();
            return holePoly.Contains(point);
        }

        // InLineOfSight
        bool IHoleArea.InLineOfSight(Vector2 origin, Vector2 destination)
        {
            InvalidateCollisionPolygons();
            return holePoly.InLineOfSight(origin, destination);
        }

        // IsActive
        bool IHoleArea.IsActive => !Collider.IsEmpty && AffectsPathfinding && IsInCurrentRoom;

        // Polygon
        IPolygon IHoleArea.Polygon => holePoly;

        #endregion

        #region ILightSource implementation

        // BoundingBox
        RectangleF ILightSource.BoundingBox => AttachedLight?.BoundingBox ?? RectangleF.Empty;

        // DrawLights
        void ILightSource.DrawLights(GameTime gameTime, LightBlendMode blendMode)
        {
            if (AttachedLight?.BlendMode == blendMode)
            {
                if (AttachedLightPosition != Vector2.Zero)
                    AttachedLight.Position = this.GetAnchoredPosition(AttachedLightPosition);
                AttachedLight.Draw(gameTime);
            }
        }

        #endregion

        #region Private members

        // ApplySoftSeparation
        private void ApplySoftSeparation()
        {
            // Si YO tengo Collider rígido, ignoro separación suave, estoy en knockback o embistiendo, salgo
            if (IgnoreSoftSeparation || IsDead || !Collider.IsEmpty || knockbackVelocity != Vector2.Zero || IsDealingChargeDamage || Room == null || CollisionSize == Vector2.Zero)
                return;

            // Leemos la masa de esta entidad
            float myMass = Mass;

            for (int i = 0; i < Room.CulledThings.Count; i++)
            {
                if (Room.CulledThings[i] is not GameThing other || other == this)
                    continue;

                // Solo nos separamos de cosas dinámicas con cuerpo físico que participen en separación suave
                if (other.IgnoreSoftSeparation || other.IsDead || !other.Collider.IsEmpty || other.knockbackVelocity != Vector2.Zero || other.IsDealingChargeDamage || other.CollisionSize == Vector2.Zero)
                    continue;

                // Leemos la masa de la otra entidad
                float otherMass = other.Mass;

                // Semiejes
                float myRadiusX = CollisionSize.X * .5f;
                float myRadiusY = CollisionSize.Y * .5f;
                float aspectY = myRadiusX / MathF.Max(0.1f, myRadiusY);

                // Escalamos delta Y
                Vector2 diff = Position - other.Position;
                diff.Y *= aspectY;

                float distSq = diff.LengthSquared();
                float minDistX = myRadiusX + (other.CollisionSize.X * .5f);

                if (distSq > 0 && distSq < (minDistX * minDistX))
                {
                    // El jugador se desplaza, pero no empuja a otros actores (enemigos/NPCs)
                    if (!IsPlayer && other.IsPlayer)
                        continue;

                    float dist = MathF.Sqrt(distSq);

                    Vector2 pushDir = diff / dist;
                    pushDir.Y /= aspectY;

                    float overlap = minDistX - dist;

                    // --- CÁLCULO DE MASA APLICADO ---
                    float myMoveRatio;
                    if (IsPlayer && other is Actor)
                    {
                        myMoveRatio = 1f;
                    }
                    else
                    {
                        float totalMass = myMass + otherMass;

                        // Cuanto más masa tiene el otro respecto al total, más me empuja a mí.
                        myMoveRatio = totalMass > 0f ? (otherMass / totalMass) : 0.5f;
                    }

                    // Aplicamos separación (multiplicador base de ~0.4f para un tacto elástico)
                    Position += pushDir * (overlap * myMoveRatio * 0.4f);
                }
            }
        }

        // CreateHPMeter
        private FlatMeter CreateHPMeter()
        {
            var back = Colors.HPMeter.Back;
            var border = Colors.HPMeter.Border;
            var fore = Colors.HPMeter.Fore;
            var diff = Colors.HPMeter.Diff;

            return new(border, back, fore, diff, new(12, 3), .85f);
        }

        // GetPivotBasedPolyOffset
        private Vector2 GetPivotBasedPolyOffset(Vector2 scale)
        {
            var result = new Vector2(X, Y);

            float width = Sprite.RenderImage != null
                ? Sprite.Width * scale.X
                : (Scale.X != 0f ? BoundingBox.Width / Scale.X * scale.X : 0f);

            float height = Sprite.RenderImage != null
                ? Sprite.Height * scale.Y
                : (Scale.Y != 0f ? BoundingBox.Height / Scale.Y * scale.Y : 0f);

            if (Sprite.Pivot.AtMiddleX)
                result.X -= width * 0.5f;
            else if (Sprite.Pivot.AtRight)
                result.X -= width;

            if (Sprite.Pivot.AtMiddleY)
                result.Y -= height * 0.5f;
            else if (Sprite.Pivot.AtBottom)
                result.Y -= height;

            return result;
        }

        // InvalidateCollisionPolygons
        private void InvalidateCollisionPolygons()
        {
            if (Collider.IsEmpty || !isCollisionDirty)
                return;

            isCollisionDirty = false;

            int vertexCount = Collider.Vertices.Count;

            if (collisionVerticesBuffer.Length != vertexCount)
                collisionVerticesBuffer = new Vector2[vertexCount];

            var currentScale = ColliderPlacement == PlacementMode.Relative && !IsStatic ? Scale : Vector2.One;
            var offset = ColliderPlacement == PlacementMode.Relative ? GetPivotBasedPolyOffset(currentScale) : Vector2.Zero;

            Collider.GetVertices(collisionVerticesBuffer, offset, currentScale);

            holePoly.SetVertices(collisionVerticesBuffer);
            RuntimeCollider.SetVertices(collisionVerticesBuffer, .05f);

            if (ColliderPlacement == PlacementMode.Relative && IsFlippedHorizontally)
            {
                holePoly.FlipHorizontally(X);
                RuntimeCollider.FlipHorizontally(X);
            }
        }

        // InvalidateWalkArea
        private void InvalidateWalkArea()
        {
            WalkArea = !string.IsNullOrWhiteSpace(WalkAreaName) ? (Room?.WalkAreas.Find(WalkAreaName)) : null;

            shouldClampToWalkablePosition = true;
            isCollisionDirty = true;
        }

        // RefreshFloatingForce
        private void RefreshFloatingForce()
        {
            if (FloatingForce > 0 && FloatingForceInterval > 0)
            {
                floatingTween ??= new FloatTween();
                floatingTween.Start(TweenStyle.CubicInOut, 0, FloatingForce, FloatingForceInterval, -1);
            }
            else
            {
                floatingTween?.Stop();
            }
        }

        // ResolveStaticCollisions
        private void ResolveStaticCollisions()
        {
            if (Room == null || !CollisionDetection)
                return;

            if (CollisionSize.X <= 0 || CollisionSize.Y <= 0)
                return;

            float radiusX = CollisionSize.X * .5f;
            float radiusY = CollisionSize.Y * .5f;
            float aspectY = radiusX / MathF.Max(.1f, radiusY);
            float radiusSq = radiusX * radiusX;

            for (int i = 0; i < Room.CulledThings.Count; i++)
            {
                if (Room.CulledThings[i] is not GameThing thing || thing == this)
                    continue;

                if (!thing.CollisionDetection || thing.Collider.IsEmpty)
                    continue;

                if (Altitude > thing.CollisionHeight)
                    continue;

                var poly = thing.RuntimeCollider;

                // --- BROAD-PHASE: Descarte AABB $O(1)$ ---
                // Ampliamos el BoundingBox del polígono por el radio de la entidad
                var bounds = poly.BoundingRectangleF;
                if (Position.X < bounds.Left - radiusX || Position.X > bounds.Right + radiusX ||
                    Position.Y < bounds.Top - radiusY || Position.Y > bounds.Bottom + radiusY)
                {
                    continue; // Está fuera del área de influencia: omitimos Raycasts y pases de aristas
                }

                int vertexCount = poly.Vertices.Count;
                if (vertexCount < 2)
                    continue;

                Vector2 initialScaledPos = new(Position.X, Position.Y * aspectY);
                Vector2 scaledPos = initialScaledPos;

                // 1. Failsafe: Solo se ejecuta si el AABB confirmó proximidad
                if (poly.Contains(Position))
                {
                    Vector2 closestReal = poly.GetClosestPointOnEdge(Position);
                    Vector2 scaledClosest = new(closestReal.X, closestReal.Y * aspectY);

                    Vector2 escapeDir = scaledClosest - scaledPos;
                    float dist = escapeDir.Length();

                    if (dist > 0.0001f)
                    {
                        escapeDir /= dist;
                        scaledPos = scaledClosest + (escapeDir * radiusX);
                    }
                    else
                    {
                        scaledPos.Y -= radiusX;
                    }
                }

                // 2. Resolución de aristas (Narrow-Phase)
                for (int iter = 0; iter < 2; iter++)
                {
                    bool movedThisIter = false;

                    for (int v = 0; v < vertexCount; v++)
                    {
                        Vector2 p1 = poly.Vertices[v];
                        Vector2 p2 = poly.Vertices[(v + 1) % vertexCount];

                        Vector2 sp1 = new(p1.X, p1.Y * aspectY);
                        Vector2 sp2 = new(p2.X, p2.Y * aspectY);

                        Vector2 closestOnSegment = Geometry.GetClosestPointOnSegment(scaledPos, sp1, sp2);
                        Vector2 delta = scaledPos - closestOnSegment;
                        float dSq = delta.LengthSquared();

                        if (dSq > 0f && dSq < radiusSq)
                        {
                            float dist = MathF.Sqrt(dSq);
                            Vector2 pushDir = delta / dist;
                            float overlap = radiusX - dist;

                            scaledPos += pushDir * overlap;
                            movedThisIter = true;
                        }
                    }

                    if (!movedThisIter)
                        break;
                }

                // 3. Aplicación final de posición
                if (scaledPos != initialScaledPos)
                {
                    Position = new Vector2(scaledPos.X, scaledPos.Y / aspectY);
                    OnCollision(thing);
                }
            }
        }

        // SyncHPMeter
        private void SyncHPMeter()
        {
            if (MaxHP < 2)
                return;

            hpMeter ??= CreateHPMeter();
            hpMeter.ShowAmount = true;
            hpMeter.MaximumValue = MaxHP;
            hpMeter.Value = HP;
        }

        // UpdateKnockback
        private void UpdateKnockback(GameTime gameTime)
        {
            if (knockbackVelocity == Vector2.Zero)
                return;

            var dt = (float)gameTime.ElapsedGameTime.TotalSeconds;

            Position += knockbackVelocity * dt;
            knockbackVelocity *= MathF.Pow(KnockbackFriction, dt * 60f);
            if (knockbackVelocity.LengthSquared() < 100f)
                knockbackVelocity = Vector2.Zero;
        }

        #endregion

        #region Protected members

        // BlocksLineOfSight
        protected virtual bool BlocksLineOfSight => false;

        // CanCheckCollisions
        protected virtual bool CanCheckCollisions()
        {
            return CollisionDetection;
        }

        // DropLoot
        protected void DropLoot()
        {
            if (Session.Room is not GameRoom room)
                return;

            if (ItemReward == null)
            {
                if (Definition != null)
                    ItemReward = Session.LootGenerator.RollForLoot(Definition);
            }

            if (ItemReward != null)
                Orb.Drop(ItemReward, room, Position, 1);
        }

        // GetHurtShakeOffset
        protected Vector2 GetHurtShakeOffset()
        {
            return hurtShakeTween?.IsRunning == true ? hurtShakeTween.CurrentValue : Vector2.Zero;
        }

        // GetKnockbackMultiplier
        protected virtual float GetKnockbackMultiplier(GameThing target)
        {
            return 1;
        }

        // OnCollision
        protected virtual void OnCollision(GameThing thing)
        {
        }

        // OnCustomStateChanged
        protected virtual void OnCustomStateChanged()
        {
        }

        // OnDeath
        protected virtual void OnDeath()
        {
        }

        // OnDraw
        protected override void OnDraw(GameTime gameTime)
        {
            if (floatingTween?.IsRunning == true)
                Altitude += floatingTween.CurrentValue;

            if (hurtShakeTween?.IsRunning == true)
                Position += hurtShakeTween.CurrentValue;

            base.OnDraw(gameTime);

            if (hurtShakeTween?.IsRunning == true)
                Position -= hurtShakeTween.CurrentValue;

            if (floatingTween?.IsRunning == true)
                Altitude -= floatingTween.CurrentValue;
        }

        // OnDrawShadow
        protected virtual void OnDrawShadow(GameTime gameTime)
        {
            if (!IsDead)
                shadowSpot.Draw(gameTime);
        }

        // OnFactionChanged
        protected virtual void OnFactionChanged()
        {
        }

        // OnHPChanged
        protected virtual void OnHPChanged(int previousValue)
        {
        }

        // OnIgnoreAttachedLightChanged
        protected virtual void OnIgnoreAttachedLightChanged()
        {
        }

        // OnItemRewardChanged
        protected virtual void OnItemRewardChanged()
        {
        }

        // OnLoad
        protected override void OnLoad()
        {
            base.OnLoad();

            if (shadowSpot.Size > 0 && shadowSpot.AnchorPosition == Vector2.Zero && Sprite.RenderImage != null)
                shadowSpot.AnchorPosition = new Vector2(Sprite.Width / 2, Sprite.Height - .5f);

            isCollisionDirty = true;
            InvalidateCollisionPolygons();
            InvalidateWalkArea();
        }

        // OnTakeDamage
        protected virtual void OnTakeDamage(GameThing attacker, int amount, DamageType damageType)
        {
        }

        // OnTransform
        protected override void OnTransform(TransformChange change)
        {
            base.OnTransform(change);

            isHotspotDirty = true;
            shouldClampToWalkablePosition = true;

            if (change != TransformChange.Altitude)
            {
                isCollisionDirty = true;
                InvalidateCollisionPolygons();
            }
        }

        // OnUnload
        protected override void OnUnload()
        {
            base.OnUnload();
            OpacityFactor = 1;
        }

        // OnUpdate
        protected override void OnUpdate(GameTime gameTime)
        {
            floatingTween?.Update(gameTime);
            hurtTween?.Update(gameTime);
            hurtShakeTween?.Update(gameTime);
            shadowSpot.Update(gameTime);

            if (hpMeter != null)
            {
                hpMeter.Update(gameTime);
                if (IsHPMeterVisible())
                    hpMeter.Position = GetOverheadPosition(new(0, -3));
            }

            // 1. Físicas de knockback y estados de muerte (fuerzas mayores)
            if (IsDead && !dieCalled)
                Die();

            UpdateKnockback(gameTime);

            base.OnUpdate(gameTime);

            // 2. Lógica de Colisiones y Navegación (Solo para entidades dinámicas)
            if (!IsStatic)
            {
                if (shouldClampToWalkablePosition || Position != lastCheckedPosition)
                {
                    ClampToWalkablePosition(); // WalkArea boundaries
                    shouldClampToWalkablePosition = false;
                }

                // 3. Resolución de escenario estático (Círculo vs Polígono)
                if (CanCheckCollisions())
                    ResolveStaticCollisions();

                // 4. Separación de entidades (Círculo vs Círculo)
                ApplySoftSeparation();

                lastCheckedPosition = Position;
            }

            AttachedLight?.Update(gameTime);
        }

        // OnUpdateEmittingSound
        protected override void OnUpdateEmittingSound(SoundInstance instance, float masterVolume)
        {
            Utils.ApplySoundEmitter(this, instance, masterVolume);
        }

        #endregion

        // AffectsPathfinding
        [ScriptProperty]
        public bool AffectsPathfinding { get; set; } = true;

        // AllowDestinationMark
        public bool AllowDestinationMark { get; init; } = true;

        // AllowInteraction
        [ScriptProperty]
        public bool AllowInteraction { get; set; } = true;

        // ApplyStatus
        public void ApplyStatus(StatusType statusType)
        {
            if (IsDead)
                return;

            Statuses ??= new StatusContainer();
            if (Statuses.Apply(statusType))
            {
                TakeDamage(this, DamageType.Status, 1, Vector2.Zero);
                ShowFlyOff(Localization.GetValue(statusType), Colors.Palette.Red, ScaleInfo.Text.Medium.X);
            }
            else if (Atlases.UI.FindImage($"{statusType}Icon") is { } statusIcon)
            {
                ShowFlyOff(statusIcon, ScaleInfo.UIElement.Tiny.X);
            }
        }

        // ApproachBehavior
        [ScriptProperty]
        public ApproachBehavior ApproachBehavior { get; set; }

        // AshCost
        [ScriptProperty]
        public int AshCost
        {
            get;
            set
            {
                if (value != field)
                    field = Math.Max(0, value);
            }
        }

        // AttachedLight
        public Light? AttachedLight { get; set; }

        // AttachedLightPosition
        public Vector2 AttachedLightPosition { get; set; }

        // BodySize
        [ScriptProperty]
        public BodySize BodySize
        {
            get;
            set
            {
                if (value != field)
                {
                    field = value;

                    this.Mass = field switch
                    {
                        BodySize.Small => 10,
                        BodySize.Medium => 30,
                        BodySize.Large => 100,
                        _ => 30
                    };
                }
            }
        } = BodySize.Medium;

        // CanBeHit
        public virtual bool CanBeHit()
        {
            return IsHittable || (MaxHP > 0 && !IsDead);
        }

        // CanInteract
        public virtual bool CanInteract()
        {
            if (Verb == Verb.None || Session.Player == null)
                return false;

            if (!AllowInteraction)
                return false;

            if (IsDead || string.IsNullOrWhiteSpace(Label))
                return false;

            if (Session.SoulMode)
                return false;

            return InteractCondition == null || InteractCondition.Evaluate();
        }

        // CanTakeDamage
        public virtual bool CanTakeDamage()
        {
            return !IsDead;
        }

        // ClampToWalkablePosition
        public void ClampToWalkablePosition()
        {
            if (IgnoreWalkArea)
                return;

            if (WalkArea != null)
            {
                Position = WalkArea.ClampInside(Position, out _);

                for (int i = 0; i < WalkArea.Holes.Count; i++)
                {
                    if (WalkArea.Holes[i].Test())
                        Position = WalkArea.Holes[i].ClampOutside(Position);
                }
            }
        }

        // Collider
        [ScriptProperty]
        public Polygon Collider
        {
            get;
            set
            {
                field = value;
                isCollisionDirty = true;
                InvalidateCollisionPolygons();
            }
        } = new();

        // ColliderPlacement
        [ScriptProperty]
        public PlacementMode ColliderPlacement
        {
            get;
            set
            {
                if (value != field)
                {
                    field = value;
                    isCollisionDirty = true;
                }
            }
        } = PlacementMode.Relative;

        // CollisionSize
        [ScriptProperty]
        public Vector2 CollisionSize { get; set; }

        // CollisionDetection
        [ScriptProperty]
        public bool CollisionDetection { get; set; } = true;

        // CollisionHeight
        [ScriptProperty]
        public int CollisionHeight { get; set; }

        // CustomState
        [ScriptProperty]
        public int CustomState
        {
            get;
            set
            {
                if (value != field)
                {
                    field = value;
                    OnCustomStateChanged();
                }
            }
        }

        // Definition
        public virtual ThingDefinition? Definition { get; }

        // Die
        [ScriptMethod]
        public void Die()
        {
            if (dieCalled)
                return;

            dieCalled = true;

            HP = int.MinValue;

            if (DeathSound?.PopInstance() is SoundInstance deathSoundInstance)
            {
                Utils.ApplySoundEmitter(this, deathSoundInstance, deathSoundInstance.GetEffectiveVolume());
                deathSoundInstance.Play();
            }

            OnDeath();

            if (!IsPlayer)
            {
                if (Definition?.AshReward > 0)
                {
                    Session.PlayerData.Ashes += Definition.AshReward;
                    var text = $"+{Definition.AshReward} {Localization.GetValue(PlayerStat.Ashes)}";
                    Session.ObjectPools.FlyOffs.Get()?.ShowText(GetOverheadPosition(), text, Colors.Palette.Text, ScaleInfo.Text.Medium.X, 2000);
                }

                DropLoot();
            }
        }

#if DEBUG
        // DrawBox
        private static void DrawBox(RectangleF bounds, Color color)
        {
            EngendroGame.Instance.Shapes.DrawRectangle(bounds, color);
        }

        // DrawDebugBoxes
        public void DrawDebugBoxes()
        {
            if (ShowColliders)
            {
                if (CollisionSize != Vector2.Zero)
                {
                    var pos = Position;

                    pos.X -= CollisionSize.X / 2;
                    pos.Y -= CollisionSize.Y / 2;
                    DrawBox(new RectangleF(pos, CollisionSize), Color.Red * .2f);
                }
                else
                    DrawBox(holePoly.BoundingRectangleF, Color.Red * .2f);
            }

            if (ShowHotspots)
                DrawBox(RuntimeHotspot.BoundingRectangleF, Color.Purple * .2f);

            if (ShowBoundingBoxes)
                Game.Shapes.DrawFrame(BoundingBox, Color.Yellow * .2f, .2f);

            if (RoomEditor.SelectedThing == this)
                Game.Shapes.DrawFrame(BoundingBox, Color.Green * .3f, .25f);
        }

        // ShowBoundingBoxes
        public static bool ShowBoundingBoxes { get; set; }

        // ShowColliders
        public static bool ShowColliders { get; set; }

        // ShowHotspots
        public static bool ShowHotspots { get; set; }
#endif

        // DeathSound
        [ScriptProperty]
        public Sound? DeathSound { get; set; }

        // DistanceToTarget
        public float DistanceToTarget(GameThing target)
        {
            if (target.X < X)
                return Vector2.Distance(target.RuntimeHotspot.BoundingRectangleF.GetPoint(RectanglePoint.RightBottom), RuntimeHotspot.BoundingRectangleF.GetPoint(RectanglePoint.LeftBottom));
            else
                return Vector2.Distance(target.RuntimeHotspot.BoundingRectangleF.GetPoint(RectanglePoint.LeftBottom), RuntimeHotspot.BoundingRectangleF.GetPoint(RectanglePoint.RightBottom));
        }

        // DrawMeter
        public virtual void DrawMeter(GameTime gameTime)
        {
            if (IsHPMeterVisible())
                hpMeter?.Draw(gameTime);
        }

        // DrawShadow
        public void DrawShadow(GameTime gameTime)
        {
            if (!IsDead)
                OnDrawShadow(gameTime);
        }

        // FaceTo
        public void FaceTo(GameThing target)
        {
            if (target != this)
            {
                if (target.Sprite.RenderImage == null)
                    FaceTo(target.RuntimeHotspot.BoundingRectangleF.GetPoint(RectanglePoint.Bottom));
                else
                    FaceTo(target.Position);
            }
        }

        // FaceTo
        public void FaceTo(Vector2 position)
        {
            Direction = X < position.X ? FacingDirection.Right : FacingDirection.Left;
        }

        // FloatingForce
        [ScriptProperty]
        public float FloatingForce
        {
            get;
            set
            {
                if (value != field)
                {
                    field = value;
                    RefreshFloatingForce();
                }
            }
        }

        // FloatingForceInterval
        [ScriptProperty]
        public int FloatingForceInterval
        {
            get;
            set
            {
                if (value != field)
                {
                    field = value;
                    RefreshFloatingForce();
                }
            }
        } = 1000;

        // GetApproachPosition
        public Vector2 GetApproachPosition(GameThing requester, ApproachBehavior? behavior = null)
        {
            behavior ??= this.ApproachBehavior;

            if (behavior == ApproachBehavior.None)
                return Vector2.Zero;

            // 1. Override manual
            if (StandPoint != Vector2.Zero)
            {
                if (HotspotPlacement == PlacementMode.Absolute || behavior is ApproachBehavior.StandPoint)
                    return StandPoint;
                else
                    return this.GetAnchoredPosition(StandPoint);
            }

            // 2. Semiancho físico en el suelo del que camina
            float requesterHalfWidth;
            if (requester.CollisionSize.X > 0)
                requesterHalfWidth = requester.CollisionSize.X * .5f;
            else if (!requester.RuntimeHotspot.IsEmpty)
                requesterHalfWidth = requester.RuntimeHotspot.BoundingRectangleF.Width * .5f;
            else
                requesterHalfWidth = requester.BoundingBox.Width * .5f;

            // Margen extra: evita el umbral exacto de ApplySoftSeparation y da aire para dialogar con Actors
            const float SafeMargin = 1.5f;
            float spacing = requesterHalfWidth + (this is Actor ? 3f : SafeMargin);

            // 3. Límites horizontales efectivos del destino en el piso
            float leftEdge;
            float rightEdge;
            float centerX = Position.X;
            float targetY = Position.Y;

            if (CollisionSize != Vector2.Zero)
            {
                float halfWidth = CollisionSize.X * .5f;
                leftEdge = Position.X - halfWidth;
                rightEdge = Position.X + halfWidth;
            }
            else
            {
                var bounds = RuntimeHotspot.IsEmpty ? BoundingBox : RuntimeHotspot.BoundingRectangleF;

                if (!Collider.IsEmpty)
                {
                    var colBounds = RuntimeCollider.BoundingRectangleF;
                    bounds = bounds.IsEmpty ? colBounds : RectangleF.Union(bounds, colBounds);
                }

                leftEdge = bounds.Left;
                rightEdge = bounds.Right;
                centerX = bounds.Center.X;

                if (behavior == ApproachBehavior.Over && !bounds.IsEmpty)
                    targetY = bounds.Center.Y;
            }

            // 4. Cálculo de posición según comportamiento
            float targetX = behavior switch
            {
                ApproachBehavior.Behind => Direction == FacingDirection.Left ? rightEdge + spacing : leftEdge - spacing,

                ApproachBehavior.FaceToFace => Direction == FacingDirection.Left ? leftEdge - spacing : rightEdge + spacing,

                ApproachBehavior.ClosestSide => requester.X < centerX ? leftEdge - spacing : rightEdge + spacing,

                ApproachBehavior.OppositeToClosestSide => requester.X < centerX ? rightEdge + spacing : leftEdge - spacing,

                ApproachBehavior.InFront or ApproachBehavior.Over => centerX,

                _ => Position.X
            };

            // Evitar bloqueo por ApplySoftSeparation si se usa InFront entre dos entidades con CollisionSize
            if (behavior == ApproachBehavior.InFront && CollisionSize != Vector2.Zero && requester.CollisionSize != Vector2.Zero)
            {
                float minDistY = (CollisionSize.Y + requester.CollisionSize.Y) * 0.5f + SafeMargin;
                targetY = Position.Y + (requester.Y < Position.Y ? -minDistY : minDistY);
            }

            var candidate = new Vector2(targetX, targetY);

            // 5. Fallback automático si el flanco elegido cae fuera del WalkArea
            var walkArea = requester.Room?.WalkArea;
            if (walkArea != null && !walkArea.IsWalkableAt(candidate))
            {
                if (behavior is ApproachBehavior.ClosestSide or ApproachBehavior.FaceToFace or ApproachBehavior.Behind)
                {
                    float mirroredX = targetX < centerX
                        ? rightEdge + spacing
                        : leftEdge - spacing;

                    var mirroredCandidate = new Vector2(mirroredX, targetY);
                    if (walkArea.IsWalkableAt(mirroredCandidate))
                        return mirroredCandidate;
                }

                return walkArea.GetWalkablePoint(candidate);
            }

            return candidate;
        }

        // GetFootstepSound
        public Sound? GetFootstepSound(Vector2 position)
        {
            return RuntimeCollider?.Contains(position) == true ? TerrainSound : null;
        }

        // GetOverheadPosition
        public Vector2 GetOverheadPosition()
        {
            return GetOverheadPosition(Vector2.Zero);
        }

        // GetOverheadPosition
        public Vector2 GetOverheadPosition(Vector2 offset)
        {
            // Origin
            if (OverheadOrigin == Vector2.Zero)
                return BoundingBox.GetPoint(RectanglePoint.Top, offset);
            else
                return this.GetAnchoredPosition(OverheadOrigin + offset);
        }

        /// <summary>
        /// Calcula la posición navegable más cercana para realizar un ataque de rango/lanzamiento,
        /// respetando la tolerancia vertical en Y y asegurando que el personaje quede dentro del 
        /// rango permitido en X (ni demasiado lejos ni demasiado cerca).
        /// </summary>
        public Vector2? GetRangedApproachPosition(Actor actor, float maxDistanceX, float minDistanceX, float yTolerance)
        {
            Vector2 targetPos = this.Position;
            Vector2 playerPos = actor.Position;

            // 1. Determinar el lado (izquierda o derecha) donde está el jugador respecto al target
            float directionX = playerPos.X >= targetPos.X ? 1f : -1f;

            // 2. Definir la Y objetivo:
            // Si el jugador ya está dentro de la franja de tolerancia Y, mantiene su Y actual.
            // Si está fuera, busca la frontera más cercana de esa franja.
            float targetY = playerPos.Y;
            float deltaY = Math.Abs(playerPos.Y - targetPos.Y);

            if (deltaY > yTolerance)
            {
                targetY = playerPos.Y > targetPos.Y
                    ? targetPos.Y + yTolerance
                    : targetPos.Y - yTolerance;
            }

            // 3. Definir la X objetivo:
            float deltaX = Math.Abs(playerPos.X - targetPos.X);
            float targetX = playerPos.X;

            // Si la distancia X actual es mayor al rango máximo, se acerca al límite exterior.
            if (deltaX > maxDistanceX)
            {
                targetX = targetPos.X + (directionX * maxDistanceX);
            }
            // Si está demasiado cerca del target (menos que la distancia mínima), retrocede hasta la distancia mínima.
            else if (deltaX < minDistanceX)
            {
                targetX = targetPos.X + (directionX * minDistanceX);
            }

            var candidatePosition = new Vector2(targetX, targetY);

            // 4. Validar si la posición candidata es navegable en el mapa.
            var gameRoom = actor.Room;
            var walkArea = gameRoom?.WalkArea;

            if (walkArea == null)
                return null;

            if (walkArea.IsWalkableAt(candidatePosition))
                return candidatePosition;

            // Fallback: si el punto exacto no es caminable (ej. hay una pared detrás al retroceder), busca el punto libre más próximo.
            return walkArea.GetWalkablePoint(candidatePosition);
        }

        // HasItemReward
        [ScriptProperty]
        public bool HasItemReward => ItemReward != null;

        // HasLineOfSightTo
        public bool HasLineOfSightTo(GameThing target)
        {
            return Room?.WalkArea == null || Room.WalkArea.HasLineOfSight(Position, target.Position, RaycastContext.LineOfSight, this, out _);
        }

        // HitTest
        public bool HitTest(Vector2 value)
        {
            if (HitTestPolygon == TestPolygon.Hotspot)
                return RuntimeHotspot.Contains(value);
            else
                return (this as IHoleArea).Contains(value);
        }

        // HitTestPolygon
        [ScriptProperty]
        public TestPolygon HitTestPolygon { get; set; }

        // HomePosition
        public Vector2 HomePosition { get; set; }

        // Hotspot
        [ScriptProperty]
        public Polygon Hotspot { get; set; } = new();

        // HotspotPlacement
        [ScriptProperty]
        public PlacementMode HotspotPlacement
        {
            get;
            set
            {
                if (value != field)
                {
                    field = value;
                    isHotspotDirty = true;
                }
            }
        } = PlacementMode.Relative;

        // HP
        [ScriptProperty]
        public int HP
        {
            get;
            set
            {
                if (value != field)
                {
                    var previousValue = field;

                    field = Math.Min(value, MaxHP);

                    if (field > 0)
                        dieCalled = false;

                    OnHPChanged(previousValue);
                    SyncHPMeter();
                }
            }
        }

        // HPMeterDisplayMode
        [ScriptProperty]
        public HPMeterDisplayMode HPMeterDisplayMode { get; set; }

        // HPRatio
        [ScriptProperty]
        public float HPRatio => (float)HP / MaxHP;

        // HurtSound
        [ScriptProperty]
        public Sound? HurtSound { get; set; }

        // IgnoreAttachedLight
        [ScriptProperty]
        public bool IgnoreAttachedLight
        {
            get;
            set
            {
                if (field != value)
                {
                    field = value;
                    OnIgnoreAttachedLightChanged();
                }
            }
        }

        // IgnoreKnockback
        [ScriptProperty]
        public bool IgnoreKnockback { get; set; }

        // IgnoreSoftSeparation
        [ScriptProperty]
        public bool IgnoreSoftSeparation { get; set; }

        // IgnoreWalkArea
        [ScriptProperty]
        public bool IgnoreWalkArea { get; set; } = true;

        // Illuminates
        public bool Illuminates(Vector2 point)
        {
            return IsEmittingLight && AttachedLight != null && AttachedLight.Illuminates(point);
        }

        // InteractCondition
        [ScriptProperty]
        public FlagCondition? InteractCondition { get; set; }

        // IsBehind
        public bool IsBehind(GameThing thing)
        {
            if (thing.Direction == FacingDirection.Right && X < thing.X)
                return true;

            else if (thing.Direction == FacingDirection.Left && X > thing.X)
                return true;

            else
                return false;
        }

        // IsDead
        [ScriptProperty]
        public bool IsDead => (HP <= 0 && MaxHP > 0) || (HP == int.MinValue);

        // IsDealingChargeDamage
        public bool IsDealingChargeDamage { get; set; }

        // IsEmittingLight
        public bool IsEmittingLight => AttachedLight?.IsEmitting == true && !IgnoreAttachedLight;

        // IsFacingTarget
        public bool IsFacingTarget(GameThing target)
        {
            float directionToTarget = target.Position.X - this.Position.X;
            if (directionToTarget == 0)
                return true;

            return (directionToTarget > 0 && this.Direction == FacingDirection.Right) ||
                   (directionToTarget < 0 && this.Direction == FacingDirection.Left);
        }

        // IsHittable
        [ScriptProperty]
        public bool IsHittable { get; set; }

        // IsHPMeterVisible
        public virtual bool IsHPMeterVisible()
        {
            if (IsPlayer || hpMeter == null || IsDead)
                return false;

            if (HPMeterDisplayMode == HPMeterDisplayMode.DamageOnly)
                return hpMeter.IsAnimating;
            else
                return Session.InteractionContext.Target == this || hpMeter.IsAnimating;
        }

        // IsIlluminated
        public bool IsIlluminated => Room?.IsIlluminated(this) == true;

        // IsKickable
        [ScriptProperty]
        public bool IsKickable { get; set; }

        // IsKnockbackInProgress
        public bool IsKnockbackInProgress => knockbackVelocity != Vector2.Zero;

        // IsMouseOver
        public bool IsMouseOver()
        {
            if (InputManager.DefaultPlayer.LastInputMethod != InputMethod.Mouse)
                return false;

            if (RuntimeHotspot.IsEmpty)
                return BoundingBox.Contains(InputManager.DefaultPlayer.Mouse.WorldPosition(Session.Camera));
            else
                return RuntimeHotspot.Contains(InputManager.DefaultPlayer.Mouse.WorldPosition(Session.Camera));
        }

        // IsPlayer
        [ScriptProperty]
        public bool IsPlayer => Session.Player == this;

        // IsStatic
        [ScriptProperty]
        public bool IsStatic
        {
            get;
            set
            {
                if (value != field)
                {
                    field = value;
                    isCollisionDirty = true;
                }
            }
        }

        // ItemReward
        public ItemDefinition? ItemReward
        {
            get;
            set
            {
                if (value != field)
                {
                    field = value;
                    ItemRewardAmount = field == null ? 0 : 1;
                    OnItemRewardChanged();
                }
            }
        }

        // ItemRewardAmount
        public int ItemRewardAmount
        {
            get;
            set
            {
                if (value != field)
                    field = Math.Max(0, value);
            }
        }

        // ItemRewardName
        [ScriptProperty]
        public string ItemRewardName
        {
            get => ItemReward?.Name ?? string.Empty;
            set
            {
                if (value != ItemRewardName)
                    ItemReward = GameData.Items.Find(value);
            }
        }

        // Label
        public virtual string Label { get; private set; } = string.Empty;

        // LabelKey
        [ScriptProperty]
        public string LabelKey
        {
            get;
            set
            {
                if (value != field)
                {
                    field = value;
                    Label = TextRepository.GetValue(LabelKey);
                }
            }
        } = string.Empty;

        // Mass
        public float Mass { get; private set; } = 30f;

        // MaxHP
        [ScriptProperty]
        public int MaxHP
        {
            get;
            set
            {
                if (value != field)
                {
                    field = value;

                    if (HP == 0)
                    {
                        HP = field;
                    }
                    else if (HP > field)
                    {
                        HP = field;
                    }

                    SyncHPMeter();
                }
            }
        }

        // OverheadOrigin
        [ScriptProperty]
        public Vector2 OverheadOrigin { get; set; }

        // Reheal
        [ScriptMethod]
        public virtual void Reheal()
        {
            HP = MaxHP;
        }

        // RenderLayer
        [ScriptProperty]
        public RenderLayer RenderLayer
        {
            get;
            set
            {
                if (value != field)
                {
                    field = value;
                    renderLayerDepth = (int)field;
                }
            }
        }

        // RenderLayerDepth
        public override int RenderLayerDepth => renderLayerDepth;

        // ResistanceTableName
        [ScriptProperty]
        public string ResistanceTableName { get; set; }

        // Room
        public new GameRoom? Room => Parent as GameRoom;

        // RuntimeCollider
        public Polygon RuntimeCollider
        {
            get
            {
                InvalidateCollisionPolygons();
                return field;
            }
        } = new();

        // RuntimeHotspot
        public Polygon RuntimeHotspot
        {
            get
            {
                if (HotspotPlacement == PlacementMode.Absolute)
                {
                    isHotspotDirty = false;
                    return Hotspot;
                }

                if (isHotspotDirty)
                {
                    if (Hotspot.IsEmpty)
                    {
                        field.Clear();
                    }
                    else if (HotspotPlacement == PlacementMode.Relative)
                    {
                        var offset = GetPivotBasedPolyOffset(Scale);
                        offset.Y -= Altitude;

                        int vertexCount = Hotspot.Vertices.Count;

                        // Validación y reúso del buffer
                        if (hotspotVerticesBuffer.Length != vertexCount)
                        {
                            hotspotVerticesBuffer = new Vector2[vertexCount];
                        }

                        Hotspot.GetVertices(hotspotVerticesBuffer, offset, Scale);
                        field.SetVertices(hotspotVerticesBuffer);

                        if (IsFlippedHorizontally)
                            field.FlipHorizontally(X);
                    }

                    isHotspotDirty = false;
                }

                return field;
            }
        } = new();

        // Session
        public new GameSession Session { get; }

        // ShadowSpotSize
        [ScriptProperty]
        public int ShadowSpotSize
        {
            get => shadowSpot.Size;
            set => shadowSpot.Size = value;
        }

        // ShowFlyOff
        public FlyOff? ShowFlyOff(AtlasImage image, float scale = 1)
        {
            if (Session.ObjectPools.FlyOffs.Get() is FlyOff flyOff)
            {
                flyOff.ShowIcon(GetOverheadPosition(), image, scale);
                return flyOff;
            }

            return null;
        }

        // ShowFlyOff
        public FlyOff? ShowFlyOff(string text, Color color)
        {
            return ShowFlyOff(text, color, ScaleInfo.Text.Medium.X);
        }

        // ShowFlyOff
        public FlyOff? ShowFlyOff(string text, Color color, float scale, Vector2? origin = null)
        {
            if (Session.ObjectPools.FlyOffs.Get() is FlyOff flyOff)
            {
                flyOff.ShowText(origin ?? GetOverheadPosition(new(0, -3)), text, color, scale, 2500);
                return flyOff;
            }

            return null;
        }

        // StandPoint
        [ScriptProperty]
        public Vector2 StandPoint { get; set; }

        // Statuses
        public StatusContainer? Statuses { get; private set; }

        // TakeDamage
        public int TakeDamage(GameThing attacker, DamageType damageType, int amount, Vector2 knockbackForce)
        {
            // Si la cantidad es 0 o negativa, no hay interacción de daño.
            if (!CanTakeDamage())
                return 0;

            StopMoving();

            // ---------------------------------------------------------
            // 1. FEEDBACK INICIAL
            // ---------------------------------------------------------
            // Esto ocurre SIEMPRE que hay un impacto válido, aunque sea indestructible.

            // Sonido de dolor o impacto
            if (HurtSound != null)
                PlaySound(HurtSound);

            // Shake: El objeto tiembla por el golpe
            hurtShakeTween ??= new();
            hurtShakeTween.Start(TweenStyle.Linear, Vector2.Zero, hurtShakeForce, 40, 4);

            // ---------------------------------------------------------
            // 2. LÓGICA DE SALUD (Solo si es Destructible)
            // ---------------------------------------------------------

            // Aquí es donde manejamos el MaxHP == 0
            if (MaxHP > 0)
            {
                // Aplicar resistencias
                //amount = (int)(amount * GetResistanceModifier(damageType));

                // Clamp para no restar más de lo que tiene
                if (amount > HP)
                    amount = HP;

                // Si después de la resistencia el daño es 0, salimos de la lógica de HP
                //if (amount > 0)
                {
                    HP -= amount;

                    if (!IsDead)
                    {
                        hurtTween ??= new();
                        hurtTween.Start(TweenStyle.Linear, 0, 1, 150, 2);
                    }
                    else
                    {
                        Die();
                    }

                    OnTakeDamage(attacker, amount, damageType);

                    if (IsPlayer && amount > 0 && damageType != DamageType.Status)
                    {
                        var damageAmount = Math.Abs(amount);
                        for (var i = 0; i < damageAmount; i++)
                        {
                            ShowFlyOff(Atlases.UI.HeartIcon, ScaleInfo.UIElement.Tiny.X);
                        }
                    }

                    if (attacker.IsPlayer)
                        Session.Camera.ShakeHorizontally(TweenStyle.Linear, 1.5f, 40, 6);
                }
            }
            else
            {
                // Lógica para Indestructibles (MaxHP == 0)
                // Opcional: Sonido de "Metal/Rebote" o palabra "BLOCK"
            }

            // ---------------------------------------------------------
            // 3. Knockback
            // ---------------------------------------------------------
            if (!IsDead && MaxHP > 0 && knockbackForce != Vector2.Zero && !IgnoreKnockback)
            {
                knockbackForce *= attacker.GetKnockbackMultiplier(this);

                Vector2 pushDirection = Position - attacker.Position;
                pushDirection = pushDirection != Vector2.Zero
                    ? Vector2.Normalize(pushDirection)
                    : new Vector2(1, 0);

                float calculatedSpeed = knockbackForce.Length() * 5f;

                // Descartar impulsos insignificantes (deadzone) en lugar de inflarlos
                if (calculatedSpeed >= 2)
                    knockbackVelocity = pushDirection * calculatedSpeed;
            }

            return amount;
        }

        // TerrainParticleColor
        [ScriptProperty]
        public Color TerrainParticleColor { get; set; }

        // TerrainSound
        [ScriptProperty]
        public Sound? TerrainSound { get; set; }

        // Verb
        [ScriptProperty]
        public Verb Verb { get; set; }

        // WalkArea
        public WalkArea? WalkArea
        {
            get => field ?? Room?.WalkArea;
            private set;
        }

        // WalkAreaName
        [ScriptProperty]
        public string WalkAreaName
        {
            get; set
            {
                if (value != field)
                {
                    field = value;
                    InvalidateWalkArea();
                }
            }
        } = string.Empty;
    }
}