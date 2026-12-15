using Adberration.Scripting;
using Windows.Graphics.Printing3D;

namespace Remizione
{
    /// <summary>
    /// ConstructibleProp
    /// </summary>
    public class ConstructibleProp : Prop
    {
        // Constructor
        public ConstructibleProp(GameSession session, string name)
            : base(session, name)
        {
            AutoPlayAnimation = false;
        }

        #region Private members

        // Invalidate
        private void Invalidate()
        {
            Sprite.ClearAnimations();
            var animation = AddAnimation("Default");
            animation.AddFrameSequence(DefaultImageName, 1000, 1, RequiredPieces);
        }

        #endregion

        // OnLoad
        protected override void OnLoad()
        {
            base.OnLoad();
            AnimationPlayer.GoTo(CurrentPieces);
        }

        // CurrentPieces
        [ScriptProperty]
        public int CurrentPieces
        {
            get;
            set
            {
                if (value != field)
                {
                    field = value;
                    AnimationPlayer.GoTo(CurrentPieces);
                }
            }
        }

        // RequiredPieces
        [ScriptProperty]
        public int RequiredPieces
        {
            get;
            set
            {
                if (value != field)
                {
                    field = value;
                    if (field < 1)
                        field = 1;

                    Invalidate();
                }
            }
        }
    }
}
