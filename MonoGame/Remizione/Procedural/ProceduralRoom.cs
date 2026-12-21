using Adberration;
using Engendro;
using Engendro.Collections;
using Microsoft.Xna.Framework;
using System;
using System.Collections.Generic;
using System.Xml;

namespace Remizione
{
    /// <summary>
    /// ProceduralRoom
    /// </summary>
    public class ProceduralRoom : GameRoom
    {
        #region Private fields

        private int darkCycleCount = -1;
        private readonly List<Vector2> occupiedPositions = [];
        private readonly record struct SavedClone(string DeclaredName, int HP, Vector2 Position, Vector2 HomePosition, float expiresAt);
        private readonly List<SavedClone> savedClones = [];
        private readonly CounterBank spawnCounter = new();

        #endregion

        #region Constructor

        // Constructor
        public ProceduralRoom(GameSession session, string name)
            : base(session, name)
        {
            this.Definition = GameData.Rooms.Get(name);
            this.LightingSystem = true;
            this.UnloadMode = UnloadMode.Manual;
            //this.Zoom = 1.2f;
        }

        #endregion

        #region Private members

        // CleanupAnnonymousThings
        private void CleanupAnnonymousThings(RectangleF safeArea)
        {
            var list = new List<Entity>();

            for (var i = 0; i < Children.Count; i++)
            {
                if (Children[i].InstanceKind == EntityInstanceKind.Anonymous)
                {
                    if (!safeArea.Intersects(Children[i].BoundingBox))
                        list.Add(Children[i]);
                }
            }

            for (var i = 0; i < list.Count; i++)
            {
                list[i].Unparent();
            }
        }

        // GetCandidateDefinitions
        private List<TDefinition> GetCandidateDefinitions<TDefinition>(IList<TDefinition> definitions)
            where TDefinition : ThingDefinition
        {
            var outList = new List<TDefinition>();

            for (int i = 0; i < definitions.Count; i++)
            {
                var definition = definitions[i];

                if (definition.SpawnWeight <= 0)
                    continue;

                if (!Session.UnlockManager.IsUnlocked(definition.Name))
                    continue;

                if (Session.GetProceduralThing(definition.Name) == null)
                    continue;

                if (!TagScope.Test(definition.Scope, Definition.Tags))
                    continue;

                outList.Add(definition);
            }

            return outList;
        }

        // IsPositionOccupied
        private bool IsPositionOccupied(Vector2 position, RectangleF safeArea, float minDistance = 20f)
        {
            if (safeArea.Contains(position))
                return true;

            float minDistanceSq = minDistance * minDistance;
            for (int i = 0; i < occupiedPositions.Count; i++)
            {
                if (Vector2.DistanceSquared(position, occupiedPositions[i]) < minDistanceSq)
                    return true;
            }

            return false;
        }

        // PopulatePlaceholders
        private int PopulatePlaceholders<TDefinition>(List<Placeholder> placeholders, IList<TDefinition> candidates, RectangleF safeArea)
            where TDefinition : ThingDefinition
        {
            if (placeholders.Count == 0 || candidates.Count == 0)
                return 0;

            int spawnedCount = 0;
            var shuffled = new List<Placeholder>(placeholders);
            shuffled.Shuffle(Session.Random);

            for (int i = 0; i < shuffled.Count; i++)
            {
                var ph = shuffled[i];

                if (safeArea.Contains(ph.Position))
                    continue;

                if (!ph.FillChance.Roll(Session.Random))
                    continue;

                var phTable = new ChanceTable();

                for (int j = 0; j < candidates.Count; j++)
                {
                    var def = candidates[j];

                    if (!def.RequiresPlaceholder)
                        continue;

                    if (ph.AllowTags.Count > 0 && !ph.AllowTags.Intersects(def.Tags))
                        continue;

                    if (!def.PassesMaxPerRoomConstraint(spawnCounter.GetCount(def.Name)))
                        continue;

                    phTable.Add(def.Name, def.SpawnWeight, def);
                }

                if (phTable.Count == 0)
                    continue;

                if (phTable.GetItem(Session.Random)?.Context is TDefinition chosen)
                {
                    SpawnThing<GameThing>(chosen.Name, ph.Position);
                    spawnedCount++;
                }
            }

            return spawnedCount;
        }

        // RestoreSavedClones
        private void RestoreSavedClones()
        {
            if (savedClones.Count == 0)
                return;

            spawnCounter.Clear();
            occupiedPositions.Clear();

            for (int i = 0; i < savedClones.Count; i++)
            {
                var saved = savedClones[i];
                var instance = Session.CreateThingClone<GameThing>(saved.DeclaredName);
                instance.HP = saved.HP;
                instance.HomePosition = saved.HomePosition;
                instance.Position = saved.Position;

                if (instance is IExpirable expirable)
                    expirable.ExpiresAt = saved.expiresAt;

                Children.Add(instance);

                spawnCounter.Increment(saved.DeclaredName);
                occupiedPositions.Add(saved.Position);
            }

            savedClones.Clear();
        }

