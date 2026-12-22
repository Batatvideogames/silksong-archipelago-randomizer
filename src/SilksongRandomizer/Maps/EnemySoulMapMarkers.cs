using System;
using System.Collections.Generic;
using System.Linq;

namespace SilksongRandomizer
{
    internal static class EnemySoulMapMarkers
    {
        private static readonly HashSet<string> SoulItems = new HashSet<string>(
            EnemySoulState.Names.Select(EnemySoulState.ItemName), StringComparer.OrdinalIgnoreCase);
        internal static bool IsSoulItem(string item) => item != null && SoulItems.Contains(item);

        internal static MapCheckPosition Position(string location, string species, string scene)
        {
            if (species == "Swamp Squit" && string.Equals(scene, "Shadow_04b", StringComparison.OrdinalIgnoreCase))
                return new MapCheckPosition(location, scene, 164.89f, 58.33f, 185f, 74f, MapMarkerPositionConfidence.ExactUpstream);
            if (species == "Marrowmaw" && string.Equals(scene, "Tut_01", StringComparison.OrdinalIgnoreCase))
                return new MapCheckPosition(location, scene, 101.233429f, 17.286209f, 120f, 120f, MapMarkerPositionConfidence.ExactUpstream);
            if (species == "Conchfly" && string.Equals(scene, "Coral_38", StringComparison.OrdinalIgnoreCase))
                return new MapCheckPosition(location, scene, 75.06f, 69.42f, 131f, 95f, MapMarkerPositionConfidence.ExactUpstream);
            return new MapCheckPosition(location, scene, .5f, .5f, 1f, 1f, MapMarkerPositionConfidence.RoomCenter);
        }

    }
}
