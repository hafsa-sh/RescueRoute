namespace RescueRoute.ViewModels
{
    public class CoordinatorVolunteerViewModel
    {
        public string UserId { get; set; } = string.Empty;

        public string Username { get; set; } = string.Empty;

        public string Email { get; set; } = string.Empty;

        public string AvailabilityStatus { get; set; } = "Not Set";

        public string ResourcesOffered { get; set; } = string.Empty;

        public string Location { get; set; } = string.Empty;

        public double? Latitude { get; set; }

        public double? Longitude { get; set; }
    }
}