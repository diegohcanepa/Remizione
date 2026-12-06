using Adberration.Scripting;
using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace Remizione
{
    /// <summary>
    /// Dialog
    /// </summary>
    public sealed class Dialog
    {
        private readonly List<DialogOption> availableOptions = [];
        private readonly List<DialogOption> options = [];

        #region Constructor

        // Constructor
        public Dialog()
        {
            this.AvailableOptions = new(availableOptions);
            this.Options = new(options);

            Invalidate();
        }

        #endregion

        // Add
        public DialogOption Add(int id, string text, FlagCondition? condition)
        {
            var result = new DialogOption(this, id, text, condition);
            options.Add(result);
            Invalidate();
            return result;
        }

        // AvailableOptions
        public ReadOnlyCollection<DialogOption> AvailableOptions { get; }

        // FindOption
        public DialogOption? FindOption(int id)
        {
            for (int i = 0; i < options.Count; i++)
            {
                if (options[i].Id == id)
                    return options[i];
            }

            return null;
        }

        // Instance
        public static Dialog? Instance { get; set; }

        // Invalidate
        public void Invalidate()
        {
            PreventQuit = false;
            availableOptions.Clear();

            for (int i = 0; i < options.Count; i++)
            {
                if (options[i].IsAvailable)
                {
                    availableOptions.Add(options[i]);
                    if (options[i].Id <= 0)
                        PreventQuit = false;
                }
            }
        }

        // Options
        public ReadOnlyCollection<DialogOption> Options { get; }

        // PreventQuit
        public bool PreventQuit { get; private set; }

        // Title
        public string Title { get; set; } = string.Empty;
    }
}
