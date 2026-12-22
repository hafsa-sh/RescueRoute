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
                    r.Status == "Pending Review" &&
                    r.RequesterConfirmedAt == null),

                Awaiting = requests.Count(r =>
                    r.Status == "Under Review" &&
                    r.RequesterConfirmedAt == null),

                Assigned = requests.Count(r =>
                    r.Status == "Volunteer Assigned" &&
                    r.RequesterConfirmedAt == null),

                Completed = requests.Count(r =>
                    r.Status == "Completed" ||
                    r.RequesterConfirmedAt != null)
            };

            return View(model);
        }
    }
}