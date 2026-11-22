
namespace RescueRoute.ViewModels
{
    public class AdminUserDetailsViewModel
    {
        public string Id { get; set; } = "";
        public string Username { get; set; } = "";
        public string Email { get; set; } = "";
        public string Role { get; set; } = "";
        public string Status { get; set; } = "";

        // Volunteer-specific information
        public string AvailabilityStatus { get; set; } = "";
        public string ResourcesOffered { get; set; } = "";
    }
}

