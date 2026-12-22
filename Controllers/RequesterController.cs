using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using RescueRoute.Data;
using RescueRoute.Hubs;
using RescueRoute.Models;
using RescueRoute.Repositories;
using RescueRoute.Repositories.Interfaces;

namespace RescueRoute.Controllers
{
    [Authorize(Roles = "Requester")]
    public class RequesterController : Controller
    {
        private readonly IEmergencyRequestRepository _requestRepository;
        private readonly UserManager<IdentityUser> _userManager;
        private readonly IHubContext<NotificationHub> _hubContext;
        private readonly ApplicationDbContext _context;
        private readonly IMemoryCache _cache;

        public RequesterController(
            IEmergencyRequestRepository requestRepository,
            UserManager<IdentityUser> userManager,
            IHubContext<NotificationHub> hubContext,
            ApplicationDbContext context,
            IMemoryCache cache)
        {
            _requestRepository = requestRepository;
            _userManager = userManager;
            _hubContext = hubContext;
            _context = context;
            _cache = cache;
        }

        // Requester Dashboard

        public async Task<IActionResult> Index(string? section)
        {
            var userId = _userManager.GetUserId(User);

            if (string.IsNullOrEmpty(userId))
                return Challenge();

            var requests =
                await _requestRepository.GetByRequesterIdAsync(userId);

            var completedRequests = requests
                .Where(r =>
                    r.Status == "Completed" ||
                    r.RequesterConfirmedAt != null)
                .ToList();

            var openRequests = requests
                .Where(r =>
                    r.Status != "Completed" &&
                    r.RequesterConfirmedAt == null)
                .ToList();

            var pendingRequests = openRequests
                .Where(r =>
                    string.IsNullOrEmpty(r.AssignedVolunteerId) ||
                    r.VolunteerResponseStatus == "Rejected")
                .ToList();

            var activeRequests = openRequests
                .Where(r =>
                    !string.IsNullOrEmpty(r.AssignedVolunteerId) &&
                    r.VolunteerResponseStatus != "Rejected")
                .ToList();

            // Dashboard statistics

            ViewBag.TotalRequests = requests.Count;

            ViewBag.PendingCount = pendingRequests.Count;

            ViewBag.ActiveCount = activeRequests.Count;

            ViewBag.CompletedCount = completedRequests.Count;

            ViewBag.WaitingConfirmationCount =
                activeRequests.Count(r =>
                    r.VolunteerCompletedAt != null);

            // Validate selected section

            section = section?.Trim().ToLowerInvariant()
                      ?? "overview";

            var allowedSections = new[]
            {
                "overview",
                "new",
                "pending",
                "active",
                "completed"
            };

            if (!allowedSections.Contains(section))
            {
                section = "overview";
            }

            ViewBag.CurrentSection = section;

            // Render separate views

            return section switch
            {
                "new" =>
                    View("NewRequest", requests),

                "pending" =>
                    View("PendingRequests", pendingRequests),

                "active" =>
                    View("ActiveRequests", activeRequests),

                "completed" =>
                    View("CompletedRequests", completedRequests),

                _ =>
                    View("Index", requests)
            };
        }

