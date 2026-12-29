using Engendro;
using System.Collections.ObjectModel;

namespace Remizione
{
    /// <summary>
    /// UIAtlas abg3340/midska/taoka24
    /// </summary>
    public sealed partial class UIAtlas : Atlas
    {
        // Constructor
        public UIAtlas()
            : base(EngendroGame.Instance.Content, "UI", ContentManagerExtension.EncodePath(ContentFolder.Atlases, "UI"))
        {
            ArrowDownIcon = this[nameof(ArrowDownIcon)];
            BonfireIcon = this[nameof(BonfireIcon)];
            CineraryUrn = this[nameof(CineraryUrn)];
            BackButton = this[nameof(BackButton)];
            BackButtonHot = this[nameof(BackButtonHot)];
            CheckMark = this[nameof(CheckMark)];
            CloseButton = this[nameof(CloseButton)];
            CloseButtonHot = this[nameof(CloseButtonHot)];
            CraftIcon = this[nameof(CraftIcon)];
            CreditsBar = this[nameof(CreditsBar)];
            CycleMeterMarker = this[nameof(CycleMeterMarker)];
            DialogArrowLarge = this[nameof(DialogArrowLarge)];
            DialogOptionBullet = this[nameof(DialogOptionBullet)];
            DialogOrnament = this[nameof(DialogOrnament)];
            EchoBackground = this[nameof(EchoBackground)];
            FakeItem = this[nameof(FakeItem)];
            GrainBackground = this[nameof(GrainBackground)];
            HeartIcon = this[nameof(HeartIcon)];
            HeartMeter = this[nameof(HeartMeter)];
            InspectItem = this[nameof(InspectItem)];
            InteractionTarget = this[nameof(InteractionTarget)];
            InventoryItemSlots = CreateReadOnlyCollection("InventoryItemSlot", 1, 3);
            ItemPerishStates = CreateReadOnlyCollection("ItemPerishState", 1, 3);
            MiniMapMarker = this[nameof(MiniMapMarker)];
            MouseLeftButtonIcon = this[nameof(MouseLeftButtonIcon)];
            MouseRightButtonIcon = this[nameof(MouseRightButtonIcon)];
            Pixel = this[nameof(Pixel)];
            QuickInventoryBackground = this[nameof(QuickInventoryBackground)];
            RemoveIcon = this[nameof(RemoveIcon)];
            Sack = this[nameof(Sack)];
            SavingIcon = this[nameof(SavingIcon)];
            SpeechTextArrow = this[nameof(SpeechTextArrow)];
            SpeechTextPipe = this[nameof(SpeechTextPipe)];
            StatusLaceration = CreateReadOnlyCollection(nameof(StatusLaceration), 1, 3);
            StatusPutrefaction = CreateReadOnlyCollection(nameof(StatusPutrefaction), 1, 3);
            StoneIcon = this[nameof(StoneIcon)];
            TransitionBackground = this[nameof(TransitionBackground)];
            UIButtonContainerEdge = this[nameof(UIButtonContainerEdge)];
            UIButtonContainerPattern = this[nameof(UIButtonContainerPattern)];
            WarningIcon = this[nameof(WarningIcon)];
            WoodIcon = this[nameof(WoodIcon)];
            WorldIcon = this[nameof(WorldIcon)];
        }

        // ArrowDownIcon
        public AtlasImage ArrowDownIcon { get; }

        // BackButton
        public AtlasImage BackButton { get; }

        // BackButtonHot
        public AtlasImage BackButtonHot { get; }

        // BonfireIcon
        public AtlasImage BonfireIcon { get; }

        // CheckMark
        public AtlasImage CheckMark { get; }

        // CloseButton
        public AtlasImage CloseButton { get; }

        // CloseButtonHot
        public AtlasImage CloseButtonHot { get; }

        // CraftIcon
        public AtlasImage CraftIcon { get; }

        // CreditsBar
        public AtlasImage CreditsBar { get; }

        // CycleMeterMarker
        public AtlasImage CycleMeterMarker { get; }

        // CineraryUrn
        public AtlasImage CineraryUrn { get; }

        // DialogArrowLarge
        public AtlasImage DialogArrowLarge { get; }

        // DialogOptionBullet
        public AtlasImage DialogOptionBullet { get; }

        // DialogOrnament
        public AtlasImage DialogOrnament { get; }

        // EchoBackground
        public AtlasImage EchoBackground { get; }

        // FakeItem
        public AtlasImage FakeItem { get; }

        // GrainBackground
        public AtlasImage GrainBackground { get; }

        // HeartIcon
        public AtlasImage HeartIcon { get; }

        // HeartMeter
        public AtlasImage HeartMeter { get; }

        // InspectItem
        public AtlasImage InspectItem { get; }

        // InteractionTarget
        public AtlasImage InteractionTarget { get; }

        // InventoryItemSlots
        public ReadOnlyCollection<AtlasImage> InventoryItemSlots { get; }

        // ItemPerishStates
        public ReadOnlyCollection<AtlasImage> ItemPerishStates { get; }

        // MiniMapMarker
        public AtlasImage MiniMapMarker { get; }

        // MouseLeftButtonIcon
        public AtlasImage MouseLeftButtonIcon { get; }

        // MouseRightButtonIcon
        public AtlasImage MouseRightButtonIcon { get; }

        // Pixel
        public AtlasImage Pixel { get; }

        // QuickInventoryBackground
        public AtlasImage QuickInventoryBackground { get; }

        // RemoveIcon
        public AtlasImage RemoveIcon { get; }

        // Sack
        public AtlasImage Sack { get; }

        // SavingIcon
        public AtlasImage SavingIcon { get; }

        // SpeechTextArrow
        public AtlasImage SpeechTextArrow { get; }

        // SpeechTextPipe
        public AtlasImage SpeechTextPipe { get; }

        // StatusLaceration
        public ReadOnlyCollection<AtlasImage> StatusLaceration { get; }

        // StatusPutrefaction
        public ReadOnlyCollection<AtlasImage> StatusPutrefaction { get; }

        // StoneIcon
        public AtlasImage StoneIcon { get; }

        // TransitionBackground
        public AtlasImage TransitionBackground { get; }

        // UIButtonContainerEdge
        public AtlasImage UIButtonContainerEdge { get; }

        // UIButtonContainerPattern
        public AtlasImage UIButtonContainerPattern { get; }

        // WarningIcon
        public AtlasImage WarningIcon { get; }

        // WoodIcon
        public AtlasImage WoodIcon { get; }

        // WorldIcon
        public AtlasImage WorldIcon { get; }
    }
}