using System;

namespace Remizione
{
    // ActionKind
    public enum ActionKind { Outcome, Proximity, Projectile }

    // ApplyUsageOutcome
    public enum ApplyUsageOutcome { None, Broken, Consumed }

    // ApproachBehavior
    public enum ApproachBehavior
    {
        FaceToFace,
        ClosestSide,
        OppositeToClosestSide,
        InFront,
        Over,
        Behind,
        StandPoint,
        None
    }

    // AttackRange
    public enum AttackRange
    {
        None,
        Medium,  // Rango medio (piedras, cuchillos, vasijas/props)
        Long     // Rango largo (lanzas, arcos)
    }

    // AttackTelegraphKind
    public enum AttackTelegraphKind
    {
        None,
        Animation,
        Vibration
    }

    // BodySize
    public enum BodySize { Small, Medium, Large }

    // CineraryUrnAction
    public enum CineraryUrnAction { None, PlaceTarget, ReloadTarget }

    // CombatDecisionType
    public enum CombatDecisionType { None, Attack, Curse, Charge, LurkMove, MoveNearby, RandomMove }

    // CombatIntentCategory
    public enum CombatIntentCategory { Basic, Special }

    // ContentFolder
    public enum ContentFolder { Ambience, Atlases, Effects, Music, Fonts, FX, Video, Voice, System, Text }

    // Cycle
    public enum Cycle { Light, Dark }

    // CycleFilter
    public enum CycleFilter { None, LightOnly, DarkOnly }

    // DamageType
    public enum DamageType { None, Physical, Acid, Explosive, Fire, Ice, Lightning, Poison, Status }

    // Difficulty
    public enum Difficulty { Easy, Normal, Hard }

    // EffectContext
    public enum EffectContext { Collect, Charge, Contact, Attack, RemainsContact, RunModifier, Update, Use, ProjectileHit, Status, ApplyStatus }

    // EffectType
    public enum EffectType { None, Damage, Death, EnergyGain, EnergyLoss, EnergyRestore, HPGain, HPLoss, HPRestore, MaxEnergyGain, MaxEnergyLoss, MaxHPGain, MaxHPLoss, Status }

    // EffectTarget
    public enum EffectTarget { Target, Self }

    // Faction
    public enum Faction
    {
        Player,
        Penitent,
        Creature,
        Neutral
    }

    // FallbackMovementKind
    public enum FallbackMovementKind
    {
        None,     // Se queda estático aguantando la posición (útil para torretas o jefes pesados)
        Flee,     // Escapa
        Random,   // Cruza el room de forma errática (el comportamiento viejo)
        Lurk      // Merodea agazapado en órbita corta (para las ratas y alimañas)
    }

    // FloatingMessage
    public enum FloatingMessage { Failed, Success }

    // HandMode
    public enum HandMode { None, Item, Prop, Unarmed }

    // HPMeterDisplayMode
    public enum HPMeterDisplayMode { HoverAndDamage, DamageOnly }

    // ImpactType
    public enum ImpactType { Low, Medium, High }

    // ImpactEffectType
    public enum ImpactEffectType { None, Lightning }

    // InteractionMode
    public enum InteractionMode { Explore, Strike }

    // ItemCategory
    public enum ItemCategory { Access, Food, Luck, Medicine, Misc, Sacred, Weapon }

    // ItemPerishState
    public enum ItemPerishState { Fresh, Withered, Rotten }

    // ItemKind
    public enum ItemKind { Common, Key, Organic }

    // ItemSelfUseAction
    public enum ItemSelfUseAction { None, Consume, Light, Rub, Use }

    // KnockbackIntensity
    public enum KnockbackIntensity { None, Low, Medium, High }

    // LightBlendMode
    public enum LightBlendMode
    {
        Max,       // No quema, ideal para ambiente y rebotes
        Additive   // Suma pura, ideal para fuego, explosiones y magia
    }

    // LightKind
    public enum LightKind { Default, Sulfur, Lantern, Fire, KeyOrb, SulfurBonfire, MuzzleFlash, Player, CommonOrb, OrganicOrb }

