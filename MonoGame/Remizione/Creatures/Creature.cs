namespace Remizione
{
    /// <summary>
    /// Creature
    /// </summary>
    public class Creature : Actor
    {
        // Constructor
        public Creature(GameSession session, string name)
            : base(session, name)
        {
            Faction = Faction.Creature;
            Verb = Verb.NoInteraction;
        }
    }
}
