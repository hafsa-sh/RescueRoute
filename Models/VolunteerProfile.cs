
using System;
using System.ComponentModel.DataAnnotations;

namespace RescueRoute.Models
{
    public class VolunteerProfile
    {
        public int Id { get; set; }

        [Required]
        public string UserId { get; set; } = string.Empty;

        [Required]
        public string AvailabilityStatus { get; set; } = "Available";

        [StringLength(500)]
        public string ResourcesOffered { get; set; } = string.Empty;

        // Volunteer location
        [StringLength(250)]
        public string Location { get; set; } = string.Empty;

        [Range(-90, 90)]
        public double? Latitude { get; set; }

        [Range(-180, 180)]
        public double? Longitude { get; set; }

        public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
    }
}
