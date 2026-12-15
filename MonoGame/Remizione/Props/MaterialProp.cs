using Engendro;

namespace Remizione
{
    /// <summary>
    /// MaterialProp
    /// </summary>
    public class MaterialProp : Prop
    {
        private bool applied;

        // Constrcutor
        public MaterialProp(GameSession session, string name)
            : base(session, name)
        {
        }

        // Apply
        public bool Apply(ConstructibleProp target)
        {
            if (target.PieceName != DeclaredName)
                return false;

            if (target.Built)
                return false;

            applied = true;

            target.Apply(this);

            Tweens.OpacityTween = FloatTween.Create(TweenStyle.Linear, Opacity, 0, 1000, Unparent);

            return true;
        }

        // CanInteract
        public override bool CanInteract()
        {
            return !applied && base.CanInteract();
        }
    }
}
