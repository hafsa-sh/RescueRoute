using System;
using System.Linq;
using System.Collections.Generic;

namespace RescueRoute.Helpers
{
    public static class ResourceMatcher
    {
        public static int GetMatchScore(
            string assistanceNeeded,
            string? resourcesOffered)
        {
            if (string.IsNullOrWhiteSpace(resourcesOffered))
            {
                return 0;
            }

            var resources = resourcesOffered

                .Split(
                    new[] { ',', ';', '|', '\n', '\r' },
                    StringSplitOptions.RemoveEmptyEntries |
                    StringSplitOptions.TrimEntries
                )

                .ToHashSet(StringComparer.OrdinalIgnoreCase);


            bool HasAny(params string[] names)
            {
                return names.Any(resources.Contains);
            }


            switch (assistanceNeeded.Trim().ToLowerInvariant())
            {
                case "medical supplies":

                    return HasAny(
                        "Medical supplies",
                        "First aid",
                        "First aid kit",
                        "Medicine",
                        "Medicines",
                        "Bandages"
                    ) ? 2 : 0;


                case "food and water":

                    bool hasFood = HasAny(
                        "Food",
                        "Meals",
                        "Groceries"
                    );

                    bool hasWater = HasAny(
                        "Water",
                        "Drinking water",
                        "Bottled water"
                    );

                    if (HasAny("Food and water", "Food & water") ||
                        (hasFood && hasWater))
                    {
                        return 2;
                    }

                    if (hasFood || hasWater)
                    {
                        return 1;
                    }

                    return 0;


                case "temporary shelter":

                    return HasAny(
                        "Temporary shelter",
                        "Shelter",
                        "Tent",
                        "Tents",
                        "Accommodation"
                    ) ? 2 : 0;


                case "transport":

                    return HasAny(
                        "Transport",
                        "Transportation",
                        "Vehicle",
                        "Car",
                        "Van",
                        "Boat",
                        "Ambulance"
                    ) ? 2 : 0;


                default:

                    return 0;
            }
        }
    }
}