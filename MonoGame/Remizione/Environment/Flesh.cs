using Engendro;

namespace Remizione
{
    /// <summary>
    /// Flesh
    /// </summary>
    public sealed class Flesh : Prop
    {
        // Constructor
        public Flesh(GameSession session, string name)
            : base(session, name)
        {
            Atlas = Atlases.Environment;
            LabelKey = "Prop.Flesh";
            Hotspot = new Polygon("8,1;22,4;22,7;0,7;0,1");
            Opacity = .5f;
            RenderLayer = RenderLayer.Background;
        }

        // CanInteract
        public override bool CanInteract()
        {
            return true;
        }
    }
}