    // LightState
    public enum LightState { Off, On, TurningOn, TurningOff }

    // LockType
    public enum LockType { None, BronzeKey, GoldenKey, GateLever, TrapDoorKey }

    // MapNodeState
    public enum MapNodeState { Current, Start, Visited, NotVisited, End };

    // MaterialType
    public enum MaterialType { Stone, Wood }

    // MenuItemName
    public enum MenuItemName { Options, Resume, Start, Exit, ExitToMainMenu, Yes, No, Cancel, Accept, Credits, WishlistNow, Memoirs }

    // MessageBoxOptions
    [Flags]
    public enum MessageBoxOptions
    {
        Yes = 1,
        No = 2,
        Cancel = 4,
        Accept = 8
    }

    // Answer
    public enum Answer { Yes, No, Cancel, Accept }

    // MessageKind
    public enum MessageKind { AreaNotSafe, CannotPlaceItem, GameSaved, GloomComing, OpenSack, InventoryFull, ItemBroken, ItemCrafted, OutOfReach, OutOfSight, StackFull, NotEnoughAshes }

    // MeterColor
    public enum MeterColor { Green, Orange, Purple, SkyBlue, White }

    // MouseCursorIcon
    public enum MouseCursorIcon { Cross, Arrow, Build, Down, Eye, Hand, Left, Lift, Disabled, Right, Sack, Talk, TargetOff, TargetOn, TargetDisabled, Up, Wait }

    // NameValidationRule
    public enum NameValidationRule
    {
        AllowDuplicates, // No requiere ser único
        Unique,          // Único entre nombres de su mismo tipo
        Strict           // Único estricto (no puede colisionar con categorías, realms ni ids)
    }

    // PlaceholderContentType
    public enum PlaceholderContentType { Prop, Actor }

    // PlayerNumber
    public enum PlayerNumber { None = -1, One = 0, Two = 1, Three = 2, Four = 3 }

    // PlayerStat
    public enum PlayerStat { Ashes }

    // PositioningMode
    public enum PositioningMode
    {
        None,
        Move,
        MoveOnY
    }

    // ProjectileTrajectoryType
    public enum ProjectileTrajectoryType { Linear, Parabolic }

    // PropLayer
    public enum PropLayer { Ground, Structure }

    // PuzzleKind
    public enum PuzzleKind { BronzeKey, GateLever }

    // RaycastContext
    public enum RaycastContext
    {
        LineOfSight,
        Navigation
    }

    // RemainsKind
    public enum RemainsKind { None, Custom, Bones, Guts, Tar, ToxicGuts }

    // RenderLayer
    public enum RenderLayer { BehindBackground, Background, OverBackground, Default, Foreground, ForegroundNoLight }

    // RunModifierScope
    public enum RunModifierScope { Room, Run }

    // SpeechTextState
    public enum SpeechTextState { Hidden, Typing, Idle }

    // StatusType
    public enum StatusType { Laceration, Putrefaction }

    // Tag
    public enum Tag { Bonfire, Ceiling, Crate, Floor, GateLever, Grate, Obstacle, PetrifiedTree, Poison, Pottery, Torch, Trap, Trapdoor, Tree, Trunk, WallDecoration, Window }

    // TestPolygon
    public enum TestPolygon { Hotspot, Collider }

    // Tip
    public enum Tip { Death, Gloom, Flesh, InteractionMode, ItemDiscarded }

    // TrapState
    public enum TrapState { None, Idle, Warning, Activating, Active, Cooldown, Disabled }

    // UIControlGroupLayoutStyle
    public enum UIControlGroupLayoutStyle { Vertically, Horizontally }

    // UnlockMode
    public enum UnlockMode { None, Manual, DarkCycles, Crafts, Room }

    // UserAction
    public enum UserAction { Discard, Drop, Use }

    // Verb
    public enum Verb { None, Build, Use, LookAt, Talk, Attack, Lift, GoLeft, GoRight, GoUp, GoDown, PickUp, NoInteraction }

    // VolumeCategory
    public enum VolumeCategory { Ambient, FX, Music, Voice, Master }
}
