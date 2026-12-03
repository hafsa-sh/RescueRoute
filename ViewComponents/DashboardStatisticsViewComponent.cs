using Microsoft.AspNetCore.Mvc;
using RescueRoute.Models;
using RescueRoute.ViewModels;

namespace RescueRoute.ViewComponents
{
    public class DashboardStatisticsViewComponent : ViewComponent
    {
        public IViewComponentResult Invoke(
            List<EmergencyRequest> requests)
        {
            var model = new DashboardStatisticsViewModel
            {
                Pending = requests.Count(r =>
                    r.Status == "Pending Review"),

                Awaiting = requests.Count(r =>
                    r.Status == "Under Review"),

                Assigned = requests.Count(r =>
                    r.Status == "Volunteer Assigned")
            };

            return View(model);
        }
    }
}
