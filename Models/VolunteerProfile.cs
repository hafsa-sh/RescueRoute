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

        public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
    }
}
