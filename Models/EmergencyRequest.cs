using System.ComponentModel.DataAnnotations.Schema;
using System;
using System.ComponentModel.DataAnnotations;

namespace RescueRoute.Models
{
    public class EmergencyRequest
    {
        public int Id { get; set; }

        [Required]
        public string RequesterId { get; set; } = "";

        [Required]
        public string AssistanceNeeded { get; set; } = "";

        [Required]
        public string Location { get; set; } = "";

        // Optional geographical coordinates
        [Range(-90, 90)]
        public double? Latitude { get; set; }

        [Range(-180, 180)]
        public double? Longitude { get; set; }

        [Required]
        public string Urgency { get; set; } = "Medium";

        [StringLength(20)]
        public string? CoordinatorPriority { get; set; }

        public DateTime? PriorityReviewedAt { get; set; }

        public string? PriorityReviewedById { get; set; }

        [NotMapped]
        public string EffectivePriority =>
            CoordinatorPriority ?? Urgency;
        [Required]
        public string Details { get; set; } = "";

        // Overall request status
        public string Status { get; set; } = "Pending Review";

        // Volunteer assignment
        public string? AssignedVolunteerId { get; set; }

        public DateTime? AssignedAt { get; set; }

        // Volunteer response
        public string VolunteerResponseStatus { get; set; } = "Pending";

        public DateTime? VolunteerAcceptedAt { get; set; }

        // Work progress
        public string ProgressStatus { get; set; } = "Not Started";

        [StringLength(1000)]
        public string ProgressNotes { get; set; } = "";

        public DateTime? StartedAt { get; set; }

        public DateTime? VolunteerCompletedAt { get; set; }

        // Requester verifies completion
        public DateTime? RequesterConfirmedAt { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.Now;
    }
}
