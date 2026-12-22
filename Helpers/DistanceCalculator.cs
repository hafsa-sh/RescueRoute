using System;

namespace RescueRoute.Helpers
{
    public static class DistanceCalculator
    {
        private const double EarthRadiusKm = 6371.0;

        public static double CalculateDistanceInKm(
            double lat1,
            double lon1,
            double lat2,
            double lon2)
        {
            double dLat = ToRadians(lat2 - lat1);

            double dLon = ToRadians(lon2 - lon1);

            double latitude1 = ToRadians(lat1);

            double latitude2 = ToRadians(lat2);

            double a =
                Math.Sin(dLat / 2) * Math.Sin(dLat / 2) +
                Math.Cos(latitude1) *
                Math.Cos(latitude2) *
                Math.Sin(dLon / 2) * Math.Sin(dLon / 2);

            a = Math.Clamp(a, 0.0, 1.0);

            double c = 2 * Math.Atan2(
                Math.Sqrt(a),
                Math.Sqrt(1 - a)
            );

            return EarthRadiusKm * c;
        }

        private static double ToRadians(double degrees)
        {
            return degrees * Math.PI / 180;
        }
    }
}