using RescueRoute.Models;

namespace RescueRoute.ViewModels
{
    public class AdminMonitoringViewModel
    {
        public List<AdminVolunteerResourceViewModel> Volunteers
        { get; set; } = new();

        public List<AdminResourceCategoryViewModel> Categories
        { get; set; } = new();

        public List<EmergencyRequest> Requests
        { get; set; } = new();
    }


    public class AdminVolunteerResourceViewModel
    {
        public string Username { get; set; } = "";

        public string AccountStatus { get; set; } = "";

        public string AvailabilityStatus { get; set; } = "";

        public string ResourcesOffered { get; set; } = "";

        public string Location { get; set; } = "";

        public bool IsEligible { get; set; }
    }


    public class AdminResourceCategoryViewModel
    {
        public string Category { get; set; } = "";

        public int OpenRequests { get; set; }

        public int PotentialMatches { get; set; }

        public int PartialMatches { get; set; }
    }
}