using System.ComponentModel.DataAnnotations;

namespace RescueRoute.ViewModels
{
    public class VolunteerAvailabilityViewModel
    {
        [Required]
        public string AvailabilityStatus { get; set; } = "Available";

        [StringLength(500)]
        public string ResourcesOffered { get; set; } = string.Empty;

        [StringLength(250)]
        public string? Location { get; set; }

        [Range(-90.0, 90.0)]
        public double? Latitude { get; set; }

        [Range(-180.0, 180.0)]
        public double? Longitude { get; set; }
    }
}