        // SpawnActorPack
        private void SpawnActorPack(ActorDefinition definition, Vector2 anchorPosition, RectangleF safeArea)
        {
            int packSize = definition.RollPackSize(Session.Random);
            SpawnThing<Actor>(definition.Name, anchorPosition);

            for (int i = 1; i < packSize; i++)
            {
                float angle = Session.Random.NextSingle() * MathHelper.TwoPi;
                float radius = 8f + (Session.Random.NextSingle() * 16f);
                var offset = new Vector2(MathF.Cos(angle) * radius, MathF.Sin(angle) * radius);
                var memberPosition = anchorPosition + offset;

                if (WalkArea == null || !WalkArea.Polygon.Contains(memberPosition) || safeArea.Contains(memberPosition))
                    memberPosition = anchorPosition;

                SpawnThing<Actor>(definition.Name, memberPosition, countTowardsLimit: false);
            }
        }

        // SpawnActors
        private void SpawnActors(RectangleF safeArea)
        {
            var candidates = GetCandidateDefinitions(GameData.Actors);
            if (candidates.Count == 0)
                return;

            var actorPlaceholders = Definition.GetPlaceholders(PlaceholderContentType.Actor);
            PopulatePlaceholders(actorPlaceholders, candidates, safeArea);

            if (WalkArea == null || Definition.MaxActors <= 0)
                return;

            var table = new ChanceTable();
            for (int i = 0; i < candidates.Count; i++)
            {
                var def = candidates[i];
                if (!def.RequiresPlaceholder && def.PassesMaxPerRoomConstraint(spawnCounter.GetCount(def.Name)))
                    table.Add(def.Name, def.SpawnWeight, def);
            }

            if (table.Count == 0)
                return;

            int targetCount = Session.Random.Next(Definition.MinActors, Definition.MaxActors + 1);
            int safetyAttempts = Math.Max(10, targetCount * 6);

            while (targetCount > 0 && safetyAttempts > 0 && table.Count > 0)
            {
                safetyAttempts--;

                Vector2 spawnPosition = WalkArea.RandomWalkablePoint(Session.Random);
                if (spawnPosition == Vector2.Zero || IsPositionOccupied(spawnPosition, safeArea, 20f))
                    continue;

                if (table.GetItem(Session.Random)?.Context is not ActorDefinition chosen)
                    continue;

                SpawnActorPack(chosen, spawnPosition, safeArea);
                targetCount--;

                if (!chosen.PassesMaxPerRoomConstraint(spawnCounter.GetCount(chosen.Name)))
                    table.Remove(chosen.Name);
            }
        }

        // SpawnPropLayer
        private void SpawnPropLayer(ChanceTable table, int minCount, int maxCount, float minDistance, RectangleF safeArea)
        {
            if (table.Count == 0 || maxCount <= 0)
                return;

            int targetCount = Session.Random.Next(minCount, maxCount + 1);
            int safetyAttempts = Math.Max(10, targetCount * 6);

            while (targetCount > 0 && safetyAttempts > 0 && table.Count > 0)
            {
                safetyAttempts--;

                Vector2 spawnPosition = WalkArea!.RandomWalkablePoint(Session.Random);
                if (spawnPosition == Vector2.Zero || IsPositionOccupied(spawnPosition, safeArea, minDistance))
                    continue;

                if (table.GetItem(Session.Random)?.Context is not PropDefinition chosen)
                    continue;

                SpawnThing<Prop>(chosen.Name, spawnPosition);
                targetCount--;

                if (!chosen.PassesMaxPerRoomConstraint(spawnCounter.GetCount(chosen.Name)))
                    table.Remove(chosen.Name);
            }
        }

        // SpawnProps
        private void SpawnProps(RectangleF safeArea)
        {
            var candidates = GetCandidateDefinitions(GameData.Props);
            if (candidates.Count == 0)
                return;

            var propPlaceholders = Definition.GetPlaceholders(PlaceholderContentType.Prop);
            PopulatePlaceholders(propPlaceholders, candidates, safeArea);

            if (WalkArea == null)
                return;

            var structureTable = new ChanceTable();
            var groundTable = new ChanceTable();

            for (int i = 0; i < candidates.Count; i++)
            {
                var def = candidates[i];
                if (def.RequiresPlaceholder || !def.PassesMaxPerRoomConstraint(spawnCounter.GetCount(def.Name)))
                    continue;

                if (def.Layer == PropLayer.Structure)
                    structureTable.Add(def.Name, def.SpawnWeight, def);
                else
                    groundTable.Add(def.Name, def.SpawnWeight, def);
            }

            SpawnPropLayer(structureTable, Definition.MinStructureProps, Definition.MaxStructureProps, 20f, safeArea);
            SpawnPropLayer(groundTable, Definition.MinGroundProps, Definition.MaxGroundProps, 7f, safeArea);
        }

