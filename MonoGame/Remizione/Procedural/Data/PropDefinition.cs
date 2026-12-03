using Engendro;
using System.Text.Json;

namespace Remizione
{
    /// <summary>
    /// PropDefinition
    /// </summary>
    public sealed class PropDefinition : ThingDefinition
    {
        #region Constructor

        // Constructor
        public PropDefinition(JsonElement element)
            : base(element, true)
        {
            // Layer
            Layer = element.GetEnum("layer", PropLayer.Structure);
        }

        #endregion

        // Layer
        public PropLayer Layer { get; }
    }
}