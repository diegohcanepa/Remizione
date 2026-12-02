using Adberration.Scripting;
using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace Remizione
{
    /// <summary>
    /// Dialog
    /// </summary>
    public sealed class Dialog : Collection<DialogOption>
    {
        private readonly List<DialogOption> availableOptions = [];

        #region Constructor

        // Constructor
        public Dialog(bool preventQuit)
        {
            this.PreventQuit = preventQuit;
            this.AvailableOptions = new(availableOptions);
            Invalidate();
        }

        #endregion

        #region Protected members

        // ClearItems
        protected override void ClearItems()
        {
            base.ClearItems();
            Invalidate();
        }

        // InsertItem
        protected override void InsertItem(int index, DialogOption item)
        {
            base.InsertItem(index, item);
            Invalidate();
        }

        // RemoveItem
        protected override void RemoveItem(int index)
        {
            base.RemoveItem(index);
            Invalidate();
        }

        // SetItem
        protected override void SetItem(int index, DialogOption item)
        {
            base.SetItem(index, item);
            Invalidate();
        }

        #endregion

        // Add
        public DialogOption Add(int id, string text, FlagCondition? condition)
        {
            var result = new DialogOption(this, id, text, condition);
            Add(result);
            return result;
        }

        // AvailableOptions
        public ReadOnlyCollection<DialogOption> AvailableOptions { get; private set; }

        // FindOption
        public DialogOption? FindOption(int id)
        {
            for (int i = 0; i < Count; i++)
            {
                if (this[i].Id == id)
                    return this[i];
            }

            return null;
        }

        // Insert
        public DialogOption Insert(int index, int id, string text, FlagCondition? condition)
        {
            var result = new DialogOption(this, id, text, condition);
            Insert(index, result);
            return result;
        }

        // Instance
        public static Dialog? Instance { get; set; }

        // Invalidate
        public void Invalidate()
        {
            availableOptions.Clear();
            for (int i = 0; i < Count; i++)
            {
                if (this[i].IsAvailable)
                    availableOptions.Add(this[i]);
            }
        }

        // IsEmpty
        public bool IsEmpty => AvailableOptions.Count == 0;

        // PreventQuit
        public bool PreventQuit { get; }

        // Remove
        public bool Remove(int id)
        {
            for (int i = 0; i < Count; i++)
            {
                if (this[i].Id == id)
                {
                    RemoveAt(i);
                    return true;
                }
            }

            return false;
        }

        // Title
        public string Title { get; set; } = string.Empty;
    }
}