        // SpawnThing
        private T SpawnThing<T>(string name, Vector2 position, bool countTowardsLimit = true)
            where T : GameThing
        {
            var instance = Session.CreateThingClone<T>(name);
            instance.HomePosition = position;
            instance.Position = position;
            Children.Add(instance);

            if (countTowardsLimit)
                spawnCounter.Increment(name);

            occupiedPositions.Add(position);

            return instance;
        }

        #endregion

        #region Protected members

        // OnLoad
        protected override void OnLoad()
        {
            base.OnLoad();

            if (!Session.IsFirstRoomSinceLoad && NeedsSpawn)
                Spawn();
            else
                RestoreSavedClones();
        }

        // OnRead
        protected override void OnRead(XmlAttributeCollection attributes)
        {
            base.OnRead(attributes);

            if (attributes[nameof(Session.DarkCycleCount)]?.Value is not string lastDarkCycleValue || string.IsNullOrEmpty(lastDarkCycleValue))
                darkCycleCount = -1;
            else
                darkCycleCount = XmlConvert.ToInt32(lastDarkCycleValue);

            savedClones.Clear();

            if (attributes["Clones"]?.Value is not string rawClones || string.IsNullOrEmpty(rawClones))
                return;

            string[] entries = rawClones.Split('|', StringSplitOptions.RemoveEmptyEntries);
            for (int i = 0; i < entries.Length; i++)
            {
                string[] parts = entries[i].Split(';');
                if (parts.Length != 5)
                    continue;

                string declaredName = parts[0];
                int hp = XmlConvert.ToInt32(parts[1]);
                Vector2 position = XmlConvert.ToVector2(parts[2]);
                Vector2 homePosition = XmlConvert.ToVector2(parts[3]);
                var expiresAt = XmlConvert.ToSingle(parts[4]);

                savedClones.Add(new SavedClone(declaredName, hp, position, homePosition, expiresAt));
            }
        }

        // OnWrite
        protected override void OnWrite(XmlWriter output)
        {
            base.OnWrite(output);

            output.WriteAttributeString(nameof(Session.DarkCycleCount), XmlConvert.ToString(darkCycleCount));

            var list = new List<string>();

            for (int i = 0; i < Children.Count; i++)
            {
                if (Children[i] is not GameThing thing || thing.InstanceKind != EntityInstanceKind.RuntimeClone)
                    continue;

                if (thing is Orb { Transient: true })
                    continue;

                var expiresAt = XmlConvert.ToString(thing is IExpirable expirable ? expirable.ExpiresAt : 0);
                var value = $"{thing.DeclaredName};{XmlConvert.ToString(thing.HP)};{XmlConvert.ToString(thing.Position)};{XmlConvert.ToString(thing.HomePosition)};{expiresAt}";
                list.Add(value);
            }

            output.WriteAttributeString("Clones", string.Join("|", list));
        }

        #endregion

        // Definition
        public RoomDefinition Definition { get; }

        // NeedsSpawn
        public bool NeedsSpawn => darkCycleCount != Session.DarkCycleCount;

        // Spawn
        public void Spawn()
        {
            darkCycleCount = Session.DarkCycleCount;
            savedClones.Clear();

            var safeArea = Session.Camera.VisibleBox;
            safeArea.Inflate(15f, 15f);

            spawnCounter.Clear();
            occupiedPositions.Clear();
            Session.UnlockManager.Refresh();
            CleanupAnnonymousThings(safeArea);

            var removeList = new List<Entity>();
            for (int i = 0; i < Children.Count; i++)
            {
                if (Children[i].InstanceKind == EntityInstanceKind.RuntimeClone)
                {
                    if (safeArea.Intersects(Children[i].BoundingBox))
                        continue;

                    if (Children[i] is not Orb orb || orb.Transient)
                        removeList.Add(Children[i]);
                }
            }

            for (var i = 0; i < removeList.Count; i++)
            {
                Session.RemoveRuntimeClone(removeList[i]);
            }

            for (int i = 0; i < Children.Count; i++)
            {
                if (Children[i] is GameThing survivingThing && survivingThing.InstanceKind == EntityInstanceKind.RuntimeClone)
                {
                    spawnCounter.Increment(survivingThing.DeclaredName);
                    occupiedPositions.Add(survivingThing.Position);
                }
            }

            SpawnProps(safeArea);
            SpawnActors(safeArea);
        }
    }
}