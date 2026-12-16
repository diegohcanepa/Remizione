using Engendro;

namespace Remizione
{
    /// <summary>
    /// MaterialProp
    /// </summary>
    public class MaterialProp : Prop
    {
        private bool consumed;

        // Constrcutor
        public MaterialProp(GameSession session, string name)
            : base(session, name)
        {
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
    }
}
