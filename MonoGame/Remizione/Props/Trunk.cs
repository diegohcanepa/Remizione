namespace Remizione
{
    /// <summary>
    /// Trunk
    /// </summary>
    public sealed class Trunk : LootContainer
    {
        // Constructor
        public Trunk(GameSession session, string name)
            : base(session, name)
        {
            AttachedLightPosition = new(6, 9);
        }

        // GetLabelKey
        protected override string GetLabelKey() => "Prop.Trunk";
    }
}