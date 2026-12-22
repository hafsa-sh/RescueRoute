namespace RescueRoute.ViewModels
{
    public class VolunteerSuggestionViewModel
    {
        public string UserId { get; set; } = string.Empty;

        public string Username { get; set; } = string.Empty;

        public string ResourcesOffered { get; set; } = string.Empty;

        public double? DistanceKm { get; set; }

        public int ResourceMatchScore { get; set; }
    }
}