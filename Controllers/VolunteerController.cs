using Microsoft.AspNetCore.SignalR;
using RescueRoute.Hubs;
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
        private readonly IHubContext<NotificationHub> _hubContext;
        private readonly ApplicationDbContext _context;
        private readonly UserManager<IdentityUser> _userManager;
        private readonly IVolunteerRepository _volunteerRepository;

        public VolunteerController(
            ApplicationDbContext context,
            UserManager<IdentityUser> userManager,
            IVolunteerRepository volunteerRepository,
            IHubContext<NotificationHub> hubContext)
        {
            _context = context;
            _userManager = userManager;
            _volunteerRepository = volunteerRepository;
            _hubContext = hubContext;
        }

        // Real-time notifications

        private async Task NotifyRequestUpdateAsync(
            EmergencyRequest request,
            string message)
        {
            await _hubContext.Clients
                .User(request.RequesterId)
                .SendAsync("ReceiveNotification", message);

            await _hubContext.Clients
                .Group("Coordinators")
                .SendAsync("ReceiveNotification", message);
        }

        // Volunteer dashboard and separate pages

        public async Task<IActionResult> Index(string? section)
        {
            var userId = _userManager.GetUserId(User);

            if (string.IsNullOrEmpty(userId))
                return Challenge();

            var requests = await _context.EmergencyRequests
                .AsNoTracking()
                .Where(r =>
                    r.AssignedVolunteerId == userId &&
                    r.VolunteerResponseStatus != "Rejected")
                .OrderByDescending(r => r.CreatedAt)
                .ToListAsync();

            // Completed assignments

            var completedRequests = requests
                .Where(r =>
                    r.VolunteerCompletedAt != null ||
                    r.RequesterConfirmedAt != null ||
                    r.Status == "Completed")
                .ToList();

            // Active assignments

            var activeRequests = requests
                .Where(r =>
                    r.VolunteerCompletedAt == null &&
                    r.RequesterConfirmedAt == null &&
                    r.Status != "Completed")
                .ToList();

            // New assignments

            var newRequests = activeRequests
                .Where(r =>
                    r.VolunteerResponseStatus == "Pending")
                .ToList();

            // Accepted assignments

            var assignedRequests = activeRequests
                .Where(r =>
                    r.VolunteerResponseStatus == "Accepted" &&
                    r.ProgressStatus != "On the Way" &&
                    r.ProgressStatus != "In Progress")
                .ToList();

            // In-progress assignments

            var inProgressRequests = activeRequests
                .Where(r =>
                    r.VolunteerResponseStatus == "Accepted" &&
                    (r.ProgressStatus == "On the Way" ||
                     r.ProgressStatus == "In Progress"))
                .ToList();

            // Dashboard statistics

            ViewBag.TotalRequests = requests.Count;

            ViewBag.NewCount = newRequests.Count;

            ViewBag.AssignedCount = assignedRequests.Count;

            ViewBag.InProgressCount = inProgressRequests.Count;

            ViewBag.CompletedCount = completedRequests.Count;

            ViewBag.WaitingConfirmationCount =
                completedRequests.Count(r =>
                    r.VolunteerCompletedAt != null &&
                    r.RequesterConfirmedAt == null &&
                    r.Status != "Completed");

            // Volunteer profile

            var profile =
                await _volunteerRepository.GetByUserIdAsync(userId);

            ViewBag.AvailabilityStatus =
                profile?.AvailabilityStatus ?? "Available";

            ViewBag.ResourcesOffered =
                profile?.ResourcesOffered ?? "";

            ViewBag.VolunteerLocation =
                profile?.Location ?? "";

            ViewBag.VolunteerLatitude =
                profile?.Latitude;

            ViewBag.VolunteerLongitude =
                profile?.Longitude;

            // Validate selected section

            var allowedSections = new[]
            {
                "overview",
                "new",
                "assigned",
                "progress",
                "completed",
                "availability"
            };

            section = section?.Trim().ToLowerInvariant()
                      ?? "overview";

            if (!allowedSections.Contains(section))
            {
                section = "overview";
            }

            ViewBag.CurrentSection = section;

            // Render separate pages

            return section switch
            {
                "new" =>
                    View("NewAssignments", newRequests),

                "assigned" =>
                    View("AssignedAssignments", assignedRequests),

                "progress" =>
                    View("InProgress", inProgressRequests),

                "completed" =>
                    View("Completed", completedRequests),

                "availability" =>
                    View("Availability", requests),

                _ =>
                    View("Index", requests)
            };
        }

        // Update volunteer availability

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateAvailability(
            VolunteerAvailabilityViewModel model)
        {
            bool isAjax =
                Request.Headers["X-Requested-With"] ==
                "XMLHttpRequest";

            var validStatuses = new[]
            {
                "Available",
                "Busy",
                "Unavailable"
            };

            if (!ModelState.IsValid ||
                !validStatuses.Contains(model.AvailabilityStatus) ||
                model.Latitude.HasValue != model.Longitude.HasValue)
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

                return RedirectToAction(nameof(Index),
                    new { section = "availability" });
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

            bool hasActiveAssignment =
                await _context.EmergencyRequests.AnyAsync(r =>
                    r.AssignedVolunteerId == userId &&
                    r.VolunteerResponseStatus != "Rejected" &&
                    r.RequesterConfirmedAt == null &&
                    r.Status != "Completed");

            if (model.AvailabilityStatus == "Available" &&
                hasActiveAssignment)
            {
                const string errorMessage =
                    "You cannot mark yourself as Available while you have an active assignment awaiting completion or confirmation.";

                if (isAjax)
                {
                    return BadRequest(new
                    {
                        success = false,
                        message = errorMessage
                    });
                }

                TempData["Error"] = errorMessage;

                return RedirectToAction(nameof(Index),
                    new { section = "availability" });
            }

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

            if (model.Location != null)
            {
                string newLocation = model.Location.Trim();

                if (profile.Location != newLocation &&
                    !model.Latitude.HasValue)
                {
                    profile.Latitude = null;
                    profile.Longitude = null;
                }

                profile.Location = newLocation;
            }

            if (model.Latitude.HasValue &&
                model.Longitude.HasValue)
            {
                profile.Latitude = model.Latitude;
                profile.Longitude = model.Longitude;
            }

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

            return RedirectToAction(nameof(Index),
                new { section = "availability" });
        }

        // Accept new assignment

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AcceptRequest(int id)
        {
            var userId = _userManager.GetUserId(User);

            if (string.IsNullOrEmpty(userId))
                return Challenge();

            var request = await _context.EmergencyRequests
                .FirstOrDefaultAsync(r =>
                    r.Id == id &&
                    r.AssignedVolunteerId == userId);

            if (request == null)
                return NotFound();

            if (request.VolunteerResponseStatus != "Pending")
            {
                TempData["Error"] =
                    "This assignment is no longer pending.";

                return RedirectToAction(nameof(Index),
                    new { section = "new" });
            }

            if (request.Status == "Completed" ||
                request.RequesterConfirmedAt != null)
            {
                TempData["Error"] =
                    "This request has already been completed.";

                return RedirectToAction(nameof(Index),
                    new { section = "new" });
            }

            request.VolunteerResponseStatus = "Accepted";

            request.VolunteerAcceptedAt = DateTime.UtcNow;

            request.ProgressStatus = "Accepted";

            await _context.SaveChangesAsync();

            await NotifyRequestUpdateAsync(
                request,
                $"Volunteer has accepted emergency request RR-{request.Id}.");

            TempData["Success"] =
                "You have accepted the emergency request.";

            return RedirectToAction(nameof(Index),
                new { section = "assigned" });
        }

        // Reject new assignment

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RejectRequest(int id)
        {
            var userId = _userManager.GetUserId(User);

            if (string.IsNullOrEmpty(userId))
                return Challenge();

            var request = await _context.EmergencyRequests
                .FirstOrDefaultAsync(r =>
                    r.Id == id &&
                    r.AssignedVolunteerId == userId);

            if (request == null)
                return NotFound();

            if (request.VolunteerResponseStatus != "Pending" ||
                request.Status == "Completed" ||
                request.RequesterConfirmedAt != null)
            {
                TempData["Error"] =
                    "This assignment can no longer be rejected.";

                return RedirectToAction(nameof(Index),
                    new { section = "new" });
            }

            request.VolunteerResponseStatus = "Rejected";

            request.ProgressStatus = "Not Started";

            request.VolunteerAcceptedAt = null;

            request.StartedAt = null;

            request.VolunteerCompletedAt = null;

            request.ProgressNotes = "";

            request.Status = "Under Review";

            // Check whether any other assignment is active

            bool hasOtherActiveAssignment =
                await _context.EmergencyRequests.AnyAsync(r =>
                    r.Id != id &&
                    r.AssignedVolunteerId == userId &&
                    r.VolunteerResponseStatus != "Rejected" &&
                    r.RequesterConfirmedAt == null &&
                    r.Status != "Completed");

            var profile = await _context.VolunteerProfiles
                .FirstOrDefaultAsync(p => p.UserId == userId);

            if (profile != null && !hasOtherActiveAssignment)
            {
                profile.AvailabilityStatus = "Available";

                profile.UpdatedAt = DateTime.UtcNow;
            }

            await _context.SaveChangesAsync();

            await NotifyRequestUpdateAsync(
                request,
                $"Volunteer has rejected request RR-{request.Id}. Coordinator will need to assign another volunteer.");

            TempData["Success"] =
                "Assignment rejected. The coordinator can assign another volunteer.";

            return RedirectToAction(nameof(Index),
                new { section = "new" });
        }

        // Update assignment progress

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateProgress(
            int id,
            string progressStatus,
            string? progressNotes)
        {
            var userId = _userManager.GetUserId(User);

            if (string.IsNullOrEmpty(userId))
                return Challenge();

            var allowedProgressStatuses = new[]
            {
                "On the Way",
                "In Progress"
            };

            if (!allowedProgressStatuses.Contains(progressStatus))
            {
                TempData["Error"] = "Invalid progress status.";

                return RedirectToAction(nameof(Index),
                    new { section = "assigned" });
            }

            var request = await _context.EmergencyRequests
                .FirstOrDefaultAsync(r =>
                    r.Id == id &&
                    r.AssignedVolunteerId == userId);

            if (request == null)
                return NotFound();

            if (request.VolunteerResponseStatus != "Accepted" ||
                request.VolunteerCompletedAt != null ||
                request.RequesterConfirmedAt != null ||
                request.Status == "Completed")
            {
                TempData["Error"] =
                    "You cannot update progress for this request.";

                return RedirectToAction(nameof(Index),
                    new { section = "assigned" });
            }

            if (progressNotes != null &&
                progressNotes.Length > 1000)
            {
                TempData["Error"] =
                    "Progress notes cannot exceed 1000 characters.";

                return RedirectToAction(nameof(Index),
                    new
                    {
                        section =
                            request.ProgressStatus == "On the Way" ||
                            request.ProgressStatus == "In Progress"
                                ? "progress"
                                : "assigned"
                    });
            }

            request.ProgressStatus = progressStatus;

            request.ProgressNotes =
                progressNotes?.Trim() ?? "";

            if (request.StartedAt == null)
            {
                request.StartedAt = DateTime.UtcNow;
            }

            await _context.SaveChangesAsync();

            await NotifyRequestUpdateAsync(
                request,
                $"Progress of request RR-{request.Id} updated to {request.ProgressStatus}.");

            TempData["Success"] =
                "Request progress updated successfully.";

            return RedirectToAction(nameof(Index),
                new { section = "progress" });
        }

        // Complete assignment

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CompleteRequest(int id)
        {
            var userId = _userManager.GetUserId(User);

            if (string.IsNullOrEmpty(userId))
                return Challenge();

            var request = await _context.EmergencyRequests
                .FirstOrDefaultAsync(r =>
                    r.Id == id &&
                    r.AssignedVolunteerId == userId);

            if (request == null)
                return NotFound();

            if (request.VolunteerResponseStatus != "Accepted" ||
                request.VolunteerCompletedAt != null ||
                request.RequesterConfirmedAt != null ||
                request.Status == "Completed")
            {
                TempData["Error"] =
                    "This request cannot be marked as completed.";

                return RedirectToAction(nameof(Index),
                    new { section = "progress" });
            }

            request.ProgressStatus = "Completed";

            request.VolunteerCompletedAt = DateTime.UtcNow;

            // Final completion requires requester confirmation

            await _context.SaveChangesAsync();

            await NotifyRequestUpdateAsync(
                request,
                $"Volunteer has completed work for request RR-{request.Id}. Waiting for requester confirmation.");

            TempData["Success"] =
                "Work completed. Waiting for requester confirmation.";

            return RedirectToAction(nameof(Index),
                new { section = "completed" });
        }
    }
}