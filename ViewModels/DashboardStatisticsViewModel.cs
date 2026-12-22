namespace RescueRoute.ViewModels
{
    public class DashboardStatisticsViewModel
    {
        public int Pending { get; set; }

        public int Awaiting { get; set; }

        public int Assigned { get; set; }

        public int Completed { get; set; }
    }
}