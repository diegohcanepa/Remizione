using Adberration;
using Adberration.Scripting;
using Engendro;
using Engendro.Audio;
using Engendro.Collections;
using Engendro.Input;
using Microsoft.Xna.Framework;
using Remizione.Scripting;
using System;
using System.Collections.Frozen;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Xml;

namespace Remizione
{
    /// <summary>
    /// GameSession
    /// </summary>
    [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.All)]
    public sealed class GameSession : Session
    {
        #region Private fields

        private readonly ScriptConsole? console;
        private readonly Sprite interactionTargetMarker;
        private readonly List<(ItemDefinition itemDef, int amount, GameRoom room, Vector2 position)> droppedKeyItems = [];
        private Vector2? playerPosition;
        private FrozenDictionary<string, GameThing>? proceduralCatalog;
        private readonly RoomEditor? roomEditor;
        private record RuntimeCloneInfo(string Name, int HP, Vector2 Position, bool flipped);
        private readonly List<RuntimeCloneInfo> savedRuntimeClones = [];

        #endregion

        #region Static constructor

        // Static constructor
        static GameSession()
        {
            RegisterAotTypes();
        }

        #endregion

        #region Constructor

        // Constructor
        public GameSession(RemizioneGame game, int slotNumber)
            : base(game, Path.Combine("Content", ContentFolder.System.ToString(), "ScriptLibrary.esl"), slotNumber)
        {
            RenewSeed();

            this.Game = game;
            this.Environment = new RoomEnvironment(this);
            this.InteractionContext = new(this);
            this.InteractionData = new();
            this.PlayerData = new(this);
            this.HUD = new(this);
            this.Overlays = new(this);
            this.LootGenerator = new(this);
            this.PersistenceModel = new RemizionePersistenceModel();
            this.UnlockManager = new(this);
            this.CycleManager = new(this);
            this.CycleManager.CycleChanged += OnCycleChanged;

            ObjectPools = new ObjectPools(this);

            BackgroundColor = Colors.BackgroundColor;
            Camera.SmoothSpeed = GameSettings.CameraSmoothSpeed;

            if (EngendroGame.DebugMode)
            {
                TextSprite consoleText = new(Fonts.CommonOutline)
                {
                    Color = Colors.Palette.Text,
                    MaximumWidth = Screen.NativeWidth - 20,
                    PivotOrigin = RectanglePoint.LeftBottom,
                    Position = Screen.HUDArea.GetPoint(RectanglePoint.LeftBottom),
                    Scale = ScaleInfo.Text.VeryLarge,
                };

                console = new(this, InputBindings.Console, consoleText, new RectangleF(0, 115, 240, 20))
                {
                    TextErrorColor = Colors.Palette.Terra
                };
                console.CommandList.Add("put PotteryA into $Room #at:260,130");

                roomEditor = new RoomEditor(this);
            }

            LocalizationSource = LocalizationSource.Script;

            this.interactionTargetMarker = new(Atlases.UI.InteractionTarget)
            {
                PivotOrigin = RectanglePoint.Bottom,
                Scale = ScaleInfo.UIElement.Medium,
            };

            interactionTargetMarker.Tweens.OpacityTween = FloatTween.Create(TweenStyle.Linear, .7f, 1, 200, -1);
        }

        #endregion

        #region Private members

        // ApplyGrainEffect
        private void ApplyGrainEffect()
        {
            RemizioneGame.Effects.Grain.CameraOffset.SetValue(Camera.Position);

            Game.RenderTargets.Swap();
            Game.SpriteBatch.Begin(effect: RemizioneGame.Effects.Grain.Effect);
            Game.SpriteBatch.Draw(Game.RenderTargets.PreviousTarget, Vector2.Zero, Color.White);
            Game.SpriteBatch.End();
        }

        // OnCycleChanged
        private void OnCycleChanged(Cycle cycle)
        {
            if (CycleManager.CurrentCycle == Cycle.Dark)
            {
                Sound.Play(SoundNames.CycleHorn);

                if (Room is ProceduralRoom room)
                {
                    RenewSeed();
                    room.Spawn();
                }
            }
            else if (Room?.Children.Contains<Bonfire>() == true)
                Save();
        }

        // DrawInteractionTargetMarker
        private void DrawInteractionTargetMarker(GameTime gameTime)
        {
            if (InteractionData.Target?.IsHPMeterVisible() == false)
            {
                if (Player?.IsMoving == true)
                {
                    Game.SpriteBatch.Begin(Camera);
                    interactionTargetMarker.Draw(gameTime);
                    Game.SpriteBatch.End();
                }
            }
        }

        // DrawFlyOffs
        private void DrawFlyOffs(GameTime gameTime)
        {
            for (var i = ObjectPools.FlyOffs.InUse.Count - 1; i >= 0; i--)
            {
                ObjectPools.FlyOffs.InUse[i].Draw(gameTime);
            }
        }

        // RegisterAotTypes
        private static void RegisterAotTypes()
        {
            AotTypeRegistry.Register(typeof(Actor));
            AotTypeRegistry.Register(typeof(Bonfire));
            AotTypeRegistry.Register(typeof(CineraryUrn));
            AotTypeRegistry.Register(typeof(Creature));
            AotTypeRegistry.Register(typeof(CreditsRoom));
            AotTypeRegistry.Register(typeof(FigTree));
            AotTypeRegistry.Register(typeof(Fleshiness));
            AotTypeRegistry.Register(typeof(GameRoom));
            AotTypeRegistry.Register(typeof(GroundTorch));
            AotTypeRegistry.Register(typeof(Orb));
            AotTypeRegistry.Register(typeof(Pottery));
            AotTypeRegistry.Register(typeof(ProceduralRoom));
            AotTypeRegistry.Register(typeof(Prop));
            AotTypeRegistry.Register(typeof(Skull));
            AotTypeRegistry.Register(typeof(SpearTrap));
            AotTypeRegistry.Register(typeof(SulfurStone));
            AotTypeRegistry.Register(typeof(Trunk));

            AotTypeRegistry.Register("add-dialog-option", typeof(AddDialogOptionCommand));
            AotTypeRegistry.Register("add-hole", typeof(AddHoleCommand), CodingContext.EntityDeclaration);
            AotTypeRegistry.Register("add-item", typeof(AddItemCommand));
            AotTypeRegistry.Register("add-light", typeof(AddLightCommand), CodingContext.EntityDeclaration);
            AotTypeRegistry.Register("add-trigger-area", typeof(AddTriggerAreaCommand), CodingContext.EntityDeclaration);
            AotTypeRegistry.Register("add-walk-area", typeof(AddWalkAreaCommand), CodingContext.EntityDeclaration);
            AotTypeRegistry.Register("animate-actor", typeof(AnimateActorCommand));
            AotTypeRegistry.Register("apply-usage", typeof(ApplyUsageCommand));
            AotTypeRegistry.Register("attach-light", typeof(AttachLightCommand), CodingContext.EntityDeclaration);
            AotTypeRegistry.Register("await-approach", typeof(AwaitApproachCommand));
            AotTypeRegistry.Register("await-credits", typeof(AwaitCreditsCommand));
            AotTypeRegistry.Register("await-dialog-block", typeof(AwaitDialogBlockCommand));
            AotTypeRegistry.Register("await-dialog-box", typeof(AwaitDialogBoxCommand));
            AotTypeRegistry.Register("await-input", typeof(AwaitInputCommand));
            AotTypeRegistry.Register("craft-item", typeof(CraftItemCommand));
            AotTypeRegistry.Register("create-dialog", typeof(CreateDialogCommand));
            AotTypeRegistry.Register("echo", typeof(EchoCommand));
            AotTypeRegistry.Register("ensure-session-scene", typeof(EnsureSessionSceneCommand));
            AotTypeRegistry.Register("exit-session", typeof(ExitSessionCommand));
            AotTypeRegistry.Register("if-can-pickup-item-reward", typeof(IfCanPickUpItemRewardStatement));
            AotTypeRegistry.Register("if-can-use-ashes", typeof(IfCanUseAshesStatement));
            AotTypeRegistry.Register("if-test-skill", typeof(IfTestSkillStatement));
            AotTypeRegistry.Register("narrate", typeof(NarrateCommand));
            AotTypeRegistry.Register("pickup-item-reward", typeof(PickUpItemRewardCommand));
            AotTypeRegistry.Register("place-item", typeof(PlaceItemCommand));
            AotTypeRegistry.Register("say", typeof(SayCommand));
            AotTypeRegistry.Register("select-walk-area", typeof(SelectWalkAreaCommand));
            AotTypeRegistry.Register("sepia-effect", typeof(SepiaEffectCommand));
            AotTypeRegistry.Register("set-item-reward", typeof(SetItemRewardCommand), CodingContext.Any);
            AotTypeRegistry.Register("set-light", typeof(SetLightCommand));
            AotTypeRegistry.Register("show-message", typeof(ShowMessageCommand));
            AotTypeRegistry.Register("spawn-prop", typeof(SpawnPropCommand));
            AotTypeRegistry.Register("x-tween", typeof(XTweenCommand));
            AotTypeRegistry.Register("y-tween", typeof(YTweenCommand));
        }

        // SerializeOrbs
        private string SerializeOrbs()
        {
            var list = new List<string>();

            foreach (var room in Entities.OfType<GameRoom>())
            {
                foreach (var orb in room.Children.OfType<Orb>())
                {
                    if (orb.ItemReward is { ItemKind: ItemKind.Key } itemDef)
                    {
                        var value = $"{itemDef.Name}|{XmlConvert.ToString(orb.ItemRewardAmount)}|{room.Name}|{DataConvert.ToString(orb.Position)}";
                        list.Add(value);
                    }
                }
            }

            return string.Join(";", list);
        }

        // SerializeRuntimeClones
        private string SerializeRuntimeClones()
        {
            var list = new List<string>();

            if (Room != null)
            {
                foreach (var thing in Room.Children.OfType<GameThing>())
                {
                    if (thing is Orb)
                        continue;

                    if (thing.InstanceKind == EntityInstanceKind.RuntimeClone)
                    {
                        var value = $"{thing.DeclaredName}|{XmlConvert.ToString(thing.HP)}|{DataConvert.ToString(thing.Position)}|{XmlConvert.ToString(thing.IsFlippedHorizontally)}";
                        list.Add(value);
                    }
                }
            }

            return string.Join(";", list);
        }

        #endregion

        #region Protected members

        // OnAwait
        protected override void OnAwait()
        {
            MouseCursor.Icon = MouseCursorIcon.Wait;
            if (Game.SceneManager.CurrentScene is InventoryScene)
                Game.SceneManager.Pop();
        }

        // OnDraw
        protected override void OnDraw(GameTime gameTime)
        {
            base.OnDraw(gameTime);

            /*
            if (IsPaused)
            {
                Game.SpriteBatch.Begin(Game.Camera);
                Game.Shapes.DrawRectangle(Screen.Area, ColorPalette.SceneShade);
                Game.SpriteBatch.End();
            }
            */

            SepiaEffect.Draw(gameTime);

            ApplyGrainEffect();

            DrawFlyOffs(gameTime);

            if (Player != null && !Player.IsDead && Player.MaxHP > 0)
            {
                DrawInteractionTargetMarker(gameTime);
                HUD?.Draw(gameTime);
            }

            console?.Draw(gameTime);

            SpeechText.DrawTexts(gameTime);

            roomEditor?.Draw(gameTime);
        }

        // OnEnterRoom
        protected override void OnEnterRoom(Room room)
        {
            if (room.Children.Contains<Bonfire>())
                RestartRoom = room;

            Game.SceneManager.PopUntil(this);
            MouseCursor.Reset();

            if (room is GameRoom gameRoom)
                gameRoom.WalkArea?.BuildStaticNavGraph();
        }

        // OnExitRoom
        protected override void OnExitRoom(Room currentRoom, Room nextRoom)
        {
            HUD?.Reset();
            ObjectPools.FlyOffs.ReturnAll();

            for (var i = currentRoom.Children.Count - 1; i >= 0; i--)
            {
                if (currentRoom.Children[i] is FallingProp fallingProp)
                    fallingProp.Unparent();
            }
        }

        // OnHandleInput
        protected override HandleInputResult OnHandleInput(GameTime gameTime)
        {
#if DEBUG

            // Console
            if (console?.IsActive == true)
                return HandleInputResult.Handled;

            // Room editor
            else if (roomEditor?.HandleInput() == HandleInputResult.Handled)
                return HandleInputResult.Handled;

#endif

            // HUD
            if (HUD.HandleInput(gameTime) == HandleInputResult.Handled)
                return HandleInputResult.Handled;

            // Player
            if (PlayerInputHandler.HandleInput(gameTime) == HandleInputResult.Handled)
                return HandleInputResult.Handled;

            if (InputBindings.Back.IsPressed(PlayerIndex.One))
                Game.Exit();

            return base.OnHandleInput(gameTime);
        }

        // OnPause
        protected override void OnPause()
        {
            base.OnPause();

            if (Room != null)
            {
                for (var i = 0; i < Room.Children.Count; i++)
                {
                    Room.Children[i].Pause();
                }
            }
        }

        // OnRead
        protected override void OnRead(XmlNode sessionNode)
        {
            if (sessionNode == null || sessionNode.Attributes == null)
                throw new InvalidOperationException("Session node attributes not found.");

            // Crafts
            if (sessionNode.Attributes[nameof(PlayerData.Crafts)]?.Value is string craftsValue)
                PlayerData.Crafts = XmlConvert.ToInt32(craftsValue);

            // DisplayHPMeter
            if (sessionNode.Attributes[nameof(DisplayHPMeter)]?.Value is string displayHPMeterValue)
                DisplayHPMeter = XmlConvert.ToBoolean(displayHPMeterValue);

            // Ashes
            if (sessionNode.Attributes[nameof(PlayerData.Ashes)]?.Value is string ashesValue)
                PlayerData.Ashes = XmlConvert.ToInt32(ashesValue);

            // AshesEnabled
            if (sessionNode.Attributes[nameof(AshesEnabled)]?.Value is string ashesEnabledValue)
                AshesEnabled = XmlConvert.ToBoolean(ashesEnabledValue);

            // Inventory
            if (sessionNode.Attributes[nameof(PlayerData.Inventory)]?.Value is string inventoryValue)
                PlayerData.Inventory.Deserialize(inventoryValue);

            // InventoryEnabled
            if (sessionNode.Attributes[nameof(InventoryEnabled)]?.Value is string inventoryEnabledValue)
                InventoryEnabled = XmlConvert.ToBoolean(inventoryEnabledValue);

            // Player
            if (sessionNode.Attributes[nameof(Player)]?.Value is string player)
                Player = FindEntity<Actor>(player);

            // Player position
            if (sessionNode.Attributes[nameof(playerPosition)]?.Value is string playerPositionValue)
                playerPosition = DataConvert.ToVector2(playerPositionValue);

            // RestartRoom
            if (sessionNode.Attributes[nameof(RestartRoom)]?.Value is string restartRoom)
                RestartRoom = FindEntity<GameRoom>(restartRoom);

            // RunCount
            if (sessionNode.Attributes[nameof(RunIndex)]?.Value is string runCountValue)
                RunIndex = XmlConvert.ToInt32(runCountValue);

            // Seed
            if (sessionNode.Attributes[nameof(Seed)]?.Value is string seedValue)
                Seed = XmlConvert.ToInt32(seedValue);

            // SepiaIntensity
            if (sessionNode.Attributes["SepiaIntensity"]?.Value is string sepiaIntensityValue)
                SepiaEffect.Intensity = XmlConvert.ToSingle(sepiaIntensityValue);

            // UnarmedAttackEnabled
            if (sessionNode.Attributes[nameof(UnarmedAttackEnabled)]?.Value is string unarmedAttackEnabledValue)
                UnarmedAttackEnabled = XmlConvert.ToBoolean(unarmedAttackEnabledValue);

            // UnlockedDefinitions
            if (sessionNode.Attributes["UnlockedDefinitions"]?.Value is string UnlockedDefinitionsValue)
                UnlockManager.Deserialize(UnlockedDefinitionsValue);

            // Dropped key items
            droppedKeyItems.Clear();
            if (sessionNode.Attributes["DroppedKeyItems"]?.Value is string droppedKeyItemsValue)
            {
                var orbs = droppedKeyItemsValue.Split(';');

                foreach (var item in orbs)
                {
                    var itemData = item.Split('|');
                    if (GameData.Items.Find(itemData[0]) is ItemDefinition itemDefinition)
                    {
                        var amount = XmlConvert.ToInt32(itemData[1]);
                        if (FindEntity<GameRoom>(itemData[2]) is GameRoom room)
                        {
                            var pos = DataConvert.ToVector2(itemData[3]);
                            droppedKeyItems.Add(new(itemDefinition, amount, room, pos));
                        }
                    }
                }
            }

            // CurrentCycle
            var currentCycle = Cycle.Light;
            if (sessionNode.Attributes[nameof(CycleManager.CurrentCycle)]?.Value is string currentCycleValue)
                currentCycle = Enum.Parse<Cycle>(currentCycleValue);

            // CycleCount
            if (sessionNode.Attributes[nameof(CycleManager.CycleCount)]?.Value is string cycleCountValue)
                CycleManager.CycleCount = XmlConvert.ToInt32(cycleCountValue);

            // CycleRemainingTime
            float cycleRemainingTime = 0;
            if (sessionNode.Attributes[nameof(CycleManager.CycleRemainingTime)]?.Value is string cycleRemainingTimeValue)
                cycleRemainingTime = XmlConvert.ToSingle(cycleRemainingTimeValue);

            CycleManager.IsEnabled = true;
            CycleManager.SetCycle(currentCycle, cycleRemainingTime);

            // Runtime clones
            if (sessionNode.Attributes["RuntimeClones"]?.Value is string runtimeClonesValue)
            {
                var clones = runtimeClonesValue.Split(';');

                foreach (var item in clones)
                {
                    var itemData = item.Split('|');
                    if (GameData.Actors.Find(itemData[0]) != null || GameData.Props.Find(itemData[0]) != null)
                    {
                        var hp = XmlConvert.ToInt32(itemData[1]);
                        var pos = DataConvert.ToVector2(itemData[2]);
                        var isFlipped = XmlConvert.ToBoolean(itemData[3]);
                        savedRuntimeClones.Add(new(itemData[0], hp, pos, isFlipped));
                    }
                }
            }
        }

        // OnResume
        protected override void OnResume()
        {
            base.OnResume();

            if (Room != null)
            {
                for (var i = 0; i < Room.Children.Count; i++)
                {
                    Room.Children[i].Resume();
                }
            }
        }

        /*
        // OnSave
        protected override void OnSave()
        {
            base.OnSave();
            HUD.Message.Show(MessageKind.GameSaved);
        }
        */

        // OnScriptLibraryLoaded
        protected override void OnScriptLibraryLoaded()
        {
            GameDataValidator.Validate(ScriptLibrary);
        }

        // OnStarted
        protected override void OnStarted()
        {
            if (IsNewSession)
                CycleManager.SetCycle(Cycle.Light, GameData.WorldSettings.LightCycleDuration);

            UnlockManager.Refresh();

            Dictionary<string, GameThing> dict = [];

            // Collect all things that has data-driven definitions
            foreach (var entity in Entities)
            {
                if (entity is not GameThing thing)
                    continue;

                if (thing.Definition == null)
                    continue;

                if (thing.InstanceKind == EntityInstanceKind.Declared)
                    dict.Add(thing.DeclaredName, thing);
            }

            proceduralCatalog = dict.ToFrozenDictionary();

            foreach (var actorDef in GameData.Actors)
            {
                actorDef.AssertScriptDeclaration(this);
            }

            foreach (var propDef in GameData.Props)
            {
                propDef.AssertScriptDeclaration(this);
            }

            foreach (var item in droppedKeyItems)
            {
                Orb.Drop(item.itemDef, item.room, item.position, item.amount);
            }
            droppedKeyItems.Clear();

            if (StartingRoom != null)
            {
                foreach (var clone in savedRuntimeClones)
                {
                    var thing = CreateThingClone<GameThing>(clone.Name);
                    StartingRoom.Children.Add(thing);
                    thing.HP = clone.HP;
                    thing.Position = clone.Position;
                    if (clone.flipped)
                        thing.FlipHorizontally();
                }
            }

            savedRuntimeClones.Clear();
        }

        // OnUpdate
        protected override void OnUpdate(GameTime gameTime)
        {
            base.OnUpdate(gameTime);

            if (IsGameplayActive)
                PlayerData.Inventory.Update(gameTime);

            CycleManager.Update(gameTime);

            SepiaEffect.Update(gameTime);

            if (console != null)
            {
                if (console.IsActive && roomEditor != null)
                    roomEditor.IsActive = false;

                console?.Update(gameTime);
            }

            if (!IsAwaiting)
            {
                if (Player?.IsDead == true)
                {
                    Player?.StopMoving();
                    AwaitRoutine(RoutineNames.DeathByHealth);
                }
            }

            HUD.Update(gameTime);

            if (IsCurrentScene)
            {
                if (Room == null || !Room.ControlMouseCursor)
                    InteractionContext.Refresh();

                if (Player != null && !IsAwaiting)
                {
                    if (Player.HeldProp == null)
                    {
                        if (InventoryEnabled && InputManager.DefaultPlayer.Mouse.VirtualPosition.Y > 130)
                        {
                            InteractionContext.HeldItem = null;
                            Overlays.ShowInventory();
                            return;
                        }
                    }
                }

                if (InteractionData.Target != null && !InteractionData.Target.IsPlayer)
                {
                    interactionTargetMarker.Update(gameTime);
                    interactionTargetMarker.Position = InteractionData.Target.GetOverheadPosition(new(0, -3));
                }
            }
        }

        // OnWrite
        protected override void OnWrite(XmlWriter output)
        {
            // Crafts
            output.WriteAttributeString("Crafts", XmlConvert.ToString(PlayerData.Crafts));

            // DisplayHPMeter
            output.WriteAttributeString(nameof(DisplayHPMeter), XmlConvert.ToString(DisplayHPMeter));

            // Ashes
            output.WriteAttributeString(nameof(PlayerData.Ashes), XmlConvert.ToString(PlayerData.Ashes));

            // AshesEnabled
            output.WriteAttributeString(nameof(AshesEnabled), XmlConvert.ToString(AshesEnabled));

            // CurrentCycle
            output.WriteAttributeString(nameof(CycleManager.CurrentCycle), XmlConvert.ToString((int)CycleManager.CurrentCycle));

            // CycleCount
            output.WriteAttributeString(nameof(CycleManager.CycleCount), XmlConvert.ToString(CycleManager.CycleCount));

            // CycleRemainingTime
            output.WriteAttributeString(nameof(CycleManager.CycleRemainingTime), XmlConvert.ToString(CycleManager.CycleRemainingTime));

            // Inventory
            output.WriteAttributeString(nameof(PlayerData.Inventory), PlayerData.Inventory.Serialize());

            // InventoryEnabled
            output.WriteAttributeString(nameof(InventoryEnabled), XmlConvert.ToString(InventoryEnabled));

            // Player
            if (Player != null)
                output.WriteAttributeString(nameof(Player), Player.Name);

            // PlayerPosition
            if (playerPosition.HasValue)
                output.WriteAttributeString(nameof(playerPosition), DataConvert.ToString(playerPosition.Value));

            // RestartRoom
            if (RestartRoom != null)
                output.WriteAttributeString(nameof(RestartRoom), RestartRoom.Name);

            // RunCount
            output.WriteAttributeString(nameof(RunIndex), XmlConvert.ToString(RunIndex));

            // Seed
            output.WriteAttributeString("Seed", XmlConvert.ToString(Seed));

            // SepiaIntensity
            output.WriteAttributeString("SepiaIntensity", XmlConvert.ToString(SepiaEffect.Intensity));

            // UnlockedDefinitions
            output.WriteAttributeString("UnlockedDefinitions", UnlockManager.Serialize());

            // Orbs
            output.WriteAttributeString("Orbs", string.Join(";", SerializeOrbs()));

            // RuntimeClones
            output.WriteAttributeString("RuntimeClones", string.Join(";", SerializeRuntimeClones()));
        }

        #endregion

        // ApplyAshCost
        [ScriptMethod]
        public void ApplyAshCost()
        {
            if (OutcomeTarget?.AshCost > 0)
                PlayerData.Ashes -= OutcomeTarget.AshCost;
        }

        // ApplyDeathPenalty
        [ScriptMethod]
        public void ApplyDeathPenalty()
        {
            PlayerData.Ashes = 0;
            Player?.HP = Player.MaxHP;

            for (var i = PlayerData.Inventory.Count - 1; i >= 0; i--)
            {
                var item = PlayerData.Inventory[i];

                if (item.Definition.ItemKind != ItemKind.Key)
                    item.Remove();

                continue;
            }

            if (CanSave())
                Save();
        }

        // ApplyTimePenalty
        [ScriptMethod]
        public void ApplyTimePenalty()
        {
            for (var i = PlayerData.Inventory.Count - 1; i >= 0; i--)
            {
                var item = PlayerData.Inventory[i];

                if (item.Definition.ItemKind == ItemKind.Organic)
                    item.Perish();
            }

            Save();
        }

        // Ashes
        [ScriptProperty]
        public int Ashes
        {
            get => PlayerData.Ashes;
            set => PlayerData.Ashes = value;
        }

        // AshesEnabled
        public bool AshesEnabled { get; set; }

        // BeginCycles
        [ScriptMethod]
        public void BeginCycles()
        {
            CycleManager.IsEnabled = true;
            CycleManager.SetCycle(Cycle.Light, skipTransition: true);
        }

        // CycleManager
        public CycleManager CycleManager { get; }

        // DialogOptionId
        [ScriptProperty]
        public int DialogOptionId { get; set; }

        // DisplayHPMeter
        [ScriptProperty]
        public bool DisplayHPMeter { get; set; }

        // EnoughMaterials
        [ScriptProperty]
        public bool EnoughMaterials => PlayerData.Inventory.Find(ItemNames.Material) is Item item && item.Amount >= 5;

        // Environment
        public RoomEnvironment Environment { get; }

        // FindProceduralThing
        public GameThing? FindProceduralThing(string name)
        {
            if (proceduralCatalog == null)
                return null;

            return proceduralCatalog.TryGetValue(name, out var result) ? result : null;
        }

        // Game
        public new RemizioneGame Game { get; }

        // GetProceduralThing
        public GameThing GetProceduralThing(string name)
        {
            return proceduralCatalog == null ? throw new InvalidOperationException() : proceduralCatalog[name];
        }

        // GoldenKeys
        [ScriptProperty]
        public int GoldenKeys
        {
            get;
            set
            {
                if (value != field)
                    field = Math.Max(0, value);
            }
        }

        // HUD
        public HUD HUD { get; }

        // InteractionContext
        public InteractionContext InteractionContext { get; }

        // InteractionData
        public InteractionData InteractionData { get; }

        // InventoryEnabled
        [ScriptProperty]
        public bool InventoryEnabled { get; set; }

        // IsConsoleVisible
        public bool IsConsoleVisible => console?.IsActive ?? false;

        // IsGameplayActive
        public bool IsGameplayActive
        {
            get
            {
                if (!IsCurrentScene)
                    return false;

                if (TransitionManager.CurrentTransition.IsRunning)
                    return false;

                if (TransitionManager.CurrentTransition.TransitionState == TransitionState.In)
                    return false;

                // Modal speech text active
                if (SpeechText.ModalInstance != null)
                    return false;

                // Session is awaiting script
                if (IsAwaiting)
                    return false;

                return true;
            }
        }

        // KillEnemies
        [ScriptMethod]
        public void KillEnemies()
        {
            if (Room == null)
                return;

            for (int i = Room.Children.Count - 1; i >= 0; i--)
            {
                if (Room.Children[i] is Actor actor && !actor.IsDead && actor.Faction == Faction.Creature)
                    actor.Die();
            }
        }

        // LightingSystem
        [ScriptProperty]
        public bool LightingSystem { get; set; } = true;

        // LootGenerator
        public LootGenerator LootGenerator { get; }

        // MasterRunRng (RNG supremo de la partida entera. Solo se usa para generar pisos.)
        public Random MasterRunRng { get; } = new();

        // NextRoom
        [ScriptProperty]
        public new GameRoom? NextRoom => (GameRoom?)base.NextRoom;

        // ObjectPools
        public ObjectPools ObjectPools { get; }

        // OutcomeTarget
        [ScriptProperty]
        public override GameThing? OutcomeTarget => base.OutcomeTarget as GameThing;

        // Overlays
        public SessionOverlays Overlays { get; }

        // Player
        [ScriptProperty]
        public Actor? Player
        {
            get;
            set
            {
                if (value != field)
                {
                    field?.StopMoving();
                    field = value;
                    PlayerInputHandler.Owner = field;
                    HUD?.Reset();
                    InteractionData.Clear();
                    if (value != null)
                        Camera.Follow(value, true);
                }
            }
        }

        // PlayerData
        public PlayerData PlayerData { get; }

        // PlayerInputHandler
        public PlayerInputHandler<Actor> PlayerInputHandler { get; } = new(PlayerIndex.One);

        // PreviousRoom
        [ScriptProperty]
        public new GameRoom? PreviousRoom => (GameRoom?)base.PreviousRoom;

        // Random
        public Random Random { get; private set; } = new(0);

        // RenewSeed
        [ScriptMethod]
        public void RenewSeed()
        {
            Seed = RandomNumberGenerator.GetInt32(int.MaxValue);
        }

        // Respawn
        [ScriptMethod]
        public void Respawn() => (Room as ProceduralRoom)?.Spawn();

        // Restart
        [ScriptMethod]
        public void Restart()
        {
            if (RestartRoom == null || Player == null)
                return;

            float distance = float.MaxValue;
            Bonfire? targetBonfire = null;
            foreach (var item in RestartRoom.Children)
            {
                if (item is Bonfire bonfire)
                {
                    var newDist = Player.DistanceTo(bonfire);
                    if (newDist < distance)
                    {
                        distance = newDist;
                        targetBonfire = bonfire;
                    }
                }
            }

            CycleManager.SetCycle(Cycle.Light);
            RestartRoom.Children.Add(Player);

            foreach (var thing in RestartRoom.Children.OfType<ITransientLight>())
            {
                thing.Reset();
            }

            if (targetBonfire != null)
                Player.Position = targetBonfire.GetApproachPosition(Player);
            EnterRoom(RestartRoom);
        }

        // RestartRoom
        public Room? RestartRoom { get; private set; }

        // Room
        [ScriptProperty]
        public new GameRoom? Room => (GameRoom?)base.Room;

        // RunIndex
        [ScriptProperty]
        public int RunIndex { get; set; }

        // Seed
        public int Seed
        {
            get;
            set
            {
                if (value != field)
                {
                    field = value;
                    Random = new(field);
                }
            }
        }

        // SepiaEffect
        public SepiaEffect SepiaEffect { get; } = new();

        // ShakeCamera
        public void ShakeCamera(ImpactType impactType)
        {
            // Shake camera
            if (impactType == ImpactType.Low)
                Camera.Shake(TweenStyle.Linear, new Vector2(.7f), 70, 2);

            else if (impactType == ImpactType.Medium)
                Camera.Shake(TweenStyle.Linear, new Vector2(1.2f), 70, 2);

            else
                Camera.Shake(TweenStyle.Linear, new Vector2(3.4f), 50, 4);
        }

        // TryCraft
        public ItemDefinition? TryCraft()
        {
            var table = new ChanceTable();

            for (int i = 0; i < GameData.Items.Count; i++)
            {
                var itemDef = GameData.Items[i];

                // 1. Excluir ítems no crafteables o sin peso
                if (itemDef.CraftWeight <= 0)
                    continue;

                // 2. Excluir ítems que el jugador aún no ha desbloqueado
                if (!UnlockManager.IsUnlocked(itemDef.Name))
                    continue;

                // Agrega el ítem a la ruleta usando su CraftWeight
                table.Add(itemDef.Name, itemDef.CraftWeight, itemDef);
            }

            if (table.Count == 0)
                return null;

            PlayerData.Crafts++;

            return table.GetItem()?.Context as ItemDefinition;
        }

        // UnarmedAttackEnabled
        [ScriptProperty]
        public bool UnarmedAttackEnabled { get; set; }

        // UnlockManager
        public UnlockManager UnlockManager { get; }
    }
}