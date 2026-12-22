using RescueRoute.Helpers;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.AspNetCore.SignalR;
using RescueRoute.Hubs;
using RescueRoute.Data;
using RescueRoute.Models;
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


        // Workflow Helpers

        private static bool IsCompleted(EmergencyRequest request)
        {
            return request.Status == "Completed" ||
                   request.RequesterConfirmedAt != null;
        }

        private static bool HasAssignment(EmergencyRequest request)
        {
            return !string.IsNullOrEmpty(request.AssignedVolunteerId) &&
                   request.VolunteerResponseStatus != "Rejected";
        }

        private static string GetSection(EmergencyRequest request)
        {
            if (IsCompleted(request))
                return "completed";

            return request.Status switch
            {
                "Under Review" => "review",
                "Volunteer Assigned" => "assigned",
                _ => "pending"
            };
        }

        private IActionResult RedirectToQueue(string? section)
        {
            var allowedSections = new[]
            {
                "overview",
                "pending",
                "review",
                "assigned",
                "completed",
                "volunteers"
            };

            if (section == null ||
                !allowedSections.Contains(section))
            {
                section = "pending";
            }

            return RedirectToAction(nameof(Index),
                new { section });
        }

        private IActionResult QueueError(
            string message,
            string? section)
        {
            TempData["Error"] = message;

            return RedirectToQueue(section);
        }


        // Coordinator Dashboard

        [HttpGet]
        public async Task<IActionResult> Index(
            string? statusFilter,
            string? section)
        {
            var coordinatorId = _userManager.GetUserId(User);

            if (string.IsNullOrEmpty(coordinatorId))
                return Challenge();

            var sessionKey =
                "CoordinatorStatusFilter_" + coordinatorId;

            section = section?.Trim().ToLowerInvariant();

            section ??= statusFilter switch
            {
                "Pending Review" => "pending",
                "Under Review" => "review",
                "Volunteer Assigned" => "assigned",
                "Completed" => "completed",
                _ => "overview"
            };

            var allowedSections = new[]
            {
                "overview",
                "pending",
                "review",
                "assigned",
                "completed",
                "volunteers"
            };

            if (!allowedSections.Contains(section))
            {
                section = "overview";
            }

            ViewBag.CurrentSection = section;


            // Session-Based Status Filter

            var selectedStatus = section switch
            {
                "pending" => "Pending Review",
                "review" => "Under Review",
                "assigned" => "Volunteer Assigned",
                "completed" => "Completed",
                _ => null
            };

            if (selectedStatus != null)
            {
                HttpContext.Session.SetString(
                    sessionKey, selectedStatus);
            }

            ViewBag.SelectedFilter =
                HttpContext.Session.GetString(sessionKey)
                ?? "Pending Review";


            // Load Requests According to Effective Priority

            var requests = await _context.EmergencyRequests
                .AsNoTracking()
                .OrderByDescending(r =>
                    (r.CoordinatorPriority ?? r.Urgency) == "Critical")
                .ThenByDescending(r =>
                    (r.CoordinatorPriority ?? r.Urgency) == "High")
                .ThenByDescending(r => r.CreatedAt)
                .ToListAsync();


            // Separate Request Categories

            var completedRequests = requests
                .Where(IsCompleted)
                .ToList();

            var openRequests = requests
                .Where(r => !IsCompleted(r))
                .ToList();

            var pendingRequests = openRequests
                .Where(r => r.Status == "Pending Review")
                .ToList();

            var reviewRequests = openRequests
                .Where(r => r.Status == "Under Review")
                .ToList();

            var assignedRequests = openRequests
                .Where(r => r.Status == "Volunteer Assigned")
                .ToList();


            // Load Volunteer Accounts

            var volunteerUsers =
                await _userManager.GetUsersInRoleAsync("Volunteer");

            var volunteerIds = volunteerUsers
                .Select(u => u.Id)
                .ToList();

            var profiles = await _context.VolunteerProfiles
                .AsNoTracking()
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
                        profile?.ResourcesOffered ?? "",

                    Location = profile?.Location ?? "",

                    Latitude = profile?.Latitude,

                    Longitude = profile?.Longitude
                };

            }).ToList();

            ViewBag.Volunteers = volunteers;


            // Identify Volunteers with Active Assignments

            var activeVolunteerIds = openRequests
                .Where(HasAssignment)
                .Select(r => r.AssignedVolunteerId!)
                .ToHashSet();


            // Identify Locked Volunteer Accounts

            var lockedVolunteerIds = volunteerUsers
                .Where(u =>
                    u.LockoutEnabled &&
                    u.LockoutEnd.HasValue &&
                    u.LockoutEnd.Value > DateTimeOffset.UtcNow)
                .Select(u => u.Id)
                .ToHashSet();


            // Get Eligible Volunteers

            var availableVolunteers = volunteers
                .Where(v =>
                    v.AvailabilityStatus == "Available" &&
                    !activeVolunteerIds.Contains(v.UserId) &&
                    !lockedVolunteerIds.Contains(v.UserId))
                .ToList();

            ViewBag.EligibleVolunteerIds = availableVolunteers
                .Select(v => v.UserId)
                .ToHashSet();

            ViewBag.LockedVolunteerIds = lockedVolunteerIds;


            // Dashboard Statistics

            ViewBag.TotalRequests = requests.Count;

            ViewBag.PendingCount = pendingRequests.Count;

            ViewBag.ReviewCount = reviewRequests.Count;

            ViewBag.AssignedCount = assignedRequests.Count;

            ViewBag.CompletedCount = completedRequests.Count;

            ViewBag.TotalVolunteers = volunteers.Count;

            ViewBag.AvailableVolunteersCount =
                availableVolunteers.Count;

            ViewBag.CriticalCount =
                openRequests.Count(r =>
                    r.EffectivePriority == "Critical");


            // Volunteer Recommendation Algorithm

            var suggestionsByRequest =
                new Dictionary<int, List<VolunteerSuggestionViewModel>>();

            var requestsForMatching = section switch
            {
                "pending" => pendingRequests,

                "review" => reviewRequests,

                _ => new List<EmergencyRequest>()
            };

            foreach (var request in requestsForMatching)
            {
                if (HasAssignment(request))
                    continue;

                var suggestions = availableVolunteers
                    .Select(volunteer =>
                    {
                        double? distanceKm = null;

                        if (request.Latitude.HasValue &&
                            request.Longitude.HasValue &&
                            volunteer.Latitude.HasValue &&
                            volunteer.Longitude.HasValue)
                        {
                            distanceKm =
                                DistanceCalculator.CalculateDistanceInKm(
                                    request.Latitude.Value,
                                    request.Longitude.Value,
                                    volunteer.Latitude.Value,
                                    volunteer.Longitude.Value);
                        }

                        return new VolunteerSuggestionViewModel
                        {
                            UserId = volunteer.UserId,

                            Username = volunteer.Username,

                            ResourcesOffered =
                                volunteer.ResourcesOffered,

                            DistanceKm = distanceKm,

                            ResourceMatchScore =
                                ResourceMatcher.GetMatchScore(
                                    request.AssistanceNeeded,
                                    volunteer.ResourcesOffered)
                        };
                    })

                    .OrderByDescending(v => v.ResourceMatchScore)

                    .ThenBy(v => v.DistanceKm ?? double.MaxValue)

                    .ThenBy(v => v.Username)

                    .ToList();

                suggestionsByRequest[request.Id] = suggestions;
            }

            ViewBag.VolunteerSuggestions = suggestionsByRequest;


            // Render Separate Pages

            return section switch
            {
                "pending" =>
                    View("PendingRequests", pendingRequests),

                "review" =>
                    View("UnderReview", reviewRequests),

                "assigned" =>
                    View("AssignedRequests", assignedRequests),

                "completed" =>
                    View("CompletedRequests", completedRequests),

                "volunteers" =>
                    View("VolunteerDirectory", volunteers),

                _ =>
                    View("Index", requests)
            };
        }


        // Update Request Review Status

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateStatus(
            int id,
            string status,
            string? section)
        {
            bool isAjax =
                Request.Headers["X-Requested-With"] ==
                "XMLHttpRequest";

            IActionResult Fail(string message)
            {
                if (isAjax)
                {
                    return BadRequest(new
                    {
                        success = false,
                        message
                    });
                }

                return QueueError(message, section);
            }

            var allowedStatuses = new[]
            {
                "Pending Review",
                "Under Review"
            };

            if (!allowedStatuses.Contains(status))
            {
                return Fail("Invalid request status.");
            }

            var request = await _context.EmergencyRequests
                .FirstOrDefaultAsync(r => r.Id == id);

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

            if (IsCompleted(request))
            {
                return Fail(
                    "A completed request cannot be modified.");
            }

            if (HasAssignment(request))
            {
                return Fail(
                    "This request has an active volunteer assignment.");
            }

            bool statusChanged = request.Status != status;

            request.Status = status;

            await _context.SaveChangesAsync();


            // Invalidate Statistics Cache

            _cache.Remove(StatisticsRepository.CacheKey);

            if (statusChanged)
            {
                await _hubContext.Clients
                    .User(request.RequesterId)
                    .SendAsync(
                        "ReceiveNotification",
                        $"Request RR-{request.Id} status updated to {status}.");
            }

            const string successMessage =
                "Request status updated successfully.";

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

            return RedirectToQueue(GetSection(request));
        }


        // Review Request Priority

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdatePriority(
            int id,
            string priority,
            string? section)
        {
            var allowedPriorities = new[]
            {
                "Medium",
                "High",
                "Critical"
            };

            if (!allowedPriorities.Contains(priority))
            {
                return QueueError(
                    "Invalid priority selected.",
                    section);
            }

            var request = await _context.EmergencyRequests
                .FirstOrDefaultAsync(r => r.Id == id);

            if (request == null)
                return NotFound();

            if (IsCompleted(request))
            {
                return QueueError(
                    "A completed request cannot be modified.",
                    section);
            }

            var coordinatorId = _userManager.GetUserId(User);

            if (string.IsNullOrEmpty(coordinatorId))
                return Challenge();

            bool changed =
                request.CoordinatorPriority != priority;

            request.CoordinatorPriority = priority;

            request.PriorityReviewedAt = DateTime.UtcNow;

            request.PriorityReviewedById = coordinatorId;

            await _context.SaveChangesAsync();

            if (changed)
            {
                string message =
                    $"Coordinator has set the priority of request RR-{request.Id} to {priority}.";

                await _hubContext.Clients
                    .User(request.RequesterId)
                    .SendAsync("ReceiveNotification", message);

                if (HasAssignment(request))
                {
                    await _hubContext.Clients
                        .User(request.AssignedVolunteerId!)
                        .SendAsync("ReceiveNotification", message);
                }
            }

            TempData["Success"] =
                "Request priority reviewed successfully.";

            return RedirectToQueue(GetSection(request));
        }


        // Assign Volunteer
        // Protected by Role and Claim-Based Authorization Policy

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Policy = "VolunteerAssignmentPolicy")]
        public async Task<IActionResult> AssignVolunteer(
            int requestId,
            string volunteerId,
            string? section)
        {
            if (string.IsNullOrWhiteSpace(volunteerId))
            {
                return QueueError(
                    "Please select a volunteer.",
                    section);
            }

            string requesterId;

            try
            {
                // Transaction prevents conflicting assignments

                await using var transaction =
                    await _context.Database.BeginTransactionAsync(
                        System.Data.IsolationLevel.Serializable);

                var request = await _context.EmergencyRequests
                    .FirstOrDefaultAsync(r =>
                        r.Id == requestId);

                if (request == null)
                {
                    return QueueError(
                        "Emergency request not found.",
                        section);
                }

                if (IsCompleted(request))
                {
                    return QueueError(
                        "This request is already completed.",
                        section);
                }

                if (HasAssignment(request))
                {
                    return QueueError(
                        "This request already has an active assignment.",
                        section);
                }


                // Verify Volunteer Account and Role

                var volunteer =
                    await _userManager.FindByIdAsync(volunteerId);

                if (volunteer == null ||
                    !await _userManager.IsInRoleAsync(
                        volunteer, "Volunteer"))
                {
                    return QueueError(
                        "Invalid volunteer selected.",
                        section);
                }

                if (await _userManager.IsLockedOutAsync(volunteer))
                {
                    return QueueError(
                        "This volunteer account is locked.",
                        section);
                }


                // Check Volunteer Availability

                var profile = await _context.VolunteerProfiles
                    .FirstOrDefaultAsync(v =>
                        v.UserId == volunteerId);

                if (profile == null ||
                    profile.AvailabilityStatus != "Available")
                {
                    return QueueError(
                        "Selected volunteer is not available.",
                        section);
                }


                // Prevent Duplicate Active Assignments

                bool hasOtherActiveAssignment =
                    await _context.EmergencyRequests.AnyAsync(r =>
                        r.AssignedVolunteerId == volunteerId &&
                        r.VolunteerResponseStatus != "Rejected" &&
                        r.RequesterConfirmedAt == null &&
                        r.Status != "Completed");

                if (hasOtherActiveAssignment)
                {
                    return QueueError(
                        "This volunteer already has an active assignment.",
                        section);
                }


                // Assign Volunteer

                request.AssignedVolunteerId = volunteerId;

                request.AssignedAt = DateTime.UtcNow;

                request.VolunteerResponseStatus = "Pending";

                request.VolunteerAcceptedAt = null;

                request.ProgressStatus = "Not Started";

                request.ProgressNotes = "";

                request.StartedAt = null;

                request.VolunteerCompletedAt = null;

                request.RequesterConfirmedAt = null;

                request.Status = "Volunteer Assigned";


                // Mark Volunteer as Busy

                profile.AvailabilityStatus = "Busy";

                profile.UpdatedAt = DateTime.UtcNow;

                requesterId = request.RequesterId;

                await _context.SaveChangesAsync();

                await transaction.CommitAsync();
            }

            // Handle SQL Server Deadlock

            catch (Microsoft.Data.SqlClient.SqlException ex)
                when (ex.Number == 1205)
            {
                return QueueError(
                    "Another assignment was being updated. Please try again.",
                    section);
            }

            catch (DbUpdateException ex)
                when (ex.InnerException
                    is Microsoft.Data.SqlClient.SqlException sqlEx
                    && sqlEx.Number == 1205)
            {
                return QueueError(
                    "Another assignment was being updated. Please try again.",
                    section);
            }


            // Invalidate Cache

            _cache.Remove(StatisticsRepository.CacheKey);


            // Notify Assigned Volunteer

            await _hubContext.Clients
                .User(volunteerId)
                .SendAsync(
                    "ReceiveNotification",
                    "A new emergency request has been assigned to you.");


            // Notify Requester

            await _hubContext.Clients
                .User(requesterId)
                .SendAsync(
                    "ReceiveNotification",
                    "A volunteer has been assigned to your emergency request.");

            TempData["Success"] =
                "Volunteer assigned successfully.";

            return RedirectToQueue("assigned");
        }
    }
}