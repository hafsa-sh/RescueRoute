using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.AspNetCore.SignalR;
using RescueRoute.Hubs;
using RescueRoute.Data;
using RescueRoute.Repositories;
using RescueRoute.ViewModels;

namespace RescueRoute.Controllers
{
    [Authorize(Roles = "Coordinator")]
    public class CoordinatorController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<IdentityUser> _userManager;
        private readonly IMemoryCache _cache;
        private readonly IHubContext<NotificationHub> _hubContext;

        public CoordinatorController(
            ApplicationDbContext context,
            UserManager<IdentityUser> userManager,
            IMemoryCache cache,
            IHubContext<NotificationHub> hubContext)
        {
            _context = context;
            _userManager = userManager;
            _cache = cache;
            _hubContext = hubContext;
        }

        public async Task<IActionResult> Index(string? statusFilter)
        {
            var sessionKey = "CoordinatorStatusFilter_" +
                _userManager.GetUserId(User);

            string[] allowedFilters =
            {
                "All",
                "Pending Review",
                "Under Review",
                "Volunteer Assigned",
                "Completed"
            };

            if (statusFilter != null &&
                allowedFilters.Contains(statusFilter))
            {
                HttpContext.Session.SetString(
                    sessionKey, statusFilter);
            }

            var selectedFilter =
                HttpContext.Session.GetString(sessionKey)
                ?? "All";

            ViewBag.SelectedFilter = selectedFilter;

            var requests = await _context.EmergencyRequests
                .OrderByDescending(r => r.Urgency == "Critical")
                .ThenByDescending(r => r.Urgency == "High")
                .ThenByDescending(r => r.CreatedAt)
                .ToListAsync();

            var volunteerUsers =
                await _userManager.GetUsersInRoleAsync("Volunteer");

            var volunteerIds = volunteerUsers
                .Select(u => u.Id)
                .ToList();

            var profiles = await _context.VolunteerProfiles
                .Where(p => volunteerIds.Contains(p.UserId))
                .ToListAsync();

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

            bool statusChanged = request.Status != status;

            request.Status = status;

            await _context.SaveChangesAsync();

            _cache.Remove(StatisticsRepository.CacheKey);

            if (statusChanged)
            {
                await _hubContext.Clients
                    .User(request.RequesterId)
                    .SendAsync("ReceiveNotification",
                        $"Your request RR-{request.Id} status has been updated to {request.Status}.");
            }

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