        // Create Emergency Request

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(
            string assistanceNeeded,
            string location,
            string urgency,
            string details,
            double? latitude,
            double? longitude)
        {
            // Validate geographical coordinates

            if (!ModelState.IsValid ||
                latitude.HasValue != longitude.HasValue ||
                (latitude.HasValue &&
                    !(latitude.Value >= -90 &&
                      latitude.Value <= 90)) ||
                (longitude.HasValue &&
                    !(longitude.Value >= -180 &&
                      longitude.Value <= 180)))
            {
                TempData["Error"] =
                    "Invalid request information or location coordinates.";

                return RedirectToAction(nameof(Index),
                    new { section = "new" });
            }

            // Validate request information

            if (string.IsNullOrWhiteSpace(assistanceNeeded) ||
                string.IsNullOrWhiteSpace(location) ||
                string.IsNullOrWhiteSpace(details) ||
                !new[] { "Medium", "High", "Critical" }
                    .Contains(urgency))
            {
                TempData["Error"] =
                    "Please provide valid request details.";

                return RedirectToAction(nameof(Index),
                    new { section = "new" });
            }

            var userId = _userManager.GetUserId(User);

            if (string.IsNullOrEmpty(userId))
                return Challenge();

            // Create emergency request

            var request = new EmergencyRequest
            {
                RequesterId = userId,

                AssistanceNeeded = assistanceNeeded.Trim(),

                Location = location.Trim(),

                Latitude = latitude,

                Longitude = longitude,

                Urgency = urgency,

                Details = details.Trim(),

                Status = "Pending Review"
            };

            // Save request

            await _requestRepository.AddAsync(request);

            // Notify coordinators

            await _hubContext.Clients
                .Group("Coordinators")
                .SendAsync(
                    "ReceiveNotification",
                    $"New emergency request RR-{request.Id} received. Urgency: {request.Urgency}."
                );

            TempData["Success"] =
                "Request submitted successfully!";

            // Open Pending Requests page

            return RedirectToAction(nameof(Index),
                new { section = "pending" });
        }

        // Confirm Completion

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ConfirmCompletion(int id)
        {
            var userId = _userManager.GetUserId(User);

            if (string.IsNullOrEmpty(userId))
                return Challenge();

            // Requester can only confirm their own request

            var request = await _context.EmergencyRequests
                .FirstOrDefaultAsync(r =>
                    r.Id == id &&
                    r.RequesterId == userId);

            if (request == null)
                return NotFound();

            // Prevent duplicate confirmation

            if (request.RequesterConfirmedAt != null ||
                request.Status == "Completed")
            {
                TempData["Error"] =
                    "This request has already been confirmed.";

                return RedirectToAction(nameof(Index),
                    new { section = "completed" });
            }

            // Volunteer must complete the work first

            if (request.VolunteerCompletedAt == null ||
                request.VolunteerResponseStatus != "Accepted")
            {
                TempData["Error"] =
                    "The volunteer has not marked this work as completed yet.";

                return RedirectToAction(nameof(Index),
                    new { section = "active" });
            }

            var volunteerId = request.AssignedVolunteerId;

            // Mark request completed

            request.RequesterConfirmedAt = DateTime.UtcNow;

            request.Status = "Completed";

            request.ProgressStatus = "Completed";

            // Restore volunteer availability

            if (!string.IsNullOrEmpty(volunteerId))
            {
                var hasOtherActiveAssignment =
                    await _context.EmergencyRequests.AnyAsync(r =>
                        r.AssignedVolunteerId == volunteerId &&
                        r.Id != request.Id &&
                        r.RequesterConfirmedAt == null &&
                        r.VolunteerResponseStatus != "Rejected" &&
                        r.Status != "Completed");

                if (!hasOtherActiveAssignment)
                {
                    var profile = await _context.VolunteerProfiles
                        .FirstOrDefaultAsync(p =>
                            p.UserId == volunteerId);

                    if (profile != null)
                    {
                        profile.AvailabilityStatus = "Available";

                        profile.UpdatedAt = DateTime.UtcNow;
                    }
                }
            }

            // Save changes

            await _context.SaveChangesAsync();

            // Invalidate dashboard statistics cache

            _cache.Remove(StatisticsRepository.CacheKey);

            // Notify coordinators

            await _hubContext.Clients
                .Group("Coordinators")
                .SendAsync(
                    "ReceiveNotification",
                    $"Emergency request RR-{request.Id} has been completed and confirmed by the requester."
                );

            // Notify assigned volunteer

            if (!string.IsNullOrEmpty(volunteerId))
            {
                await _hubContext.Clients
                    .User(volunteerId)
                    .SendAsync(
                        "ReceiveNotification",
                        $"Requester has confirmed completion of request RR-{request.Id}."
                    );
            }

            TempData["Success"] =
                "Completion confirmed successfully! Your emergency request is now completed.";

            // Open Completed Requests page

            return RedirectToAction(nameof(Index),
                new { section = "completed" });
        }
    }
}