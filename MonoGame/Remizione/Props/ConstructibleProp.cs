using Adberration.Scripting;
using Engendro;
using Engendro.Audio;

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

        #region Protected members

        // OnLoad
        protected override void OnLoad()
        {
            base.OnLoad();
            AnimationPlayer.GoTo(CurrentPieces);
        }

        #endregion

        // Apply
        public void Apply(MaterialProp material)
        {
            if (BuildSound != null)
                PlaySound(BuildSound);

            CurrentPieces++;

            Tweens.XTween = FloatTween.Create(TweenStyle.Linear, X, X + .5f, 60, 12);
        }

        // BuildSound
        [ScriptProperty]
        public Sound? BuildSound { get; set; }

        // Built
        [ScriptProperty]
        public bool Built => RequiredPieces == CurrentPieces;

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

                    if (field > RequiredPieces)
                        field = RequiredPieces;
                    else
                        AnimationPlayer.GoTo(CurrentPieces);

                    ProgressLabel = RequiredPieces == 0 ? string.Empty : $"{(float)CurrentPieces / RequiredPieces * 100}%";
                }
            }
        }

        // PieceName
        [ScriptProperty]
        public string PieceName { get; set; } = string.Empty;

        // ProgressLabel
        public string ProgressLabel { get; private set; } = string.Empty;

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
