using Engendro;
using Microsoft.Xna.Framework;

namespace Remizione
{
    /// <summary>
    /// UIMessageOptions
    /// </summary>
    public readonly record struct UIMessageOptions()
    {
        // BottomIcon
        public AtlasImage? BottomIcon { get; init; }

        // Color
        public Color Color { get; init; } = Colors.Palette.Text;

        // Default
        public static UIMessageOptions Default => new();

        // Duration
        public int Duration { get; init; } = 4000;

        // LeftIcon
        public AtlasImage? LeftIcon { get; init; }

        // TopIcon
        public AtlasImage? TopIcon { get; init; }
    }
}
