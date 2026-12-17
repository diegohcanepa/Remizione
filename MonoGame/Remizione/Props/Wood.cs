namespace Remizione
{
    /// <summary>
    /// Wood
    /// </summary>
    public sealed class Wood : Material
    {
        // Constructor
        public Wood(GameSession session, string name)
            : base(session, name)
        {
            Collider = new("7,9;8,12;-1,12;0,9");
            DepthOffset = 1;
            Hotspot = new("18,-1;18,5;0,5;0,-1");
            LabelKey = "MaterialType.Wood";
            RenderLayer = RenderLayer.Background;
            ShadowSpotSize = 0;
            StandPoint = new(8, 0);
        }

        // MaterialType
        public override MaterialType MaterialType => MaterialType.Wood;
    }
}
