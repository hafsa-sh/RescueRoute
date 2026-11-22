
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RescueRoute.Data;
using RescueRoute.Models;
using RescueRoute.Repositories.Interfaces;
using RescueRoute.ViewModels;

namespace RescueRoute.Controllers
{
    [Authorize(Roles = "Volunteer")]
    public class VolunteerController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<IdentityUser> _userManager;
        private readonly IVolunteerRepository _volunteerRepository;

        public VolunteerController(
            ApplicationDbContext context,
            UserManager<IdentityUser> userManager,
            IVolunteerRepository volunteerRepository)
        {
            _context = context;
            _userManager = userManager;
            _volunteerRepository = volunteerRepository;
        }

        public async Task<IActionResult> Index()
        {
            // Existing emergency requests functionality
            var requests = await _context.EmergencyRequests
                .Where(r => r.Status != "Completed")
                .OrderByDescending(r => r.Urgency == "Critical")
                .ThenByDescending(r => r.Urgency == "High")
                .ThenByDescending(r => r.CreatedAt)
                .ToListAsync();

            var userId = _userManager.GetUserId(User);

            if (string.IsNullOrEmpty(userId))
                return Challenge();

            // Get volunteer profile through repository
            var profile =
                await _volunteerRepository.GetByUserIdAsync(userId);

            ViewBag.AvailabilityStatus =
                profile?.AvailabilityStatus ?? "Available";

            ViewBag.ResourcesOffered =
                profile?.ResourcesOffered ?? "";

            return View(requests);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateAvailability(
            VolunteerAvailabilityViewModel model)
        {
            bool isAjax =
                Request.Headers["X-Requested-With"] == "XMLHttpRequest";

            var validStatuses = new[]
            {
                "Available",
                "Busy",
                "Unavailable"
            };

            if (!ModelState.IsValid ||
                !validStatuses.Contains(model.AvailabilityStatus))
            {
                const string errorMessage =
                    "Please provide valid availability information.";

                if (isAjax)
                {
                    return BadRequest(new
                    {
                        success = false,
                        message = errorMessage
                    });
                }

                TempData["Error"] = errorMessage;
                return RedirectToAction(nameof(Index));
            }

            var userId = _userManager.GetUserId(User);

            if (string.IsNullOrEmpty(userId))
            {
                if (isAjax)
                {
                    return Unauthorized(new
                    {
                        success = false,
                        message = "Please log in again."
                    });
                }

                return Challenge();
            }

            // Retrieve profile using repository
            var profile =
                await _volunteerRepository.GetByUserIdAsync(userId);

            if (profile == null)
            {
                profile = new VolunteerProfile
                {
                    UserId = userId,
                    AvailabilityStatus = model.AvailabilityStatus,
                    ResourcesOffered =
                        model.ResourcesOffered?.Trim() ?? "",
                    UpdatedAt = DateTime.UtcNow
                };
            }
            else
            {
                profile.AvailabilityStatus =
                    model.AvailabilityStatus;

                profile.ResourcesOffered =
                    model.ResourcesOffered?.Trim() ?? "";

                profile.UpdatedAt = DateTime.UtcNow;
            }

            // Save using repository instead of DbContext
            await _volunteerRepository.SaveAsync(profile);

            const string successMessage =
                "Your availability has been updated successfully.";

            if (isAjax)
            {
                return Json(new
                {
                    success = true,
                    message = successMessage,
                    availabilityStatus = profile.AvailabilityStatus,
                    resourcesOffered = profile.ResourcesOffered
                });
            }

            TempData["Success"] = successMessage;
            return RedirectToAction(nameof(Index));
        }
    }
}
