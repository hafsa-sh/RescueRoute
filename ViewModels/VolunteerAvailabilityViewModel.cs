using System.ComponentModel.DataAnnotations;

namespace RescueRoute.ViewModels
{
    public class VolunteerAvailabilityViewModel
    {
        [Required]
        public string AvailabilityStatus { get; set; } = "Available";

        [StringLength(500)]
        public string ResourcesOffered { get; set; } = string.Empty;
    }
}
