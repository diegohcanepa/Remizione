using Engendro;
using System.Collections.ObjectModel;

namespace Remizione
{
    /// <summary>
    /// EnvironmentAtlas
    /// </summary>
    public sealed partial class EnvironmentAtlas : Atlas
    {
        // Constructor
        public EnvironmentAtlas()
            : base(EngendroGame.Instance.Content, "Environment", ContentManagerExtension.EncodePath(ContentFolder.Atlases, "Environment"))
        {
            Bones = CreateReadOnlyCollection("Bone", 1, 5);
            DefaultLight = this[nameof(DefaultLight)];
            DestinationMark = this[nameof(DestinationMark)];
            DustParticles = CreateReadOnlyCollection("DustParticle", 1, 1);
            FireflyParticles = CreateReadOnlyCollection("FireflyParticle", 1, 2);
            Guts = CreateReadOnlyCollection("Gut", 1, 12);
            GutStains = CreateReadOnlyCollection("GutStain", 1, 2);
            LightningLight = this[nameof(LightningLight)];
            Sparkle = this[nameof(Sparkle)];
            Tar = CreateReadOnlyCollection("Tar", 1, 12);
            TarStains = CreateReadOnlyCollection("TarStain", 1, 2);
            ToxicGuts = CreateReadOnlyCollection("ToxicGut", 1, 12);
            ToxicGutStains = CreateReadOnlyCollection("ToxicGutStain", 1, 2);
        }

        // Bones
        public ReadOnlyCollection<AtlasImage> Bones { get; }

        // DefaultLight
        public AtlasImage DefaultLight { get; }

        // DestinationMark
        public AtlasImage DestinationMark { get; }

        // DustParticles
        public ReadOnlyCollection<AtlasImage> DustParticles { get; }

        // FireflyParticles
        public ReadOnlyCollection<AtlasImage> FireflyParticles { get; }

        // Guts
        public ReadOnlyCollection<AtlasImage> Guts { get; }

        // GutStains
        public ReadOnlyCollection<AtlasImage> GutStains { get; }

        // LightningLight
        public AtlasImage LightningLight { get; }

        // Saprkle
        public AtlasImage Sparkle { get; }

        // Tar
        public ReadOnlyCollection<AtlasImage> Tar { get; }

        // TarStains
        public ReadOnlyCollection<AtlasImage> TarStains { get; }

        // ToxicGuts
        public ReadOnlyCollection<AtlasImage> ToxicGuts { get; }

        // ToxicGutStains
        public ReadOnlyCollection<AtlasImage> ToxicGutStains { get; }
    }
}
