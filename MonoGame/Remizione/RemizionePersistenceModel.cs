using Adberration;
using Adberration.Persistence;
using System.Globalization;

namespace Remizione
{
    /// <summary>
    /// RemizionePersistenceModel
    /// </summary>
    internal sealed class RemizionePersistenceModel : PersistenceModel
    {
        // Constructor
        internal RemizionePersistenceModel()
            : base(GameSettings.Build.ToString(CultureInfo.InvariantCulture))
        {
            PersistentType persistentType;

            // Actor
            persistentType = Track(typeof(Actor));
            persistentType.Track(nameof(Actor.Effects));
            persistentType.Track(nameof(Actor.HP));
            persistentType.Track(nameof(Actor.Position));

            // Bonfire
            persistentType = Track(typeof(Bonfire));
            persistentType.Track(nameof(Bonfire.RemainingTime));
            persistentType.Track(nameof(Bonfire.IsLit));

            // CinearyUrn
            persistentType = Track(typeof(CineraryUrn));
            persistentType.Track(nameof(CineraryUrn.Ashes));

            // ConstructibleProp
            persistentType = Track(typeof(ConstructibleProp));
            persistentType.Track(nameof(ConstructibleProp.CurrentMaterial));

            // FigTree
            persistentType = Track(typeof(FigTree));
            persistentType.Track(nameof(FigTree.CustomState));
            persistentType.Track(nameof(FigTree.CycleThreshold));

            // Flesh
            persistentType = Track(typeof(Flesh));
            persistentType.Track(nameof(Flesh.Position));

            // Trunk
            persistentType = Track(typeof(Trunk));
            persistentType.Track(nameof(Trunk.IsOpen));
            persistentType.Track(nameof(Trunk.ItemRewardName));
        }
    }
}
