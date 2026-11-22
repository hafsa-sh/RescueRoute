
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RescueRoute.Data;
using RescueRoute.ViewModels;

namespace RescueRoute.Controllers
{
    [Authorize(Roles = "Coordinator")]
    public class CoordinatorController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<IdentityUser> _userManager;

        public CoordinatorController(
            ApplicationDbContext context,
            UserManager<IdentityUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        public async Task<IActionResult> Index()
        {
            // Load emergency requests
            var requests = await _context.EmergencyRequests
                .OrderByDescending(r => r.Urgency == "Critical")
                .ThenByDescending(r => r.Urgency == "High")
                .ThenByDescending(r => r.CreatedAt)
                .ToListAsync();

            // Get all users with Volunteer role
            var volunteerUsers =
                await _userManager.GetUsersInRoleAsync("Volunteer");

            var volunteerIds = volunteerUsers
                .Select(u => u.Id)
                .ToList();

            // Load volunteer availability profiles
            var profiles = await _context.VolunteerProfiles
                .Where(p => volunteerIds.Contains(p.UserId))
                .ToListAsync();

            // Prepare volunteer information for dashboard
            var volunteers = volunteerUsers.Select(user =>
            {
                var profile = profiles
                    .FirstOrDefault(p => p.UserId == user.Id);

                return new CoordinatorVolunteerViewModel
                {
                    UserId = user.Id,
                    Username = user.UserName ?? "",
                    Email = user.Email ?? "",
                    AvailabilityStatus =
                        profile?.AvailabilityStatus ?? "Not Set",
                    ResourcesOffered =
                        profile?.ResourcesOffered ?? ""
                };
            }).ToList();

            // Send volunteer data to the view
            ViewBag.Volunteers = volunteers;

            return View(requests);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateStatus(
    int id, string status)
        {
            bool isAjax = Request.Headers["X-Requested-With"]
                == "XMLHttpRequest";

            string[] allowedStatuses =
            {
        "Pending Review",
        "Under Review",
        "Volunteer Assigned",
        "Completed"
    };

            if (!allowedStatuses.Contains(status))
            {
                if (isAjax)
                {
                    return BadRequest(new
                    {
                        success = false,
                        message = "Invalid request status."
                    });
                }

                TempData["Error"] = "Invalid request status.";
                return RedirectToAction(nameof(Index));
            }

            var request = await _context.EmergencyRequests
                .FindAsync(id);

            if (request == null)
            {
                if (isAjax)
                {
                    return NotFound(new
                    {
                        success = false,
                        message = "Emergency request not found."
                    });
                }

                return NotFound();
            }

            request.Status = status;

            await _context.SaveChangesAsync();

            const string successMessage =
                "Request status updated successfully!";

            if (isAjax)
            {
                return Json(new
                {
                    success = true,
                    message = successMessage,
                    requestId = request.Id,
                    status = request.Status
                });
            }

            TempData["Success"] = successMessage;
            return RedirectToAction(nameof(Index));
        }
        
    }
}
