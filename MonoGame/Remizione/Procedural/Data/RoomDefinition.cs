using Engendro;
using System.Collections.Generic;
using System.Text.Json;

namespace Remizione
{
    /// <summary>
    /// RoomDefinition
    /// </summary>
    public sealed class RoomDefinition : EntityDefinition
    {
        #region Private fields

        private readonly List<Placeholder> placeholders = [];

        #endregion

        #region Constructor

        // Constructor
        public RoomDefinition(JsonElement element)
            : base(element)
        {
            // MinActors
            this.MinActors = element.GetInt32("minActors", 0);

            // MaxActors
            this.MaxActors = element.GetInt32("maxActors", 0);

            if (MinActors > MaxActors)
                RaiseValidationError(this, $"Minimum actors exceeds maximum actors.");

            // MinGroundProps
            this.MinGroundProps = element.GetInt32("minGroundProps", 0);

            // MaxGroundProps
            this.MaxGroundProps = element.GetInt32("maxGroundProps", 0);

            if (MinGroundProps > MaxGroundProps)
                RaiseValidationError(this, $"Minimum ground props exceeds maximum ground props.");

            // MinStructureProps
            this.MinStructureProps = element.GetInt32("minStructureProps", 0);

            // MaxStructureProps
            this.MaxStructureProps = element.GetInt32("maxStructureProps", 0);

            if (MinStructureProps > MaxStructureProps)
                RaiseValidationError(this, $"Minimum structure props exceeds maximum structure props.");

            // Placeholders
            if (element.TryGetProperty("placeholders", out JsonElement placeholdersElement))
            {
                foreach (var phElement in placeholdersElement.EnumerateArray())
                {
                    placeholders.Add(new Placeholder(phElement));
                }
            }

            Placeholders = new(placeholders);
        }

        #endregion

        // GetPlaceholders
        public List<Placeholder> GetPlaceholders(PlaceholderContentType contentType)
        {
            var result = new List<Placeholder>();

            for (int i = 0; i < placeholders.Count; i++)
            {
                if (placeholders[i].ContentType == contentType)
                    result.Add(placeholders[i]);
            }

            return result;
        }

        // MaxActors
        public int MaxActors { get; }

        // MaxGroundProps
        public int MaxGroundProps { get; }

        // MaxStructureProps
        public int MaxStructureProps { get; }

        // MinActors
        public int MinActors { get; }

        // MinGroundProps
        public int MinGroundProps { get; }

        // MinStructureProps
        public int MinStructureProps { get; }

        // Placeholders
        public ReadOnlyPlaceholderCollection Placeholders { get; }
    }
}