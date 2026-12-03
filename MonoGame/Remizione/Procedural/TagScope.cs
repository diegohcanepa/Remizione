using Engendro.Collections;
using System.Collections.Generic;
using System.Text.Json;

namespace Remizione
{
    /// <summary>
    /// TagScope
    /// </summary>
    public sealed class TagScope
    {
        #region Constructor

        // Constructor
        public TagScope(IList<Tag> allowTags, IList<Tag> denyTags)
        {
            this.AllowTags = new(allowTags);
            this.DenyTags = new(denyTags);
        }

        #endregion

        // AllowTags
        public ReadOnlyEnumSet<Tag> AllowTags { get; }

        // DenyTags
        public ReadOnlyEnumSet<Tag> DenyTags { get; }

        // FromJson
        public static TagScope FromJson(JsonElement element)
        {
            var allowTags = ReadOnlyEnumSet<Tag>.FromJsonOrEmpty(element, "allowTags");
            var denyTags = ReadOnlyEnumSet<Tag>.FromJsonOrEmpty(element, "denyTags");

            return new TagScope(allowTags, denyTags);
        }

        // Test
        public static bool Test(TagScope scope, ReadOnlyEnumSet<Tag> roomTags)
        {
            if (scope.DenyTags.Count > 0 && scope.DenyTags.Intersects(roomTags))
                return false;

            if (scope.AllowTags.Count > 0 && !scope.AllowTags.Intersects(roomTags))
                return false;

            return true;
        }
    }
}