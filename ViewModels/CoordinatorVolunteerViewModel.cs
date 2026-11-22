namespace RescueRoute.ViewModels
{
    public class CoordinatorVolunteerViewModel
    {
        public string UserId { get; set; } = string.Empty;
        public string Username { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string AvailabilityStatus { get; set; } = "Not Set";
        public string ResourcesOffered { get; set; } = string.Empty;
    }
}
