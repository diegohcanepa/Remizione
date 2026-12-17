using Engendro;

namespace Remizione
{
    /// <summary>
    /// Material
    /// </summary>
    public abstract class Material : Prop
    {
        private bool consumed;

        // Constrcutor
        protected Material(GameSession session, string name)
            : base(session, name)
        {
            Atlas = Atlases.Props;
            Verb = Verb.Lift;
        }

        // CanInteract
        public override bool CanInteract()
        {
            return !consumed && base.CanInteract();
        }

        // Consume
        public void Consume()
        {
            consumed = true;
            Tweens.OpacityTween = FloatTween.Create(TweenStyle.Linear, Opacity, 0, 1000, Unparent);
        }

        // MaterialType
        public abstract MaterialType MaterialType { get; }
    }
}
